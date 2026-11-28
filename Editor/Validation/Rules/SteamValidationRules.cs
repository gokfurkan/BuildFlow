using System.IO;
using System.Text.RegularExpressions;
using FurkanGok.BuildFlow.Utilities;

namespace FurkanGok.BuildFlow.Validation.Rules
{
    public sealed class SteamWindowsOnlyRule : IValidationRule
    {
        public string RuleId => "steam.windowsOnly";
        public string RuleName => "Steam Windows Source";
        public ValidationSeverity Severity => ValidationSeverity.Error;
        public string Description => "Steam staging is only valid for Windows Standalone builds.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (profile == null || !profile.PrepareSteamStaging)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description, "Steam staging is disabled.", true);
            }

            var passed = profile.TargetPlatform == BuildFlowTargetPlatform.WindowsStandaloneX64;
            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                passed
                    ? "Steam staging is configured for a Windows Standalone profile."
                    : "Steam staging requires Target Platform = Windows Standalone x64.",
                passed);
        }
    }

    public sealed class SteamAppDepotRule : IValidationRule
    {
        private static readonly Regex NumericId = new Regex(@"^\d+$", RegexOptions.Compiled);

        public string RuleId => "steam.appDepot";
        public string RuleName => "Steam AppID / Depot ID";
        public ValidationSeverity Severity => ValidationSeverity.Error;
        public string Description => "Steam AppID and Depot ID must be numeric when staging is enabled.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (profile == null || !profile.PrepareSteamStaging)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description, "Steam staging is disabled.", true);
            }

            var appOk = !string.IsNullOrWhiteSpace(profile.SteamAppId) && NumericId.IsMatch(profile.SteamAppId.Trim());
            var depots = profile.GetSteamDepotIds();
            var depotOk = depots.Count > 0 && System.Linq.Enumerable.All(depots, id => NumericId.IsMatch(id));
            var passed = appOk && depotOk;
            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                passed
                    ? $"Steam AppID '{profile.SteamAppId}' / Depots '{string.Join(", ", depots)}' look valid."
                    : "Provide numeric Steam AppID and one or more Depot IDs (for example 480 / 481).",
                passed);
        }
    }

    public sealed class SteamContentRootRule : IValidationRule
    {
        public string RuleId => "steam.contentRoot";
        public string RuleName => "Steam Content Root";
        public ValidationSeverity Severity => ValidationSeverity.Error;
        public string Description => "Steam content root path must be valid when staging is enabled.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (profile == null || !profile.PrepareSteamStaging)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description, "Steam staging is disabled.", true);
            }

            var passed = PathUtility.IsValidDirectoryPath(profile.SteamContentRoot);
            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                passed
                    ? $"Steam content root '{profile.SteamContentRoot}' is valid."
                    : $"Steam content root '{profile.SteamContentRoot}' is invalid.",
                passed);
        }
    }

    public sealed class SteamCmdUploadRule : IValidationRule
    {
        public string RuleId => "steam.steamCmd";
        public string RuleName => "SteamCMD Upload Path";
        public ValidationSeverity Severity => ValidationSeverity.Warning;
        public string Description => "SteamCMD path should exist when upload is enabled.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (profile == null || !profile.PrepareSteamStaging || !profile.UploadWithSteamCmd)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description,
                    "SteamCMD upload is disabled.", true);
            }

            if (string.IsNullOrWhiteSpace(profile.SteamCmdPath))
            {
                return new ValidationResult(
                    RuleId, RuleName, Severity, Description,
                    "Upload With SteamCMD is enabled but SteamCMD path is empty.",
                    false);
            }

            var absolute = PathUtility.ToAbsolutePath(profile.SteamCmdPath);
            var exists = File.Exists(profile.SteamCmdPath) || File.Exists(absolute);
            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                exists
                    ? $"SteamCMD found at '{profile.SteamCmdPath}'."
                    : $"SteamCMD was not found at '{profile.SteamCmdPath}'. Staging can still run; upload will fail until the path is fixed.",
                exists);
        }
    }

    public sealed class SteamSetLiveWarningRule : IValidationRule
    {
        public string RuleId => "steam.setLive";
        public string RuleName => "Steam SetLive Branch";
        public ValidationSeverity Severity => ValidationSeverity.Warning;
        public string Description => "SetLive publishes the build to a branch automatically after upload.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (profile == null || !profile.PrepareSteamStaging || !profile.SteamSetLiveOnBranch)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description,
                    "SetLive is disabled (safer default).", true);
            }

            var branch = string.IsNullOrWhiteSpace(profile.SteamBranch) ? "default" : profile.SteamBranch;
            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                $"SetLive is enabled for branch '{branch}'. Uploaded builds will go live on that branch.",
                false);
        }
    }

    public sealed class LocalDeliveryDirectoryRule : IValidationRule
    {
        public string RuleId => "delivery.local.directory";
        public string RuleName => "Local Delivery Directory";
        public ValidationSeverity Severity => ValidationSeverity.Error;
        public string Description => "Local delivery directory must be valid when enabled.";

        public ValidationResult Evaluate(BuildFlowProfile profile)
        {
            if (profile == null || !profile.DeliverToLocalFolder)
            {
                return new ValidationResult(
                    RuleId, RuleName, ValidationSeverity.Information, Description,
                    "Local folder delivery is disabled.", true);
            }

            var passed = PathUtility.IsValidDirectoryPath(profile.LocalDeliveryDirectory);
            return new ValidationResult(
                RuleId, RuleName, Severity, Description,
                passed
                    ? $"Local delivery directory '{profile.LocalDeliveryDirectory}' is valid."
                    : $"Local delivery directory '{profile.LocalDeliveryDirectory}' is invalid.",
                passed);
        }
    }
}
