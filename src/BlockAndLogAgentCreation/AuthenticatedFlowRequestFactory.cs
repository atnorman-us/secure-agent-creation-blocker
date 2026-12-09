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
            Uri approvedEndpoint,
            string json,
            IManagedIdentityService identity,
            string scope)
        {
            // Trust is established before anything else, so a token is never acquired for an
            // endpoint other than the administrator-approved one.
            ValidateEndpoint(endpoint, approvedEndpoint);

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

        // Returns normally only when both URIs are absolute https URIs without user info or a
        // fragment, and scheme, host, effective port, path and query all match. Host comparison
        // is case-insensitive; path and query are compared ordinally. Messages are generic on
        // purpose: they must never contain the URL or its query (which carries a secret).
        internal static void ValidateEndpoint(Uri endpoint, Uri approvedEndpoint)
        {
            if (approvedEndpoint == null || !IsTrustableHttpsUri(approvedEndpoint))
            {
                throw new InvalidOperationException("The approved flow endpoint is missing or invalid.");
            }

            if (endpoint == null || !IsTrustableHttpsUri(endpoint))
            {
                throw new InvalidOperationException("The flow endpoint is not an acceptable HTTPS endpoint.");
            }

            if (!string.Equals(endpoint.Scheme, approvedEndpoint.Scheme, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(endpoint.IdnHost, approvedEndpoint.IdnHost, StringComparison.OrdinalIgnoreCase)
                || endpoint.Port != approvedEndpoint.Port
                || !string.Equals(endpoint.AbsolutePath, approvedEndpoint.AbsolutePath, StringComparison.Ordinal)
                || !string.Equals(endpoint.Query, approvedEndpoint.Query, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The flow endpoint does not match the approved endpoint.");
            }
        }

        private static bool IsTrustableHttpsUri(Uri uri)
        {
            return uri.IsAbsoluteUri
                && string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrEmpty(uri.UserInfo)
                && string.IsNullOrEmpty(uri.Fragment);
        }
    }
}
