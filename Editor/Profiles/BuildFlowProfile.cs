using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;

namespace FurkanGok.BuildFlow
{
    /// <summary>
    /// Orchestration profile for BuildFlow builds. Stored in the consuming Unity project, not in the package.
    /// </summary>
    [CreateAssetMenu(
        fileName = "BuildFlowProfile",
        menuName = "BuildFlow/Build Profile",
        order = 0)]
    public sealed class BuildFlowProfile : ScriptableObject
    {
        [SerializeField] private string profileName = "New Build Profile";
        [SerializeField] private string profileId;
        [SerializeField] [TextArea(2, 4)] private string description;
        [SerializeField] private BuildFlowTargetPlatform targetPlatform = BuildFlowTargetPlatform.WindowsStandaloneX64;
        [SerializeField] private BuildFlowBuildConfiguration buildConfiguration = BuildFlowBuildConfiguration.Release;
        [SerializeField] private string applicationVersion = "0.1.0";
        [SerializeField] private string buildNumber = "1";
        [SerializeField] private string outputDirectory = "Builds";
        [SerializeField] private string artifactNamingFormat = BuildFlowConstants.DefaultArtifactFormat;

        [Header("Build Options")]
        [SerializeField] private bool developmentBuild;
        [SerializeField] private bool scriptDebugging;
        [SerializeField] private bool autoconnectProfiler;
        [SerializeField] private BuildFlowCompressionMethod compressionMethod = BuildFlowCompressionMethod.Default;
        [SerializeField] private bool cleanOutputBeforeBuild;
        [SerializeField] private bool allowOverwriteExistingOutput;

        [Header("Packaging")]
        [SerializeField] private bool packageArtifacts;
        [SerializeField] private bool writeSha256Checksum = true;

        [Header("Delivery / Local")]
        [SerializeField] private bool deliverToLocalFolder;
        [SerializeField] private string localDeliveryDirectory = "Builds/Delivery";

        [Header("Delivery / SMTP")]
        [SerializeField] private bool deliverViaSmtp;
        [SerializeField] private string smtpHost;
        [SerializeField] private int smtpPort = 587;
        [SerializeField] private bool smtpUseSsl = true;
        [SerializeField] private string smtpUsername;
        [SerializeField] private string smtpPassword;
        [SerializeField] private string smtpFrom;
        [SerializeField] private string smtpTo;
        [SerializeField] private string smtpSubject;

        [Header("Delivery / S3")]
        [SerializeField] private bool deliverToS3;
        [SerializeField] private string s3Bucket;
        [SerializeField] private string s3Region = "us-east-1";
        [SerializeField] private string s3KeyPrefix = "buildflow";
        [SerializeField] private string s3AccessKeyId;
        [SerializeField] private string s3SecretAccessKey;
        [SerializeField] private string s3Endpoint;

        [Header("Delivery / rclone (Drive etc.)")]
        [SerializeField] private bool deliverViaRclone;
        [SerializeField] private string rclonePath = "rclone";
        [SerializeField] private string rcloneRemotePath;
        [SerializeField] private string rcloneExtraArgs;

        [Header("Steam Distribution")]
        [SerializeField] private bool prepareSteamStaging;
        [SerializeField] private bool uploadWithSteamCmd;
        [SerializeField] private string steamAppId;
        [FormerlySerializedAs("steamDepotId")]
        [SerializeField] private string steamDepotId;
        [SerializeField] private List<string> steamDepotIds = new List<string>();
        [SerializeField] private string steamBranch = "default";
        [SerializeField] private string steamContentRoot = "Builds/Steam";
        [SerializeField] private string steamCmdPath;
        [SerializeField] private string steamUsername;
        [SerializeField] private string steamBuildDescription;
        [SerializeField] private bool steamSetLiveOnBranch;
        [SerializeField] private bool pollSteamBuildStatus;
        [SerializeField] private string steamWebApiKey;

