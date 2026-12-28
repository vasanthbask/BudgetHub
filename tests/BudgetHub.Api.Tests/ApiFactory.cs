using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BudgetHub.Api.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        // Tests must never reach the real vault, database or email service.
        builder.UseSetting("KeyVault:Uri", "");
        builder.UseSetting("Email:Endpoint", "");
        builder.UseSetting("ConnectionStrings:BudgetDb", "Server=localhost;Database=NotUsed");
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(key.ExportPkcs8PrivateKey()));
    }
}