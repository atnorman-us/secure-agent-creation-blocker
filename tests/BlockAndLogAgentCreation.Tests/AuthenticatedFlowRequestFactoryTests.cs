using LogAgentCreationAttempt;
using Microsoft.Xrm.Sdk;
using NUnit.Framework;
using System;
using System.Collections.Generic;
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
