using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FurkanGok.BuildFlow.Build;
using FurkanGok.BuildFlow.Utilities;
using UnityEngine;

namespace FurkanGok.BuildFlow.History
{
    [Serializable]
    public sealed class BuildHistoryIndex
    {
        public List<string> ReportFiles = new List<string>();
    }

    public sealed class BuildHistoryService
    {
        private const string IndexFileName = "history_index.json";
        public const int DefaultRetentionCount = 50;

        public string HistoryDirectory => PathUtility.GetHistoryDirectory();

        public void SaveResult(BuildFlowBuildResult result)
        {
            if (result == null)
                return;

            Directory.CreateDirectory(HistoryDirectory);
            var reportPath = BuildReportGenerator.WriteJsonReport(result);
            var index = LoadIndex();
            if (!index.ReportFiles.Contains(Path.GetFileName(reportPath)))
                index.ReportFiles.Insert(0, Path.GetFileName(reportPath));
            SaveIndex(index);
            TrimTo(DefaultRetentionCount);
        }

        public IReadOnlyList<BuildFlowBuildResult> LoadHistory()
        {
            Directory.CreateDirectory(HistoryDirectory);
            var results = new List<BuildFlowBuildResult>();

            foreach (var file in Directory.GetFiles(HistoryDirectory, "build_*.json")
                         .OrderByDescending(File.GetLastWriteTimeUtc))
            {
                try
                {
                    var result = BuildReportGenerator.ReadJsonReport(file);
                    if (result != null)
                    {
                        if (string.IsNullOrEmpty(result.ReportPath))
                            result.ReportPath = file;
                        results.Add(result);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[BuildFlow] Failed to read history entry '{file}': {ex.Message}");
                }
            }

            return results;
        }

        public IReadOnlyList<BuildFlowBuildResult> FilterHistory(
            string statusFilter = null,
            string targetFilter = null,
            string search = null)
        {
            IEnumerable<BuildFlowBuildResult> query = LoadHistory();

            if (!string.IsNullOrWhiteSpace(statusFilter) &&
                !string.Equals(statusFilter, "All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(r =>
                    string.Equals(r.Result, statusFilter, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(targetFilter) &&
                !string.Equals(targetFilter, "All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(r =>
                    !string.IsNullOrEmpty(r.Target) &&
                    r.Target.IndexOf(targetFilter, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(r =>
                    (!string.IsNullOrEmpty(r.ProfileName) &&
                     r.ProfileName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (!string.IsNullOrEmpty(r.BuildId) &&
                     r.BuildId.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0));
            }

            return query.ToList();
        }

        public BuildFlowBuildResult GetLatest()
        {
            return LoadHistory().FirstOrDefault();
        }

        public int CountByStatus(BuildFlowResultStatus status)
        {
            return LoadHistory().Count(r => r.Status == status);
        }

        public int ClearAll()
        {
            Directory.CreateDirectory(HistoryDirectory);
            var deleted = 0;
            foreach (var file in Directory.GetFiles(HistoryDirectory, "build_*.json"))
            {
                File.Delete(file);
                deleted++;
            }

            SaveIndex(new BuildHistoryIndex());
            return deleted;
        }

        public int TrimTo(int maxEntries)
        {
            if (maxEntries < 1)
                maxEntries = DefaultRetentionCount;

            var files = Directory.Exists(HistoryDirectory)
                ? Directory.GetFiles(HistoryDirectory, "build_*.json")
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .ToList()
                : new List<string>();

            var removed = 0;
            for (var i = maxEntries; i < files.Count; i++)
            {
                File.Delete(files[i]);
                removed++;
            }

            if (removed > 0)
            {
                var index = new BuildHistoryIndex
                {
                    ReportFiles = files.Take(maxEntries).Select(Path.GetFileName).ToList()
                };
                SaveIndex(index);
            }

            return removed;
        }

        private BuildHistoryIndex LoadIndex()
        {
            var path = Path.Combine(HistoryDirectory, IndexFileName);
            if (!File.Exists(path))
                return new BuildHistoryIndex();

            try
            {
                return JsonUtility.FromJson<BuildHistoryIndex>(File.ReadAllText(path)) ?? new BuildHistoryIndex();
            }
            catch
            {
                return new BuildHistoryIndex();
            }
        }

        private void SaveIndex(BuildHistoryIndex index)
        {
            var path = Path.Combine(HistoryDirectory, IndexFileName);
            File.WriteAllText(path, JsonUtility.ToJson(index, true));
        }
    }
}