        [Header("Remote Mac Agent (iOS)")]
        [SerializeField] private bool useRemoteMacAgent;
        [SerializeField] private string remoteMacAgentUrl;
        [SerializeField] private string remoteMacAgentApiKey;
        [SerializeField] private bool waitForRemoteMacAgent = true;
        [SerializeField] private int remoteMacAgentTimeoutSeconds = 1800;

        [Header("Scenes")]
        [SerializeField] private bool useEditorBuildSettingsScenes = true;
        [SerializeField] private List<SceneAsset> scenes = new List<SceneAsset>();

        [Header("Unity Native Build Profile (Optional)")]
        [SerializeField] private UnityEditor.Build.Profile.BuildProfile nativeBuildProfile;

        [Header("Windows")]
        [SerializeField] private string windowsExecutableName = "Game";

        [FormerlySerializedAs("androidPackageName")]
        [Header("Android")]
        [SerializeField] private bool overrideAndroidBundleIdentifier;
        [SerializeField] private string androidBundleIdentifier = "com.company.product";
        [SerializeField] private int androidMinSdkOverride;
        [SerializeField] private int androidTargetSdkOverride;

        [Header("iOS")]
        [SerializeField] private bool overrideIosBundleIdentifier;
        [SerializeField] private string iosBundleIdentifier = "com.company.product";
        [SerializeField] private string iosTeamId;

        public string ProfileName
        {
            get => string.IsNullOrWhiteSpace(profileName) ? name : profileName;
            set => profileName = value;
        }

        public string ProfileId => profileId;
        public string Description => description;

        public BuildFlowTargetPlatform TargetPlatform
        {
            get => targetPlatform;
            set => targetPlatform = value;
        }

        public BuildFlowBuildConfiguration BuildConfiguration
        {
            get => buildConfiguration;
            set => buildConfiguration = value;
        }

        public string ApplicationVersion
        {
            get => applicationVersion;
            set => applicationVersion = value;
        }

        public string BuildNumber
        {
            get => buildNumber;
            set => buildNumber = value;
        }

        public string OutputDirectory
        {
            get => outputDirectory;
            set => outputDirectory = value;
        }

        public string ArtifactNamingFormat
        {
            get => artifactNamingFormat;
            set => artifactNamingFormat = value;
        }

        public bool DevelopmentBuild
        {
            get => developmentBuild;
            set => developmentBuild = value;
        }

        public bool ScriptDebugging
        {
            get => scriptDebugging;
            set => scriptDebugging = value;
        }

        public bool AutoconnectProfiler
        {
            get => autoconnectProfiler;
            set => autoconnectProfiler = value;
        }

        public BuildFlowCompressionMethod CompressionMethod
        {
            get => compressionMethod;
            set => compressionMethod = value;
        }

        public bool CleanOutputBeforeBuild
        {
            get => cleanOutputBeforeBuild;
            set => cleanOutputBeforeBuild = value;
        }

        public bool AllowOverwriteExistingOutput
        {
            get => allowOverwriteExistingOutput;
            set => allowOverwriteExistingOutput = value;
        }

        public bool PackageArtifacts
        {
            get => packageArtifacts;
            set => packageArtifacts = value;
        }

        public bool WriteSha256Checksum
        {
            get => writeSha256Checksum;
            set => writeSha256Checksum = value;
        }

        public bool DeliverToLocalFolder
        {
            get => deliverToLocalFolder;
            set => deliverToLocalFolder = value;
        }

        public string LocalDeliveryDirectory
        {
            get => localDeliveryDirectory;
            set => localDeliveryDirectory = value;
        }

        public bool DeliverViaSmtp
        {
            get => deliverViaSmtp;
            set => deliverViaSmtp = value;
        }

        public string SmtpHost
        {
            get => smtpHost;
            set => smtpHost = value;
        }

        public int SmtpPort
        {
            get => smtpPort;
            set => smtpPort = value;
        }

