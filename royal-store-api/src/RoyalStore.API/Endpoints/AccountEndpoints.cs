using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Options;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Accounts.Billing.Commands.SaveBillingProfile;
using RoyalStore.Application.Accounts.Billing.Queries.GetBillingProfile;
using RoyalStore.Application.Accounts.Billing.Queries.GetInvoices;
using RoyalStore.Application.Accounts.DataExport.Queries.GetMyDataExport;
using RoyalStore.Application.Accounts.Deletion.Commands.RequestAccountDeletion;
using RoyalStore.Application.Accounts.Preferences.Commands.CreateMyPreferences;
using RoyalStore.Application.Accounts.Preferences.Commands.UpdateMyPreferences;
using RoyalStore.Application.Accounts.Preferences.Queries.GetMyPreferences;
using RoyalStore.Application.Accounts.Profile.Commands.UpdateMyPersonalData;
using RoyalStore.Application.Accounts.Profile.Queries.GetMyAccountProfile;
using RoyalStore.Application.Accounts.Security.Commands.EndOtherSessions;
using RoyalStore.Application.Accounts.Security.Queries.GetMySecurityActivity;
using RoyalStore.Application.Accounts.Security.Queries.GetMySessions;
using RoyalStore.Application.Accounts.StoreSurveys.Commands.SaveStoreSurvey;
using RoyalStore.Application.Accounts.StoreSurveys.Queries.GetStoreSurvey;
using RoyalStore.Application.Options;
using RoyalStore.Domain.Const;

namespace RoyalStore.API.Endpoints;

/// <summary>The signed-in user's account page (068). Everything is "me"-scoped; billing is the store's.</summary>
public sealed class AccountEndpoints : IEndpointDefinition
{
    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/account").WithTags("Account").RequireAuthorization().AllowWhenReadOnly();

        // Profile
        routes.MapGet("profile", GetProfile);
        routes.MapPut("profile", UpdateProfile);

        // Data subject access / portability (LGPD Art. 18, II and V): a JSON file, generated on request.
        routes.MapGet("data-export", ExportMyData);

        // Security
        routes.MapGet("sessions", GetSessions);
        routes.MapPost("sessions/end-others", EndOtherSessions);
        routes.MapGet("activity", GetActivity);

        // Subscription — the store's fiscal data and invoices belong to its admin.
        routes.MapGet("billing-profile", GetBillingProfile).RequireAuthorization(PolicyNames.Admin);
        routes.MapPut("billing-profile", SaveBillingProfile).RequireAuthorization(PolicyNames.Admin);
        routes.MapGet("invoices", GetInvoices).RequireAuthorization(PolicyNames.Admin);

        // Onboarding survey (beta) — about the store, answered by its admin.
        routes.MapGet("store-survey", GetStoreSurvey).RequireAuthorization(PolicyNames.Admin);
        routes.MapPut("store-survey", SaveStoreSurvey).RequireAuthorization(PolicyNames.Admin);

        // Preferences
        routes.MapGet("preferences", GetPreferences);
        routes.MapPost("preferences", CreatePreferences);
        routes.MapPut("preferences", UpdatePreferences);

        // Account
        routes.MapPost("deletion", RequestDeletion);
    }

    private static readonly JsonSerializerOptions ExportJsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    private static async Task<IResult> ExportMyData(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetMyDataExportQuery(), ct);
        return result.ToHttpResult(export => TypedResults.File(
            JsonSerializer.SerializeToUtf8Bytes(export, ExportJsonOptions),
            "application/json",
            $"meus-dados-{export.ExportedAt:yyyy-MM-dd}.json"));
    }

    private static async Task<IResult> GetProfile(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetMyAccountProfileQuery(), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> UpdateProfile(
        IMediator mediator, UpdateMyPersonalDataCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetSessions(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetMySessionsQuery(), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> EndOtherSessions(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new EndOtherSessionsCommand(), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetActivity(int? limit, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(
            new GetMySecurityActivityQuery(limit ?? GetMySecurityActivityQuery.DefaultLimit), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    /// <summary>204 while the store has not filled its billing profile in yet.</summary>
    private static async Task<IResult> GetBillingProfile(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetBillingProfileQuery(), ct);
        return result.ToHttpResult(r => r is null ? TypedResults.NoContent() : TypedResults.Ok(r));
    }

    private static async Task<IResult> GetStoreSurvey(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetStoreSurveyQuery(), ct);
        return result.ToHttpResult(r => r is null ? TypedResults.NoContent() : TypedResults.Ok(r));
    }

    private static async Task<IResult> SaveStoreSurvey(
        IMediator mediator, SaveStoreSurveyCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> SaveBillingProfile(
        IMediator mediator, SaveBillingProfileCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetInvoices(int? limit, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetInvoicesQuery(limit ?? GetInvoicesQuery.DefaultLimit), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    /// <summary>204 until the user saves their preferences once (the page shows defaults).</summary>
    private static async Task<IResult> GetPreferences(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetMyPreferencesQuery(), ct);
        return result.ToHttpResult(r => r is null ? TypedResults.NoContent() : TypedResults.Ok(r));
    }

    private static async Task<IResult> CreatePreferences(
        IMediator mediator, CreateMyPreferencesCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(r => TypedResults.Created("/api/account/preferences", r));
    }

    private static async Task<IResult> UpdatePreferences(
        IMediator mediator, UpdateMyPreferencesCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    /// <summary>202: accepted now, executed when the grace period ends. Signs the caller out.</summary>
    private static async Task<IResult> RequestDeletion(
        IMediator mediator,
        RequestAccountDeletionCommand command,
        HttpContext httpContext,
        IOptions<AuthCookieOptions> authCookieOptions,
        CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(r =>
        {
            httpContext.Response.ClearAuthCookie(authCookieOptions.Value);
            return TypedResults.Accepted("/api/account/deletion", r);
        });
    }
}
