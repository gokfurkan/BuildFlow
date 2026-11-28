using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using FurkanGok.BuildFlow.Agents;
using FurkanGok.BuildFlow.Build.Platform;
using FurkanGok.BuildFlow.Delivery;
using FurkanGok.BuildFlow.Distribution;
using FurkanGok.BuildFlow.History;
using FurkanGok.BuildFlow.Packaging;
using FurkanGok.BuildFlow.Profiles;
using FurkanGok.BuildFlow.Utilities;
using FurkanGok.BuildFlow.Validation;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using BuildResult = UnityEditor.Build.Reporting.BuildResult;

namespace FurkanGok.BuildFlow.Build
{
    public sealed class BuildExecutionService
    {
        private readonly BuildValidator _validator;
        private readonly BuildHistoryService _historyService;
        private readonly IArtifactPackager _packager;
        private readonly List<IDeliveryProvider> _deliveryProviders;
        private readonly SteamPipeDistributionProvider _steamProvider;
        private readonly RemoteMacAgentClient _remoteMacAgent = new RemoteMacAgentClient();
        private readonly WindowsBuildConfigurator _windows = new WindowsBuildConfigurator();
        private readonly AndroidBuildConfigurator _android = new AndroidBuildConfigurator();
        private readonly IosBuildConfigurator _ios = new IosBuildConfigurator();

        private volatile bool _cancelRequested;

        public BuildExecutionService()
            : this(
                new BuildValidator(),
                new BuildHistoryService(),
                new ZipSha256ArtifactPackager(),
                null,
                new SteamPipeDistributionProvider())
        {
        }

        public BuildExecutionService(
            BuildValidator validator,
            BuildHistoryService historyService,
            IArtifactPackager packager = null,
            IEnumerable<IDeliveryProvider> deliveryProviders = null,
            SteamPipeDistributionProvider steamProvider = null)
        {
            _validator = validator ?? throw new ArgumentNullException(nameof(validator));
            _historyService = historyService ?? throw new ArgumentNullException(nameof(historyService));
            _packager = packager ?? new ZipSha256ArtifactPackager();
            _steamProvider = steamProvider ?? new SteamPipeDistributionProvider();
            _deliveryProviders = deliveryProviders != null
                ? new List<IDeliveryProvider>(deliveryProviders)
                : new List<IDeliveryProvider>
                {
                    new LocalFolderDeliveryProvider(),
                    new SmtpDeliveryProvider(),
                    new S3DeliveryProvider(),
                    new RcloneDeliveryProvider()
                };
        }

        public event Action<string> OperationChanged;
        public event Action<float, string> ProgressChanged;
        public event Action<BuildFlowBuildResult> BuildCompleted;

        public string CurrentOperation { get; private set; } = "Idle";
        public float CurrentProgress { get; private set; }
        public bool IsBuilding { get; private set; }
        public bool CanCancel { get; private set; }
        public bool CancelRequested => _cancelRequested;

        public bool AllowSteamUploadWithoutPrompt { get; set; }

        public ValidationReport Validate(BuildFlowProfile profile)
        {
            return _validator.Validate(profile);
        }

        public void RequestCancel()
        {
            if (!IsBuilding || !CanCancel)
                return;

            _cancelRequested = true;
            SetOperation("Cancel requested…", CurrentProgress);
        }

