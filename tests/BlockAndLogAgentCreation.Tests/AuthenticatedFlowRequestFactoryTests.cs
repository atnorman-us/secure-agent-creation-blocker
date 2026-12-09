using LogAgentCreationAttempt;
using Microsoft.Xrm.Sdk;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;

namespace BlockAndLogAgentCreation.Tests
{
    [TestFixture]
    public sealed class AuthenticatedFlowRequestFactoryTests
    {
        private const string Scope = "https://service.flow.microsoft.com/.default";

        [Test]
        public void Create_requests_the_configured_scope_and_sets_bearer_authentication()
        {
            var identity = new RecordingManagedIdentityService("token-value");

            using (var request = AuthenticatedFlowRequestFactory.Create(
                new Uri("https://example.test/flow"),
                "{\"attempt\":true}",
                identity,
                Scope))
            {
                Assert.That(identity.RequestedScopes, Is.EqualTo(new[] { Scope }));
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.Headers.Authorization.Scheme, Is.EqualTo("Bearer"));
                Assert.That(request.Headers.Authorization.Parameter, Is.EqualTo("token-value"));
            }
        }

        [Test]
        public void Create_preserves_json_content_type_and_body()
        {
            var identity = new RecordingManagedIdentityService("token-value");

            using (var request = AuthenticatedFlowRequestFactory.Create(
                new Uri("https://example.test/flow"),
                "{\"attempt\":true}",
                identity,
                Scope))
            {
                Assert.That(request.Content.Headers.ContentType.MediaType, Is.EqualTo("application/json"));
                Assert.That(request.Content.Headers.ContentType.CharSet, Is.EqualTo("utf-8"));
                Assert.That(request.Content.ReadAsStringAsync().GetAwaiter().GetResult(), Is.EqualTo("{\"attempt\":true}"));
            }
        }

        [Test]
        public void Create_disables_keep_alive_for_the_dataverse_sandbox()
        {
            var identity = new RecordingManagedIdentityService("token-value");

            using (var request = AuthenticatedFlowRequestFactory.Create(
                new Uri("https://example.test/flow"),
                "{}",
                identity,
                Scope))
            {
                Assert.That(request.Headers.ConnectionClose, Is.True);
            }
        }

        [Test]
        public void Create_rejects_a_missing_managed_identity_service()
        {
            Assert.That(
                () => AuthenticatedFlowRequestFactory.Create(
                    new Uri("https://example.test/flow"),
                    "{}",
                    null,
                    Scope),
                Throws.TypeOf<InvalidOperationException>());
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void Create_rejects_an_empty_access_token(string token)
        {
            var identity = new RecordingManagedIdentityService(token);

            Assert.That(
                () => AuthenticatedFlowRequestFactory.Create(
                    new Uri("https://example.test/flow"),
                    "{}",
                    identity,
                    Scope),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void Plugin_resolves_managed_identity_and_builds_the_request_inside_the_logging_boundary()
        {
            var sourcePath = Path.Combine(
                TestContext.CurrentContext.WorkDirectory,
                "src",
                "BlockAndLogAgentCreation",
                "LogAgentCreationAttemptPlugin.cs");
            Assert.That(File.Exists(sourcePath), Is.True, "The integrated plug-in source must exist.");
            var source = File.ReadAllText(sourcePath);

            StringAssert.Contains(
                "serviceProvider.GetService(typeof(IManagedIdentityService))",
                source);
            StringAssert.Contains(
                "AuthenticatedFlowRequestFactory.Create(",
                source);

            var tryIndex = source.IndexOf("try\n            {", StringComparison.Ordinal);
            var factoryIndex = source.IndexOf("AuthenticatedFlowRequestFactory.Create(", StringComparison.Ordinal);
            var catchIndex = source.IndexOf("catch (Exception ex)", factoryIndex, StringComparison.Ordinal);
            Assert.That(tryIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(factoryIndex, Is.GreaterThan(tryIndex));
            Assert.That(catchIndex, Is.GreaterThan(factoryIndex));
        }

        [Test]
        public void Project_signs_with_externally_supplied_key_and_commits_no_key()
        {
            var projectPath = Path.Combine(
                TestContext.CurrentContext.WorkDirectory,
                "src",
                "BlockAndLogAgentCreation",
                "BlockAndLogAgentCreation.csproj");
            var project = File.ReadAllText(projectPath);

            StringAssert.Contains("<SignAssembly>true</SignAssembly>", project);
            StringAssert.Contains("<AssemblyOriginatorKeyFile>$(StrongNameKeyFile)</AssemblyOriginatorKeyFile>", project);
            StringAssert.DoesNotContain("keys/", project);
            Assert.That(Directory.GetFiles(TestContext.CurrentContext.WorkDirectory, "*.snk", SearchOption.AllDirectories), Is.Empty);
        }

        private sealed class RecordingManagedIdentityService : IManagedIdentityService
        {
            private readonly string token;

            public RecordingManagedIdentityService(string token)
            {
                this.token = token;
            }

            public string[] RequestedScopes { get; private set; }

            public string AcquireToken(IEnumerable<string> scopes)
            {
                RequestedScopes = scopes.ToArray();
                return token;
            }

            public string AcquireToken(Guid managedIdentityId, IEnumerable<string> scopes)
            {
                throw new NotSupportedException();
            }
        }
    }
}
