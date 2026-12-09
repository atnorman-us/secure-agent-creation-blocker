# Managed-identity Authentication Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Produce a tested, strongly named `net48` Dataverse plug-in DLL that authenticates Power Automate logging calls with Power Platform managed identity.

**Architecture:** Preserve the existing plug-in business logic and introduce a focused authenticated-request helper. The helper obtains a token through `IManagedIdentityService`, creates the Bearer-authenticated JSON request, and is exercised independently before the plug-in integration is built.

**Tech Stack:** C# 7.3, .NET Framework 4.8 reference assemblies, Microsoft.CrmSdk.CoreAssemblies, NUnit, .NET 8 SDK, Mono strong-name tooling.

**Spec:** `docs/superpowers/specs/2026-12-09-managed-identity-design.md`

## Global Constraints

- Preserve blocking behavior and keep logging failure non-fatal.
- Target `net48`; do not embed Dataverse SDK platform assemblies in the output.
- Require managed-identity token acquisition for every logging request.
- Build, strong-name-sign, and Authenticode-sign on macOS without executing the plug-in or contacting Power Platform.
- Use a new development strong-name key and document that it changes the assembly identity.

## Review Focus

- Missing `IManagedIdentityService` must fail logging locally without sending an anonymous request.
- Empty token results must be rejected before an HTTP request exists.
- The Power Automate scope must be exactly configurable and default to `https://service.flow.microsoft.com/.default`.
- The request must contain `Authorization: Bearer` and `application/json; charset=utf-8`.
- Authentication exceptions must remain inside the existing non-fatal logging boundary.

---

### Task 1: Reproducible project and authenticated request helper

**Files:**
- Create: `src/BlockAndLogAgentCreation/BlockAndLogAgentCreation.csproj`
- Create: `src/BlockAndLogAgentCreation/AuthenticatedFlowRequestFactory.cs`
- Create: `tests/BlockAndLogAgentCreation.Tests/BlockAndLogAgentCreation.Tests.csproj`
- Create: `tests/BlockAndLogAgentCreation.Tests/AuthenticatedFlowRequestFactoryTests.cs`

**Interfaces:**
- Consumes: `IManagedIdentityService.AcquireToken(IEnumerable<string>)`.
- Produces: `AuthenticatedFlowRequestFactory.Create(Uri endpoint, string json, IManagedIdentityService identity, string scope)` returning `HttpRequestMessage`.

- [ ] Write tests for scope acquisition, Bearer header, JSON content, missing service, and empty token.
- [ ] Run tests and verify they fail because the helper does not exist.
- [ ] Implement the minimal helper.
- [ ] Run the complete test project and verify all tests pass.

### Task 2: Integrate authentication into the plug-in

**Files:**
- Create: `src/BlockAndLogAgentCreation/LogAgentCreationAttemptPlugin.cs`
- Modify: `tests/BlockAndLogAgentCreation.Tests/AuthenticatedFlowRequestFactoryTests.cs`

**Interfaces:**
- Consumes: `AuthenticatedFlowRequestFactory.Create(...)`.
- Produces: the existing `IPlugin` implementation with authenticated logging.

- [ ] Add a source-level integration test proving the plugin obtains `IManagedIdentityService` and uses the helper inside the logging try/catch.
- [ ] Run it and verify it fails against the unmodified source.
- [ ] Copy the current plugin source and minimally integrate the helper and scope constant.
- [ ] Run all tests and build the signed release DLL.

### Task 3: Developer and deployment package

**Files:**
- Create: `.vscode/tasks.json`
- Create: `README.md`
- Create: `DEPLOYMENT.md`
- Create: `checksums.txt`
- Create: `BlockAndLogAgentCreation.sln`

**Interfaces:**
- Consumes: signed release DLL and test/build commands.
- Produces: a self-contained macOS/VS Code source bundle and deployment checklist.

- [ ] Add build/test tasks and managed-identity deployment steps.
- [ ] Run restore, tests, release build, strong-name verification, and assembly metadata checks.
- [ ] Package the source bundle and DLL under `outputs/` and record SHA-256 checksums.
