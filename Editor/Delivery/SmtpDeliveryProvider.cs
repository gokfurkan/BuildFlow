using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using FurkanGok.BuildFlow.Build;
using UnityEngine;

namespace FurkanGok.BuildFlow.Delivery
{
    /// <summary>
    /// Emails a packaged artifact (or single output file) via SMTP.
    /// Prefer <c>BUILDFLOW_SMTP_PASSWORD</c> over the serialized profile password.
    /// </summary>
    public sealed class SmtpDeliveryProvider : IDeliveryProvider
    {
        public const string PasswordEnvironmentVariable = "BUILDFLOW_SMTP_PASSWORD";

        public string Id => "delivery.smtp";
        public string DisplayName => "SMTP Email";

        public bool CanDeliver(BuildFlowBuildResult buildResult, BuildFlowProfile profile)
        {
            if (profile == null || !profile.DeliverViaSmtp)
                return false;

            if (buildResult == null || buildResult.Status != BuildFlowResultStatus.Succeeded)
                return false;

            if (string.IsNullOrWhiteSpace(profile.SmtpHost) ||
                string.IsNullOrWhiteSpace(profile.SmtpFrom) ||
                string.IsNullOrWhiteSpace(profile.SmtpTo))
                return false;

            return !string.IsNullOrWhiteSpace(ArtifactPathResolver.ResolveFileForUpload(buildResult));
        }

        public DeliveryResult Deliver(BuildFlowBuildResult buildResult, BuildFlowProfile profile)
        {
            if (!CanDeliver(buildResult, profile))
                return DeliveryResult.Failure("SMTP delivery is not configured or no uploadable artifact was found.");

            var artifactPath = ArtifactPathResolver.ResolveFileForUpload(buildResult);
            if (string.IsNullOrWhiteSpace(artifactPath) || !File.Exists(artifactPath))
                return DeliveryResult.Failure("SMTP delivery requires a file artifact (ZIP / APK / AAB). Directories are not emailed.");

            try
            {
                var password = ResolvePassword(profile);
                var subject = string.IsNullOrWhiteSpace(profile.SmtpSubject)
                    ? $"BuildFlow {buildResult.ProfileName} {buildResult.ApplicationVersion} ({buildResult.BuildNumber})"
                    : profile.SmtpSubject;

                using (var message = new MailMessage())
                {
                    message.From = new MailAddress(profile.SmtpFrom.Trim());
                    foreach (var recipient in profile.SmtpTo.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                        message.To.Add(recipient.Trim());

                    message.Subject = subject;
                    message.Body =
                        $"BuildFlow artifact delivery\n\n" +
                        $"Profile: {buildResult.ProfileName}\n" +
                        $"Version: {buildResult.ApplicationVersion}\n" +
                        $"Build: {buildResult.BuildNumber}\n" +
                        $"Target: {buildResult.Target}\n" +
                        $"Artifact: {Path.GetFileName(artifactPath)}\n";

                    message.Attachments.Add(new Attachment(artifactPath));

                    using (var client = new SmtpClient(profile.SmtpHost.Trim(), profile.SmtpPort <= 0 ? 587 : profile.SmtpPort))
                    {
                        client.EnableSsl = profile.SmtpUseSsl;
                        if (!string.IsNullOrWhiteSpace(profile.SmtpUsername))
                        {
                            client.Credentials = new NetworkCredential(
                                profile.SmtpUsername.Trim(),
                                password ?? string.Empty);
                        }

                        client.Send(message);
                    }
                }

                return DeliveryResult.Success(
                    $"Emailed '{Path.GetFileName(artifactPath)}' to '{profile.SmtpTo}'.",
                    artifactPath);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return DeliveryResult.Failure($"SMTP delivery failed: {ex.Message}");
            }
        }

        private static string ResolvePassword(BuildFlowProfile profile)
        {
            var fromEnv = Environment.GetEnvironmentVariable(PasswordEnvironmentVariable);
            if (!string.IsNullOrEmpty(fromEnv))
                return fromEnv;

            return profile != null ? profile.SmtpPassword : null;
        }
    }
}
