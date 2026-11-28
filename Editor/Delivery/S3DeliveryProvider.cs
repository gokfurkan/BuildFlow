using System;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using FurkanGok.BuildFlow.Build;
using UnityEngine;

namespace FurkanGok.BuildFlow.Delivery
{
    /// <summary>
    /// Uploads a single artifact file to S3 (or S3-compatible storage) using SigV4 PUT.
    /// Prefer <c>BUILDFLOW_S3_SECRET_ACCESS_KEY</c> over the serialized profile secret.
    /// </summary>
    public sealed class S3DeliveryProvider : IDeliveryProvider
    {
        public const string SecretEnvironmentVariable = "BUILDFLOW_S3_SECRET_ACCESS_KEY";

        public string Id => "delivery.s3";
        public string DisplayName => "Amazon S3";

        public bool CanDeliver(BuildFlowBuildResult buildResult, BuildFlowProfile profile)
        {
            if (profile == null || !profile.DeliverToS3)
                return false;

            if (buildResult == null || buildResult.Status != BuildFlowResultStatus.Succeeded)
                return false;

            if (string.IsNullOrWhiteSpace(profile.S3Bucket) ||
                string.IsNullOrWhiteSpace(profile.S3AccessKeyId) ||
                string.IsNullOrWhiteSpace(ResolveSecret(profile)))
                return false;

            return !string.IsNullOrWhiteSpace(ArtifactPathResolver.ResolveFileForUpload(buildResult));
        }

        public DeliveryResult Deliver(BuildFlowBuildResult buildResult, BuildFlowProfile profile)
        {
            if (!CanDeliver(buildResult, profile))
                return DeliveryResult.Failure("S3 delivery is not configured or no uploadable artifact was found.");

            var artifactPath = ArtifactPathResolver.ResolveFileForUpload(buildResult);
            if (string.IsNullOrWhiteSpace(artifactPath) || !File.Exists(artifactPath))
                return DeliveryResult.Failure("S3 delivery requires a file artifact (ZIP / APK / AAB).");

            try
            {
                var region = string.IsNullOrWhiteSpace(profile.S3Region) ? "us-east-1" : profile.S3Region.Trim();
                var bucket = profile.S3Bucket.Trim();
                var key = BuildObjectKey(profile, buildResult, artifactPath);
                var secret = ResolveSecret(profile);
                var endpointHost = ResolveHost(profile, bucket, region);
                var url = $"https://{endpointHost}/{EscapePath(key)}";

                var payloadHash = Sha256HexFile(artifactPath);
                var now = DateTime.UtcNow;
                var amzDate = now.ToString("yyyyMMddTHHmmssZ", CultureInfo.InvariantCulture);
                var dateStamp = now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                var contentType = GuessContentType(artifactPath);

                var canonicalHeaders =
                    $"content-type:{contentType}\n" +
                    $"host:{endpointHost}\n" +
                    $"x-amz-content-sha256:{payloadHash}\n" +
                    $"x-amz-date:{amzDate}\n";
                const string signedHeaders = "content-type;host;x-amz-content-sha256;x-amz-date";

                var canonicalRequest =
                    "PUT\n" +
                    $"/{EscapePath(key)}\n" +
                    "\n" +
                    canonicalHeaders +
                    "\n" +
                    signedHeaders + "\n" +
                    payloadHash;

                var credentialScope = $"{dateStamp}/{region}/s3/aws4_request";
                var stringToSign =
                    "AWS4-HMAC-SHA256\n" +
                    amzDate + "\n" +
                    credentialScope + "\n" +
                    Sha256Hex(Encoding.UTF8.GetBytes(canonicalRequest));

                var signingKey = GetSignatureKey(secret, dateStamp, region, "s3");
                var signature = ToHex(HmacSha256(signingKey, stringToSign));
                var authorization =
                    "AWS4-HMAC-SHA256 " +
                    $"Credential={profile.S3AccessKeyId.Trim()}/{credentialScope}, " +
                    $"SignedHeaders={signedHeaders}, " +
                    $"Signature={signature}";

                using (var client = new HttpClient())
                using (var content = new ByteArrayContent(File.ReadAllBytes(artifactPath)))
                {
                    content.Headers.TryAddWithoutValidation("Content-Type", contentType);

                    var request = new HttpRequestMessage(HttpMethod.Put, url)
                    {
                        Content = content
                    };
                    request.Headers.TryAddWithoutValidation("Host", endpointHost);
                    request.Headers.TryAddWithoutValidation("x-amz-content-sha256", payloadHash);
                    request.Headers.TryAddWithoutValidation("x-amz-date", amzDate);
                    request.Headers.TryAddWithoutValidation("Authorization", authorization);

                    var response = client.SendAsync(request).GetAwaiter().GetResult();
                    var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    if (!response.IsSuccessStatusCode)
                    {
                        return DeliveryResult.Failure(
                            $"S3 upload failed ({(int)response.StatusCode} {response.ReasonPhrase}): {TrimForLog(body)}");
                    }
                }

                var destination = $"s3://{bucket}/{key}";
                return DeliveryResult.Success($"Uploaded artifact to '{destination}'.", destination);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return DeliveryResult.Failure($"S3 delivery failed: {ex.Message}");
            }
        }

