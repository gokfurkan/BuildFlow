using FurkanGok.BuildFlow.Build;
using FurkanGok.BuildFlow.History;
using NUnit.Framework;
using UnityEngine;

namespace FurkanGok.BuildFlow.Tests
{
    public sealed class BuildFlowBatchAndReportTests
    {
        [Test]
        public void GitHubJobSummaryWriter_BuildMarkdown_IncludesCoreFields()
        {
            var result = new BuildFlowBuildResult
            {
                ProfileName = "Windows Release",
                Result = BuildFlowResultStatus.Succeeded.ToString(),
                Target = "Windows Standalone x64",
                ApplicationVersion = "0.3.0",
                BuildNumber = "9",
                DurationSeconds = 12.5,
                UnityBuildTimeMs = 11000,
                UnityTotalSizeDisplay = "64 MB",
                OutputPath = "Builds/Out",
                BuildStepsSummary = "1. Compile — 1000 ms"
            };

            var markdown = GitHubJobSummaryWriter.BuildMarkdown(result);
            Assert.IsTrue(markdown.Contains("Windows Release"));
            Assert.IsTrue(markdown.Contains("Succeeded"));
            Assert.IsTrue(markdown.Contains("Top Unity build steps"));
            Assert.IsTrue(markdown.Contains("Compile"));
        }

        [Test]
        public void BatchBuildResult_AllSucceeded_RequiresResults()
        {
            var empty = new BatchBuildResult();
            Assert.IsFalse(empty.AllSucceeded);

            var ok = new BatchBuildResult
            {
                SucceededCount = 2,
                Results =
                {
                    new BuildFlowBuildResult { Result = BuildFlowResultStatus.Succeeded.ToString() },
                    new BuildFlowBuildResult { Result = BuildFlowResultStatus.Succeeded.ToString() }
                }
            };
            Assert.IsTrue(ok.AllSucceeded);
        }

        [Test]
        public void BuildFlowBuildResult_StoresTopBuildSteps()
        {
            var result = new BuildFlowBuildResult
            {
                TopBuildSteps = new[]
                {
                    new BuildStepTimingEntry { Name = "IL2CPP", DurationMs = 5000 },
                    new BuildStepTimingEntry { Name = "Write", DurationMs = 200 }
                }
            };

            Assert.AreEqual(2, result.TopBuildSteps.Length);
            Assert.AreEqual("IL2CPP", result.TopBuildSteps[0].Name);
        }
    }
}
