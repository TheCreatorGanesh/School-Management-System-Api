# Firebase Auth Security Rules

This rule enforces the security guidelines for the Firebase Authentication integration in the School Management System API.

## Core Constraints

1. **BypassSignatureValidation Setting**:
   - `Firebase:BypassSignatureValidation` must be set to `true` **only** in local development environments (`appsettings.Development.json` or local environment).
   - In production and staging environments (`appsettings.json` or production app configs), `BypassSignatureValidation` **must** be set to `false`.
   - Any code modifications to `AuthController.cs` or the token verification pipeline must ensure signature validation is strictly enforced when `BypassSignatureValidation` is `false`.

2. **Secrets Prevention**:
   - Do not commit any Firebase service account credentials, private keys, or JWT signing keys to the repository.
   - Use environment variables or `dotnet user-secrets` to configure sensitive Firebase keys locally.
