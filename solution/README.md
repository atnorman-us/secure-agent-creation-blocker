# Test solutions

UNTESTED: not yet imported into a sandbox. Not a statement that the deployment is secure.

- `BlockAgentCreationCore_2026_11_23_0.zip`: unchanged from upstream (ValentinMaz/Power-Platform-Samples, Agent Creation Blocker). Table, flows, card settings.
- `BlockAgentCreationSat_2026_12_09_0.zip`: upstream satellite 2026.11.23.0 with the plug-in replaced by the strong-name-signed `BlockAndLogAgentCreation.Secure.dll` (2.0.0.0, key token 67a5ccf951504ac7). New assembly identity: it cannot upgrade an upstream install.

## Steps (fresh central sandbox with Dataverse)
1. Import the Core zip; set its four connection references.
2. In flow `bac - Log Agent Creation Attempt`, set the HTTP trigger to **Specific users in my tenant** (your service principal), save, copy the full trigger URL. The zip still has upstream's "Anyone".
3. Import the Sat zip; set the Dataverse connection reference.
4. Set `ptricks_AgentCreationLoggingFlowUrl` to the URL; optionally set `ptricks_AgentCreationAllowedEmailContains` to your full address.
5. In the Plug-in Registration Tool, open step `Create of bot` and paste the same URL into **Secure Configuration** (not stored in solutions). Empty = logging off, blocking still on.
6. Bind the managed identity (DEPLOYMENT.md sections 1-2), then run the checks in DEPLOYMENT.md section 5.

The `oid`-to-organization check (DEPLOYMENT.md section 4) is not in the flow yet.
