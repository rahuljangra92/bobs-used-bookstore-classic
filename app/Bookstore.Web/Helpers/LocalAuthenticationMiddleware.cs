using Bookstore.Domain.Customers;
using Bookstore.Web.Helpers;
using System.Security.Claims;

namespace Bookstore.Web.Helpers
{
    /// <summary>
    /// ASP.NET Core IMiddleware-based local authentication middleware.
    /// On each request it checks for the "LocalAuthentication" cookie and,
    /// when present, injects a synthetic ClaimsPrincipal representing the
    /// local dev user.  The Login path sets the cookie and creates the customer
    /// record; subsequent requests re-hydrate the principal from the cookie.
    /// </summary>
    public class LocalAuthenticationMiddleware : IMiddleware
    {
        private const string UserId = "FB6135C7-1464-4A72-B74E-4B63D343DD09";
        private const string CookieName = "LocalAuthentication";

        private readonly ICustomerService _customerService;

        public LocalAuthenticationMiddleware(ICustomerService customerService)
        {
            _customerService = customerService;
        }

        public async Task InvokeAsync(HttpContext context, RequestDelegate next)
        {
            if (context.Request.Path.Value?.StartsWith("/Authentication/Login",
                    StringComparison.OrdinalIgnoreCase) == true)
            {
                // Sign in: create principal, save customer, set cookie and redirect.
                CreateClaimsPrincipal(context);
                await SaveCustomerDetailsAsync(context);

                context.Response.Cookies.Append(CookieName, "true",
                    new CookieOptions { Expires = DateTimeOffset.UtcNow.AddDays(1), HttpOnly = true });

                context.Response.Redirect("/");
            }
            else if (context.Request.Cookies[CookieName] != null)
            {
                // Authenticated request: restore the principal.
                CreateClaimsPrincipal(context);
                await SaveCustomerDetailsAsync(context);
                await next(context);
            }
            else
            {
                await next(context);
            }
        }

        private static void CreateClaimsPrincipal(HttpContext context)
        {
            var identity = new ClaimsIdentity("Application");
            identity.AddClaim(new Claim(ClaimTypes.Name, "bookstoreuser"));
            identity.AddClaim(new Claim("nameidentifier", UserId));
            identity.AddClaim(new Claim("given_name", "Bookstore"));
            identity.AddClaim(new Claim("family_name", "User"));
            identity.AddClaim(new Claim(ClaimTypes.Role, "Administrators"));

            context.User = new ClaimsPrincipal(identity);
        }

        private async Task SaveCustomerDetailsAsync(HttpContext context)
        {
            if (context.User.Identity is not ClaimsIdentity identity) return;

            var dto = new CreateOrUpdateCustomerDto(
                identity.FindFirst("nameidentifier")?.Value ?? UserId,
                identity.Name ?? "bookstoreuser",
                identity.FindFirst("given_name")?.Value ?? "Bookstore",
                identity.FindFirst("family_name")?.Value ?? "User");

            await _customerService.CreateOrUpdateCustomerAsync(dto);
        }
    }
}