        public bool SmtpUseSsl
        {
            get => smtpUseSsl;
            set => smtpUseSsl = value;
        }

        public string SmtpUsername
        {
            get => smtpUsername;
            set => smtpUsername = value;
        }

        public string SmtpPassword
        {
            get => smtpPassword;
            set => smtpPassword = value;
        }

        public string SmtpFrom
        {
            get => smtpFrom;
            set => smtpFrom = value;
        }

        public string SmtpTo
        {
            get => smtpTo;
            set => smtpTo = value;
        }

        public string SmtpSubject
        {
            get => smtpSubject;
            set => smtpSubject = value;
        }

        public bool DeliverToS3
        {
            get => deliverToS3;
            set => deliverToS3 = value;
        }

        public string S3Bucket
        {
            get => s3Bucket;
            set => s3Bucket = value;
        }

        public string S3Region
        {
            get => s3Region;
            set => s3Region = value;
        }

        public string S3KeyPrefix
        {
            get => s3KeyPrefix;
            set => s3KeyPrefix = value;
        }

        public string S3AccessKeyId
        {
            get => s3AccessKeyId;
            set => s3AccessKeyId = value;
        }

        public string S3SecretAccessKey
        {
            get => s3SecretAccessKey;
            set => s3SecretAccessKey = value;
        }

        public string S3Endpoint
        {
            get => s3Endpoint;
            set => s3Endpoint = value;
        }

        public bool DeliverViaRclone
        {
            get => deliverViaRclone;
            set => deliverViaRclone = value;
        }

        public string RclonePath
        {
            get => rclonePath;
            set => rclonePath = value;
        }

        public string RcloneRemotePath
        {
            get => rcloneRemotePath;
            set => rcloneRemotePath = value;
        }

        public string RcloneExtraArgs
        {
            get => rcloneExtraArgs;
            set => rcloneExtraArgs = value;
        }

        public bool PrepareSteamStaging
        {
            get => prepareSteamStaging;
            set => prepareSteamStaging = value;
        }

        public bool UploadWithSteamCmd
        {
            get => uploadWithSteamCmd;
            set => uploadWithSteamCmd = value;
        }

        public string SteamAppId
        {
            get => steamAppId;
            set => steamAppId = value;
        }

        public string SteamDepotId
        {
            get => steamDepotId;
            set => steamDepotId = value;
        }

        public IReadOnlyList<string> SteamDepotIds => steamDepotIds;

        public string SteamBranch
        {
            get => steamBranch;
            set => steamBranch = value;
        }

        public string SteamContentRoot
        {
            get => steamContentRoot;
            set => steamContentRoot = value;
        }

        public string SteamCmdPath
        {
            get => steamCmdPath;
            set => steamCmdPath = value;
        }

        public string SteamUsername
        {
            get => steamUsername;
            set => steamUsername = value;
        }

        public string SteamBuildDescription
        {
            get => steamBuildDescription;
            set => steamBuildDescription = value;
        }

        public bool SteamSetLiveOnBranch
        {
            get => steamSetLiveOnBranch;
            set => steamSetLiveOnBranch = value;
        }

        public bool PollSteamBuildStatus
        {
            get => pollSteamBuildStatus;
            set => pollSteamBuildStatus = value;
        }

        public string SteamWebApiKey
        {
            get => steamWebApiKey;
            set => steamWebApiKey = value;
        }

        public bool UseRemoteMacAgent
        {
            get => useRemoteMacAgent;
            set => useRemoteMacAgent = value;
        }

        public string RemoteMacAgentUrl
        {
            get => remoteMacAgentUrl;
            set => remoteMacAgentUrl = value;
        }

        public string RemoteMacAgentApiKey
        {
            get => remoteMacAgentApiKey;
            set => remoteMacAgentApiKey = value;
        }