        public BuildFlowBuildResult Execute(BuildFlowProfile profile, bool confirmOverwrite = true)
        {
            if (IsBuilding)
                throw new InvalidOperationException("A BuildFlow build is already running.");

            IsBuilding = true;
            _cancelRequested = false;
            CanCancel = true;
            var result = BuildFlowBuildResult.CreateSkeleton(profile);

            try
            {
                if (profile == null)
                {
                    result.Result = BuildFlowResultStatus.ValidationBlocked.ToString();
                    result.ErrorSummary = "No BuildFlow profile was provided.";
                    result.ErrorCount = 1;
                    result.CompleteTiming();
                    Persist(result);
                    return result;
                }

                SetOperation("Validating profile", 0.05f);
                if (ThrowIfCancelled(result))
                    return result;

                var validation = _validator.Validate(profile);
                if (validation.HasBlockingErrors)
                {
                    result.Result = BuildFlowResultStatus.ValidationBlocked.ToString();
                    result.ErrorSummary = $"Validation blocked the build ({validation.ErrorCount} error(s)).";
                    result.ErrorCount = validation.ErrorCount;
                    result.WarningCount = validation.WarningCount;
                    result.CompleteTiming();
                    Persist(result);
                    return result;
                }

                result.WarningCount = validation.WarningCount;

                SetOperation("Preparing output path", 0.12f);
                if (ThrowIfCancelled(result))
                    return result;

                var outputFolder = PrepareOutputFolder(profile, confirmOverwrite, out var prepareError);
                if (!string.IsNullOrEmpty(prepareError))
                {
                    result.Result = BuildFlowResultStatus.Failed.ToString();
                    result.ErrorSummary = prepareError;
                    result.CompleteTiming();
                    Persist(result);
                    return result;
                }

                var configurator = GetConfigurator(profile.TargetPlatform);
                var locationPathName = configurator.ResolveLocationPathName(profile, outputFolder);
                result.OutputPath = locationPathName;

                // Unity BuildPipeline.BuildPlayer is synchronous and not cancelable mid-compile.
                CanCancel = false;
                SetOperation(
                    $"Building {PlatformSupportUtility.GetDisplayName(profile.TargetPlatform)} (not cancelable)",
                    0.35f);

                IDisposableBuildState restoreState = new NoopBuildState();
                BuildReport report = null;

                try
                {
                    configurator.ApplyPreBuildSettings(profile, out restoreState);

                    if (profile.NativeBuildProfile != null)
                    {
                        var profileOptions = new BuildPlayerWithProfileOptions
                        {
                            buildProfile = profile.NativeBuildProfile,
                            locationPathName = locationPathName,
                            options = BuildBuildOptions(profile)
                        };
                        report = BuildPipeline.BuildPlayer(profileOptions);
                    }
                    else
                    {
                        var scenes = BuildFlowSceneResolver.ResolveEnabledScenePaths(profile);
                        var options = new BuildPlayerOptions
                        {
                            scenes = scenes,
                            locationPathName = locationPathName,
                            target = PlatformSupportUtility.ToUnityBuildTarget(profile.TargetPlatform),
                            options = BuildBuildOptions(profile)
                        };
                        report = BuildPipeline.BuildPlayer(options);
                    }
                }
                finally
                {
                    restoreState?.Dispose();
                    CanCancel = true;
                }

                SetOperation("Processing build report", 0.7f);
                if (ThrowIfCancelled(result))
                    return result;

                MapReport(report, result);
                configurator.ValidateGeneratedOutput(locationPathName, result);

                var sizePath = Directory.Exists(outputFolder) ? outputFolder : locationPathName;
                result.SetOutput(locationPathName, DirectorySizeUtility.Calculate(sizePath));

                if (profile.TargetPlatform == BuildFlowTargetPlatform.IosXcodeProject &&
                    result.Status == BuildFlowResultStatus.Succeeded)
                {
                    result.Notes = string.IsNullOrEmpty(result.Notes)
                        ? "Xcode project export completed. This is not an IPA build."
                        : result.Notes;
                }

                if (result.Status == BuildFlowResultStatus.Succeeded)
                    RunPostBuildSteps(profile, result);

                result.CompleteTiming();
                Persist(result);
                return result;
            }
            catch (OperationCanceledException)
            {
                result.Result = BuildFlowResultStatus.Cancelled.ToString();
                result.ErrorSummary = "Build cancelled by user.";
                result.CompleteTiming();
                Persist(result);
                return result;
            }
            catch (Exception ex)
            {
                result.Result = BuildFlowResultStatus.Failed.ToString();
                result.ErrorSummary = ex.Message;
                result.ErrorCount = Math.Max(1, result.ErrorCount);
                result.CompleteTiming();
                Persist(result);
                Debug.LogException(ex);
                return result;
            }
            finally
            {
                IsBuilding = false;
                CanCancel = false;
                _cancelRequested = false;
                SetOperation("Idle", 0f);
                EditorUtility.ClearProgressBar();
            }
        }

        private bool ThrowIfCancelled(BuildFlowBuildResult result)
        {
            if (!_cancelRequested)
                return false;

            result.Result = BuildFlowResultStatus.Cancelled.ToString();
            result.ErrorSummary = "Build cancelled by user.";
            return true;
        }

