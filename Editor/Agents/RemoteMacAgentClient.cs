using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using FurkanGok.BuildFlow.Build;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace FurkanGok.BuildFlow.Agents
{
    /// <summary>
    /// HTTP client for the optional remote Mac agent that archives/signs iOS Xcode exports.
    /// </summary>
    public sealed class RemoteMacAgentClient
    {
        public RemoteMacAgentResult SubmitAndOptionallyWait(
            BuildFlowProfile profile,
            BuildFlowBuildResult buildResult,
            Func<bool> cancelRequested = null)
        {
            if (profile == null || !profile.UseRemoteMacAgent)
            {
                return new RemoteMacAgentResult
                {
                    Attempted = false,
                    Succeeded = false,
                    Message = "Remote Mac agent is disabled."
                };
            }

            if (string.IsNullOrWhiteSpace(profile.RemoteMacAgentUrl))
            {
                return new RemoteMacAgentResult
                {
                    Attempted = true,
                    Succeeded = false,
                    Message = "Remote Mac agent URL is empty."
                };
            }

            if (buildResult == null || string.IsNullOrWhiteSpace(buildResult.OutputPath))
            {
                return new RemoteMacAgentResult
                {
                    Attempted = true,
                    Succeeded = false,
                    Message = "No Xcode export path is available to submit to the remote Mac agent."
                };
            }

            try
            {
                var baseUrl = profile.RemoteMacAgentUrl.Trim().TrimEnd('/');
                var request = BuildJobRequest(profile, buildResult);
                var json = JsonUtility.ToJson(request);

                using (var client = CreateClient(profile))
                {
                    var createResponse = PostJson(client, $"{baseUrl}/v1/jobs", json);
                    if (createResponse == null || string.IsNullOrWhiteSpace(createResponse.id))
                    {
                        return new RemoteMacAgentResult
                        {
                            Attempted = true,
                            Succeeded = false,
                            Message = "Remote Mac agent did not return a job id."
                        };
                    }

                    var jobId = createResponse.id;
                    var status = (createResponse.status ?? string.Empty).Trim().ToLowerInvariant();
                    if (IsTerminalSuccess(status))
                    {
                        return new RemoteMacAgentResult
                        {
                            Attempted = true,
                            Succeeded = true,
                            JobId = jobId,
                            ArtifactPath = createResponse.artifactPath,
                            Message = string.IsNullOrWhiteSpace(createResponse.message)
                                ? $"Remote Mac agent job '{jobId}' succeeded."
                                : createResponse.message
                        };
                    }

                    if (IsTerminalFailure(status))
                    {
                        return new RemoteMacAgentResult
                        {
                            Attempted = true,
                            Succeeded = false,
                            JobId = jobId,
                            Message = string.IsNullOrWhiteSpace(createResponse.message)
                                ? $"Remote Mac agent job '{jobId}' failed."
                                : createResponse.message
                        };
                    }

                    if (!profile.WaitForRemoteMacAgent)
                    {
                        return new RemoteMacAgentResult
                        {
                            Attempted = true,
                            Succeeded = true,
                            JobId = jobId,
                            Message = $"Submitted remote Mac agent job '{jobId}' (not waiting)."
                        };
                    }

                    return PollUntilDone(client, baseUrl, jobId, profile.RemoteMacAgentTimeoutSeconds, cancelRequested);
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return new RemoteMacAgentResult
                {
                    Attempted = true,
                    Succeeded = false,
                    Message = $"Remote Mac agent request failed: {ex.Message}"
                };
            }
        }

        private static RemoteMacAgentResult PollUntilDone(
            HttpClient client,
            string baseUrl,
            string jobId,
            int timeoutSeconds,
            Func<bool> cancelRequested)
        {
            var timeout = TimeSpan.FromSeconds(timeoutSeconds <= 0 ? 1800 : timeoutSeconds);
            var started = DateTime.UtcNow;

            while (DateTime.UtcNow - started < timeout)
            {
                if (cancelRequested != null && cancelRequested())
                {
                    return new RemoteMacAgentResult
                    {
                        Attempted = true,
                        Succeeded = false,
                        JobId = jobId,
                        Message = $"Remote Mac agent job '{jobId}' cancelled while waiting."
                    };
                }

                var status = GetJson(client, $"{baseUrl}/v1/jobs/{Uri.EscapeDataString(jobId)}");
                if (status == null)
                {
                    Thread.Sleep(2000);
                    continue;
                }

                var state = (status.status ?? string.Empty).Trim().ToLowerInvariant();
                if (IsTerminalSuccess(state))
                {
                    return new RemoteMacAgentResult
                    {
                        Attempted = true,
                        Succeeded = true,
                        JobId = jobId,
                        ArtifactPath = status.artifactPath,
                        Message = string.IsNullOrWhiteSpace(status.message)
                            ? $"Remote Mac agent job '{jobId}' succeeded."
                            : status.message
                    };
                }

                if (IsTerminalFailure(state))
                {
                    return new RemoteMacAgentResult
                    {
                        Attempted = true,
                        Succeeded = false,
                        JobId = jobId,
                        Message = string.IsNullOrWhiteSpace(status.message)
                            ? $"Remote Mac agent job '{jobId}' ended with status '{status.status}'."
                            : status.message
                    };
                }

                Thread.Sleep(2000);
            }

            return new RemoteMacAgentResult
            {
                Attempted = true,
                Succeeded = false,
                JobId = jobId,
                Message = $"Timed out waiting for remote Mac agent job '{jobId}'."
            };
        }

        private static JobRequest BuildJobRequest(BuildFlowProfile profile, BuildFlowBuildResult buildResult)
        {
            var bundleId = profile.OverrideIosBundleIdentifier
                ? profile.IosBundleIdentifier
                : PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS);

            return new JobRequest
            {
                type = "ios-ipa",
                profileName = profile.ProfileName,
                profileId = profile.ProfileId,
                applicationVersion = profile.ApplicationVersion,
                buildNumber = profile.BuildNumber,
                xcodeProjectPath = buildResult.OutputPath,
                bundleIdentifier = bundleId,
                teamId = profile.IosTeamId,
                notes = "Submitted by BuildFlow"
            };
        }

        private static HttpClient CreateClient(BuildFlowProfile profile)
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromMinutes(5)
            };

            if (!string.IsNullOrWhiteSpace(profile.RemoteMacAgentApiKey))
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", profile.RemoteMacAgentApiKey.Trim());
            }

            return client;
        }

        private static JobStatus PostJson(HttpClient client, string url, string json)
        {
            using (var content = new StringContent(json ?? "{}", Encoding.UTF8, "application/json"))
            using (var response = client.PostAsync(url, content).GetAwaiter().GetResult())
            {
                var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                if (!response.IsSuccessStatusCode)
                    throw new InvalidOperationException(
                        $"POST {url} failed ({(int)response.StatusCode}): {TrimForLog(body)}");

                return JsonUtility.FromJson<JobStatus>(body);
            }
        }

        private static JobStatus GetJson(HttpClient client, string url)
        {
            using (var response = client.GetAsync(url).GetAwaiter().GetResult())
            {
                var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                if (!response.IsSuccessStatusCode)
                    throw new InvalidOperationException(
                        $"GET {url} failed ({(int)response.StatusCode}): {TrimForLog(body)}");

                return JsonUtility.FromJson<JobStatus>(body);
            }
        }

        private static bool IsTerminalSuccess(string status) =>
            status == "succeeded" || status == "success" || status == "completed";

        private static bool IsTerminalFailure(string status) =>
            status == "failed" || status == "error" || status == "cancelled" || status == "canceled";

        private static string TrimForLog(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
                return string.Empty;

            body = body.Replace("\r", " ").Replace("\n", " ").Trim();
            return body.Length <= 300 ? body : body.Substring(0, 300) + "…";
        }
    }

    public sealed class RemoteMacAgentResult
    {
        public bool Attempted;
        public bool Succeeded;
        public string JobId;
        public string Message;
        public string ArtifactPath;
    }

    [Serializable]
    public sealed class JobRequest
    {
        public string type;
        public string profileName;
        public string profileId;
        public string applicationVersion;
        public string buildNumber;
        public string xcodeProjectPath;
        public string bundleIdentifier;
        public string teamId;
        public string notes;
    }

    [Serializable]
    public sealed class JobStatus
    {
        public string id;
        public string status;
        public string message;
        public string artifactPath;
    }
}
