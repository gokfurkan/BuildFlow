using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using FurkanGok.BuildFlow.Build;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace FurkanGok.BuildFlow.Delivery
{
    /// <summary>
    /// Delivers artifacts by invoking <c>rclone copy</c> to a configured remote path (Drive, S3 remotes, etc.).
    /// </summary>
    public sealed class RcloneDeliveryProvider : IDeliveryProvider
    {
        public string Id => "delivery.rclone";
        public string DisplayName => "rclone";

        public bool CanDeliver(BuildFlowBuildResult buildResult, BuildFlowProfile profile)
        {
            if (profile == null || !profile.DeliverViaRclone)
                return false;

            if (buildResult == null || buildResult.Status != BuildFlowResultStatus.Succeeded)
                return false;

            if (string.IsNullOrWhiteSpace(profile.RcloneRemotePath))
                return false;

            return !string.IsNullOrWhiteSpace(ArtifactPathResolver.ResolvePreferredArtifact(buildResult));
        }

        public DeliveryResult Deliver(BuildFlowBuildResult buildResult, BuildFlowProfile profile)
        {
            if (!CanDeliver(buildResult, profile))
                return DeliveryResult.Failure("rclone delivery is not configured or build output is unavailable.");

            var source = ArtifactPathResolver.ResolvePreferredArtifact(buildResult);
            if (string.IsNullOrWhiteSpace(source) || (!File.Exists(source) && !Directory.Exists(source)))
                return DeliveryResult.Failure("rclone delivery could not resolve a source artifact.");

            try
            {
                var rclone = string.IsNullOrWhiteSpace(profile.RclonePath) ? "rclone" : profile.RclonePath.Trim();
                var remote = profile.RcloneRemotePath.Trim().TrimEnd('/', '\\');
                var arguments = new StringBuilder();
                arguments.Append("copy ").Append(Quote(source)).Append(' ').Append(Quote(remote));

                if (!string.IsNullOrWhiteSpace(profile.RcloneExtraArgs))
                    arguments.Append(' ').Append(profile.RcloneExtraArgs.Trim());

                var startInfo = new ProcessStartInfo
                {
                    FileName = rclone,
                    Arguments = arguments.ToString(),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (var process = Process.Start(startInfo))
                {
                    if (process == null)
                        return DeliveryResult.Failure("Failed to start rclone.");

                    var stdout = process.StandardOutput.ReadToEnd();
                    var stderr = process.StandardError.ReadToEnd();
                    process.WaitForExit();

                    if (!string.IsNullOrWhiteSpace(stdout))
                        Debug.Log("[BuildFlow][rclone]\n" + stdout);
                    if (!string.IsNullOrWhiteSpace(stderr))
                        Debug.LogWarning("[BuildFlow][rclone]\n" + stderr);

                    if (process.ExitCode != 0)
                    {
                        return DeliveryResult.Failure(
                            $"rclone exited with code {process.ExitCode}." +
                            (string.IsNullOrWhiteSpace(stderr) ? string.Empty : " " + TrimForLog(stderr)));
                    }
                }

                return DeliveryResult.Success(
                    $"Copied artifacts to rclone remote '{remote}'.",
                    remote);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return DeliveryResult.Failure($"rclone delivery failed: {ex.Message}");
            }
        }

        private static string Quote(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\\\"") + "\"";
        }

        private static string TrimForLog(string text)
        {
            text = text.Replace("\r", " ").Replace("\n", " ").Trim();
            return text.Length <= 300 ? text : text.Substring(0, 300) + "…";
        }
    }
}