        public bool WaitForRemoteMacAgent
        {
            get => waitForRemoteMacAgent;
            set => waitForRemoteMacAgent = value;
        }

        public int RemoteMacAgentTimeoutSeconds
        {
            get => remoteMacAgentTimeoutSeconds;
            set => remoteMacAgentTimeoutSeconds = value;
        }

        public bool UseEditorBuildSettingsScenes
        {
            get => useEditorBuildSettingsScenes;
            set => useEditorBuildSettingsScenes = value;
        }

        public IReadOnlyList<SceneAsset> Scenes => scenes;

        public UnityEditor.Build.Profile.BuildProfile NativeBuildProfile
        {
            get => nativeBuildProfile;
            set => nativeBuildProfile = value;
        }

        public string WindowsExecutableName
        {
            get => windowsExecutableName;
            set => windowsExecutableName = value;
        }

        public bool OverrideAndroidBundleIdentifier
        {
            get => overrideAndroidBundleIdentifier;
            set => overrideAndroidBundleIdentifier = value;
        }

        public string AndroidBundleIdentifier
        {
            get => androidBundleIdentifier;
            set => androidBundleIdentifier = value;
        }

        public int AndroidMinSdkOverride
        {
            get => androidMinSdkOverride;
            set => androidMinSdkOverride = value;
        }

        public int AndroidTargetSdkOverride
        {
            get => androidTargetSdkOverride;
            set => androidTargetSdkOverride = value;
        }

        public bool OverrideIosBundleIdentifier
        {
            get => overrideIosBundleIdentifier;
            set => overrideIosBundleIdentifier = value;
        }

        public string IosBundleIdentifier
        {
            get => iosBundleIdentifier;
            set => iosBundleIdentifier = value;
        }

        public string IosTeamId
        {
            get => iosTeamId;
            set => iosTeamId = value;
        }

        public IReadOnlyList<string> GetSteamDepotIds()
        {
            MigrateLegacySteamDepotId();
            return steamDepotIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .Distinct()
                .ToList();
        }

        private void OnEnable()
        {
            EnsureProfileId();
            SyncConfigurationFlags();
            MigrateLegacySteamDepotId();
        }

        private void OnValidate()
        {
            EnsureProfileId();
            SyncConfigurationFlags();
            MigrateLegacySteamDepotId();
        }

        public void EnsureProfileId()
        {
            if (string.IsNullOrWhiteSpace(profileId))
                profileId = Guid.NewGuid().ToString("N");
        }

        public void RegenerateProfileId()
        {
            profileId = Guid.NewGuid().ToString("N");
        }

        public void SetScenes(IEnumerable<SceneAsset> newScenes)
        {
            scenes = newScenes != null ? new List<SceneAsset>(newScenes) : new List<SceneAsset>();
        }

        public void SetSteamDepotIds(IEnumerable<string> depotIds)
        {
            steamDepotIds = depotIds != null
                ? depotIds.Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id.Trim()).Distinct().ToList()
                : new List<string>();
            steamDepotId = steamDepotIds.Count > 0 ? steamDepotIds[0] : string.Empty;
        }

