# BuildFlow Documentation

## Package

- ID: `com.furkangok.buildflow`
- Version: `0.3.0`
- Unity: `6000.3`
- Repository: https://github.com/furkangokdev/BuildFlow

## Modules

| Folder | Responsibility |
| --- | --- |
| `Editor/Profiles` | Profiles + scene resolution |
| `Editor/Validation` | Pre-build rules |
| `Editor/Build` | Execution, batch, BuildReport summary |
| `Editor/History` | JSON history + GitHub Job Summary |
| `Editor/UI` | Build Manager + custom inspector |
| `Editor/Packaging` | ZIP + SHA-256 |
| `Editor/Delivery` | Local / SMTP / S3 / rclone |
| `Editor/Distribution` | SteamPipe |
| `Editor/Build` | Execution, batch, BuildReport summary, remote Mac agent |
| `Editor/Cli` | Batchmode entry points |

## CI samples

- `.github/workflows/buildflow-gameci-sample.yml`
- `.github/workflows/buildflow-ci-sample.yml`
