# Contributing to BuildFlow

Thanks for helping improve BuildFlow.

## Development setup

1. Clone this repository next to a Unity `6000.3+` project.
2. Add a local UPM reference in the host project `Packages/manifest.json`:

```json
"com.furkangok.buildflow": "file:../../BuildFlow"
```

3. Open **Tools > BuildFlow > Build Manager**.
4. Run Editor tests under `Tests/Editor` from the Unity Test Runner.

## Guidelines

- Keep the package **Editor-only** (no runtime player dependencies).
- Prefer env vars for secrets (`BUILDFLOW_SMTP_PASSWORD`, `BUILDFLOW_S3_SECRET_ACCESS_KEY`, `BUILDFLOW_STEAM_WEB_API_KEY`). Never commit credentials.
- Match existing namespaces, validation-rule style, and JSON history shape.
- Update `CHANGELOG.md` and bump both `package.json` and `BuildFlowConstants.PackageVersion` together.
- Add or extend Editor tests for new validation/packaging/distribution behavior when practical.

## Pull requests

- Keep PRs focused and describe the why.
- Include a short test plan (Validate / Build / CLI / History).
- Do not commit `.idea/`, `Library/`, or host-project build outputs.

## License

By contributing you agree that your contributions are licensed under the MIT License.
