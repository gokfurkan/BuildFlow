using System;
using System.IO;
using FurkanGok.BuildFlow.Build;
using FurkanGok.BuildFlow.Utilities;
using UnityEngine;

namespace FurkanGok.BuildFlow.Delivery
{
    /// <summary>
    /// Copies the packaged ZIP (preferred) or raw build output into a local delivery folder.
    /// </summary>
    public sealed class LocalFolderDeliveryProvider : IDeliveryProvider
    {
        public string Id => "delivery.local-folder";
        public string DisplayName => "Local Folder";

        public bool CanDeliver(BuildFlowBuildResult buildResult, BuildFlowProfile profile)
        {
            if (profile == null || !profile.DeliverToLocalFolder)
                return false;

            if (buildResult == null || buildResult.Status != BuildFlowResultStatus.Succeeded)
                return false;

            if (string.IsNullOrWhiteSpace(profile.LocalDeliveryDirectory))
                return false;

            return !string.IsNullOrWhiteSpace(ResolveSourcePath(buildResult));
        }

        public DeliveryResult Deliver(BuildFlowBuildResult buildResult, BuildFlowProfile profile)
        {
            if (!CanDeliver(buildResult, profile))
                return DeliveryResult.Failure("Local folder delivery is not configured or build output is unavailable.");

            try
            {
                var source = ResolveSourcePath(buildResult);
                var destinationRoot = PathUtility.ToAbsolutePath(profile.LocalDeliveryDirectory);
                Directory.CreateDirectory(destinationRoot);

                var stamp = $"{ArtifactNaming.Sanitize(buildResult.ProfileName)}_{buildResult.ApplicationVersion}_{buildResult.BuildNumber}";
                var destination = Path.Combine(destinationRoot, stamp);
                if (Directory.Exists(destination) || File.Exists(destination))
                    destination = PathUtility.EnsureUniqueDirectory(destination);

                if (File.Exists(source))
                {
                    Directory.CreateDirectory(destination);
                    var targetFile = Path.Combine(destination, Path.GetFileName(source));
                    File.Copy(source, targetFile, overwrite: true);

                    TryCopySidecar(buildResult.ChecksumPath, destination);
                    TryCopySidecar(buildResult.PackagePath != null && buildResult.PackagePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
                        ? Path.ChangeExtension(buildResult.PackagePath, ".BuildInfo.json")
                        : null, destination);
                }
                else
                {
                    CopyDirectory(source, destination);
                }

                return DeliveryResult.Success(
                    $"Delivered artifacts to '{destination}'.",
                    destination);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return DeliveryResult.Failure($"Local folder delivery failed: {ex.Message}");
            }
        }

        private static string ResolveSourcePath(BuildFlowBuildResult buildResult)
        {
            if (!string.IsNullOrWhiteSpace(buildResult.PackagePath) && File.Exists(buildResult.PackagePath))
                return buildResult.PackagePath;

            if (string.IsNullOrWhiteSpace(buildResult.OutputPath))
                return null;

            if (File.Exists(buildResult.OutputPath) || Directory.Exists(buildResult.OutputPath))
            {
                if (File.Exists(buildResult.OutputPath) &&
                    buildResult.OutputPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    var parent = Path.GetDirectoryName(buildResult.OutputPath);
                    if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
                        return parent;
                }

                return buildResult.OutputPath;
            }

            return null;
        }

        private static void TryCopySidecar(string path, string destinationDirectory)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return;

            File.Copy(path, Path.Combine(destinationDirectory, Path.GetFileName(path)), overwrite: true);
        }

        private static void CopyDirectory(string sourceDir, string destinationDir)
        {
            Directory.CreateDirectory(destinationDir);
            foreach (var file in Directory.GetFiles(sourceDir))
            {
                File.Copy(file, Path.Combine(destinationDir, Path.GetFileName(file)), overwrite: true);
            }

            foreach (var directory in Directory.GetDirectories(sourceDir))
            {
                CopyDirectory(directory, Path.Combine(destinationDir, Path.GetFileName(directory)));
            }
        }
    }
}
