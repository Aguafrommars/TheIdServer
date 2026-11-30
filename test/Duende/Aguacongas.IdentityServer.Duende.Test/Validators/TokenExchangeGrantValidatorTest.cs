using Aguacongas.IdentityServer.Duende.Validators;
using Duende.IdentityServer.Models;
using Duende.IdentityServer.Validation;
using IdentityModel;
using Moq;
using System;
using System.Collections.Specialized;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;

namespace Aguacongas.IdentityServer.Duende.Test.Validators;

public class TokenExchangeGrantValidatorTest
{
    [Fact]
    public void Constructor_should_verify_paramenters()
    {
        Assert.Throws<ArgumentNullException>(() => new TokenExchangeGrantValidator(null));
    }

    [Fact]
    public async Task ValidateAsync_should_verify_subject_token()
    {
        var sut = new TokenExchangeGrantValidator(new Mock<ITokenValidator>().Object);
        var context = new ExtensionGrantValidationContext
        {
            Request = new ValidatedTokenRequest
            {
                Raw = []
            }
        };
        await sut.ValidateAsync(context, default);

        Assert.Equal("invalid_request", context.Result.Error);

        context.Request.Raw.Add(OidcConstants.TokenRequest.SubjectToken, "test");

        await sut.ValidateAsync(context, default);

        Assert.Equal("invalid_request", context.Result.Error);
    }

    [Fact]
    public async Task ValidateAsync_should_validate_token_using_validator()
    {
        var validatorMock = new Mock<ITokenValidator>();
        validatorMock.Setup(m => m.ValidateAccessTokenAsync(It.IsAny<string>(), It.IsAny<string>(), default)).ReturnsAsync(new TokenValidationResult
        {
            IsError = true
        });

        var context = new ExtensionGrantValidationContext
        {
            Request = new ValidatedTokenRequest
            {
                Raw = new NameValueCollection
                {
                    [OidcConstants.TokenRequest.SubjectToken] = "test",
                    [OidcConstants.TokenRequest.SubjectTokenType] = OidcConstants.TokenTypeIdentifiers.AccessToken,
                }
            }
        };

        var sut = new TokenExchangeGrantValidator(validatorMock.Object);
        await sut.ValidateAsync(context, default);

        Assert.Equal("invalid_request", context.Result.Error);
    }

    [Fact]
    public async Task ValidateAsync_should_create_impersonation_result()
    {
        var validatorMock = new Mock<ITokenValidator>();
        validatorMock.Setup(m => m.ValidateAccessTokenAsync(It.IsAny<string>(), It.IsAny<string>(), default)).ReturnsAsync(new TokenValidationResult
        {
            IsError = false,
            Claims =
            [
                new Claim(JwtClaimTypes.Subject, "test"),
            new Claim(JwtClaimTypes.ClientId, "source-client")
            ]
        });

        var context = new ExtensionGrantValidationContext
        {
            Request = new ValidatedTokenRequest
            {
                Raw = new NameValueCollection
                {
                    [OidcConstants.TokenRequest.SubjectToken] = "test",
                    [OidcConstants.TokenRequest.SubjectTokenType] = OidcConstants.TokenTypeIdentifiers.AccessToken,
                    ["exchange_style"] = "impersonation"
                },
                ClientId = "caller",
                Client = new Client
                {
                    ClientId = "caller",
                    Properties =
                {
                    [TokenExchangeGrantValidator.AllowedSubjectClientsProperty] = "source-client"
                }
                }
            }
        };

        var sut = new TokenExchangeGrantValidator(validatorMock.Object);
        await sut.ValidateAsync(context, default);

        Assert.False(context.Result.IsError);
        Assert.Equal("caller", context.Request.ClientId); // not overwritten with "source-client"
        Assert.Contains(context.Result.Subject.Claims, c => c.Type == JwtClaimTypes.Subject && c.Value == "test");
        Assert.Contains(context.Result.Subject.Claims, c => c.Type == JwtClaimTypes.AuthenticationMethod && c.Value == OidcConstants.GrantTypes.TokenExchange);
        Assert.DoesNotContain(context.Result.Subject.Claims, c => c.Type == JwtClaimTypes.Actor);
    }