        public void DuplicateFrom(BuildFlowProfile source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            profileName = source.profileName + " Copy";
            description = source.description;
            targetPlatform = source.targetPlatform;
            buildConfiguration = source.buildConfiguration;
            applicationVersion = source.applicationVersion;
            buildNumber = source.buildNumber;
            outputDirectory = source.outputDirectory;
            artifactNamingFormat = source.artifactNamingFormat;
            developmentBuild = source.developmentBuild;
            scriptDebugging = source.scriptDebugging;
            autoconnectProfiler = source.autoconnectProfiler;
            compressionMethod = source.compressionMethod;
            cleanOutputBeforeBuild = source.cleanOutputBeforeBuild;
            allowOverwriteExistingOutput = source.allowOverwriteExistingOutput;
            packageArtifacts = source.packageArtifacts;
            writeSha256Checksum = source.writeSha256Checksum;
            deliverToLocalFolder = source.deliverToLocalFolder;
            localDeliveryDirectory = source.localDeliveryDirectory;
            deliverViaSmtp = source.deliverViaSmtp;
            smtpHost = source.smtpHost;
            smtpPort = source.smtpPort;
            smtpUseSsl = source.smtpUseSsl;
            smtpUsername = source.smtpUsername;
            smtpPassword = source.smtpPassword;
            smtpFrom = source.smtpFrom;
            smtpTo = source.smtpTo;
            smtpSubject = source.smtpSubject;
            deliverToS3 = source.deliverToS3;
            s3Bucket = source.s3Bucket;
            s3Region = source.s3Region;
            s3KeyPrefix = source.s3KeyPrefix;
            s3AccessKeyId = source.s3AccessKeyId;
            s3SecretAccessKey = source.s3SecretAccessKey;
            s3Endpoint = source.s3Endpoint;
            deliverViaRclone = source.deliverViaRclone;
            rclonePath = source.rclonePath;
            rcloneRemotePath = source.rcloneRemotePath;
            rcloneExtraArgs = source.rcloneExtraArgs;
            prepareSteamStaging = source.prepareSteamStaging;
            uploadWithSteamCmd = source.uploadWithSteamCmd;
            steamAppId = source.steamAppId;
            steamDepotId = source.steamDepotId;
            steamDepotIds = source.steamDepotIds != null ? new List<string>(source.steamDepotIds) : new List<string>();
            steamBranch = source.steamBranch;
            steamContentRoot = source.steamContentRoot;
            steamCmdPath = source.steamCmdPath;
            steamUsername = source.steamUsername;
            steamBuildDescription = source.steamBuildDescription;
            steamSetLiveOnBranch = source.steamSetLiveOnBranch;
            pollSteamBuildStatus = source.pollSteamBuildStatus;
            steamWebApiKey = source.steamWebApiKey;
            useRemoteMacAgent = source.useRemoteMacAgent;
            remoteMacAgentUrl = source.remoteMacAgentUrl;
            remoteMacAgentApiKey = source.remoteMacAgentApiKey;
            waitForRemoteMacAgent = source.waitForRemoteMacAgent;
            remoteMacAgentTimeoutSeconds = source.remoteMacAgentTimeoutSeconds;
            useEditorBuildSettingsScenes = source.useEditorBuildSettingsScenes;
            scenes = source.scenes != null ? new List<SceneAsset>(source.scenes) : new List<SceneAsset>();
            nativeBuildProfile = source.nativeBuildProfile;
            windowsExecutableName = source.windowsExecutableName;
            overrideAndroidBundleIdentifier = source.overrideAndroidBundleIdentifier;
            androidBundleIdentifier = source.androidBundleIdentifier;
            androidMinSdkOverride = source.androidMinSdkOverride;
            androidTargetSdkOverride = source.androidTargetSdkOverride;
            overrideIosBundleIdentifier = source.overrideIosBundleIdentifier;
            iosBundleIdentifier = source.iosBundleIdentifier;
            iosTeamId = source.iosTeamId;
            RegenerateProfileId();
        }

        private void MigrateLegacySteamDepotId()
        {
            if (steamDepotIds == null)
                steamDepotIds = new List<string>();

            if (steamDepotIds.Count == 0 && !string.IsNullOrWhiteSpace(steamDepotId))
                steamDepotIds.Add(steamDepotId.Trim());

            if (steamDepotIds.Count > 0)
                steamDepotId = steamDepotIds[0];
        }

        private void SyncConfigurationFlags()
        {
            if (buildConfiguration == BuildFlowBuildConfiguration.Development)
            {
                developmentBuild = true;
            }
            else
            {
                developmentBuild = false;
                scriptDebugging = false;
                autoconnectProfiler = false;
            }
        }
    }
}
