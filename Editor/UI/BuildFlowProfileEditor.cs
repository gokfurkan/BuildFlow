using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace FurkanGok.BuildFlow.UI
{
    [CustomEditor(typeof(BuildFlowProfile))]
    public sealed class BuildFlowProfileEditor : Editor
    {
        private SerializedProperty _profileName;
        private SerializedProperty _description;
        private SerializedProperty _targetPlatform;
        private SerializedProperty _buildConfiguration;
        private SerializedProperty _applicationVersion;
        private SerializedProperty _buildNumber;
        private SerializedProperty _outputDirectory;
        private SerializedProperty _artifactNamingFormat;

        private SerializedProperty _developmentBuild;
        private SerializedProperty _scriptDebugging;
        private SerializedProperty _autoconnectProfiler;
        private SerializedProperty _compressionMethod;
        private SerializedProperty _cleanOutputBeforeBuild;
        private SerializedProperty _allowOverwriteExistingOutput;

        private SerializedProperty _packageArtifacts;
        private SerializedProperty _writeSha256Checksum;

        private SerializedProperty _deliverToLocalFolder;
        private SerializedProperty _localDeliveryDirectory;

        private SerializedProperty _deliverViaSmtp;
        private SerializedProperty _smtpHost;
        private SerializedProperty _smtpPort;
        private SerializedProperty _smtpUseSsl;
        private SerializedProperty _smtpUsername;
        private SerializedProperty _smtpPassword;
        private SerializedProperty _smtpFrom;
        private SerializedProperty _smtpTo;
        private SerializedProperty _smtpSubject;

        private SerializedProperty _deliverToS3;
        private SerializedProperty _s3Bucket;
        private SerializedProperty _s3Region;
        private SerializedProperty _s3KeyPrefix;
        private SerializedProperty _s3AccessKeyId;
        private SerializedProperty _s3SecretAccessKey;
        private SerializedProperty _s3Endpoint;

        private SerializedProperty _deliverViaRclone;
        private SerializedProperty _rclonePath;
        private SerializedProperty _rcloneRemotePath;
        private SerializedProperty _rcloneExtraArgs;

        private SerializedProperty _prepareSteamStaging;
        private SerializedProperty _uploadWithSteamCmd;
        private SerializedProperty _steamAppId;
        private SerializedProperty _steamDepotIds;
        private SerializedProperty _steamBranch;
        private SerializedProperty _steamContentRoot;
        private SerializedProperty _steamCmdPath;
        private SerializedProperty _steamUsername;
        private SerializedProperty _steamBuildDescription;
        private SerializedProperty _steamSetLiveOnBranch;
        private SerializedProperty _pollSteamBuildStatus;
        private SerializedProperty _steamWebApiKey;

        private SerializedProperty _useRemoteMacAgent;
        private SerializedProperty _remoteMacAgentUrl;
        private SerializedProperty _remoteMacAgentApiKey;
        private SerializedProperty _waitForRemoteMacAgent;
        private SerializedProperty _remoteMacAgentTimeoutSeconds;

        private SerializedProperty _useEditorBuildSettingsScenes;
        private SerializedProperty _scenes;
        private SerializedProperty _nativeBuildProfile;

        private SerializedProperty _windowsExecutableName;

        private SerializedProperty _overrideAndroidBundleIdentifier;
        private SerializedProperty _androidBundleIdentifier;
        private SerializedProperty _androidMinSdkOverride;
        private SerializedProperty _androidTargetSdkOverride;

        private SerializedProperty _overrideIosBundleIdentifier;
        private SerializedProperty _iosBundleIdentifier;
        private SerializedProperty _iosTeamId;

        private ReorderableList _steamDepotList;

        private void OnEnable()
        {
            _profileName = serializedObject.FindProperty("profileName");
            _description = serializedObject.FindProperty("description");
            _targetPlatform = serializedObject.FindProperty("targetPlatform");
            _buildConfiguration = serializedObject.FindProperty("buildConfiguration");
            _applicationVersion = serializedObject.FindProperty("applicationVersion");
            _buildNumber = serializedObject.FindProperty("buildNumber");
            _outputDirectory = serializedObject.FindProperty("outputDirectory");
            _artifactNamingFormat = serializedObject.FindProperty("artifactNamingFormat");

            _developmentBuild = serializedObject.FindProperty("developmentBuild");
            _scriptDebugging = serializedObject.FindProperty("scriptDebugging");
            _autoconnectProfiler = serializedObject.FindProperty("autoconnectProfiler");
            _compressionMethod = serializedObject.FindProperty("compressionMethod");
            _cleanOutputBeforeBuild = serializedObject.FindProperty("cleanOutputBeforeBuild");
            _allowOverwriteExistingOutput = serializedObject.FindProperty("allowOverwriteExistingOutput");

            _packageArtifacts = serializedObject.FindProperty("packageArtifacts");
            _writeSha256Checksum = serializedObject.FindProperty("writeSha256Checksum");

            _deliverToLocalFolder = serializedObject.FindProperty("deliverToLocalFolder");
            _localDeliveryDirectory = serializedObject.FindProperty("localDeliveryDirectory");

            _deliverViaSmtp = serializedObject.FindProperty("deliverViaSmtp");
            _smtpHost = serializedObject.FindProperty("smtpHost");
            _smtpPort = serializedObject.FindProperty("smtpPort");
            _smtpUseSsl = serializedObject.FindProperty("smtpUseSsl");
            _smtpUsername = serializedObject.FindProperty("smtpUsername");
            _smtpPassword = serializedObject.FindProperty("smtpPassword");
            _smtpFrom = serializedObject.FindProperty("smtpFrom");
            _smtpTo = serializedObject.FindProperty("smtpTo");
            _smtpSubject = serializedObject.FindProperty("smtpSubject");

            _deliverToS3 = serializedObject.FindProperty("deliverToS3");
            _s3Bucket = serializedObject.FindProperty("s3Bucket");
            _s3Region = serializedObject.FindProperty("s3Region");
            _s3KeyPrefix = serializedObject.FindProperty("s3KeyPrefix");
            _s3AccessKeyId = serializedObject.FindProperty("s3AccessKeyId");
            _s3SecretAccessKey = serializedObject.FindProperty("s3SecretAccessKey");
            _s3Endpoint = serializedObject.FindProperty("s3Endpoint");

            _deliverViaRclone = serializedObject.FindProperty("deliverViaRclone");
            _rclonePath = serializedObject.FindProperty("rclonePath");
            _rcloneRemotePath = serializedObject.FindProperty("rcloneRemotePath");
            _rcloneExtraArgs = serializedObject.FindProperty("rcloneExtraArgs");

            _prepareSteamStaging = serializedObject.FindProperty("prepareSteamStaging");
            _uploadWithSteamCmd = serializedObject.FindProperty("uploadWithSteamCmd");
            _steamAppId = serializedObject.FindProperty("steamAppId");
            _steamDepotIds = serializedObject.FindProperty("steamDepotIds");
            _steamBranch = serializedObject.FindProperty("steamBranch");
            _steamContentRoot = serializedObject.FindProperty("steamContentRoot");
            _steamCmdPath = serializedObject.FindProperty("steamCmdPath");
            _steamUsername = serializedObject.FindProperty("steamUsername");
            _steamBuildDescription = serializedObject.FindProperty("steamBuildDescription");
            _steamSetLiveOnBranch = serializedObject.FindProperty("steamSetLiveOnBranch");
            _pollSteamBuildStatus = serializedObject.FindProperty("pollSteamBuildStatus");
            _steamWebApiKey = serializedObject.FindProperty("steamWebApiKey");

            _useRemoteMacAgent = serializedObject.FindProperty("useRemoteMacAgent");
            _remoteMacAgentUrl = serializedObject.FindProperty("remoteMacAgentUrl");
            _remoteMacAgentApiKey = serializedObject.FindProperty("remoteMacAgentApiKey");
            _waitForRemoteMacAgent = serializedObject.FindProperty("waitForRemoteMacAgent");
            _remoteMacAgentTimeoutSeconds = serializedObject.FindProperty("remoteMacAgentTimeoutSeconds");

            _useEditorBuildSettingsScenes = serializedObject.FindProperty("useEditorBuildSettingsScenes");
            _scenes = serializedObject.FindProperty("scenes");
            _nativeBuildProfile = serializedObject.FindProperty("nativeBuildProfile");

            _windowsExecutableName = serializedObject.FindProperty("windowsExecutableName");

            _overrideAndroidBundleIdentifier = serializedObject.FindProperty("overrideAndroidBundleIdentifier");
            _androidBundleIdentifier = serializedObject.FindProperty("androidBundleIdentifier");
            _androidMinSdkOverride = serializedObject.FindProperty("androidMinSdkOverride");
            _androidTargetSdkOverride = serializedObject.FindProperty("androidTargetSdkOverride");

            _overrideIosBundleIdentifier = serializedObject.FindProperty("overrideIosBundleIdentifier");
            _iosBundleIdentifier = serializedObject.FindProperty("iosBundleIdentifier");
            _iosTeamId = serializedObject.FindProperty("iosTeamId");

            _steamDepotList = new ReorderableList(serializedObject, _steamDepotIds, true, true, true, true)
            {
                drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Steam Depot IDs"),
                drawElementCallback = (rect, index, active, focused) =>
                {
                    var element = _steamDepotIds.GetArrayElementAtIndex(index);
                    rect.height = EditorGUIUtility.singleLineHeight;
                    rect.y += 2f;
                    EditorGUI.PropertyField(rect, element, GUIContent.none);
                }
            };
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var platform = (BuildFlowTargetPlatform)_targetPlatform.intValue;
            var isWindows = platform == BuildFlowTargetPlatform.WindowsStandaloneX64;
            var isAndroid = platform == BuildFlowTargetPlatform.AndroidApk ||
                            platform == BuildFlowTargetPlatform.AndroidAab;
            var isIos = platform == BuildFlowTargetPlatform.IosXcodeProject;

            EditorGUILayout.LabelField("Identity", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_profileName);
            EditorGUILayout.PropertyField(_description);
            EditorGUILayout.PropertyField(_targetPlatform);
            EditorGUILayout.PropertyField(_buildConfiguration);
            EditorGUILayout.PropertyField(_applicationVersion);
            EditorGUILayout.PropertyField(_buildNumber);
            EditorGUILayout.PropertyField(_outputDirectory);
            EditorGUILayout.PropertyField(_artifactNamingFormat);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Build Options", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_developmentBuild);
            using (new EditorGUI.DisabledScope(!_developmentBuild.boolValue))
            {
                EditorGUILayout.PropertyField(_scriptDebugging);
                EditorGUILayout.PropertyField(_autoconnectProfiler);
            }

            EditorGUILayout.PropertyField(_compressionMethod);
            EditorGUILayout.PropertyField(_cleanOutputBeforeBuild);
            EditorGUILayout.PropertyField(_allowOverwriteExistingOutput);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Packaging", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_packageArtifacts);
            using (new EditorGUI.DisabledScope(!_packageArtifacts.boolValue))
                EditorGUILayout.PropertyField(_writeSha256Checksum);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Delivery / Local", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_deliverToLocalFolder);
            using (new EditorGUI.DisabledScope(!_deliverToLocalFolder.boolValue))
                EditorGUILayout.PropertyField(_localDeliveryDirectory);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Delivery / SMTP", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_deliverViaSmtp);
            using (new EditorGUI.DisabledScope(!_deliverViaSmtp.boolValue))
            {
                EditorGUILayout.PropertyField(_smtpHost);
                EditorGUILayout.PropertyField(_smtpPort);
                EditorGUILayout.PropertyField(_smtpUseSsl);
                EditorGUILayout.PropertyField(_smtpUsername);
                DrawPasswordField(_smtpPassword, "SMTP Password", "Prefer env BUILDFLOW_SMTP_PASSWORD.");
                EditorGUILayout.PropertyField(_smtpFrom);
                EditorGUILayout.PropertyField(_smtpTo);
                EditorGUILayout.PropertyField(_smtpSubject);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Delivery / S3", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_deliverToS3);
            using (new EditorGUI.DisabledScope(!_deliverToS3.boolValue))
            {
                EditorGUILayout.PropertyField(_s3Bucket);
                EditorGUILayout.PropertyField(_s3Region);
                EditorGUILayout.PropertyField(_s3KeyPrefix);
                EditorGUILayout.PropertyField(_s3AccessKeyId);
                DrawPasswordField(_s3SecretAccessKey, "S3 Secret Access Key", "Prefer env BUILDFLOW_S3_SECRET_ACCESS_KEY.");
                EditorGUILayout.PropertyField(_s3Endpoint);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Delivery / rclone", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_deliverViaRclone);
            using (new EditorGUI.DisabledScope(!_deliverViaRclone.boolValue))
            {
                EditorGUILayout.PropertyField(_rclonePath);
                EditorGUILayout.PropertyField(_rcloneRemotePath);
                EditorGUILayout.PropertyField(_rcloneExtraArgs);
            }

            if (isWindows || _prepareSteamStaging.boolValue)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Steam Distribution", EditorStyles.boldLabel);
                if (!isWindows)
                    EditorGUILayout.HelpBox("Steam staging is only valid for Windows Standalone profiles.", MessageType.Warning);

                EditorGUILayout.PropertyField(_prepareSteamStaging);
                using (new EditorGUI.DisabledScope(!_prepareSteamStaging.boolValue))
                {
                    EditorGUILayout.PropertyField(_uploadWithSteamCmd);
                    EditorGUILayout.PropertyField(_steamAppId);
                    _steamDepotList.DoLayoutList();
                    EditorGUILayout.PropertyField(_steamBranch);
                    EditorGUILayout.PropertyField(_steamContentRoot);
                    EditorGUILayout.PropertyField(_steamCmdPath);
                    EditorGUILayout.PropertyField(_steamUsername);
                    EditorGUILayout.PropertyField(_steamBuildDescription);
                    EditorGUILayout.PropertyField(_steamSetLiveOnBranch);
                    EditorGUILayout.PropertyField(_pollSteamBuildStatus);
                    DrawPasswordField(_steamWebApiKey, "Steam Web API Key", "Prefer env BUILDFLOW_STEAM_WEB_API_KEY.");
                }
            }

            if (isIos || _useRemoteMacAgent.boolValue)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Remote Mac Agent (iOS)", EditorStyles.boldLabel);
                if (!isIos)
                    EditorGUILayout.HelpBox("Remote Mac agent is intended for iOS Xcode project profiles.", MessageType.Warning);

                EditorGUILayout.PropertyField(_useRemoteMacAgent);
                using (new EditorGUI.DisabledScope(!_useRemoteMacAgent.boolValue))
                {
                    EditorGUILayout.PropertyField(_remoteMacAgentUrl);
                    DrawPasswordField(_remoteMacAgentApiKey, "Remote Mac Agent API Key", null);
                    EditorGUILayout.PropertyField(_waitForRemoteMacAgent);
                    EditorGUILayout.PropertyField(_remoteMacAgentTimeoutSeconds);
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Scenes", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_useEditorBuildSettingsScenes);
            using (new EditorGUI.DisabledScope(_useEditorBuildSettingsScenes.boolValue))
                EditorGUILayout.PropertyField(_scenes, true);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Unity Native Build Profile (Optional)", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_nativeBuildProfile);

            if (isWindows)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Windows", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(_windowsExecutableName);
            }

            if (isAndroid)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Android", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(_overrideAndroidBundleIdentifier);
                using (new EditorGUI.DisabledScope(!_overrideAndroidBundleIdentifier.boolValue))
                    EditorGUILayout.PropertyField(_androidBundleIdentifier);
                EditorGUILayout.PropertyField(_androidMinSdkOverride);
                EditorGUILayout.PropertyField(_androidTargetSdkOverride);
            }

            if (isIos)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("iOS", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(_overrideIosBundleIdentifier);
                using (new EditorGUI.DisabledScope(!_overrideIosBundleIdentifier.boolValue))
                    EditorGUILayout.PropertyField(_iosBundleIdentifier);
                EditorGUILayout.PropertyField(_iosTeamId);
            }

            serializedObject.ApplyModifiedProperties();
        }

        private static void DrawPasswordField(SerializedProperty property, string label, string help)
        {
            if (property == null)
                return;

            var value = property.stringValue ?? string.Empty;
            EditorGUI.BeginChangeCheck();
            var next = EditorGUILayout.PasswordField(label, value);
            if (EditorGUI.EndChangeCheck())
                property.stringValue = next;

            if (!string.IsNullOrEmpty(help))
                EditorGUILayout.HelpBox(help, MessageType.None);
        }
    }
}
