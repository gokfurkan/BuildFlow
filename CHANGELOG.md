# Changelog

All notable changes to BuildFlow are documented in this file.

## [0.3.0] - 2026-11-28

### Added

- Batch Build page + `BatchBuildService` for sequential multi-profile builds
- CLI `BuildFlowCli.BuildBatch` with `-buildFlowProfiles` and `-buildFlowStopOnFailure`
- Unity `BuildReport` step/size/time capture into history JSON
- GitHub Actions Job Summary writer (`GITHUB_STEP_SUMMARY`)
- GameCI sample workflow (`.github/workflows/buildflow-gameci-sample.yml`)
- `CONTRIBUTING.md`, `SECURITY.md`, issue templates
- README screenshots (Dashboard, Profiles, Build, Batch, History)

### Changed

- Package version `0.3.0`
- Repository URLs point to `https://github.com/furkangokdev/BuildFlow`
- `.idea/` ignored for public-ready repo hygiene

## [0.2.0] - 2026-11-28

### Added

- Cancelable progress across pre/post-build stages (Unity `BuildPlayer` remains non-cancelable mid-compile)
- Cloud delivery providers: SMTP, Amazon S3 (SigV4), rclone (Google Drive / cloud remotes)
- Steam multi-depot VDF generation + optional partner Web API status polling
- Remote Mac agent client for iOS Xcode → IPA handoff (`Samples~/RemoteMacAgent`)
- Deeper Android/iOS validation (min/target SDK, Gradle templates, Team ID, remote agent URL)
- History filters, clear/trim retention, and Rebuild-from-history
- Custom `BuildFlowProfile` inspector with platform-conditional sections
- Sample CI workflow (`.github/workflows/buildflow-ci-sample.yml`) and Samples~

### Changed

- Package version bumped to `0.2.0`
- Post-build pipeline runs local + cloud delivery providers in sequence

## [0.1.2] - 2026-11-28

### Fixed

- Resolved `CompressionLevel` ambiguity between `System.IO.Compression` and `UnityEngine` in ZIP packaging

### Added

- Local folder delivery provider (`Deliver To Local Folder`)
- SteamPipe distribution provider: content staging + app/depot VDF generation
- Optional SteamCMD upload with Editor confirmation or `-buildFlowSteamUpload` in CI
- Steam / delivery validation rules (AppID, Depot ID, content root, SetLive warning)
- Build result fields for delivery and Steam distribution outcomes

### Notes

- Steam passwords are never stored or logged
- SetLive remains opt-in and warns during validation

## [0.1.1] - 2026-11-28

### Fixed

- Restore `PlayerSettings.bundleVersion` after Windows builds (no longer permanently overwrites project settings)
- Mark builds as Failed when expected EXE / APK / AAB / Xcode output is missing
- Android release signing and SDK/NDK warnings now report as failed checks (`passed: false`) so UI badges and warning counts are accurate
- Output overwrite conflict now increments the warning count
- Explicit `CompressionMethod.None` handling in build options
- Null-safe `Execute(null)` returns ValidationBlocked instead of throwing
- `FindAllProfiles` filters missing / broken assets

### Added

- Batchmode / CI CLI entry points: `FurkanGok.BuildFlow.Cli.BuildFlowCli.Build` and `.Validate`
  - `-buildFlowProfile "Name"` or `-buildFlowProfilePath "Assets/.../Profile.asset"`
  - Headless overwrite (`confirmOverwrite: false`) and process exit codes
- ZIP + SHA-256 artifact packager with BuildInfo.json sidecar (profile: Package Artifacts)
- Android ARM64 architecture validation rule
- Windows scripting backend (Mono vs IL2CPP) validation rule
- Build result packaging fields in JSON history reports

### Changed

- `package.json` no longer presents Steam as a shipped feature
- Prefer explicit `BuildTargetGroup` mapping over obsolete `GetBuildTargetGroup`
- Build page shows native Unity Build Profile override notice and packaging status

## [0.1.0] - 2026-11-25

### Added

- Editor-only UPM package foundation (`com.furkangok.buildflow`)
- `BuildFlowProfile` ScriptableObject with Windows, Android APK/AAB, and iOS Xcode targets
- Optional Unity 6 native `BuildProfile` reference with platform mismatch validation
- Validation system with structured rule results (Error / Warning / Information)
- Build execution service using `BuildPipeline.BuildPlayer` and BuildReport summary results
- Windows Standalone x64, Android APK/AAB, and iOS Xcode project export support
- JSON build reports and history stored under `Library/BuildFlow/History/`
- Build Manager EditorWindow (Dashboard, Profiles, Build, History)
- Extension-point interfaces for packaging, delivery, and distribution
- Steam distribution roadmap documentation (no upload implementation)
- Editor automated tests for profiles, validation, naming, and history serialization

### Notes

- Steam is modeled as a Windows distribution destination, not a Unity BuildTarget
- iOS success means Xcode project export only; IPA compilation requires macOS and Xcode
