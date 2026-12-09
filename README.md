# Secure Agent Creation Blocker rebuild

This project rebuilds the sample Dataverse plug-in with authenticated Power Automate logging. It preserves the original allow/block behavior but replaces anonymous logging calls with a Power Platform managed-identity token.

## Security change

`LogAgentCreationAttemptPlugin` resolves `IManagedIdentityService`, acquires a token for `https://service.flow.microsoft.com/.default`, and sends it as a Bearer token. If token acquisition or logging fails, the failure is traced and the existing block decision still executes.

The bearer token is acquired only after the runtime destination (`ptricks_AgentCreationLoggingFlowUrl`) exactly matches the administrator-approved trigger URL stored in the plug-in step's **Secure Configuration** (scheme, host, effective port, path and query; HTTPS only, no user-info or fragment). An empty, malformed or mismatched secure configuration sends no request and acquires no token, so remote logging is skipped while the block decision is still enforced. The DLL still depends on the flow's OAuth trigger restrictions and on server-side `oid`-to-organization binding.

The Power Automate flow must also be changed from **Anyone** to **Specific users in my tenant** and restricted to the service-principal object ID bound to this plug-in. The DLL alone does not secure an anonymously configured flow.

## macOS prerequisites

```sh
brew install dotnet@8 mono osslsigncode
```

VS Code is sufficient; use **Terminal → Run Task** for restore, tests, or the release build.

## Command-line build

```sh
export DOTNET_ROOT=/opt/homebrew/opt/dotnet@8/libexec
export PATH=/opt/homebrew/opt/dotnet@8/bin:$PATH
dotnet restore BlockAndLogAgentCreation.sln
dotnet build tests/BlockAndLogAgentCreation.Tests/BlockAndLogAgentCreation.Tests.csproj --nologo
mono tests/BlockAndLogAgentCreation.Tests/bin/Debug/net48/BlockAndLogAgentCreation.Tests.exe --noresult
dotnet build src/BlockAndLogAgentCreation/BlockAndLogAgentCreation.csproj -c Release --nologo
sn -vf src/BlockAndLogAgentCreation/bin/Release/net48/BlockAndLogAgentCreation.Secure.dll
```

## Signing warning

`keys/BlockAndLogAgentCreation.Secure.snk` is a development strong-name key included only to make this sample reproducible. Its public-key token is not the original sample's token, and the key is public with this source bundle. Do not use this identity as a production trust boundary.

The compiled evaluation DLL is also Authenticode-signed with a local self-signed development certificate. The public certificate is supplied for inspection, but its private key is intentionally excluded. Create an organization-controlled code-signing certificate for production and follow [DEPLOYMENT.md](DEPLOYMENT.md).

## Security hardening notes

- The allow-list in `ptricks_AgentCreationAllowedEmailContains` no longer does substring matching. Use full addresses (`jane@contoso.com`) or exact domains starting with `@` (`@contoso.com`). Existing entries without `@` that relied on substring matching must be updated.
- The logging Flow URL must be `https` on a Power Automate host (`*.logic.azure.com`, `*.api.powerplatform.com`, and the US Gov / China equivalents in `AllowedFlowHostSuffixes`). Other URLs are skipped, so the managed-identity token is never sent elsewhere.
- Trace logs no longer contain email addresses or Flow response bodies.
