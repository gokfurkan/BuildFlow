using System;
using System.IO;
using FurkanGok.BuildFlow.Build;

namespace FurkanGok.BuildFlow.Delivery
{
    internal static class ArtifactPathResolver
    {
        public static string ResolvePreferredArtifact(BuildFlowBuildResult buildResult)
        {
            if (buildResult == null)
                return null;

            if (!string.IsNullOrWhiteSpace(buildResult.PackagePath) && File.Exists(buildResult.PackagePath))
                return buildResult.PackagePath;

            if (string.IsNullOrWhiteSpace(buildResult.OutputPath))
                return null;

            if (File.Exists(buildResult.OutputPath))
                return buildResult.OutputPath;

            if (Directory.Exists(buildResult.OutputPath))
                return buildResult.OutputPath;

            return null;
        }

        public static string ResolveFileForUpload(BuildFlowBuildResult buildResult)
        {
            var preferred = ResolvePreferredArtifact(buildResult);
            if (preferred == null)
                return null;

            if (File.Exists(preferred))
                return preferred;

            if (!string.IsNullOrWhiteSpace(buildResult.PackagePath) && File.Exists(buildResult.PackagePath))
                return buildResult.PackagePath;

            return null;
        }
    }
}
