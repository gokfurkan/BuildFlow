using System;
using System.IO;
using System.Text;
using FurkanGok.BuildFlow.Build;
using UnityEngine;

namespace FurkanGok.BuildFlow.History
{
    /// <summary>
    /// Appends a Markdown summary to GitHub Actions <c>GITHUB_STEP_SUMMARY</c> when present.
    /// </summary>
    public static class GitHubJobSummaryWriter
    {
        public static bool TryWrite(BuildFlowBuildResult result)
        {
            var path = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
            if (string.IsNullOrWhiteSpace(path) || result == null)
                return false;

            try
            {
                File.AppendAllText(path, BuildMarkdown(result), Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BuildFlow] Failed to write GitHub job summary: {ex.Message}");
                return false;
            }
        }

        public static bool TryWriteBatch(BatchBuildResult batch)
        {
            var path = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
            if (string.IsNullOrWhiteSpace(path) || batch == null)
                return false;

            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("## BuildFlow Batch Summary");
                sb.AppendLine();
                sb.AppendLine(batch.Summary);
                sb.AppendLine();
                sb.AppendLine($"- Duration: `{batch.DurationSeconds:0.##}s`");
                sb.AppendLine($"- Succeeded: `{batch.SucceededCount}`");
                sb.AppendLine($"- Failed: `{batch.FailedCount}`");
                sb.AppendLine($"- Validation blocked: `{batch.ValidationBlockedCount}`");
                sb.AppendLine($"- Cancelled: `{batch.CancelledCount}`");
                sb.AppendLine();

                if (batch.Results != null)
                {
                    foreach (var result in batch.Results)
                        sb.Append(BuildMarkdown(result)).AppendLine();
                }

                File.AppendAllText(path, sb.ToString(), Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BuildFlow] Failed to write GitHub batch summary: {ex.Message}");
                return false;
            }
        }

        public static string BuildMarkdown(BuildFlowBuildResult result)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"### BuildFlow — {result.ProfileName}");
            sb.AppendLine();
            sb.AppendLine($"- Result: **{result.Result}**");
            sb.AppendLine($"- Target: `{result.Target}`");
            sb.AppendLine($"- Version: `{result.ApplicationVersion}` ({result.BuildNumber})");
            sb.AppendLine($"- Duration: `{result.DurationSeconds:0.##}s`");
            if (result.UnityBuildTimeMs > 0)
                sb.AppendLine($"- Unity build time: `{result.UnityBuildTimeMs:0} ms`");
            if (!string.IsNullOrEmpty(result.UnityTotalSizeDisplay))
                sb.AppendLine($"- Unity reported size: `{result.UnityTotalSizeDisplay}`");
            if (!string.IsNullOrEmpty(result.OutputSizeDisplay))
                sb.AppendLine($"- Output size: `{result.OutputSizeDisplay}`");
            sb.AppendLine($"- Warnings / Errors: `{result.WarningCount}` / `{result.ErrorCount}`");
            if (!string.IsNullOrEmpty(result.OutputPath))
                sb.AppendLine($"- Output: `{result.OutputPath}`");
            if (!string.IsNullOrEmpty(result.PackagePath))
                sb.AppendLine($"- Package: `{result.PackagePath}`");
            if (!string.IsNullOrEmpty(result.ErrorSummary))
                sb.AppendLine($"- Summary: {result.ErrorSummary}");

            if (!string.IsNullOrEmpty(result.BuildStepsSummary))
            {
                sb.AppendLine();
                sb.AppendLine("<details><summary>Top Unity build steps</summary>");
                sb.AppendLine();
                sb.AppendLine("```");
                sb.AppendLine(result.BuildStepsSummary);
                sb.AppendLine("```");
                sb.AppendLine();
                sb.AppendLine("</details>");
            }

            sb.AppendLine();
            return sb.ToString();
        }
    }
}
