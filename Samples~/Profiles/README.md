# BuildFlow sample profile notes

Create profiles in your Unity project (not inside this package):

`Assets > Create > BuildFlow > Build Profile`

Suggested starter settings:

| Field | Example |
| --- | --- |
| Target | Windows Standalone x64 |
| Configuration | Release |
| Output Directory | `Builds` |
| Package Artifacts | enabled |
| Steam Staging | AppID + Depot IDs when distributing to Steam |
| Local Delivery | `Builds/Delivery` |

Secrets (SMTP / S3 / Steam Web API) should prefer environment variables:

- `BUILDFLOW_SMTP_PASSWORD`
- `BUILDFLOW_S3_SECRET_ACCESS_KEY`
- `BUILDFLOW_STEAM_WEB_API_KEY`
