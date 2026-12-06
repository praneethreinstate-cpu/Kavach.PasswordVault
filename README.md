# Kavach Password Vault

## Architecture
Controller -> Services -> Repository -> EF Core -> SQL Server (`PasswordVaultDb`). The existing four-project solution is retained. The service project folder spelling `Kavach.PassswordVault.Services` is retained to avoid breaking the supplied solution path.

## Implemented endpoints
- `GET /api/v1/passwords` list safe metadata (`q`, `limit`, `cursor`)
- `POST /api/v1/passwords` create encrypted record (201)
- `GET /api/v1/passwords/{id}` get metadata only
- `POST /api/v1/passwords/{id}/reveal` scoped step-up reveal, no-store response and audit event
- `PATCH /api/v1/passwords/{id}` partial update with `If-Match`
- `DELETE /api/v1/passwords/{id}` soft delete with `If-Match` (204)

## Configuration before running
Do not use the placeholder secrets in `appsettings.json` outside local setup. Set secrets using .NET user-secrets or environment variables:
- `ConnectionStrings__PasswordVaultDb`
- `Jwt__Issuer`, `Jwt__Audience`, `Jwt__SigningKey` (same issuer/audience/key as your Identity token issuer)
- `StepUp__Issuer`, `StepUp__Audience`, `StepUp__SigningKey` (a separate signing key; step-up JWT must contain `sub` equal to the user GUID and `scope` containing `vault:reveal`)
- `Encryption__Key` (base64-encoded 32 random bytes; protect and back up securely, preferably use a KMS/HSM in production)

Generate a local AES key with PowerShell: `[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))`.
Generate signing secrets with a cryptographically secure random generator. Never commit production keys.

## Database
Install the EF tool if needed, then from the solution folder:
```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialPasswordVault --project Kavach.PasswordVault.Infrastructure --startup-project Kavach.PasswordVault
dotnet ef database update --project Kavach.PasswordVault.Infrastructure --startup-project Kavach.PasswordVault
dotnet run --project Kavach.PasswordVault
```
Swagger UI: `https://localhost:7080/swagger` (Development only).

## Important implementation notes
- All website, username and password values are encrypted using AES-256-GCM before persistence. Each encrypted value has a fresh random nonce and authentication tag.
- Every repository query is scoped by the authenticated user's GUID (`sub`/NameIdentifier). A user cannot access another user's record by changing the ID.
- Metadata endpoints decrypt only website and username for display; password is never included. Reveal decrypts the password only after validating the separate step-up JWT.
- This implementation uses a configurable default cap of 1,000 active records per user as a placeholder plan limit. Replace with your subscription/entitlement service.
- `q` is applied after decrypting metadata in the service. For large vaults, use keyed blind indexes for searchable metadata and cursor pagination in SQL.
- Cursor pagination uses an opaque base64 cursor. Treat it as an implementation cursor, not an authorization token.
- Delete is soft-delete. Add retention/purge policy as required.
- To meet a strict zero-knowledge requirement, move encryption/decryption to the client and change reveal to return ciphertext. The current reveal response necessarily means server-side decryption occurs before HTTPS delivery.
- The archive could not be compiled in this environment because the .NET SDK is not installed. Restore/build/test on a machine with the .NET 10 SDK and resolve any package-version availability differences before deployment.