    [Fact]
    public async Task ValidateAsync_should_create_delegation_result()
    {
        var validatorMock = new Mock<ITokenValidator>();
        validatorMock.Setup(m => m.ValidateAccessTokenAsync(It.IsAny<string>(), It.IsAny<string>(), default)).ReturnsAsync(new TokenValidationResult
        {
            IsError = false,
            Claims =
            [
                new Claim(JwtClaimTypes.Subject, "test"),
                new Claim(JwtClaimTypes.ClientId, "test")
            ]
        });

        var context = new ExtensionGrantValidationContext
        {
            Request = new ValidatedTokenRequest
            {
                Raw = new NameValueCollection
                {
                    [OidcConstants.TokenRequest.SubjectToken] = "test",
                    [OidcConstants.TokenRequest.SubjectTokenType] = OidcConstants.TokenTypeIdentifiers.AccessToken,
                    ["exchange_style"] = "delegation"
                },
                ClientId = "test",
                Client = new Client
                {
                    ClientId = "test"
                }
            }
        };

        var sut = new TokenExchangeGrantValidator(validatorMock.Object);
        await sut.ValidateAsync(context, default);

        Assert.False(context.Result.IsError);
        Assert.Equal("test", context.Request.ClientId);
        Assert.Contains(context.Result.Subject.Claims, c => c.Type == JwtClaimTypes.Subject && c.Value == "test");
        Assert.Contains(context.Result.Subject.Claims, c => c.Type == JwtClaimTypes.AuthenticationMethod && c.Value == OidcConstants.GrantTypes.TokenExchange);
        Assert.Contains(context.Result.Subject.Claims, c => c.Type == JwtClaimTypes.Actor && c.Value == "{\"client_id\":\"test\"}");
    }

    [Fact]
    public async Task ValidateAsync_should_create_custom_result()
    {
        var validatorMock = new Mock<ITokenValidator>();
        validatorMock.Setup(m => m.ValidateAccessTokenAsync(It.IsAny<string>(), It.IsAny<string>(), default)).ReturnsAsync(new TokenValidationResult
        {
            IsError = false,
            Claims =
            [
                new(JwtClaimTypes.Subject, "test"),
                new Claim(JwtClaimTypes.ClientId, "test")
            ]
        });

        var context = new ExtensionGrantValidationContext
        {
            Request = new ValidatedTokenRequest
            {
                Raw = new NameValueCollection
                {
                    [OidcConstants.TokenRequest.SubjectToken] = "test",
                    [OidcConstants.TokenRequest.SubjectTokenType] = OidcConstants.TokenTypeIdentifiers.AccessToken,
                    ["exchange_style"] = "custom"
                },
                Client = new Client
                {
                    ClientId = "test"
                }
            }
        };

        var sut = new TokenExchangeGrantValidator(validatorMock.Object);
        await sut.ValidateAsync(context, default);

        Assert.False(context.Result.IsError);
        Assert.Contains(context.Result.Subject.Claims, c => c.Type == JwtClaimTypes.Subject && c.Value == "test");
        Assert.Contains(context.Result.Subject.Claims, c => c.Type == JwtClaimTypes.AuthenticationMethod && c.Value == OidcConstants.GrantTypes.TokenExchange);
    }


    [Fact]
    public async Task ValidateAsync_should_reject_exchange_of_other_client_token_without_authorization()
    {
        // PoC de l'advisory : client-b échange un jeton émis pour client-a
        var validator = CreateValidator(
            new Claim(JwtClaimTypes.Subject, "victim"),
            new Claim(JwtClaimTypes.ClientId, "client-a"));
        var context = CreateContext("client-b");

        await new TokenExchangeGrantValidator(validator.Object).ValidateAsync(context, default);

        Assert.True(context.Result.IsError);
        Assert.Equal("unauthorized_client", context.Result.Error);
    }

    [Fact]
    public async Task ValidateAsync_should_allow_exchange_of_own_token()
    {
        var validator = CreateValidator(
            new Claim(JwtClaimTypes.Subject, "victim"),
            new Claim(JwtClaimTypes.ClientId, "client-a"));
        var context = CreateContext("client-a");

        await new TokenExchangeGrantValidator(validator.Object).ValidateAsync(context, default);

        Assert.False(context.Result.IsError);
    }

