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
                    new Uri("https://example.test/flow"),
                    "{}",
                    identity,
                    Scope),
                Throws.TypeOf<InvalidOperationException>());
        }

        private const string Approved = "https://example.test/flow/trigger?sig=abc";

        private static void AssertRejectedWithoutToken(string runtime, string approved)
        {
            var identity = new RecordingManagedIdentityService("token-value");
            var runtimeUri = runtime == null ? null : new Uri(runtime, UriKind.Absolute);
            var approvedUri = approved == null ? null : new Uri(approved, UriKind.Absolute);

            Assert.That(
                () => AuthenticatedFlowRequestFactory.Create(runtimeUri, approvedUri, "{}", identity, Scope),
                Throws.TypeOf<InvalidOperationException>());
            Assert.That(identity.AcquireTokenCallCount, Is.EqualTo(0));
        }

        [Test]
        public void Create_rejects_http_before_acquiring_a_token()
        {
            AssertRejectedWithoutToken("http://example.test/flow/trigger?sig=abc", "http://example.test/flow/trigger?sig=abc");
            AssertRejectedWithoutToken("http://example.test/flow/trigger?sig=abc", Approved);
        }

        [Test]
        public void Create_rejects_an_unapproved_host_before_acquiring_a_token()
        {
            AssertRejectedWithoutToken("https://other.test/flow/trigger?sig=abc", Approved);
        }

        [Test]
        public void Create_rejects_a_lookalike_host_before_acquiring_a_token()
        {
            AssertRejectedWithoutToken("https://example.test.attacker.test/flow/trigger?sig=abc", Approved);
            AssertRejectedWithoutToken("https://attacker-example.test/flow/trigger?sig=abc", Approved);
        }

        [Test]
        public void Create_rejects_a_different_path_before_acquiring_a_token()
        {
            AssertRejectedWithoutToken("https://example.test/flow/other?sig=abc", Approved);
            AssertRejectedWithoutToken("https://example.test/Flow/trigger?sig=abc", Approved);
        }

        [Test]
        public void Create_rejects_a_different_query_before_acquiring_a_token()
        {
            AssertRejectedWithoutToken("https://example.test/flow/trigger?sig=xyz", Approved);
            AssertRejectedWithoutToken("https://example.test/flow/trigger", Approved);
            AssertRejectedWithoutToken("https://example.test/flow/trigger?sig=ABC", Approved);
        }

        [Test]
        public void Create_rejects_a_different_port_before_acquiring_a_token()
        {
            AssertRejectedWithoutToken("https://example.test:8443/flow/trigger?sig=abc", Approved);
        }

        [Test]
        public void Create_rejects_user_info_before_acquiring_a_token()
        {
            AssertRejectedWithoutToken("https://user:pw@example.test/flow/trigger?sig=abc", Approved);
            AssertRejectedWithoutToken("https://user:pw@example.test/flow/trigger?sig=abc", "https://user:pw@example.test/flow/trigger?sig=abc");
        }

        [Test]
        public void Create_rejects_a_fragment_before_acquiring_a_token()
        {
            AssertRejectedWithoutToken("https://example.test/flow/trigger?sig=abc#frag", Approved);
            AssertRejectedWithoutToken("https://example.test/flow/trigger?sig=abc#frag", "https://example.test/flow/trigger?sig=abc#frag");
        }

        [Test]
        public void Create_rejects_a_missing_approved_endpoint_before_acquiring_a_token()
        {
            AssertRejectedWithoutToken("https://example.test/flow/trigger?sig=abc", null);
        }

        [Test]
        public void Rejection_messages_do_not_contain_the_endpoint_or_query()
        {
            var ex = Assert.Throws<InvalidOperationException>(() =>
                AuthenticatedFlowRequestFactory.Create(
                    new Uri("https://other.test/flow/trigger?sig=secret"),
                    new Uri(Approved),
                    "{}",
                    new RecordingManagedIdentityService("token-value"),
                    Scope));
            StringAssert.DoesNotContain("secret", ex.Message);
            StringAssert.DoesNotContain("other.test", ex.Message);
            StringAssert.DoesNotContain("example.test", ex.Message);
        }

        [Test]
        public void Create_accepts_identical_endpoints_and_acquires_exactly_one_token()
        {
            var identity = new RecordingManagedIdentityService("token-value");

            using (var request = AuthenticatedFlowRequestFactory.Create(
                new Uri(Approved), new Uri(Approved), "{}", identity, Scope))
            {
                Assert.That(request.RequestUri.AbsoluteUri, Is.EqualTo(new Uri(Approved).AbsoluteUri));
            }

            Assert.That(identity.AcquireTokenCallCount, Is.EqualTo(1));
        }

        [Test]
        public void Create_accepts_host_and_scheme_case_differences_and_explicit_default_port()
        {
            var identity = new RecordingManagedIdentityService("token-value");

            using (AuthenticatedFlowRequestFactory.Create(
                new Uri("HTTPS://EXAMPLE.TEST:443/flow/trigger?sig=abc"),
                new Uri(Approved),
                "{}",
                identity,
                Scope))
            {
            }

            Assert.That(identity.AcquireTokenCallCount, Is.EqualTo(1));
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
        public void Plugin_trusts_only_the_secure_configuration_as_the_approved_endpoint()
        {
            var source = File.ReadAllText(Path.Combine(
                TestContext.CurrentContext.WorkDirectory,
                "src",
                "BlockAndLogAgentCreation",
                "LogAgentCreationAttemptPlugin.cs"));

            StringAssert.Contains("private readonly Uri approvedFlowEndpoint;", source);
            StringAssert.Contains("public LogAgentCreationAttemptPlugin()", source);
            StringAssert.Contains("public LogAgentCreationAttemptPlugin(string unsecureConfiguration, string secureConfiguration)", source);
            StringAssert.Contains(": this(null, null)", source);
            StringAssert.Contains("secureConfiguration", source.Substring(source.IndexOf("public LogAgentCreationAttemptPlugin(string", StringComparison.Ordinal)));

            // The unsecure configuration must never feed the approved endpoint.
            var ctorStart = source.IndexOf("public LogAgentCreationAttemptPlugin(string", StringComparison.Ordinal);
            var ctorEnd = source.IndexOf("public void Execute(", ctorStart, StringComparison.Ordinal);
            var ctorBody = source.Substring(ctorStart, ctorEnd - ctorStart);
            var afterSignature = ctorBody.Substring(ctorBody.IndexOf('{'));
            StringAssert.DoesNotContain("unsecureConfiguration", afterSignature);
            StringAssert.Contains("approvedFlowEndpoint = ", afterSignature);

            // The approved endpoint flows into the factory, which stays inside the caught logging path.
            StringAssert.Contains("approvedFlowEndpoint,", source);
            var factoryIndex = source.IndexOf("AuthenticatedFlowRequestFactory.Create(", StringComparison.Ordinal);
            var callArgs = source.Substring(factoryIndex, 260);
            StringAssert.Contains("approvedFlowEndpoint", callArgs);
            var tryIndex = source.LastIndexOf("try\n            {", factoryIndex, StringComparison.Ordinal);
            var catchIndex = source.IndexOf("catch (Exception ex)", factoryIndex, StringComparison.Ordinal);
            Assert.That(tryIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(catchIndex, Is.GreaterThan(factoryIndex));
        }

        [Test]
        public void Production_project_requires_strong_name_signing()
        {
            var projectPath = Path.Combine(
                TestContext.CurrentContext.WorkDirectory,
                "src",
                "BlockAndLogAgentCreation",
                "BlockAndLogAgentCreation.csproj");
            var project = File.ReadAllText(projectPath);

            StringAssert.Contains("<SignAssembly>true</SignAssembly>", project);
            StringAssert.Contains("<AssemblyOriginatorKeyFile>../../keys/BlockAndLogAgentCreation.Secure.snk</AssemblyOriginatorKeyFile>", project);
        }

        private sealed class RecordingManagedIdentityService : IManagedIdentityService
        {
            private readonly string token;

            public RecordingManagedIdentityService(string token)
            {
                this.token = token;
            }

            public string[] RequestedScopes { get; private set; }

            public int AcquireTokenCallCount { get; private set; }

            public string AcquireToken(IEnumerable<string> scopes)
            {
                AcquireTokenCallCount++;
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
