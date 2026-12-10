using RoyalStore.API.Authorization;
using RoyalStore.API.Extensions;
using RoyalStore.API.Middleware;
using RoyalStore.Infrastructure;
using RoyalStore.Infrastructure.Seed;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.ConfigureSerilog();

builder.Services.AddOpenApi();

builder.Services.InstallServicesFromAssemblies(
    builder.Configuration,
    typeof(AssemblyReference).Assembly,
    typeof(RoyalStore.Application.AssemblyReference).Assembly);

var app = builder.Build();

// First: everything after it (logging, rate limits, sessions) must see the real client IP.
app.UseForwardedHeaders();

app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

app.UseCors("frontend");

if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.UseRateLimiter();

await PiiEncryptionBackfillSeeder.BackfillAsync(app.Services);
await DatabaseSeeder.SeedRolesAsync(app.Services);
await ExpenseCategorySeeder.SeedDefaultsForExistingTenantsAsync(app.Services);
await UnitMeasureOptionSeeder.SeedDefaultsForExistingTenantsAsync(app.Services);
await PriceListBackfillSeeder.BackfillAsync(app.Services);
await BillingCatalogSeeder.SeedAsync(app.Services);

app.UseAuthentication();
app.UseMiddleware<LogEnrichmentMiddleware>();
app.UseMiddleware<AuthorizationAuditMiddleware>();
app.UseAuthorization();
app.UseMiddleware<SubscriptionAccessMiddleware>();

app.RegisterEndpointDefinitions();

app.Run();
