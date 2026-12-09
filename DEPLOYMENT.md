# Managed-identity deployment

The delivered DLL is an evaluation build. Production deployment requires tenant-specific identity configuration and a production signature.

## 1. Create the identity

1. Create an Entra application registration or user-assigned managed identity.
2. Record its application/client ID, service-principal object ID, and tenant ID.
3. Use Power Platform managed identity version 2 for the Dataverse plug-in assembly.

Microsoft's current procedure is documented at:

- https://learn.microsoft.com/power-platform/admin/set-up-managed-identity

## 2. Production-sign and register the assembly

1. Build with an organization-controlled strong-name key: `dotnet build -c Release -p:StrongNameKeyFile=/path/to/key.snk`. The key must never be committed.
2. Authenticode-sign the rebuilt DLL with a trusted organization code-signing certificate. Do not reuse the included self-signed development certificate.
3. Register the result as a **new** plugin assembly. The original author's private signing key is unavailable, so this assembly has a different identity and is not a drop-in binary replacement.
4. Register `LogAgentCreationAttempt.LogAgentCreationAttemptPlugin` on synchronous PreValidation (`Stage=10`) for `Create` of the `bot` entity.
5. Bind the new plugin assembly to the Dataverse managed-identity record, then configure the version 2 federated identity credential.

## 3. Protect the Power Automate trigger

In `bac - Log Agent Creation Attempt`:

1. Open **When an HTTP request is received**.
2. Set **Who can trigger the flow?** to **Specific users in my tenant**.
3. Add only the service-principal object IDs used by approved satellite plugin assemblies.
4. Enable secure inputs and outputs where maker identity data could otherwise appear in run history.
5. Save the flow and update `ptricks_AgentCreationLoggingFlowUrl` with the resulting endpoint URL. The endpoint is now a locator, not the only credential, but access should still be restricted.

See Microsoft's OAuth trigger documentation:

- https://learn.microsoft.com/power-automate/oauth-authentication

## 4. Bind identity to environment

The current flow trusts `organizationId` from the request body. Add a server-side mapping from the authenticated service-principal object ID (`oid` claim) to its expected Dataverse organization ID and reject mismatches before `List Environments as Admin` or any Dataverse write.

Also validate these fields before writing or notifying:

- `messageName` must be `Create`.
- `primaryEntity` must be `bot`.
- `stage` must be `10`.
- IDs and `requestFingerprint` must be GUIDs.
- `blockScope` and `harness` must be recognized enum values.
- timestamps must be within an acceptable clock-skew window.

## 5. Validate in a non-production tenant

1. A genuine blocked request creates one audit row and sends the expected maker card.
2. A genuine allowed request creates an audit row and does not send a block card.
3. A request without a Bearer token is rejected before connector actions run.
4. A token from an unapproved principal is rejected.
5. An approved principal claiming another organization ID is rejected.
6. A managed-identity outage leaves the configured agent-creation block decision unchanged and records only a trace failure.

## Cloud variants

The source defaults to the public-cloud scope `https://service.flow.microsoft.com/.default`. Change `PowerAutomateManagedIdentityScope` for GCC, GCCH, DoD, or China to match Microsoft's documented Power Automate audience for that cloud.
