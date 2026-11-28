using System;
using System.Reflection;

namespace FurkanGok.BuildFlow.Validation.Rules
{
    internal static class PlayerSettingsProbe
    {
        public static bool? TryGetAndroidBool(string propertyName) =>
            TryGetNestedBool("UnityEditor.PlayerSettings+Android, UnityEditor", propertyName);

        public static bool? TryGetIosBool(string propertyName) =>
            TryGetNestedBool("UnityEditor.PlayerSettings+iOS, UnityEditor", propertyName);

        public static string TryGetIosString(string propertyName)
        {
            try
            {
                var type = Type.GetType("UnityEditor.PlayerSettings+iOS, UnityEditor");
                var prop = type?.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Static);
                return prop?.GetValue(null, null) as string;
            }
            catch
            {
                return null;
            }
        }

        private static bool? TryGetNestedBool(string typeName, string propertyName)
        {
            try
            {
                var type = Type.GetType(typeName);
                var prop = type?.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Static);
                if (prop == null || prop.PropertyType != typeof(bool))
                    return null;

                return (bool)prop.GetValue(null, null);
            }
            catch
            {
                return null;
            }
        }
    }

    public sealed class AndroidMinSdkRule : IValidationRule
    {
        public string RuleId => "android.minSdk";
        public string RuleName => "Android Min SDK Override";
        public ValidationSeverity Severity => ValidationSeverity.Warning;
        public string Description => "Android Min SDK override should be a positive API level when set.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (!IsAndroid(profile))
                return NotApplicable();

            if (profile.AndroidMinSdkOverride <= 0)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description,
                    "No Min SDK override; Player Settings value will be used.",
                    true);
            }

            var passed = profile.AndroidMinSdkOverride >= 21;
            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                passed
                    ? $"Min SDK override is API {profile.AndroidMinSdkOverride}."
                    : $"Min SDK override API {profile.AndroidMinSdkOverride} looks unusually low (expected >= 21).",
                passed);
        }

        private static bool IsAndroid(BuildFlowProfile profile) =>
            profile != null &&
            (profile.TargetPlatform == BuildFlowTargetPlatform.AndroidApk ||
             profile.TargetPlatform == BuildFlowTargetPlatform.AndroidAab);

        private ValidationResult NotApplicable() =>
            new ValidationResult(RuleId, RuleName, ValidationSeverity.Information, Description, "Not applicable.", true);
    }

    public sealed class AndroidTargetSdkRule : IValidationRule
    {
        public string RuleId => "android.targetSdk";
        public string RuleName => "Android Target SDK Override";
        public ValidationSeverity Severity => ValidationSeverity.Warning;
        public string Description => "Android Target SDK override should be a positive API level when set.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (profile == null ||
                (profile.TargetPlatform != BuildFlowTargetPlatform.AndroidApk &&
                 profile.TargetPlatform != BuildFlowTargetPlatform.AndroidAab))
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description, "Not applicable.", true);
            }

            if (profile.AndroidTargetSdkOverride <= 0)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description,
                    "No Target SDK override; Player Settings / Unity default will be used.",
                    true);
            }

            var min = profile.AndroidMinSdkOverride;
            var passed = profile.AndroidTargetSdkOverride >= 28 &&
                         (min <= 0 || profile.AndroidTargetSdkOverride >= min);

            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                passed
                    ? $"Target SDK override is API {profile.AndroidTargetSdkOverride}."
                    : $"Target SDK override API {profile.AndroidTargetSdkOverride} may be too low or below Min SDK.",
                passed);
        }
    }

    public sealed class AndroidGradleProjectRule : IValidationRule
    {
        public string RuleId => "android.gradleTemplates";
        public string RuleName => "Android Gradle Templates";
        public ValidationSeverity Severity => ValidationSeverity.Warning;
        public string Description =>
            "Custom main Gradle and Gradle properties templates should be enabled for exportable Android projects.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (profile == null ||
                (profile.TargetPlatform != BuildFlowTargetPlatform.AndroidApk &&
                 profile.TargetPlatform != BuildFlowTargetPlatform.AndroidAab))
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description, "Not applicable.", true);
            }

            // Resolve via reflection so the rule compiles across Unity versions / missing Android module.
            var main = PlayerSettingsProbe.TryGetAndroidBool("useCustomMainGradleTemplate");
            var props = PlayerSettingsProbe.TryGetAndroidBool("useCustomGradlePropertiesTemplate");
            if (!main.HasValue || !props.HasValue)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description,
                    "Could not read Android Gradle template Player Settings on this Unity version.",
                    true);
            }

            var passed = main.Value && props.Value;
            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                passed
                    ? "Custom main Gradle template and Gradle properties template are enabled."
                    : $"Custom Gradle templates incomplete (useCustomMainGradleTemplate={main.Value}, useCustomGradlePropertiesTemplate={props.Value}). Enable both in Player Settings → Android → Publishing Settings when you rely on project Gradle customization.",
                passed);
        }
    }

    public sealed class IosTeamIdRule : IValidationRule
    {
        public string RuleId => "ios.teamId";
        public string RuleName => "iOS Team ID";
        public ValidationSeverity Severity => ValidationSeverity.Warning;
        public string Description => "iOS signing Team ID should be set for remote agent / Xcode workflows.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (profile == null || profile.TargetPlatform != BuildFlowTargetPlatform.IosXcodeProject)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description, "Not applicable.", true);
            }

            var teamId = !string.IsNullOrWhiteSpace(profile.IosTeamId)
                ? profile.IosTeamId.Trim()
                : PlayerSettingsProbe.TryGetIosString("appleDeveloperTeamID");

            var passed = !string.IsNullOrWhiteSpace(teamId);
            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                passed
                    ? $"iOS Team ID '{teamId}' is set."
                    : "iOS Team ID is empty on the profile and in Player Settings. Set it before signing or remote Mac agent jobs.",
                passed);
        }
    }

    public sealed class IosAutomaticSigningRule : IValidationRule
    {
        public string RuleId => "ios.automaticSigning";
        public string RuleName => "iOS Automatic Signing";
        public ValidationSeverity Severity => ValidationSeverity.Information;
        public string Description => "Reports whether Apple automatic signing is enabled in Player Settings.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (profile == null || profile.TargetPlatform != BuildFlowTargetPlatform.IosXcodeProject)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description, "Not applicable.", true);
            }

            var automatic = PlayerSettingsProbe.TryGetIosBool("appleEnableAutomaticSigning");
            if (!automatic.HasValue)
            {
                return new ValidationResult(
                    RuleId, RuleName, Severity, Description,
                    "Could not read Apple automatic signing Player Settings on this Unity version.",
                    true);
            }

            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                automatic.Value
                    ? "Apple automatic signing is enabled in Player Settings."
                    : "Apple automatic signing is disabled. Ensure provisioning profiles are configured for the exported Xcode project.",
                true);
        }
    }

    public sealed class RemoteMacAgentRule : IValidationRule
    {
        public string RuleId => "ios.remoteMacAgent";
        public string RuleName => "Remote Mac Agent";
        public ValidationSeverity Severity => ValidationSeverity.Error;
        public string Description => "Remote Mac agent URL must be valid when enabled.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (profile == null || !profile.UseRemoteMacAgent)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description,
                    "Remote Mac agent is disabled.", true);
            }

            if (profile.TargetPlatform != BuildFlowTargetPlatform.IosXcodeProject)
            {
                return new ValidationResult(
                    RuleId, RuleName, Severity, Description,
                    "Remote Mac agent is only valid for iOS Xcode project profiles.",
                    false);
            }

            if (string.IsNullOrWhiteSpace(profile.RemoteMacAgentUrl) ||
                !Uri.TryCreate(profile.RemoteMacAgentUrl.Trim(), UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return new ValidationResult(
                    RuleId, RuleName, Severity, Description,
                    "Remote Mac agent URL must be an absolute http(s) URL.",
                    false);
            }

            if (profile.WaitForRemoteMacAgent && profile.RemoteMacAgentTimeoutSeconds <= 0)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Warning, Description,
                    "Wait For Remote Mac Agent is enabled but timeout seconds is not positive.",
                    false);
            }

            var keyNote = string.IsNullOrWhiteSpace(profile.RemoteMacAgentApiKey)
                ? " No API key configured (ok if the agent allows anonymous access)."
                : " API key is set.";

            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                $"Remote Mac agent configured at '{profile.RemoteMacAgentUrl}'.{keyNote}",
                true);
        }
    }

    public sealed class SmtpDeliveryRule : IValidationRule
    {
        public string RuleId => "delivery.smtp";
        public string RuleName => "SMTP Delivery";
        public ValidationSeverity Severity => ValidationSeverity.Error;
        public string Description => "SMTP host, from, and to addresses are required when email delivery is enabled.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (profile == null || !profile.DeliverViaSmtp)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description,
                    "SMTP delivery is disabled.", true);
            }

            var issues = new System.Collections.Generic.List<string>();
            if (string.IsNullOrWhiteSpace(profile.SmtpHost))
                issues.Add("SmtpHost is empty.");
            if (profile.SmtpPort <= 0)
                issues.Add("SmtpPort must be positive.");
            if (string.IsNullOrWhiteSpace(profile.SmtpFrom))
                issues.Add("SmtpFrom is empty.");
            if (string.IsNullOrWhiteSpace(profile.SmtpTo))
                issues.Add("SmtpTo is empty.");

            var hasPassword =
                !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BUILDFLOW_SMTP_PASSWORD")) ||
                !string.IsNullOrEmpty(profile.SmtpPassword);

            if (!string.IsNullOrWhiteSpace(profile.SmtpUsername) && !hasPassword)
                issues.Add("SMTP username is set but no password was found (profile or BUILDFLOW_SMTP_PASSWORD).");

            var passed = issues.Count == 0;
            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                passed
                    ? $"SMTP delivery configured for host '{profile.SmtpHost}:{profile.SmtpPort}'."
                    : string.Join(" ", issues),
                passed);
        }
    }

    public sealed class S3DeliveryRule : IValidationRule
    {
        public string RuleId => "delivery.s3";
        public string RuleName => "S3 Delivery";
        public ValidationSeverity Severity => ValidationSeverity.Error;
        public string Description => "S3 bucket and credentials are required when S3 delivery is enabled.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (profile == null || !profile.DeliverToS3)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description,
                    "S3 delivery is disabled.", true);
            }

            var issues = new System.Collections.Generic.List<string>();
            if (string.IsNullOrWhiteSpace(profile.S3Bucket))
                issues.Add("S3Bucket is empty.");
            if (string.IsNullOrWhiteSpace(profile.S3AccessKeyId))
                issues.Add("S3AccessKeyId is empty.");
            if (string.IsNullOrWhiteSpace(profile.S3Region))
                issues.Add("S3Region is empty.");

            var hasSecret =
                !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BUILDFLOW_S3_SECRET_ACCESS_KEY")) ||
                !string.IsNullOrEmpty(profile.S3SecretAccessKey);
            if (!hasSecret)
                issues.Add("S3 secret is missing (profile or BUILDFLOW_S3_SECRET_ACCESS_KEY).");

            var passed = issues.Count == 0;
            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                passed
                    ? $"S3 delivery configured for bucket '{profile.S3Bucket}' ({profile.S3Region})."
                    : string.Join(" ", issues),
                passed);
        }
    }

    public sealed class RcloneDeliveryRule : IValidationRule
    {
        public string RuleId => "delivery.rclone";
        public string RuleName => "rclone Delivery";
        public ValidationSeverity Severity => ValidationSeverity.Error;
        public string Description => "rclone remote path is required when rclone delivery is enabled.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (profile == null || !profile.DeliverViaRclone)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description,
                    "rclone delivery is disabled.", true);
            }

            if (string.IsNullOrWhiteSpace(profile.RcloneRemotePath))
            {
                return new ValidationResult(
                    RuleId, RuleName, Severity, Description,
                    "RcloneRemotePath is empty (example: remote:Builds/Game).",
                    false);
            }

            if (string.IsNullOrWhiteSpace(profile.RclonePath))
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Warning, Description,
                    "RclonePath is empty; BuildFlow will invoke 'rclone' from PATH.",
                    false);
            }

            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                $"rclone delivery configured for '{profile.RcloneRemotePath}'.",
                true);
        }
    }
}
