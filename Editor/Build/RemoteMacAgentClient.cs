using System;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Networking;

namespace FurkanGok.BuildFlow.Build
{
    /// <summary>
    /// HTTP client for the optional remote Mac agent that archives/signs iOS Xcode exports.
    /// Uses UnityWebRequest so it compiles reliably in Unity Editor assemblies.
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
                var requestPayload = BuildJobRequest(profile, buildResult);
                var json = JsonUtility.ToJson(requestPayload);
                var createResponse = PostJson($"{baseUrl}/v1/jobs", json, profile.RemoteMacAgentApiKey, cancelRequested);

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
                    return SuccessResult(jobId, createResponse.artifactPath, createResponse.message);
                }

                if (IsTerminalFailure(status))
                {
                    return FailureResult(
                        jobId,
                        string.IsNullOrWhiteSpace(createResponse.message)
                            ? $"Remote Mac agent job '{jobId}' failed."
                            : createResponse.message);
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

                return PollUntilDone(
                    baseUrl,
                    jobId,
                    profile.RemoteMacAgentApiKey,
                    profile.RemoteMacAgentTimeoutSeconds,
                    cancelRequested);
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
            string baseUrl,
            string jobId,
            string apiKey,
            int timeoutSeconds,
            Func<bool> cancelRequested)
        {
            var timeout = TimeSpan.FromSeconds(timeoutSeconds <= 0 ? 1800 : timeoutSeconds);
            var started = DateTime.UtcNow;

            while (DateTime.UtcNow - started < timeout)
            {
                if (cancelRequested != null && cancelRequested())
                {
                    return FailureResult(jobId, $"Remote Mac agent job '{jobId}' cancelled while waiting.");
                }

                JobStatus status;
                try
                {
                    status = GetJson($"{baseUrl}/v1/jobs/{UnityWebRequest.EscapeURL(jobId)}", apiKey, cancelRequested);
                }
                catch
                {
                    Thread.Sleep(2000);
                    continue;
                }

                if (status == null)
                {
                    Thread.Sleep(2000);
                    continue;
                }

                var state = (status.status ?? string.Empty).Trim().ToLowerInvariant();
                if (IsTerminalSuccess(state))
                    return SuccessResult(jobId, status.artifactPath, status.message);

                if (IsTerminalFailure(state))
                {
                    return FailureResult(
                        jobId,
                        string.IsNullOrWhiteSpace(status.message)
                            ? $"Remote Mac agent job '{jobId}' ended with status '{status.status}'."
                            : status.message);
                }

                Thread.Sleep(2000);
            }

            return FailureResult(jobId, $"Timed out waiting for remote Mac agent job '{jobId}'.");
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

        private static JobStatus PostJson(string url, string json, string apiKey, Func<bool> cancelRequested)
        {
            var body = Encoding.UTF8.GetBytes(json ?? "{}");
            using (var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                ApplyAuth(request, apiKey);
                SendBlocking(request, cancelRequested);

                if (request.result != UnityWebRequest.Result.Success)
                {
                    throw new InvalidOperationException(
                        $"POST {url} failed ({request.responseCode}): {TrimForLog(request.downloadHandler?.text)}");
                }

                return JsonUtility.FromJson<JobStatus>(request.downloadHandler.text);
            }
        }

        private static JobStatus GetJson(string url, string apiKey, Func<bool> cancelRequested)
        {
            using (var request = UnityWebRequest.Get(url))
            {
                ApplyAuth(request, apiKey);
                SendBlocking(request, cancelRequested);

                if (request.result != UnityWebRequest.Result.Success)
                {
                    throw new InvalidOperationException(
                        $"GET {url} failed ({request.responseCode}): {TrimForLog(request.downloadHandler?.text)}");
                }

                return JsonUtility.FromJson<JobStatus>(request.downloadHandler.text);
            }
        }

        private static void ApplyAuth(UnityWebRequest request, string apiKey)
        {
            if (!string.IsNullOrWhiteSpace(apiKey))
                request.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());
        }

        private static void SendBlocking(UnityWebRequest request, Func<bool> cancelRequested)
        {
            var operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                if (cancelRequested != null && cancelRequested())
                {
                    request.Abort();
                    throw new OperationCanceledException("Remote Mac agent HTTP request cancelled.");
                }

                Thread.Sleep(20);
            }
        }

        private static RemoteMacAgentResult SuccessResult(string jobId, string artifactPath, string message)
        {
            return new RemoteMacAgentResult
            {
                Attempted = true,
                Succeeded = true,
                JobId = jobId,
                ArtifactPath = artifactPath,
                Message = string.IsNullOrWhiteSpace(message)
                    ? $"Remote Mac agent job '{jobId}' succeeded."
                    : message
            };
        }

        private static RemoteMacAgentResult FailureResult(string jobId, string message)
        {
            return new RemoteMacAgentResult
            {
                Attempted = true,
                Succeeded = false,
                JobId = jobId,
                Message = message
            };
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

        [Serializable]
        private sealed class JobRequest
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
        private sealed class JobStatus
        {
            public string id;
            public string status;
            public string message;
            public string artifactPath;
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
}