        private void RunPostBuildSteps(BuildFlowProfile profile, BuildFlowBuildResult result)
        {
            if (ThrowIfCancelled(result))
                return;

            if (profile.PackageArtifacts && _packager.CanPack(result))
            {
                SetOperation("Packaging artifacts", 0.78f);
                if (ThrowIfCancelled(result))
                    return;

                result.PackagingAttempted = true;
                if (_packager is ZipSha256ArtifactPackager zipPackager)
                    zipPackager.WriteChecksum = profile.WriteSha256Checksum;

                var packaging = _packager.Pack(result);
                result.PackagingSucceeded = packaging.Succeeded;
                result.PackagePath = packaging.OutputPath;
                result.ChecksumPath = packaging.ChecksumPath;
                result.PackagingMessage = packaging.Message;
                if (!packaging.Succeeded)
                    AppendWarningNote(result, packaging.Message);
            }

            var deliveryMessages = new StringBuilder();
            var anyDelivery = false;
            var allDeliveryOk = true;
            string lastDeliveryPath = null;

            foreach (var provider in _deliveryProviders)
            {
                if (ThrowIfCancelled(result))
                    return;

                if (!provider.CanDeliver(result, profile))
                    continue;

                SetOperation($"Delivering via {provider.DisplayName}", 0.85f);
                anyDelivery = true;
                var delivery = provider.Deliver(result, profile);
                if (!string.IsNullOrEmpty(delivery.DestinationPath))
                    lastDeliveryPath = delivery.DestinationPath;

                deliveryMessages.AppendLine($"[{provider.DisplayName}] {delivery.Message}");
                if (!delivery.Succeeded)
                {
                    allDeliveryOk = false;
                    AppendWarningNote(result, delivery.Message);
                }
            }

            if (anyDelivery)
            {
                result.DeliveryAttempted = true;
                result.DeliverySucceeded = allDeliveryOk;
                result.DeliveryPath = lastDeliveryPath;
                result.DeliveryMessage = deliveryMessages.ToString().Trim();
            }

            if (ThrowIfCancelled(result))
                return;

            _steamProvider.AllowUploadWithoutPrompt = AllowSteamUploadWithoutPrompt;
            if (_steamProvider.CanDistribute(result, profile))
            {
                SetOperation("Steam distribution", 0.92f);
                if (ThrowIfCancelled(result))
                    return;

                result.DistributionAttempted = true;
                var distribution = _steamProvider.Distribute(result, profile);
                result.DistributionSucceeded = distribution.Succeeded;
                result.DistributionPath = distribution.StagingPath;
                result.DistributionMessage = distribution.Message;
                result.SteamAppBuildVdfPath = distribution.AppBuildVdfPath;
                result.SteamUploadAttempted = distribution.UploadAttempted;
                result.SteamUploadSucceeded = distribution.UploadSucceeded;
                if (!distribution.Succeeded)
                    AppendWarningNote(result, distribution.Message);
            }

            if (ThrowIfCancelled(result))
                return;

            if (profile.UseRemoteMacAgent &&
                profile.TargetPlatform == BuildFlowTargetPlatform.IosXcodeProject)
            {
                SetOperation("Remote Mac agent", 0.96f);
                var agentResult = _remoteMacAgent.SubmitAndOptionallyWait(
                    profile,
                    result,
                    () => _cancelRequested);

                result.RemoteMacAgentAttempted = agentResult.Attempted;
                result.RemoteMacAgentSucceeded = agentResult.Succeeded;
                result.RemoteMacAgentJobId = agentResult.JobId;
                result.RemoteMacAgentMessage = agentResult.Message;
                result.RemoteMacAgentArtifactPath = agentResult.ArtifactPath;
                if (agentResult.Attempted && !agentResult.Succeeded)
                    AppendWarningNote(result, agentResult.Message);
            }

            SetOperation("Post-build complete", 1f);
        }

        private static void AppendWarningNote(BuildFlowBuildResult result, string message)
        {
            result.WarningCount = Math.Max(result.WarningCount + 1, 1);
            if (string.IsNullOrEmpty(message))
                return;

            result.Notes = string.IsNullOrEmpty(result.Notes)
                ? message
                : $"{result.Notes}\n{message}";
        }

        private void Persist(BuildFlowBuildResult result)
        {
            _historyService.SaveResult(result);
            GitHubJobSummaryWriter.TryWrite(result);
            BuildCompleted?.Invoke(result);
        }

