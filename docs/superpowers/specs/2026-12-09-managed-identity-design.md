# Managed-identity security design

## Intent

Rebuild the Agent Creation Blocker Dataverse plug-in so its central logging call is authenticated and the resulting DLL can be reproduced on macOS with VS Code.

## Goals

- Preserve the existing synchronous agent-creation allow/block behavior.
- Acquire a Microsoft Entra token through Dataverse `IManagedIdentityService`.
- Send that token as an HTTP Bearer credential to the Power Automate request trigger.
- Keep logging failures non-fatal to the blocking decision.
- Produce a strongly named and X.509 Authenticode-signed .NET Framework 4.8 DLL plus a source bundle with tests and deployment instructions.

## Non-goals

- Provision the Entra application, federated identity credential, Dataverse managed-identity record, or tenant flow connections.
- Import or activate the solution in a live Power Platform environment.
- Preserve the original assembly public-key token; its private signing key is unavailable.

## Constraints

- Build on macOS using the .NET 8 SDK plus .NET Framework reference assemblies.
- Use `Microsoft.CrmSdk.CoreAssemblies` and target `net48`, which Dataverse supports for plug-ins.
- A new strong-name key creates a new assembly identity, so deployment requires registration as a new assembly or solution metadata migration.
- Power Automate must configure the HTTP trigger for `Specific users in my tenant` and allow the plug-in managed identity's service-principal object ID.

## Approaches considered

1. Keep the anonymous/SAS trigger and add an HMAC shared secret. This improves request integrity but preserves secret distribution and rotation problems.
2. Put an Azure Function or API Management gateway in front of the flow. This is flexible and offers better throttling, but adds infrastructure not present in the sample.
3. Use Power Platform managed identity and Power Automate's OAuth-protected HTTP trigger. Selected because it directly fixes sender authentication with native platform controls and no long-lived client secret.

## Design

The plug-in resolves `IManagedIdentityService` from `IServiceProvider`, requests a token for the configurable Power Automate audience scope (default `https://service.flow.microsoft.com/.default`), and attaches it to the existing POST. Token acquisition or HTTP failure is caught and traced exactly like current logging failures; the subsequent allow/block outcome remains independent.

Authentication-specific request creation is isolated in a small helper so tests can prove that a token is required, the correct scope is requested, the Authorization header is set, and JSON content is retained. The original business logic remains in the plug-in class.

The deliverable includes source, tests, VS Code tasks, a development strong-name key, an Authenticode-signed evaluation DLL, its public development certificate, checksums, and deployment instructions. The private development certificate remains local and is not distributed. Production must use an organization-controlled trusted certificate/key and update the registered assembly identity accordingly.
