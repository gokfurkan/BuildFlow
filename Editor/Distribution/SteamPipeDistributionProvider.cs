using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using FurkanGok.BuildFlow.Build;
using FurkanGok.BuildFlow.Utilities;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace FurkanGok.BuildFlow.Distribution
{
    /// <summary>
    /// Stages a Windows Standalone build for SteamPipe, writes multi-depot VDF scripts,
    /// optionally invokes SteamCMD, and can poll partner Web API status.
    /// </summary>
    public sealed class SteamPipeDistributionProvider : IDistributionProvider
    {
        public string Id => SteamDistributionRoadmap.ProviderId;
        public string DisplayName => SteamDistributionRoadmap.DisplayName;

        public BuildFlowTargetPlatform[] SupportedSourcePlatforms { get; } =
        {
            BuildFlowTargetPlatform.WindowsStandaloneX64
        };

        public bool AllowUploadWithoutPrompt { get; set; }

        public bool CanDistribute(BuildFlowBuildResult buildResult, BuildFlowProfile profile)
        {
            if (profile == null || !profile.PrepareSteamStaging)
                return false;

            if (buildResult == null || buildResult.Status != BuildFlowResultStatus.Succeeded)
                return false;

            if (profile.TargetPlatform != BuildFlowTargetPlatform.WindowsStandaloneX64)
                return false;

            if (string.IsNullOrWhiteSpace(profile.SteamAppId) || profile.GetSteamDepotIds().Count == 0)
                return false;

            return TryResolveWindowsContentSource(buildResult.OutputPath, out _);
        }

        public DistributionResult Distribute(BuildFlowBuildResult buildResult, BuildFlowProfile profile)
        {
            if (!CanDistribute(buildResult, profile))
                return DistributionResult.Failure(
                    "Steam staging requires a successful Windows build plus AppID and at least one Depot ID.");

            try
            {
                if (!TryResolveWindowsContentSource(buildResult.OutputPath, out var sourceDirectory))
                    return DistributionResult.Failure("Could not resolve Windows build content for Steam staging.");

                var depotIds = profile.GetSteamDepotIds().ToList();
                var stagingRoot = PathUtility.ToAbsolutePath(profile.SteamContentRoot);
                var contentDir = Path.Combine(stagingRoot, "content");
                var outputDir = Path.Combine(stagingRoot, "output");
                var scriptsDir = Path.Combine(stagingRoot, "scripts");

                Directory.CreateDirectory(stagingRoot);
                PrepareCleanDirectory(contentDir);
                Directory.CreateDirectory(outputDir);
                Directory.CreateDirectory(scriptsDir);

                CopyDirectory(sourceDirectory, contentDir);

                // Multi-depot VDF mapping: each depot references the same staged content root by default.
                // Per-depot content roots can be added later without changing the app_build schema.
                var depotVdfPaths = new Dictionary<string, string>();
                foreach (var depotId in depotIds)
                {
                    var depotVdfPath = Path.Combine(scriptsDir, $"depot_build_{depotId}.vdf");
                    File.WriteAllText(depotVdfPath, BuildDepotVdf(depotId, contentDir), Encoding.UTF8);
                    depotVdfPaths[depotId] = depotVdfPath;
                }

                var appVdfPath = Path.Combine(scriptsDir, $"app_build_{profile.SteamAppId}.vdf");
                File.WriteAllText(
                    appVdfPath,
                    BuildAppVdf(profile, contentDir, outputDir, depotVdfPaths),
                    Encoding.UTF8);

                var message =
                    $"Steam content staged at '{contentDir}'. " +
                    $"Wrote app VDF and {depotVdfPaths.Count} depot VDF(s) under '{scriptsDir}'.";

                var uploadAttempted = false;
                var uploadSucceeded = false;
                var primaryDepotVdf = depotVdfPaths.Values.FirstOrDefault();

                if (profile.UploadWithSteamCmd)
                {
                    if (!ConfirmUpload(profile, depotIds))
                    {
                        message += " SteamCMD upload was skipped (not confirmed).";
                    }
                    else if (string.IsNullOrWhiteSpace(profile.SteamCmdPath) || !File.Exists(profile.SteamCmdPath))
                    {
                        return DistributionResult.Failure(
                            $"Steam staging succeeded, but SteamCMD was not found at '{profile.SteamCmdPath}'.");
                    }
                    else
                    {
                        uploadAttempted = true;
                        uploadSucceeded = RunSteamCmd(profile, appVdfPath, out var uploadMessage);
                        message += " " + uploadMessage;
                        if (!uploadSucceeded)
                        {
                            return new DistributionResult
                            {
                                Succeeded = false,
                                Message = message,
                                StagingPath = contentDir,
                                AppBuildVdfPath = appVdfPath,
                                DepotBuildVdfPath = primaryDepotVdf,
                                UploadAttempted = true,
                                UploadSucceeded = false
                            };
                        }
                    }
                }

                if (profile.PollSteamBuildStatus)
                {
                    var key = SteamWebApiClient.ResolveApiKey(profile);
                    var status = SteamWebApiClient.QueryLatestBuild(profile.SteamAppId, key);
                    message += " " + status.Message;
                    if (!status.Succeeded)
                        message += " (status polling warning)";
                }

                return DistributionResult.Success(
                    message,
                    contentDir,
                    appVdfPath,
                    primaryDepotVdf,
                    uploadAttempted,
                    uploadSucceeded);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return DistributionResult.Failure($"Steam distribution failed: {ex.Message}");
            }
        }

        private bool ConfirmUpload(BuildFlowProfile profile, IReadOnlyList<string> depotIds)
        {
            if (AllowUploadWithoutPrompt || Application.isBatchMode)
                return AllowUploadWithoutPrompt;

            return UnityEditor.EditorUtility.DisplayDialog(
                "SteamCMD Upload",
                "Upload staged content with SteamCMD?\n\n" +
                $"AppID: {profile.SteamAppId}\n" +
                $"Depots: {string.Join(", ", depotIds)}\n" +
                $"Branch: {profile.SteamBranch}\n" +
                $"SetLive: {(profile.SteamSetLiveOnBranch ? profile.SteamBranch : "(disabled)")}\n\n" +
                "BuildFlow never stores Steam passwords. SteamCMD must already be authenticated " +
                "(cached login) or you will be prompted by SteamCMD itself.",
                "Upload",
                "Skip Upload");
        }

        private static bool RunSteamCmd(BuildFlowProfile profile, string appVdfPath, out string message)
        {
            var arguments = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(profile.SteamUsername))
                arguments.Append("+login ").Append(Quote(profile.SteamUsername)).Append(' ');

            arguments.Append("+run_app_build ").Append(Quote(appVdfPath)).Append(" +quit");

            var startInfo = new ProcessStartInfo
            {
                FileName = profile.SteamCmdPath,
                Arguments = arguments.ToString(),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (var process = Process.Start(startInfo))
            {
                if (process == null)
                {
                    message = "Failed to start SteamCMD.";
                    return false;
                }

                var stdout = process.StandardOutput.ReadToEnd();
                var stderr = process.StandardError.ReadToEnd();
                process.WaitForExit();

                if (!string.IsNullOrWhiteSpace(stdout))
                    Debug.Log("[BuildFlow][SteamCMD]\n" + stdout);
                if (!string.IsNullOrWhiteSpace(stderr))
                    Debug.LogWarning("[BuildFlow][SteamCMD]\n" + stderr);

                if (process.ExitCode == 0)
                {
                    message = "SteamCMD upload completed successfully.";
                    return true;
                }

                message = $"SteamCMD exited with code {process.ExitCode}.";
                return false;
            }
        }

        private static string BuildDepotVdf(string depotId, string contentDir)
        {
            return string.Join("\n", new[]
            {
                "\"DepotBuildConfig\"",
                "{",
                $"\t\"DepotID\" \"{EscapeVdf(depotId)}\"",
                $"\t\"ContentRoot\" \"{EscapeVdf(NormalizeVdfPath(contentDir))}\"",
                "\t\"FileMapping\"",
                "\t{",
                "\t\t\"LocalPath\" \"*\"",
                "\t\t\"DepotPath\" \".\"",
                "\t\t\"recursive\" \"1\"",
                "\t}",
                "}"
            });
        }

        private static string BuildAppVdf(
            BuildFlowProfile profile,
            string contentDir,
            string outputDir,
            IReadOnlyDictionary<string, string> depotVdfPaths)
        {
            var setLive = profile.SteamSetLiveOnBranch
                ? EscapeVdf(string.IsNullOrWhiteSpace(profile.SteamBranch) ? "default" : profile.SteamBranch)
                : string.Empty;

            var description = string.IsNullOrWhiteSpace(profile.SteamBuildDescription)
                ? $"BuildFlow {profile.ApplicationVersion} ({profile.BuildNumber})"
                : profile.SteamBuildDescription;

            var lines = new List<string>
            {
                "\"AppBuild\"",
                "{",
                $"\t\"AppID\" \"{EscapeVdf(profile.SteamAppId)}\"",
                $"\t\"Desc\" \"{EscapeVdf(description)}\"",
                $"\t\"BuildOutput\" \"{EscapeVdf(NormalizeVdfPath(outputDir))}\"",
                $"\t\"ContentRoot\" \"{EscapeVdf(NormalizeVdfPath(contentDir))}\"",
                $"\t\"SetLive\" \"{setLive}\"",
                "\t\"Depots\"",
                "\t{"
            };

            foreach (var pair in depotVdfPaths)
            {
                lines.Add(
                    $"\t\t\"{EscapeVdf(pair.Key)}\" \"{EscapeVdf(NormalizeVdfPath(pair.Value))}\"");
            }

            lines.Add("\t}");
            lines.Add("}");
            return string.Join("\n", lines);
        }

        internal static bool TryResolveWindowsContentSource(string outputPath, out string sourceDirectory)
        {
            sourceDirectory = null;
            if (string.IsNullOrWhiteSpace(outputPath))
                return false;

            if (File.Exists(outputPath) &&
                outputPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                sourceDirectory = Path.GetDirectoryName(outputPath);
                return !string.IsNullOrEmpty(sourceDirectory) && Directory.Exists(sourceDirectory);
            }

            if (Directory.Exists(outputPath))
            {
                sourceDirectory = outputPath;
                return true;
            }

            return false;
        }

        private static void PrepareCleanDirectory(string path)
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);
            Directory.CreateDirectory(path);
        }

        private static void CopyDirectory(string sourceDir, string destinationDir)
        {
            Directory.CreateDirectory(destinationDir);
            foreach (var file in Directory.GetFiles(sourceDir))
                File.Copy(file, Path.Combine(destinationDir, Path.GetFileName(file)), overwrite: true);

            foreach (var directory in Directory.GetDirectories(sourceDir))
                CopyDirectory(directory, Path.Combine(destinationDir, Path.GetFileName(directory)));
        }

        private static string NormalizeVdfPath(string path)
        {
            return Path.GetFullPath(path).Replace('\\', '/');
        }

        private static string EscapeVdf(string value)
        {
            return (value ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private static string Quote(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\\\"") + "\"";
        }
    }
}