        private void SetOperation(string operation, float progress)
        {
            CurrentOperation = operation;
            CurrentProgress = Mathf.Clamp01(progress);
            OperationChanged?.Invoke(operation);
            ProgressChanged?.Invoke(CurrentProgress, operation);

            if (!Application.isBatchMode)
            {
                if (CanCancel)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("BuildFlow", operation, CurrentProgress))
                        RequestCancel();
                }
                else
                {
                    EditorUtility.DisplayProgressBar("BuildFlow", operation, CurrentProgress);
                }
            }
        }

        private void SetOperation(string operation)
        {
            SetOperation(operation, CurrentProgress);
        }

        private string PrepareOutputFolder(BuildFlowProfile profile, bool confirmOverwrite, out string error)
        {
            error = null;
            var root = PathUtility.ToAbsolutePath(profile.OutputDirectory);
            Directory.CreateDirectory(root);

            var artifactFolderName = ArtifactNaming.Resolve(profile.ArtifactNamingFormat, profile);
            var desired = Path.Combine(root, artifactFolderName);

            var exists = Directory.Exists(desired) || File.Exists(desired);
            if (!exists)
            {
                Directory.CreateDirectory(desired);
                return desired;
            }

            if (profile.CleanOutputBeforeBuild)
            {
                if (confirmOverwrite)
                {
                    var ok = EditorUtility.DisplayDialog(
                        "Clean Output",
                        $"Delete existing output at:\n{desired}\n\nand create a fresh build folder?",
                        "Clean and Build",
                        "Cancel");
                    if (!ok)
                    {
                        error = "Build cancelled: existing output was not cleaned.";
                        return null;
                    }
                }

                try
                {
                    if (Directory.Exists(desired))
                        Directory.Delete(desired, true);
                    if (File.Exists(desired))
                        File.Delete(desired);
                }
                catch (Exception ex)
                {
                    error = $"Failed to clean output directory: {ex.Message}";
                    return null;
                }

                Directory.CreateDirectory(desired);
                return desired;
            }

            if (profile.AllowOverwriteExistingOutput)
            {
                if (confirmOverwrite)
                {
                    var ok = EditorUtility.DisplayDialog(
                        "Overwrite Output",
                        $"Output already exists at:\n{desired}\n\nOverwrite existing build files?",
                        "Overwrite",
                        "Cancel");
                    if (!ok)
                    {
                        error = "Build cancelled: overwrite was not confirmed.";
                        return null;
                    }
                }

                Directory.CreateDirectory(desired);
                return desired;
            }

            var unique = PathUtility.EnsureUniqueDirectory(desired);
            Directory.CreateDirectory(unique);
            return unique;
        }

        private static BuildOptions BuildBuildOptions(BuildFlowProfile profile)
        {
            var options = BuildOptions.None;

            if (profile.DevelopmentBuild || profile.BuildConfiguration == BuildFlowBuildConfiguration.Development)
                options |= BuildOptions.Development;

            if (profile.ScriptDebugging)
                options |= BuildOptions.AllowDebugging;

            if (profile.AutoconnectProfiler)
                options |= BuildOptions.ConnectWithProfiler;

            switch (profile.CompressionMethod)
            {
                case BuildFlowCompressionMethod.None:
                    break;
                case BuildFlowCompressionMethod.Lz4:
                    options |= BuildOptions.CompressWithLz4;
                    break;
                case BuildFlowCompressionMethod.Lz4HC:
                    options |= BuildOptions.CompressWithLz4HC;
                    break;
            }

            return options;
        }

        private static void MapReport(BuildReport report, BuildFlowBuildResult result)
        {
            if (report == null)
            {
                result.MarkFailed("BuildPipeline returned no BuildReport.");
                return;
            }

            var summary = report.summary;
            switch (summary.result)
            {
                case BuildResult.Succeeded:
                    result.Result = BuildFlowResultStatus.Succeeded.ToString();
                    break;
                case BuildResult.Failed:
                    result.Result = BuildFlowResultStatus.Failed.ToString();
                    break;
                case BuildResult.Cancelled:
                    result.Result = BuildFlowResultStatus.Cancelled.ToString();
                    break;
                default:
                    result.Result = BuildFlowResultStatus.Unknown.ToString();
                    break;
            }

            result.WarningCount = summary.totalWarnings;
            result.ErrorCount = summary.totalErrors;
            BuildReportSummaryUtility.Apply(report, result);

            if (summary.result != BuildResult.Succeeded)
            {
                result.ErrorSummary =
                    $"Unity BuildReport result: {summary.result}. Errors: {summary.totalErrors}, Warnings: {summary.totalWarnings}.";
            }
        }

        private IPlatformBuildConfigurator GetConfigurator(BuildFlowTargetPlatform platform)
        {
            switch (platform)
            {
                case BuildFlowTargetPlatform.WindowsStandaloneX64:
                    return _windows;
                case BuildFlowTargetPlatform.AndroidApk:
                case BuildFlowTargetPlatform.AndroidAab:
                    return _android;
                case BuildFlowTargetPlatform.IosXcodeProject:
                    return _ios;
                default:
                    throw new ArgumentOutOfRangeException(nameof(platform), platform, null);
            }
        }
    }
}
