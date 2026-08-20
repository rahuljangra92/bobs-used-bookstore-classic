using BobsBookstoreClassic.Data;
using Bookstore.Domain.Customers;
using Bookstore.Web.Helpers;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

namespace Bookstore.Web
{
    public static class AuthenticationSetup
    {
        public static void ConfigureAuthentication(IServiceCollection services)
        {
            if (BookstoreConfiguration.GetSetting("Services/Authentication") == "aws")
            {
                ConfigureCognitoAuthentication(services);
            }
            else
            {
                // Local auth: register a basic cookie scheme so UseAuthentication()
                // can establish the principal; the actual identity is set per-request
                // by LocalAuthenticationMiddleware.
                services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                    .AddCookie();
            }
        }

        private static void ConfigureCognitoAuthentication(IServiceCollection services)
        {
            services
                .AddAuthentication(options =>
                {
                    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
                })
                .AddCookie()
                .AddOpenIdConnect(options =>
                {
                    options.ClientId = BookstoreConfiguration.GetSetting("Authentication/Cognito/LocalClientId");
                    options.MetadataAddress = BookstoreConfiguration.GetSetting("Authentication/Cognito/MetadataAddress");
                    options.ResponseType = "code";
                    options.UsePkce = true;
                    options.Scope.Clear();
                    options.Scope.Add("openid");
                    options.Scope.Add("profile");
                    options.SaveTokens = true;
                    options.UseTokenLifetime = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        NameClaimType = "cognito:username",
                        RoleClaimType = "cognito:groups"
                    };

                    options.Events = new OpenIdConnectEvents
                    {
                        OnRedirectToIdentityProvider = ctx =>
                        {
                            var request = ctx.Request;
                            var redirectUri = $"{request.Scheme}://{request.Host}/signin-oidc";
                            ctx.ProtocolMessage.RedirectUri = redirectUri;
                            return Task.CompletedTask;
                        },

                        OnTokenValidated = async ctx =>
                        {
                            var service = ctx.HttpContext.RequestServices
                                .GetRequiredService<ICustomerService>();

                            if (ctx.Principal?.Identity is ClaimsIdentity identity)
                            {
                                var dto = new CreateOrUpdateCustomerDto(
                                    identity.GetSub(),
                                    identity.Name ?? string.Empty,
                                    identity.FindFirst(c => c.Type.Contains("givenname"))?.Value ?? string.Empty,
                                    identity.FindFirst(c => c.Type.Contains("surname"))?.Value ?? string.Empty);

                                await service.CreateOrUpdateCustomerAsync(dto);
                            }
                        }
                    };
                });
        }
    }
}
