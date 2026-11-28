using FurkanGok.BuildFlow.Build;

namespace FurkanGok.BuildFlow.Delivery
{
    /// <summary>
    /// Extension point for delivering build artifacts (local folder, SMTP, Drive, S3, etc.).
    /// </summary>
    public interface IDeliveryProvider
    {
        string Id { get; }
        string DisplayName { get; }
        bool CanDeliver(BuildFlowBuildResult buildResult, BuildFlowProfile profile);
        DeliveryResult Deliver(BuildFlowBuildResult buildResult, BuildFlowProfile profile);
    }

    public sealed class DeliveryResult
    {
        public bool Succeeded;
        public string Message;
        public string DestinationPath;

        public static DeliveryResult Success(string message, string destinationPath)
        {
            return new DeliveryResult
            {
                Succeeded = true,
                Message = message,
                DestinationPath = destinationPath
            };
        }

        public static DeliveryResult Failure(string message)
        {
            return new DeliveryResult
            {
                Succeeded = false,
                Message = message
            };
        }
    }
}
