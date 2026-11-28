using System;
using System.Collections.Generic;
using System.Linq;
using FurkanGok.BuildFlow.Build;
using FurkanGok.BuildFlow.History;
using FurkanGok.BuildFlow.Profiles;
using FurkanGok.BuildFlow.Utilities;
using UnityEditor;
using UnityEngine;

namespace FurkanGok.BuildFlow.Cli
{
    /// <summary>
    /// Headless / batchmode entry points for CI.
    /// Example:
    /// Unity -batchmode -quit -projectPath . -executeMethod FurkanGok.BuildFlow.Cli.BuildFlowCli.Build -buildFlowProfile "Windows Release"
    /// </summary>
    public static class BuildFlowCli
    {
        public const int ExitSuccess = 0;
        public const int ExitBuildFailed = 1;
        public const int ExitUsageError = 2;

        /// <summary>
        /// Validates then builds the selected profile. Always exits the Editor in batchmode.
        /// </summary>
        public static void Build()
        {
            Run(validateOnly: false);
        }

        /// <summary>
        /// Validates the selected profile without building. Always exits the Editor in batchmode.
        /// </summary>
        public static void Validate()
        {
            Run(validateOnly: true);
        }

        /// <summary>
        /// Builds multiple profiles sequentially.
        /// Use <c>-buildFlowProfiles "A,B,C"</c> or omit to build every project profile.
        /// Optional <c>-buildFlowStopOnFailure</c>.
        /// </summary>
        public static void BuildBatch()
        {
            var batchMode = Application.isBatchMode;
            try
            {
                if (!TryResolveProfiles(out var profiles, out var resolveError))
                {
                    Fail(ExitUsageError, resolveError, batchMode);
                    return;
                }

                var service = new BuildExecutionService
                {
                    AllowSteamUploadWithoutPrompt = HasFlag(Environment.GetCommandLineArgs(), "-buildFlowSteamUpload")
                };
                var batchService = new BatchBuildService(service);
                var stopOnFailure = HasFlag(Environment.GetCommandLineArgs(), "-buildFlowStopOnFailure");
                var batch = batchService.Execute(profiles, confirmOverwrite: false, stopOnFailure: stopOnFailure);
                GitHubJobSummaryWriter.TryWriteBatch(batch);
                Debug.Log($"[BuildFlow] {batch.Summary}");

                if (batch.AllSucceeded)
                {
                    Exit(ExitSuccess, batchMode);
                    return;
                }

                Fail(ExitBuildFailed, $"[BuildFlow] Batch did not fully succeed. {batch.Summary}", batchMode);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                Fail(ExitBuildFailed, $"[BuildFlow] Unhandled batch CLI failure: {ex.Message}", batchMode);
            }
        }

        private static void Run(bool validateOnly)
        {
            var batchMode = Application.isBatchMode;
            try
            {
                if (!TryResolveProfile(out var profile, out var resolveError))
                {
                    Fail(ExitUsageError, resolveError, batchMode);
                    return;
                }

                var service = new BuildExecutionService();
                var validation = service.Validate(profile);
                LogValidation(validation);

                if (validation.HasBlockingErrors)
                {
                    Fail(
                        ExitBuildFailed,
                        $"[BuildFlow] Validation blocked ({validation.ErrorCount} error(s), {validation.WarningCount} warning(s)).",
                        batchMode);
                    return;
                }

                if (validateOnly)
                {
                    Debug.Log(
                        $"[BuildFlow] Validation passed for '{profile.ProfileName}' " +
                        $"({validation.WarningCount} warning(s)).");
                    Exit(ExitSuccess, batchMode);
                    return;
                }

                // Never show overwrite dialogs in CLI / batchmode.
                // SteamCMD upload only runs in batchmode when -buildFlowSteamUpload is present.
                service.AllowSteamUploadWithoutPrompt = HasFlag(Environment.GetCommandLineArgs(), "-buildFlowSteamUpload");
                var result = service.Execute(profile, confirmOverwrite: false);
                Debug.Log(
                    $"[BuildFlow] Build finished. Result={result.Result}, Output={result.OutputPath}, " +
                    $"Report={result.ReportPath}, Package={result.PackagePath}, " +
                    $"Delivery={result.DeliveryPath}, Steam={result.DistributionPath}, " +
                    $"Duration={result.DurationSeconds:0.##}s");

                if (result.Status == BuildFlowResultStatus.Succeeded)
                {
                    Exit(ExitSuccess, batchMode);
                    return;
                }

                Fail(
                    ExitBuildFailed,
                    $"[BuildFlow] Build did not succeed: {result.Result}. {result.ErrorSummary}",
                    batchMode);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                Fail(ExitBuildFailed, $"[BuildFlow] Unhandled CLI failure: {ex.Message}", batchMode);
            }
        }

