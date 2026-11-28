using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor.Build.Reporting;

namespace FurkanGok.BuildFlow.Build
{
    [Serializable]
    public sealed class BuildStepTimingEntry
    {
        public string Name;
        public double DurationMs;
    }

    public static class BuildReportSummaryUtility
    {
        public static void Apply(BuildReport report, BuildFlowBuildResult result, int maxSteps = 12)
        {
            if (report == null || result == null)
                return;

            var summary = report.summary;
            result.UnityTotalSizeBytes = (long)summary.totalSize;
            result.UnityTotalSizeDisplay = FormatBytes((long)summary.totalSize);
            result.UnityBuildTimeMs = summary.totalTime.TotalMilliseconds;

            var steps = report.steps;
            if (steps == null || steps.Length == 0)
            {
                result.BuildStepsSummary = string.Empty;
                result.TopBuildSteps = Array.Empty<BuildStepTimingEntry>();
                return;
            }

            var ranked = steps
                .Select(step => new BuildStepTimingEntry
                {
                    Name = step.name,
                    DurationMs = step.duration.TotalMilliseconds
                })
                .OrderByDescending(s => s.DurationMs)
                .Take(Math.Max(1, maxSteps))
                .ToArray();

            result.TopBuildSteps = ranked;

            var sb = new StringBuilder();
            for (var i = 0; i < ranked.Length; i++)
            {
                var step = ranked[i];
                sb.Append(i + 1)
                    .Append(". ")
                    .Append(step.Name)
                    .Append(" — ")
                    .Append(step.DurationMs.ToString("0"))
                    .Append(" ms");
                if (i < ranked.Length - 1)
                    sb.Append('\n');
            }

            result.BuildStepsSummary = sb.ToString();
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes < 1024)
                return bytes + " B";
            double value = bytes;
            string[] units = { "KB", "MB", "GB", "TB" };
            var unit = -1;
            do
            {
                value /= 1024d;
                unit++;
            } while (value >= 1024d && unit < units.Length - 1);

            return $"{value:0.##} {units[unit]}";
        }
    }
}