        private static string ResolveSecret(BuildFlowProfile profile)
        {
            var fromEnv = Environment.GetEnvironmentVariable(SecretEnvironmentVariable);
            if (!string.IsNullOrEmpty(fromEnv))
                return fromEnv;

            return profile != null ? profile.S3SecretAccessKey : null;
        }

        private static string BuildObjectKey(BuildFlowProfile profile, BuildFlowBuildResult buildResult, string artifactPath)
        {
            var prefix = (profile.S3KeyPrefix ?? string.Empty).Trim().Trim('/');
            var fileName = Path.GetFileName(artifactPath);
            var stamp =
                $"{Sanitize(buildResult.ProfileName)}_{Sanitize(buildResult.ApplicationVersion)}_{Sanitize(buildResult.BuildNumber)}";
            var relative = $"{stamp}/{fileName}";
            return string.IsNullOrEmpty(prefix) ? relative : $"{prefix}/{relative}";
        }

        private static string ResolveHost(BuildFlowProfile profile, string bucket, string region)
        {
            if (!string.IsNullOrWhiteSpace(profile.S3Endpoint))
            {
                var endpoint = profile.S3Endpoint.Trim();
                if (endpoint.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    endpoint = endpoint.Substring("https://".Length);
                else if (endpoint.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                    endpoint = endpoint.Substring("http://".Length);

                endpoint = endpoint.TrimEnd('/');

                // Allow either host-only or bucket.virtual-host style endpoints.
                if (endpoint.StartsWith(bucket + ".", StringComparison.OrdinalIgnoreCase))
                    return endpoint;

                return $"{bucket}.{endpoint}";
            }

            if (string.Equals(region, "us-east-1", StringComparison.OrdinalIgnoreCase))
                return $"{bucket}.s3.amazonaws.com";

            return $"{bucket}.s3.{region}.amazonaws.com";
        }

        private static string GuessContentType(string path)
        {
            var ext = Path.GetExtension(path)?.ToLowerInvariant();
            switch (ext)
            {
                case ".zip": return "application/zip";
                case ".apk": return "application/vnd.android.package-archive";
                case ".aab": return "application/octet-stream";
                case ".json": return "application/json";
                default: return "application/octet-stream";
            }
        }

        private static string EscapePath(string key)
        {
            var parts = key.Replace('\\', '/').Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i < parts.Length; i++)
                parts[i] = Uri.EscapeDataString(parts[i]);
            return string.Join("/", parts);
        }

        private static string Sanitize(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "unknown";

            var chars = value.Trim().ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '-' && chars[i] != '_')
                    chars[i] = '_';
            }

            return new string(chars);
        }

        private static string TrimForLog(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
                return string.Empty;

            body = body.Replace("\r", " ").Replace("\n", " ").Trim();
            return body.Length <= 300 ? body : body.Substring(0, 300) + "…";
        }

        private static byte[] GetSignatureKey(string secretKey, string dateStamp, string region, string service)
        {
            var kDate = HmacSha256(Encoding.UTF8.GetBytes("AWS4" + secretKey), dateStamp);
            var kRegion = HmacSha256(kDate, region);
            var kService = HmacSha256(kRegion, service);
            return HmacSha256(kService, "aws4_request");
        }

        private static byte[] HmacSha256(byte[] key, string data)
        {
            using (var hmac = new HMACSHA256(key))
                return hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        }

        private static string Sha256Hex(byte[] data)
        {
            using (var sha = SHA256.Create())
                return ToHex(sha.ComputeHash(data));
        }

        private static string Sha256HexFile(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var sha = SHA256.Create())
                return ToHex(sha.ComputeHash(stream));
        }

        private static string ToHex(byte[] bytes)
        {
            var sb = new StringBuilder(bytes.Length * 2);
            for (var i = 0; i < bytes.Length; i++)
                sb.Append(bytes[i].ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }
    }
}