        private static bool TryResolveProfiles(out List<BuildFlowProfile> profiles, out string error)
        {
            profiles = new List<BuildFlowProfile>();
            error = null;

            var args = Environment.GetCommandLineArgs();
            var names = GetArg(args, "-buildFlowProfiles");
            var all = BuildFlowProfileFactory.FindAllProfiles().Where(p => p != null).ToArray();

            if (string.IsNullOrWhiteSpace(names))
            {
                if (all.Length == 0)
                {
                    error = "[BuildFlow] No BuildFlow profiles found for batch build.";
                    return false;
                }

                profiles.AddRange(all);
                Debug.Log($"[BuildFlow] Batch will run all {profiles.Count} profile(s).");
                return true;
            }

            foreach (var raw in names.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var name = raw.Trim();
                var match = all.FirstOrDefault(p =>
                    string.Equals(p.ProfileName, name, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(p.name, name, StringComparison.OrdinalIgnoreCase));
                if (match == null)
                {
                    error = $"[BuildFlow] Batch profile '{name}' was not found.";
                    return false;
                }

                profiles.Add(match);
            }

            if (profiles.Count == 0)
            {
                error = "[BuildFlow] -buildFlowProfiles did not resolve any profiles.";
                return false;
            }

            return true;
        }

        private static bool TryResolveProfile(out BuildFlowProfile profile, out string error)
        {
            profile = null;
            error = null;

            var args = Environment.GetCommandLineArgs();
            var profilePath = GetArg(args, "-buildFlowProfilePath");
            var profileName = GetArg(args, "-buildFlowProfile");

            if (!string.IsNullOrWhiteSpace(profilePath))
            {
                var absolute = PathUtility.ToAbsolutePath(profilePath);
                var assetPath = absolute.Replace('\\', '/');
                var projectRoot = PathUtility.GetProjectRoot().Replace('\\', '/');
                if (assetPath.StartsWith(projectRoot, StringComparison.OrdinalIgnoreCase))
                {
                    assetPath = assetPath.Substring(projectRoot.Length).TrimStart('/');
                }

                profile = AssetDatabase.LoadAssetAtPath<BuildFlowProfile>(assetPath);
                if (profile == null && FileExists(absolute))
                {
                    // Fallback: try original relative path as-is (Assets/...).
                    profile = AssetDatabase.LoadAssetAtPath<BuildFlowProfile>(profilePath.Replace('\\', '/'));
                }

                if (profile == null)
                {
                    error = $"[BuildFlow] Profile asset not found at '{profilePath}'.";
                    return false;
                }

                return true;
            }

            if (!string.IsNullOrWhiteSpace(profileName))
            {
                profile = BuildFlowProfileFactory.FindAllProfiles()
                    .Where(p => p != null)
                    .FirstOrDefault(p =>
                        string.Equals(p.ProfileName, profileName, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(p.name, profileName, StringComparison.OrdinalIgnoreCase));

                if (profile == null)
                {
                    error = $"[BuildFlow] No profile named '{profileName}' was found in the project.";
                    return false;
                }

                return true;
            }

            var profiles = BuildFlowProfileFactory.FindAllProfiles().Where(p => p != null).ToArray();
            if (profiles.Length == 1)
            {
                profile = profiles[0];
                Debug.Log($"[BuildFlow] Using the only available profile '{profile.ProfileName}'.");
                return true;
            }

            error =
                "[BuildFlow] Specify -buildFlowProfile \"Name\" or -buildFlowProfilePath \"Assets/.../Profile.asset\".";
            return false;
        }

        private static string GetArg(string[] args, string key)
        {
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }

            return null;
        }

        private static bool HasFlag(string[] args, string flag)
        {
            for (var i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static bool FileExists(string path)
        {
            try
            {
                return System.IO.File.Exists(path);
            }
            catch
            {
                return false;
            }
        }

        private static void LogValidation(Validation.ValidationReport validation)
        {
            if (validation == null)
                return;

            foreach (var item in validation.Results)
            {
                var line = $"[BuildFlow][{item.Severity}] {item.RuleName}: {item.DetailedMessage}";
                if (item.IsBlocking)
                    Debug.LogError(line);
                else if (!item.Passed && item.Severity == ValidationSeverity.Warning)
                    Debug.LogWarning(line);
                else
                    Debug.Log(line);
            }
        }

        private static void Fail(int exitCode, string message, bool batchMode)
        {
            Debug.LogError(message);
            Exit(exitCode, batchMode);
        }

        private static void Exit(int exitCode, bool batchMode)
        {
            if (!batchMode)
            {
                Debug.Log($"[BuildFlow] CLI finished with exit code {exitCode} (Editor remains open outside batchmode).");
                return;
            }

            EditorApplication.Exit(exitCode);
        }
    }
}
