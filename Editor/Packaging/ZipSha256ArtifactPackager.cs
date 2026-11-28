using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using FurkanGok.BuildFlow.Build;
using FurkanGok.BuildFlow.Utilities;
using UnityEngine;

namespace FurkanGok.BuildFlow.Packaging
{
    /// <summary>
    /// Packages build output into a ZIP archive, writes SHA-256 checksum, and a BuildInfo.json sidecar.
    /// </summary>
    public sealed class ZipSha256ArtifactPackager : IArtifactPackager
    {
        public string Id => "buildflow.zip-sha256";
        public string DisplayName => "ZIP + SHA-256";

        /// <summary>
        /// When false, ZIP and BuildInfo are still written but the .sha256 sidecar is skipped.
        /// </summary>
        public bool WriteChecksum { get; set; } = true;

        public bool CanPack(BuildFlowBuildResult buildResult)
        {
            if (buildResult == null || buildResult.Status != BuildFlowResultStatus.Succeeded)
                return false;

            if (string.IsNullOrWhiteSpace(buildResult.OutputPath))
                return false;

            return File.Exists(buildResult.OutputPath) || Directory.Exists(buildResult.OutputPath);
        }

        public ArtifactPackagingResult Pack(BuildFlowBuildResult buildResult)
        {
            if (!CanPack(buildResult))
                return ArtifactPackagingResult.Failure("Build result is not eligible for packaging.");

            try
            {
                var sourcePath = Path.GetFullPath(buildResult.OutputPath);
                var packageRoot = ResolvePackageRoot(sourcePath);
                Directory.CreateDirectory(packageRoot);

                var baseName = ResolvePackageBaseName(buildResult, sourcePath);
                var zipPath = Path.Combine(packageRoot, baseName + ".zip");
                var checksumPath = Path.Combine(packageRoot, baseName + ".sha256");
                var buildInfoPath = Path.Combine(packageRoot, baseName + ".BuildInfo.json");

                if (File.Exists(zipPath))
                    File.Delete(zipPath);

                if (File.Exists(sourcePath))
                {
                    using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
                    {
                        archive.CreateEntryFromFile(
                            sourcePath,
                            Path.GetFileName(sourcePath),
                            System.IO.Compression.CompressionLevel.Optimal);
                    }
                }
                else
                {
                    ZipFile.CreateFromDirectory(
                        sourcePath,
                        zipPath,
                        System.IO.Compression.CompressionLevel.Optimal,
                        includeBaseDirectory: true);
                }

                var sha256 = ComputeSha256(zipPath);
                string writtenChecksumPath = null;
                if (WriteChecksum)
                {
                    File.WriteAllText(checksumPath, $"{sha256}  {Path.GetFileName(zipPath)}\n", Encoding.UTF8);
                    writtenChecksumPath = checksumPath;
                }

                File.WriteAllText(buildInfoPath, BuildInfoJson(buildResult, zipPath, sha256), Encoding.UTF8);

                return ArtifactPackagingResult.Success(
                    $"Packaged artifacts to '{zipPath}'.",
                    zipPath,
                    writtenChecksumPath,
                    buildInfoPath);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return ArtifactPackagingResult.Failure($"Packaging failed: {ex.Message}");
            }
        }

        private static string ResolvePackageRoot(string sourcePath)
        {
            if (File.Exists(sourcePath))
                return Path.GetDirectoryName(sourcePath) ?? PathUtility.GetProjectRoot();

            var parent = Path.GetDirectoryName(sourcePath);
            return string.IsNullOrEmpty(parent) ? PathUtility.GetProjectRoot() : parent;
        }

        private static string ResolvePackageBaseName(BuildFlowBuildResult buildResult, string sourcePath)
        {
            var fromProfile = ArtifactNaming.Sanitize(
                $"{buildResult.ProfileName}_{buildResult.ApplicationVersion}_{buildResult.BuildNumber}");
            if (!string.IsNullOrWhiteSpace(fromProfile) && fromProfile != "_")
                return fromProfile;

            if (File.Exists(sourcePath))
                return Path.GetFileNameWithoutExtension(sourcePath);

            return Path.GetFileName(sourcePath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        }

        private static string ComputeSha256(string filePath)
        {
            using (var stream = File.OpenRead(filePath))
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(stream);
                var builder = new StringBuilder(hash.Length * 2);
                foreach (var value in hash)
                    builder.Append(value.ToString("x2"));
                return builder.ToString();
            }
        }

        private static string BuildInfoJson(BuildFlowBuildResult result, string zipPath, string sha256)
        {
            var info = new BuildInfoPayload
            {
                buildId = result.BuildId,
                profileId = result.ProfileId,
                profileName = result.ProfileName,
                target = result.Target,
                buildConfiguration = result.BuildConfiguration,
                applicationVersion = result.ApplicationVersion,
                buildNumber = result.BuildNumber,
                unityVersion = result.UnityVersion,
                editorPlatform = result.EditorPlatform,
                outputPath = result.OutputPath,
                packagePath = zipPath,
                sha256 = sha256,
                createdUtc = DateTime.UtcNow.ToString("o")
            };

            return JsonUtility.ToJson(info, true);
        }

        [Serializable]
        private sealed class BuildInfoPayload
        {
            public string buildId;
            public string profileId;
            public string profileName;
            public string target;
            public string buildConfiguration;
            public string applicationVersion;
            public string buildNumber;
            public string unityVersion;
            public string editorPlatform;
            public string outputPath;
            public string packagePath;
            public string sha256;
            public string createdUtc;
        }
    }
}
