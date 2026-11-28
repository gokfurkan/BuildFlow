using System.IO;
using FurkanGok.BuildFlow.Build;
using FurkanGok.BuildFlow.Delivery;
using FurkanGok.BuildFlow.Distribution;
using FurkanGok.BuildFlow.Utilities;
using FurkanGok.BuildFlow.Validation.Rules;
using NUnit.Framework;
using UnityEngine;

namespace FurkanGok.BuildFlow.Tests
{
    public sealed class BuildFlowSteamTests
    {
        [Test]
        public void SteamAppDepotRule_RequiresNumericIdsWhenEnabled()
        {
            var profile = ScriptableObject.CreateInstance<BuildFlowProfile>();
            profile.TargetPlatform = BuildFlowTargetPlatform.WindowsStandaloneX64;
            profile.PrepareSteamStaging = true;
            profile.SteamAppId = "abc";
            profile.SteamDepotId = "481";

            Assert.IsFalse(new SteamAppDepotRule().Evaluate(profile).Passed);

            profile.SteamAppId = "480";
            Assert.IsTrue(new SteamAppDepotRule().Evaluate(profile).Passed);
            Object.DestroyImmediate(profile);
        }

        [Test]
        public void SteamWindowsOnlyRule_BlocksNonWindowsProfiles()
        {
            var profile = ScriptableObject.CreateInstance<BuildFlowProfile>();
            profile.PrepareSteamStaging = true;
            profile.TargetPlatform = BuildFlowTargetPlatform.AndroidApk;
            Assert.IsFalse(new SteamWindowsOnlyRule().Evaluate(profile).Passed);

            profile.TargetPlatform = BuildFlowTargetPlatform.WindowsStandaloneX64;
            Assert.IsTrue(new SteamWindowsOnlyRule().Evaluate(profile).Passed);
            Object.DestroyImmediate(profile);
        }

        [Test]
        public void SteamPipeProvider_StagesContentAndWritesVdf()
        {
            var tempRoot = Path.Combine(PathUtility.GetProjectRoot(), "Library", "BuildFlow", "SteamTest");
            var buildDir = Path.Combine(tempRoot, "Build");
            var contentRoot = Path.Combine(tempRoot, "SteamRoot");
            Directory.CreateDirectory(buildDir);
            File.WriteAllText(Path.Combine(buildDir, "Game.exe"), "exe");
            Directory.CreateDirectory(Path.Combine(buildDir, "Game_Data"));
            File.WriteAllText(Path.Combine(buildDir, "Game_Data", "level0"), "data");

            var profile = ScriptableObject.CreateInstance<BuildFlowProfile>();
            profile.TargetPlatform = BuildFlowTargetPlatform.WindowsStandaloneX64;
            profile.PrepareSteamStaging = true;
            profile.UploadWithSteamCmd = false;
            profile.SteamAppId = "480";
            profile.SetSteamDepotIds(new[] { "481", "482" });
            profile.SteamContentRoot = contentRoot;
            profile.ApplicationVersion = "0.1.2";
            profile.BuildNumber = "3";

            var result = new BuildFlowBuildResult
            {
                Result = BuildFlowResultStatus.Succeeded.ToString(),
                OutputPath = Path.Combine(buildDir, "Game.exe"),
                ProfileName = "SteamTest",
                ApplicationVersion = "0.1.2",
                BuildNumber = "3"
            };

            var provider = new SteamPipeDistributionProvider();
            Assert.IsTrue(provider.CanDistribute(result, profile));

            var distribution = provider.Distribute(result, profile);
            Assert.IsTrue(distribution.Succeeded, distribution.Message);
            Assert.IsTrue(Directory.Exists(distribution.StagingPath));
            Assert.IsTrue(File.Exists(distribution.AppBuildVdfPath));
            Assert.IsTrue(File.Exists(distribution.DepotBuildVdfPath));
            Assert.IsTrue(File.Exists(Path.Combine(distribution.StagingPath, "Game.exe")));

            var appVdf = File.ReadAllText(distribution.AppBuildVdfPath);
            Assert.IsTrue(appVdf.Contains("\"AppID\" \"480\""));
            Assert.IsTrue(appVdf.Contains("\"481\""));
            Assert.IsTrue(appVdf.Contains("\"482\""));
            Assert.IsTrue(File.Exists(Path.Combine(
                Path.GetDirectoryName(distribution.AppBuildVdfPath) ?? string.Empty,
                "depot_build_482.vdf")));

            try
            {
                if (Directory.Exists(tempRoot))
                    Directory.Delete(tempRoot, true);
            }
            catch
            {
                // Best-effort cleanup.
            }

            Object.DestroyImmediate(profile);
        }

        [Test]
        public void LocalFolderDeliveryProvider_CopiesZip()
        {
            var tempRoot = Path.Combine(PathUtility.GetProjectRoot(), "Library", "BuildFlow", "DeliveryTest");
            var sourceDir = Path.Combine(tempRoot, "Source");
            var deliveryDir = Path.Combine(tempRoot, "Delivery");
            Directory.CreateDirectory(sourceDir);
            var zipPath = Path.Combine(sourceDir, "artifact.zip");
            File.WriteAllText(zipPath, "zip-bytes");

            var profile = ScriptableObject.CreateInstance<BuildFlowProfile>();
            profile.DeliverToLocalFolder = true;
            profile.LocalDeliveryDirectory = deliveryDir;

            var result = new BuildFlowBuildResult
            {
                Result = BuildFlowResultStatus.Succeeded.ToString(),
                PackagePath = zipPath,
                ProfileName = "DeliveryTest",
                ApplicationVersion = "1.0.0",
                BuildNumber = "1"
            };

            var provider = new LocalFolderDeliveryProvider();
            Assert.IsTrue(provider.CanDeliver(result, profile));
            var delivery = provider.Deliver(result, profile);
            Assert.IsTrue(delivery.Succeeded, delivery.Message);
            Assert.IsTrue(Directory.Exists(delivery.DestinationPath));
            Assert.IsTrue(File.Exists(Path.Combine(delivery.DestinationPath, "artifact.zip")));

            try
            {
                if (Directory.Exists(tempRoot))
                    Directory.Delete(tempRoot, true);
            }
            catch
            {
                // Best-effort cleanup.
            }

            Object.DestroyImmediate(profile);
        }
    }
}
