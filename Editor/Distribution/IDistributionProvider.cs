using FurkanGok.BuildFlow.Build;

namespace FurkanGok.BuildFlow.Distribution
{
    /// <summary>
    /// Extension point for distribution destinations such as SteamPipe.
    /// Steam consumes a successful Windows Standalone build; it is not a Unity BuildTarget.
    /// </summary>
    public interface IDistributionProvider
    {
        string Id { get; }
        string DisplayName { get; }
        BuildFlowTargetPlatform[] SupportedSourcePlatforms { get; }
        bool CanDistribute(BuildFlowBuildResult buildResult, BuildFlowProfile profile);
        DistributionResult Distribute(BuildFlowBuildResult buildResult, BuildFlowProfile profile);
    }

    public sealed class DistributionResult
    {
        public bool Succeeded;
        public string Message;
        public string StagingPath;
        public string AppBuildVdfPath;
        public string DepotBuildVdfPath;
        public bool UploadAttempted;
        public bool UploadSucceeded;

        public static DistributionResult Success(
            string message,
            string stagingPath,
            string appBuildVdfPath,
            string depotBuildVdfPath,
            bool uploadAttempted = false,
            bool uploadSucceeded = false)
        {
            return new DistributionResult
            {
                Succeeded = true,
                Message = message,
                StagingPath = stagingPath,
                AppBuildVdfPath = appBuildVdfPath,
                DepotBuildVdfPath = depotBuildVdfPath,
                UploadAttempted = uploadAttempted,
                UploadSucceeded = uploadSucceeded
            };
        }

        public static DistributionResult Failure(string message)
        {
            return new DistributionResult
            {
                Succeeded = false,
                Message = message
            };
        }
    }
}
