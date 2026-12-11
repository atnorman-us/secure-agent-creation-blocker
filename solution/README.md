# Test solutions

UNTESTED: not yet imported into a sandbox. Not a statement that the deployment is secure.

**Publisher prefix:** these builds use publisher `TZ` with prefix `tz_` (option value prefix 71829), replacing upstream's. They are a fresh install, not an upgrade of any earlier build. The Teams card links in `tz_AgentCreationCardSettings` are placeholders (`example.invalid`): set your own. Card images still point at upstream-hosted blob storage.

- `BlockAgentCreationCore_2026_12_11_0.zip`: upstream core 2026.11.23.0 (ValentinMaz/Power-Platform-Samples) with a modified `bac - Log Agent Creation Attempt` flow: before any Dataverse or admin call it decodes the bearer token claims and rejects (HTTP 401, run terminated) unless `tid` matches, `oid` is a configured caller, and the request's `organizationId` is the one bound to that `oid`; it also requires messageName `Create`, primaryEntity `bot`, stage `10`. New environment variable `tz_AgentCreationCallerBindings`.
- `BlockAgentCreationSat_2026_12_11_0.zip`: upstream satellite 2026.11.23.0 with the plug-in replaced by the strong-name-signed `BlockAndLogAgentCreation.Secure.dll` (2.0.0.0, key token 67a5ccf951504ac7). New assembly identity: it cannot upgrade an upstream install.

## Steps (fresh central sandbox with Dataverse)
1. Import the Core zip; set its four connection references.
2. Set `tz_AgentCreationCallerBindings` to `{"tenantId":"<tenant GUID>","callers":[{"oid":"<service principal object ID>","organizationId":"<satellite Dataverse organization ID>"}]}`. Empty or unmatched means every request is rejected.
3. REQUIRED manual step: in flow `bac - Log Agent Creation Attempt`, set the HTTP trigger to **Specific users in my tenant** (your service principal) and save. The zip still has upstream's "Anyone" because that setting could not be verified in the flow JSON. The claim check reads an unsigned token body and is only meaningful once the platform has validated the token this way. Then copy the full trigger URL.
4. Import the Sat zip; set the Dataverse connection reference.
5. Set `tz_AgentCreationLoggingFlowUrl` to the URL; optionally set `tz_AgentCreationAllowedEmailContains` to your full address.
6. In the Plug-in Registration Tool, open step `Create of bot` and paste the same URL into **Secure Configuration** (not stored in solutions). Empty = logging off, blocking still on.
7. Bind the managed identity (DEPLOYMENT.md sections 1-2), then run the checks in DEPLOYMENT.md section 5.

Unverified until imported: that the `Authorization` header is available to the flow under **Specific users** (if not, the flow fails closed and rejects everything), and that the 401 path works. GUID/timestamp/enum field validation from DEPLOYMENT.md section 4 is still not in the flow.
