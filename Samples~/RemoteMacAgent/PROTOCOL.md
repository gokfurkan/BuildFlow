# BuildFlow Remote Mac Agent Protocol

Minimal HTTP API used by `RemoteMacAgentClient` after a successful iOS Xcode export.

## Auth

Optional bearer token:

```http
Authorization: Bearer <api-key>
```

## Create job

`POST /v1/jobs`

```json
{
  "type": "ios-ipa",
  "profileName": "iOS Release",
  "profileId": "...",
  "applicationVersion": "1.0.0",
  "buildNumber": "12",
  "xcodeProjectPath": "C:/Builds/... or shared mount path",
  "bundleIdentifier": "com.company.product",
  "teamId": "ABCDE12345",
  "notes": "Submitted by BuildFlow"
}
```

Response `201`:

```json
{
  "id": "job_123",
  "status": "queued",
  "message": "",
  "artifactPath": ""
}
```

## Job status

`GET /v1/jobs/{id}`

Statuses: `queued`, `running`, `succeeded`, `failed`, `cancelled`

On success, `artifactPath` should point to the IPA (or shared output path).

## Notes

- The agent is responsible for Xcode archive/export and signing.
- BuildFlow only exports the Xcode project from Unity and submits/polls the agent.
- Prefer mounting/syncing the Xcode export directory to the Mac agent host.
