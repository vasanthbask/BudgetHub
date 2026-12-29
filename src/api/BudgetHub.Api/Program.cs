using BudgetHub.Api.Endpoints;
using BudgetHub.Api.OpenApi;
using BudgetHub.Api.Security;
using BudgetHub.Infrastructure;
using BudgetHub.Infrastructure.Identity;
using BudgetHub.Infrastructure.KeyVault;
using BudgetHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Scalar.AspNetCore;
using BudgetHub.Infrastructure.Email;

var builder = WebApplication.CreateBuilder(args);

var isDevelopment = builder.Environment.IsDevelopment();

// "migrate" updates the database and stops. It needs no Key Vault, because the connection has no password.
if (args is ["migrate"])
{
    await DatabaseMigrator.RunAsync(builder.Configuration.GetConnectionString("BudgetDb")
        ?? throw new InvalidOperationException("Connection string 'BudgetDb' is not configured."));
    return;
}

// Added last, so Key Vault values override every other source.
var keyVault = KeyVaultAccess.Create(builder.Configuration["KeyVault:Uri"], isDevelopment);
if (keyVault is not null)
{
    builder.Configuration.AddAzureKeyVault(keyVault.Uri, keyVault.Credential);
}

var connectionString = builder.Configuration.GetConnectionString("BudgetDb");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Connection string 'BudgetDb' is not configured.");
}

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddAuth(keyVault);
builder.Services.AddEmail(builder.Configuration, isDevelopment);
builder.Services.AddRateLimits();
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi("v1", options => options.AddDocumentTransformer<BearerSecurityTransformer>());
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database", tags: ["ready"]);

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // Malformed requests are the caller's mistake, not a server error.
    StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
        ? badRequest.StatusCode
        : StatusCodes.Status500InternalServerError
});
app.UseStatusCodePages();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("BudgetHub API"));
}

// Live: the process is responding. It runs no dependency checks.
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

// Ready: the database can be reached.
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.MapSystemEndpoints();
app.MapAuthEndpoints();
app.MapProfileEndpoints();
app.MapBudgetEndpoints();
app.MapUserEndpoints();

app.Run();