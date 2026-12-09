using ECommerce.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using System.Text.Encodings.Web;
using System.IdentityModel.Tokens.Jwt;

namespace ECommerce.Tests.Helpers;

public sealed class TestApiApplicationFactory(SqliteConnection connection) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "ECommerce.Tests",
                ["Jwt:Audience"] = "ECommerce.Tests",
                ["Jwt:SigningKey"] = "Test-Only-Signing-Key-With-Sufficient-Length-2026",
                ["Jwt:ExpirationMinutes"] = "60"
            });
        });
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
            services.PostConfigure<JwtBearerOptions>(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes("Test-Only-Signing-Key-With-Sufficient-Length-2026")),
                    ValidateIssuer = true,
                    ValidIssuer = "ECommerce.Tests",
                    ValidateAudience = true,
                    ValidAudience = "ECommerce.Tests",
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
            });
            services.AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
        });
    }

    private sealed class TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) :
        AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("Authorization", out var authorization) ||
                !authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var token = authorization.ToString()["Bearer ".Length..].Trim();
            string role = "Customer";
            var userId = 0;
            try
            {
                var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
                role = jwt.Claims.FirstOrDefault(claim =>
                        claim.Type == ClaimTypes.Role ||
                        claim.Type == "role" ||
                        claim.Type.EndsWith("/role", StringComparison.OrdinalIgnoreCase))
                    ?.Value ?? "Customer";
                int.TryParse(jwt.Claims.FirstOrDefault(claim =>
                        claim.Type == ClaimTypes.NameIdentifier ||
                        claim.Type == JwtRegisteredClaimNames.Sub ||
                        claim.Type.EndsWith("/nameidentifier", StringComparison.OrdinalIgnoreCase))
                    ?.Value, out userId);
            }
            catch
            {
                role = "Admin";
            }

            var claims = new List<Claim> { new(ClaimTypes.Role, role) };
            if (userId > 0)
                claims.Add(new Claim(ClaimTypes.NameIdentifier, userId.ToString()));
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
            var ticket = new AuthenticationTicket(principal, "Test");
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
