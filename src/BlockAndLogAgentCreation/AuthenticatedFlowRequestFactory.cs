using Microsoft.Xrm.Sdk;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;

namespace LogAgentCreationAttempt
{
    public static class AuthenticatedFlowRequestFactory
    {
        public static HttpRequestMessage Create(
            Uri endpoint,
            string json,
            IManagedIdentityService identity,
            string scope)
        {
            if (endpoint == null)
            {
                throw new ArgumentNullException(nameof(endpoint));
            }

            if (identity == null)
            {
                throw new InvalidOperationException("Power Platform managed identity is not available to the plug-in.");
            }

            if (string.IsNullOrWhiteSpace(scope))
            {
                throw new ArgumentException("A managed-identity scope is required.", nameof(scope));
            }

            var token = identity.AcquireToken(new[] { scope });
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new InvalidOperationException("Power Platform managed identity returned an empty access token.");
            }

            var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new StringContent(json ?? string.Empty, Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.ConnectionClose = true;
            return request;
        }
    }
}
