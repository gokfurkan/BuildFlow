using System.IO;
using FurkanGok.BuildFlow.Utilities;
using UnityEditor;

namespace FurkanGok.BuildFlow.Build.Platform
{
    public sealed class WindowsBuildConfigurator : IPlatformBuildConfigurator
    {
        public BuildFlowTargetPlatform Platform => BuildFlowTargetPlatform.WindowsStandaloneX64;

        public string ResolveLocationPathName(BuildFlowProfile profile, string outputFolder)
        {
            var exeBase = string.IsNullOrWhiteSpace(profile.WindowsExecutableName)
                ? ArtifactNaming.Sanitize(profile.ProfileName)
                : ArtifactNaming.Sanitize(profile.WindowsExecutableName);
            return Path.Combine(outputFolder, exeBase + ".exe");
        }

        public void ApplyPreBuildSettings(BuildFlowProfile profile, out IDisposableBuildState restoreState)
        {
            var previousBundleVersion = PlayerSettings.bundleVersion;
            PlayerSettings.bundleVersion = profile.ApplicationVersion;
            restoreState = new WindowsSettingsRestoreState(previousBundleVersion);
        }

        public void ValidateGeneratedOutput(string locationPathName, BuildFlowBuildResult result)
        {
            if (!File.Exists(locationPathName))
            {
                result.MarkFailed($"Expected Windows EXE was not found at '{locationPathName}'.");
            }
        }

        private sealed class WindowsSettingsRestoreState : IDisposableBuildState
        {
            private readonly string _bundleVersion;

            public WindowsSettingsRestoreState(string bundleVersion)
            {
                _bundleVersion = bundleVersion;
            }

            public void Dispose()
            {
                PlayerSettings.bundleVersion = _bundleVersion;
            }
        }
    }
}
