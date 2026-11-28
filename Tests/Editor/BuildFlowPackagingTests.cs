using System.IO;
using FurkanGok.BuildFlow.Build;
using FurkanGok.BuildFlow.Packaging;
using FurkanGok.BuildFlow.Utilities;
using FurkanGok.BuildFlow.Validation;
using FurkanGok.BuildFlow.Validation.Rules;
using NUnit.Framework;
using UnityEngine;

namespace FurkanGok.BuildFlow.Tests
{
    public sealed class BuildFlowPackagingTests
    {
        [Test]
        public void AndroidSigningRule_DevelopmentAcceptsDebugSigning()
        {
            var profile = ScriptableObject.CreateInstance<BuildFlowProfile>();
            profile.TargetPlatform = BuildFlowTargetPlatform.AndroidApk;
            profile.BuildConfiguration = BuildFlowBuildConfiguration.Development;
            profile.DevelopmentBuild = true;

            var result = new AndroidSigningRule().Evaluate(profile);
            Assert.IsTrue(result.Passed);
            Object.DestroyImmediate(profile);
        }

        [Test]
        public void ValidationReport_CountsFailedWarnings()
        {
            var report = new ValidationReport();
            report.Add(new ValidationResult(
                "test.warn",
                "Warn",
                ValidationSeverity.Warning,
                "desc",
                "incomplete signing",
                false));
            report.Add(new ValidationResult(
                "test.pass",
                "Pass",
                ValidationSeverity.Warning,
                "desc",
                "ok",
                true));

            Assert.AreEqual(1, report.WarningCount);
            Assert.AreEqual(0, report.ErrorCount);
        }

        [Test]
        public void BuildFlowBuildResult_MarkFailed_SetsFailedStatus()
        {
            var result = new BuildFlowBuildResult
            {
                Result = BuildFlowResultStatus.Succeeded.ToString()
            };

            result.MarkFailed("missing output");
            Assert.AreEqual(BuildFlowResultStatus.Failed, result.Status);
            Assert.AreEqual("missing output", result.ErrorSummary);
            Assert.GreaterOrEqual(result.ErrorCount, 1);
        }

        [Test]
        public void ZipSha256ArtifactPackager_CreatesZipChecksumAndBuildInfo()
        {
            var tempRoot = Path.Combine(PathUtility.GetProjectRoot(), "Library", "BuildFlow", "TestPackaging");
            var sourceDir = Path.Combine(tempRoot, "Source");
            Directory.CreateDirectory(sourceDir);
            var sourceFile = Path.Combine(sourceDir, "artifact.txt");
            File.WriteAllText(sourceFile, "buildflow-packaging-test");

            var buildResult = new BuildFlowBuildResult
            {
                BuildId = "packtest",
                ProfileId = "p1",
                ProfileName = "PackTest",
                Target = "Windows Standalone x64",
                BuildConfiguration = "Release",
                ApplicationVersion = "0.1.1",
                BuildNumber = "2",
                Result = BuildFlowResultStatus.Succeeded.ToString(),
                OutputPath = sourceDir,
                UnityVersion = Application.unityVersion,
                EditorPlatform = Application.platform.ToString()
            };

            var packager = new ZipSha256ArtifactPackager { WriteChecksum = true };
            Assert.IsTrue(packager.CanPack(buildResult));

            var packaging = packager.Pack(buildResult);
            Assert.IsTrue(packaging.Succeeded, packaging.Message);
            Assert.IsTrue(File.Exists(packaging.OutputPath));
            Assert.IsTrue(File.Exists(packaging.ChecksumPath));
            Assert.IsTrue(File.Exists(packaging.BuildInfoPath));

            try
            {
                if (Directory.Exists(tempRoot))
                    Directory.Delete(tempRoot, true);
            }
            catch
            {
                // Best-effort cleanup in Editor test hosts.
            }
        }

        [Test]
        public void OutputOverwriteRule_FailsWhenConflictWillUseUniquePath()
        {
            var profile = ScriptableObject.CreateInstance<BuildFlowProfile>();
            profile.ProfileName = "OverwriteProbe";
            profile.ApplicationVersion = "1.0.0";
            profile.BuildNumber = "1";
            profile.TargetPlatform = BuildFlowTargetPlatform.WindowsStandaloneX64;
            profile.BuildConfiguration = BuildFlowBuildConfiguration.Release;
            profile.OutputDirectory = "Library/BuildFlow/OverwriteProbeOut";
            profile.ArtifactNamingFormat = "OverwriteProbeArtifact";
            profile.AllowOverwriteExistingOutput = false;
            profile.CleanOutputBeforeBuild = false;

            var absolute = PathUtility.ToAbsolutePath(Path.Combine(profile.OutputDirectory, "OverwriteProbeArtifact"));
            Directory.CreateDirectory(absolute);

            try
            {
                var result = new OutputOverwriteRule().Evaluate(profile);
                Assert.IsFalse(result.Passed);
                Assert.AreEqual(ValidationSeverity.Warning, result.Severity);
            }
            finally
            {
                if (Directory.Exists(PathUtility.ToAbsolutePath(profile.OutputDirectory)))
                    Directory.Delete(PathUtility.ToAbsolutePath(profile.OutputDirectory), true);
                Object.DestroyImmediate(profile);
            }
        }
    }
}