    [Fact]
    public async Task ValidateAsync_should_allow_exchange_when_subject_client_is_listed_and_keep_calling_client_id()
    {
        var validator = CreateValidator(
            new Claim(JwtClaimTypes.Subject, "victim"),
            new Claim(JwtClaimTypes.ClientId, "client-a"));
        var context = CreateContext("client-b", configureClient: c =>
            c.Properties[TokenExchangeGrantValidator.AllowedSubjectClientsProperty] = "client-x client-a");

        await new TokenExchangeGrantValidator(validator.Object).ValidateAsync(context, default);

        Assert.False(context.Result.IsError);
        Assert.Equal("client-b", context.Request.ClientId); // plus d'écrasement par "client-a"
    }

    [Theory]
    [InlineData(JwtClaimTypes.Subject)]
    [InlineData(JwtClaimTypes.ClientId)]
    public async Task ValidateAsync_should_return_invalid_request_when_claim_is_missing(string missing)
    {
        var claims = new[]
        {
        new Claim(JwtClaimTypes.Subject, "victim"),
        new Claim(JwtClaimTypes.ClientId, "client-a")
    }.Where(c => c.Type != missing).ToArray();
        var context = CreateContext("client-a");

        await new TokenExchangeGrantValidator(CreateValidator(claims).Object).ValidateAsync(context, default);

        Assert.Equal("invalid_request", context.Result.Error); // plus d'InvalidOperationException
    }

    [Fact]
    public async Task ValidateAsync_should_reject_scope_not_in_subject_token()
    {
        var validator = CreateValidator(
            new Claim(JwtClaimTypes.Subject, "victim"),
            new Claim(JwtClaimTypes.ClientId, "client-a"),
            new Claim(JwtClaimTypes.Scope, "api1"));
        var context = CreateContext("client-a", scope: "api1 api2");

        await new TokenExchangeGrantValidator(validator.Object).ValidateAsync(context, default);

        Assert.Equal("invalid_scope", context.Result.Error);
    }

    [Fact]
    public async Task ValidateAsync_should_accept_scope_subset()
    {
        var validator = CreateValidator(
            new Claim(JwtClaimTypes.Subject, "victim"),
            new Claim(JwtClaimTypes.ClientId, "client-a"),
            new Claim(JwtClaimTypes.Scope, "api1"),
            new Claim(JwtClaimTypes.Scope, "api2"));
        var context = CreateContext("client-a", scope: "api1");

        await new TokenExchangeGrantValidator(validator.Object).ValidateAsync(context, default);

        Assert.False(context.Result.IsError);
    }

    [Theory]
    [InlineData("resource")]
    [InlineData("audience")]
    public async Task ValidateAsync_should_reject_unsupported_parameters(string parameter)
    {
        var validator = CreateValidator(
            new Claim(JwtClaimTypes.Subject, "victim"),
            new Claim(JwtClaimTypes.ClientId, "client-a"));
        var context = CreateContext("client-a", configureRaw: r => r[parameter] = "https://api.example");

        await new TokenExchangeGrantValidator(validator.Object).ValidateAsync(context, default);

        Assert.Equal("invalid_target", context.Result.Error);
    }

    private static Mock<ITokenValidator> CreateValidator(params Claim[] claims)
    {
        var mock = new Mock<ITokenValidator>();
        mock.Setup(m => m.ValidateAccessTokenAsync(It.IsAny<string>(), It.IsAny<string>(), default))
            .ReturnsAsync(new TokenValidationResult { IsError = false, Claims = claims });
        return mock;
    }

    private static ExtensionGrantValidationContext CreateContext(
        string callingClientId, string style = "impersonation", string scope = null,
        Action<NameValueCollection> configureRaw = null, Action<Client> configureClient = null)
    {
        var raw = new NameValueCollection
        {
            [OidcConstants.TokenRequest.SubjectToken] = "token",
            [OidcConstants.TokenRequest.SubjectTokenType] = OidcConstants.TokenTypeIdentifiers.AccessToken,
            ["exchange_style"] = style
        };
        if (scope != null) raw[OidcConstants.TokenRequest.Scope] = scope;
        configureRaw?.Invoke(raw);

        var client = new Client { ClientId = callingClientId };
        configureClient?.Invoke(client);

        return new ExtensionGrantValidationContext
        {
            Request = new ValidatedTokenRequest { Raw = raw, Client = client, ClientId = callingClientId }
        };
    }

}