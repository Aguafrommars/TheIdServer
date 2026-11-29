using Duende.IdentityServer;
using Duende.IdentityServer.Models;
using Duende.IdentityServer.Validation;
using IdentityModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Aguacongas.IdentityServer.Duende.Validators
{
    /// <summary>
    /// Validates the RFC 8693 token exchange grant.
    /// A client may only exchange tokens it is explicitly authorized to exchange,
    /// and the issued token never claims to belong to another client.
    /// </summary>
    public class TokenExchangeGrantValidator(ITokenValidator validator) : IExtensionGrantValidator
    {
        /// <summary>
        /// Client property listing the client ids (space separated) whose tokens
        /// the calling client is allowed to exchange. Empty by default (deny).
        /// </summary>
        public static readonly string AllowedSubjectClientsProperty = "token_exchange_allowed_subject_clients";

        private readonly ITokenValidator _validator = validator ?? throw new ArgumentNullException(nameof(validator));

        public string GrantType => OidcConstants.GrantTypes.TokenExchange;

        public async Task ValidateAsync(ExtensionGrantValidationContext context, CancellationToken ct)
        {
            // Fail closed: any early return below leaves this error as the result
            context.Result = new GrantValidationResult(TokenRequestErrors.InvalidRequest);

            var customResponse = new Dictionary<string, object>
            {
                { OidcConstants.TokenResponse.IssuedTokenType, OidcConstants.TokenTypeIdentifiers.AccessToken }
            };

            var raw = context.Request.Raw;
            var subjectToken = raw.Get(OidcConstants.TokenRequest.SubjectToken);
            var subjectTokenType = raw.Get(OidcConstants.TokenRequest.SubjectTokenType);

            // Mandatory parameters: a subject token of type access_token
            if (string.IsNullOrWhiteSpace(subjectToken) ||
                !string.Equals(subjectTokenType, OidcConstants.TokenTypeIdentifiers.AccessToken))
            {
                return;
            }

            // RFC 8693 "resource" and "audience" are not supported yet:
            // reject them explicitly instead of silently ignoring them
            if (!string.IsNullOrEmpty(raw.Get("resource")) || !string.IsNullOrEmpty(raw.Get("audience")))
            {
                context.Result = new GrantValidationResult(
                    TokenRequestErrors.InvalidTarget,
                    "resource and audience parameters are not supported");
                return;
            }

            // Validate signature, lifetime, etc. The expected scope is deliberately null:
            // the scope check is done below, one scope at a time, against the token claims
            var validationResult = await _validator.ValidateAccessTokenAsync(subjectToken, null, ct);
            if (validationResult.IsError)
            {
                return;
            }

            // FirstOrDefault instead of First: a token without "sub" (e.g. client_credentials)
            // or without "client_id" must give a clean error, not an unhandled exception (HTTP 500)
            var sub = validationResult.Claims.FirstOrDefault(c => c.Type == JwtClaimTypes.Subject)?.Value;
            var subjectClientId = validationResult.Claims.FirstOrDefault(c => c.Type == JwtClaimTypes.ClientId)?.Value;
            if (string.IsNullOrEmpty(sub) || string.IsNullOrEmpty(subjectClientId))
            {
                return;
            }

            // The client that authenticated this request, not the one inside the subject token
            var callingClient = context.Request.Client;

            // 1. Authorization: the calling client must be entitled to exchange
            //    a token issued to subjectClientId
            if (!IsExchangeAllowed(callingClient, subjectClientId))
            {
                context.Result = new GrantValidationResult(
                    TokenRequestErrors.UnauthorizedClient,
                    "client is not allowed to exchange this token");
                return;
            }

            // 2. Downscoping only: every requested scope must already be present in the subject token
            var tokenScopes = validationResult.Claims
                .Where(c => c.Type == JwtClaimTypes.Scope)
                .Select(c => c.Value)
                .ToHashSet(StringComparer.Ordinal);

            var requestedScopes = (raw.Get(OidcConstants.TokenRequest.Scope) ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (requestedScopes.Any(s => !tokenScopes.Contains(s)))
            {
                context.Result = new GrantValidationResult(
                    TokenRequestErrors.InvalidScope,
                    "requested scope exceeds subject token scope");
                return;
            }

            // 3. Issue the result. context.Request.ClientId is intentionally left untouched:
            //    the new token's client_id stays the calling client's, never the original one
            switch (raw.Get("exchange_style"))
            {
                case "impersonation":
                case "custom":
                    context.Result = new GrantValidationResult(
                        subject: sub,
                        authenticationMethod: GrantType,
                        customResponse: customResponse);
                    break;

                case "delegation":
                    // Record who is acting on behalf of the subject, using the "act" claim (RFC 8693 section 4.1)
                    var actor = new { client_id = callingClient.ClientId };
                    var actClaim = new Claim(
                        JwtClaimTypes.Actor,
                        JsonSerializer.Serialize(actor),
                        IdentityServerConstants.ClaimValueTypes.Json);

                    context.Result = new GrantValidationResult(
                        subject: sub,
                        authenticationMethod: GrantType,
                        claims: new[] { actClaim },
                        customResponse: customResponse);
                    break;

                    // Unknown or missing exchange_style: keep the default invalid_request
            }
        }

        /// <summary>
        /// A client can always exchange its own tokens; tokens of other clients
        /// only if their id is listed in the <see cref="AllowedSubjectClientsProperty"/> client property.
        /// </summary>
        private static bool IsExchangeAllowed(Client callingClient, string subjectClientId)
        {
            if (string.Equals(callingClient.ClientId, subjectClientId, StringComparison.Ordinal))
            {
                return true;
            }

            return callingClient.Properties != null
                && callingClient.Properties.TryGetValue(AllowedSubjectClientsProperty, out var allowed)
                && allowed.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                          .Contains(subjectClientId, StringComparer.Ordinal);
        }
    }
}