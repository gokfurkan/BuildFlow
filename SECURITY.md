# Security Policy

## Supported versions

| Version | Supported |
| --- | --- |
| 0.2.x | Yes |
| 0.1.x | Best-effort |
| &lt; 0.1 | No |

## Reporting a vulnerability

Please **do not** open a public GitHub issue for security problems.

Email the maintainer listed in `package.json` / GitHub profile, or use GitHub Security Advisories on this repository if enabled.

Include:

- Affected package version
- Reproduction steps
- Impact assessment (credential leak, path traversal, unsafe process invocation, etc.)

## Secret handling

BuildFlow can store delivery/distribution settings on project profiles. Prefer environment variables:

- `BUILDFLOW_SMTP_PASSWORD`
- `BUILDFLOW_S3_SECRET_ACCESS_KEY`
- `BUILDFLOW_STEAM_WEB_API_KEY`

Never commit profile assets that contain live passwords, API keys, or Steam publisher keys.
