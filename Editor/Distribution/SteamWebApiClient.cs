using System;
using System.Net.Http;
using FurkanGok.BuildFlow;
using UnityEngine;

namespace FurkanGok.BuildFlow.Distribution
{
    /// <summary>
    /// Lightweight partner Steam Web API helper for post-upload build status polling.
    /// Prefer <c>BUILDFLOW_STEAM_WEB_API_KEY</c> over the serialized profile key.
    /// </summary>
    public static class SteamWebApiClient
    {
        public const string ApiKeyEnvironmentVariable = "BUILDFLOW_STEAM_WEB_API_KEY";
        private const string GetAppBuildsUrl = "https://partner.steam-api.com/ISteamApps/GetAppBuilds/v1/";

        public static string ResolveApiKey(BuildFlowProfile profile)
        {
            var fromEnv = Environment.GetEnvironmentVariable(ApiKeyEnvironmentVariable);
            if (!string.IsNullOrEmpty(fromEnv))
                return fromEnv;

            return profile != null ? profile.SteamWebApiKey : null;
        }

        public static SteamBuildStatusResult QueryLatestBuild(string appId, string apiKey)
        {
            if (string.IsNullOrWhiteSpace(appId))
            {
                return new SteamBuildStatusResult
                {
                    Succeeded = false,
                    Message = "Steam AppID is empty; cannot poll build status."
                };
            }

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return new SteamBuildStatusResult
                {
                    Succeeded = false,
                    Message = "Steam Web API key is missing. Set BUILDFLOW_STEAM_WEB_API_KEY or profile.SteamWebApiKey."
                };
            }

            try
            {
                var url =
                    $"{GetAppBuildsUrl}?key={Uri.EscapeDataString(apiKey.Trim())}" +
                    $"&appid={Uri.EscapeDataString(appId.Trim())}&count=1";

                using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) })
                using (var response = client.GetAsync(url).GetAwaiter().GetResult())
                {
                    var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    if (!response.IsSuccessStatusCode)
                    {
                        return new SteamBuildStatusResult
                        {
                            Succeeded = false,
                            Message =
                                $"GetAppBuilds failed ({(int)response.StatusCode} {response.ReasonPhrase}): {TrimForLog(body)}",
                            RawResponse = body
                        };
                    }

                    // Partner responses vary; keep parsing resilient and surface a useful summary.
                    var summary = SummarizeBuildsResponse(body);
                    return new SteamBuildStatusResult
                    {
                        Succeeded = true,
                        Message = summary,
                        RawResponse = body
                    };
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return new SteamBuildStatusResult
                {
                    Succeeded = false,
                    Message = $"Steam Web API polling failed: {ex.Message}"
                };
            }
        }

        private static string SummarizeBuildsResponse(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
                return "Steam GetAppBuilds returned an empty body.";

            // Avoid hard dependency on a rigid schema; extract buildid when present.
            var buildId = TryExtractJsonNumber(body, "buildid") ?? TryExtractJsonNumber(body, "BuildID");
            if (!string.IsNullOrEmpty(buildId))
                return $"Steam GetAppBuilds ok. Latest buildid={buildId}.";

            return "Steam GetAppBuilds ok (no buildid field parsed).";
        }

        private static string TryExtractJsonNumber(string json, string fieldName)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(fieldName))
                return null;

            var token = "\"" + fieldName + "\"";
            var index = json.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
                return null;

            var colon = json.IndexOf(':', index + token.Length);
            if (colon < 0)
                return null;

            var i = colon + 1;
            while (i < json.Length && char.IsWhiteSpace(json[i]))
                i++;

            if (i < json.Length && json[i] == '"')
            {
                i++;
                var end = json.IndexOf('"', i);
                return end > i ? json.Substring(i, end - i) : null;
            }

            var start = i;
            while (i < json.Length && (char.IsDigit(json[i]) || json[i] == '-'))
                i++;

            return i > start ? json.Substring(start, i - start) : null;
        }

        private static string TrimForLog(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
                return string.Empty;

            body = body.Replace("\r", " ").Replace("\n", " ").Trim();
            return body.Length <= 300 ? body : body.Substring(0, 300) + "…";
        }
    }

    public sealed class SteamBuildStatusResult
    {
        public bool Succeeded;
        public string Message;
        public string RawResponse;
    }
}
