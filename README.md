# BuildFlow

A professional Unity Editor toolkit for build automation and release management across **Android**, **iOS**, and **Windows**, with **SteamPipe** staging, cloud delivery, batch builds, and CI-friendly reporting.

Package ID: `com.furkangok.buildflow`  
Version: `0.3.0`  
Unity: `6000.3`  
Type: **Editor-only**  
Repository: https://github.com/furkangokdev/BuildFlow

---

## Supported platforms

| Target | Unity output |
| --- | --- |
| Windows Standalone x64 | `.exe` + Data |
| Android APK | `.apk` |
| Android AAB | `.aab` |
| iOS | Xcode project export |

**Steam** is a distribution destination for successful Windows builds, not a Unity BuildTarget.

---

## Main features (v0.3.0)

- Profiles + platform-aware custom inspector
- Structured validation
- Single and **batch** multi-profile builds
- Cancelable progress between stages
- ZIP + SHA-256 packaging
- Delivery: local folder, SMTP, S3, rclone
- SteamPipe multi-depot staging / optional SteamCMD / Web API poll
- Remote Mac agent hook for iOS
- History with filters, retention, rebuild
- Unity BuildReport step/size summary in history
- GitHub Job Summary + GameCI sample workflow
- Batchmode CLI

---

## Installation

```json
"com.furkangok.buildflow": "https://github.com/furkangokdev/BuildFlow.git"
```

Local development:

```json
"com.furkangok.buildflow": "file:../../BuildFlow"
```

---

## Quick start

1. Unity `6000.3+`
2. Install via UPM
3. **Tools > BuildFlow > Build Manager**
4. Create a profile → Validate → Start Build
5. Use **Batch** to run multiple profiles sequentially
6. Inspect **History** (filters / rebuild / BuildReport steps)

---

## CI / batchmode

Single profile:

```text
Unity -batchmode -quit -projectPath <path> ^
  -executeMethod FurkanGok.BuildFlow.Cli.BuildFlowCli.Build ^
  -buildFlowProfile "Windows Release"
```

Batch:

```text
Unity -batchmode -quit -projectPath <path> ^
  -executeMethod FurkanGok.BuildFlow.Cli.BuildFlowCli.BuildBatch ^
  -buildFlowProfiles "Windows Release,Android APK" ^
  -buildFlowStopOnFailure
```

GameCI sample: `.github/workflows/buildflow-gameci-sample.yml`  
When `GITHUB_STEP_SUMMARY` is set, BuildFlow appends a Markdown job summary automatically.

| Argument | Purpose |
| --- | --- |
| `-buildFlowProfile` | Single profile name |
| `-buildFlowProfilePath` | Single profile asset path |
| `-buildFlowProfiles` | Comma-separated batch names (omit = all) |
| `-buildFlowStopOnFailure` | Stop batch early |
| `-buildFlowSteamUpload` | Allow SteamCMD upload without dialog |

Exit codes: `0` success, `1` failure, `2` usage error.

---

## Secrets

Prefer environment variables over profile assets:

- `BUILDFLOW_SMTP_PASSWORD`
- `BUILDFLOW_S3_SECRET_ACCESS_KEY`
- `BUILDFLOW_STEAM_WEB_API_KEY`

See [SECURITY.md](SECURITY.md).

---

## Architecture

```text
BuildFlowProfile(s)
        │
        ▼
 BuildValidator
        │
        ▼
BuildExecutionService / BatchBuildService
   ├─ Platform configurators
   ├─ BuildPipeline + BuildReport summary
   ├─ Packaging / Delivery / Steam / Remote Mac
   └─ History + GitHub Job Summary
```

---

## Screenshots

| View | Preview |
| --- | --- |
| Dashboard | ![Dashboard](Documentation~/Screenshots/dashboard.png) |
| Profiles | ![Profiles](Documentation~/Screenshots/profiles.png) |
| Build | ![Build](Documentation~/Screenshots/build.png) |
| Batch | ![Batch](Documentation~/Screenshots/batch.png) |
| History | ![History](Documentation~/Screenshots/history.png) |

---

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

---


## Known limitations

- Unity `BuildPlayer` cannot be cancelled mid-compile
- iOS IPA requires macOS/Xcode or a remote Mac agent
- Per-depot unique content roots not mapped in UI yet

---

## License

MIT — see [LICENSE](LICENSE).
