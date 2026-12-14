using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Build.Framework;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Bison.Tests;
public class AuthTestHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public AuthTestHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : base(options, logger, encoder)
    {  
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "7"),
            new Claim(ClaimTypes.Name, "UserForTest")
        };
        var identity = new ClaimsIdentity(claims, "testing");
        var principal = new ClaimsPrincipal(identity);

        var ticket = new AuthenticationTicket(principal, "testing");

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}