using System;
using System.Collections.Generic;
using System.Linq;
using FurkanGok.BuildFlow.Profiles;
using UnityEngine;

namespace FurkanGok.BuildFlow.Build
{
    [Serializable]
    public sealed class BatchBuildResult
    {
        public string BatchId = Guid.NewGuid().ToString("N");
        public List<BuildFlowBuildResult> Results = new List<BuildFlowBuildResult>();
        public int SucceededCount;
        public int FailedCount;
        public int CancelledCount;
        public int ValidationBlockedCount;
        public double DurationSeconds;
        public string Summary;

        public bool AllSucceeded => FailedCount == 0 && CancelledCount == 0 && ValidationBlockedCount == 0 &&
                                    Results.Count > 0;
    }

    /// <summary>
    /// Runs multiple BuildFlow profiles sequentially (multi-target / multi-config batch).
    /// </summary>
    public sealed class BatchBuildService
    {
        private readonly BuildExecutionService _executionService;

        public BatchBuildService()
            : this(new BuildExecutionService())
        {
        }

        public BatchBuildService(BuildExecutionService executionService)
        {
            _executionService = executionService ?? throw new ArgumentNullException(nameof(executionService));
        }

        public event Action<int, int, BuildFlowProfile> ProfileStarted;
        public event Action<int, int, BuildFlowBuildResult> ProfileFinished;

        public BuildExecutionService ExecutionService => _executionService;

        public BatchBuildResult Execute(
            IEnumerable<BuildFlowProfile> profiles,
            bool confirmOverwrite = false,
            bool stopOnFailure = false)
        {
            var start = DateTime.UtcNow;
            var batch = new BatchBuildResult();
            var list = profiles?.Where(p => p != null).ToList() ?? new List<BuildFlowProfile>();

            if (list.Count == 0)
            {
                batch.Summary = "No profiles selected for batch build.";
                batch.DurationSeconds = 0;
                return batch;
            }

            for (var i = 0; i < list.Count; i++)
            {
                if (_executionService.CancelRequested)
                {
                    batch.CancelledCount++;
                    batch.Summary = $"Batch cancelled after {i} of {list.Count} profile(s).";
                    break;
                }

                var profile = list[i];
                ProfileStarted?.Invoke(i + 1, list.Count, profile);
                Debug.Log($"[BuildFlow] Batch {i + 1}/{list.Count}: {profile.ProfileName}");

                var result = _executionService.Execute(profile, confirmOverwrite);
                batch.Results.Add(result);
                ProfileFinished?.Invoke(i + 1, list.Count, result);

                switch (result.Status)
                {
                    case BuildFlowResultStatus.Succeeded:
                        batch.SucceededCount++;
                        break;
                    case BuildFlowResultStatus.Cancelled:
                        batch.CancelledCount++;
                        break;
                    case BuildFlowResultStatus.ValidationBlocked:
                        batch.ValidationBlockedCount++;
                        break;
                    default:
                        batch.FailedCount++;
                        break;
                }

                if (stopOnFailure &&
                    result.Status != BuildFlowResultStatus.Succeeded)
                {
                    batch.Summary =
                        $"Batch stopped early after '{profile.ProfileName}' ({result.Result}). " +
                        $"{batch.SucceededCount} succeeded, {batch.FailedCount + batch.ValidationBlockedCount} failed/blocked.";
                    break;
                }
            }

            batch.DurationSeconds = Math.Max(0, (DateTime.UtcNow - start).TotalSeconds);
            if (string.IsNullOrEmpty(batch.Summary))
            {
                batch.Summary =
                    $"Batch finished: {batch.SucceededCount} succeeded, {batch.FailedCount} failed, " +
                    $"{batch.ValidationBlockedCount} blocked, {batch.CancelledCount} cancelled " +
                    $"({batch.Results.Count}/{list.Count} run).";
            }

            return batch;
        }
    }
}
