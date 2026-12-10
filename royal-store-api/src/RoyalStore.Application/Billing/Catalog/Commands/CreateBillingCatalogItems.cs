using MediatR;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Billing.DTOs;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Billing.Catalog.Commands;

/// <summary>A plan whose recurring price already exists at Stripe. A new default replaces the previous one.</summary>
public sealed record CreateSubscriptionPlanCommand(
    string Code, string Name, string StripePriceId, long AmountInCents, int TrialDays, bool IsDefault)
    : IRequest<Result<PlanResponse>>;

public sealed class CreateSubscriptionPlanCommandHandler(
    IBillingCatalogRepository catalog, IBillingAuditLog audit, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateSubscriptionPlanCommand, Result<PlanResponse>>
{
    public async Task<Result<PlanResponse>> Handle(CreateSubscriptionPlanCommand command, CancellationToken ct)
    {
        var created = SubscriptionPlan.Create(command.Code, command.Name, command.StripePriceId,
            command.AmountInCents, command.TrialDays, command.IsDefault);
        if (created.IsFailure)
            return created.Error;

        var plan = created.Value;
        if (await catalog.PlanCodeExistsAsync(plan.Code, ct))
            return Error.Conflict("billing_plan.code_taken", "A plan with this code already exists.");

        if (plan.IsDefault)
        {
            foreach (var other in await catalog.GetPlansAsync(ct))
                other.ClearDefault();
        }

        await catalog.AddPlanAsync(plan, ct);
        await unitOfWork.SaveChangesAsync(ct);

        audit.Record(Guid.Empty, "catalog.plan_created",
            $"plan={plan.Code} amountInCents={plan.AmountInCents} trialDays={plan.TrialDays} default={plan.IsDefault}");
        return PlanResponse.From(plan);
    }
}

/// <summary>An integration add-on whose recurring price already exists at Stripe.</summary>
public sealed record CreateIntegrationAddonCommand(
    string Code, string Name, string? Description, string StripePriceId, long AmountInCents)
    : IRequest<Result<AddonCatalogItemResponse>>;

public sealed class CreateIntegrationAddonCommandHandler(
    IBillingCatalogRepository catalog, IBillingAuditLog audit, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateIntegrationAddonCommand, Result<AddonCatalogItemResponse>>
{
    public async Task<Result<AddonCatalogItemResponse>> Handle(CreateIntegrationAddonCommand command, CancellationToken ct)
    {
        var created = IntegrationAddon.Create(command.Code, command.Name, command.Description,
            command.StripePriceId, command.AmountInCents);
        if (created.IsFailure)
            return created.Error;

        var addon = created.Value;
        if (await catalog.AddonCodeExistsAsync(addon.Code, ct))
            return Error.Conflict("billing_addon.code_taken", "An integration with this code already exists.");

        await catalog.AddAddonAsync(addon, ct);
        await unitOfWork.SaveChangesAsync(ct);

        audit.Record(Guid.Empty, "catalog.addon_created", $"addon={addon.Code} amountInCents={addon.AmountInCents}");
        return AddonCatalogItemResponse.From(addon);
    }
}

/// <summary>A coupon, created at Stripe first: it is saved only once the provider has it.</summary>
public sealed record CreateCouponCommand(
    string Code, string Name, CouponKind Kind, decimal? PercentOff, long? AmountOffInCents,
    CouponDuration Duration, int? DurationInMonths, bool IsStackable,
    DateTimeOffset? ValidFrom, DateTimeOffset? ValidUntil)
    : IRequest<Result<CouponResponse>>;

public sealed class CreateCouponCommandHandler(
    IBillingCatalogRepository catalog, IBillingGateway gateway, IBillingAuditLog audit, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateCouponCommand, Result<CouponResponse>>
{
    public async Task<Result<CouponResponse>> Handle(CreateCouponCommand command, CancellationToken ct)
    {
        var created = Coupon.Create(command.Code, command.Name, command.Kind, command.PercentOff,
            command.AmountOffInCents, command.Duration, command.DurationInMonths, command.IsStackable,
            command.ValidFrom, command.ValidUntil);
        if (created.IsFailure)
            return created.Error;

        var coupon = created.Value;
        if (await catalog.GetCouponByCodeAsync(coupon.Code, ct) is not null)
            return Error.Conflict("coupon.code_taken", "A coupon with this code already exists.");

        var providerId = await gateway.CreateCouponAsync(new CouponDefinition(coupon.Id, coupon.Code, coupon.Name,
            coupon.PercentOff, coupon.AmountOffInCents, coupon.Currency, coupon.Duration, coupon.DurationInMonths), ct);
        if (providerId.IsFailure)
            return providerId.Error;

        coupon.LinkStripeCoupon(providerId.Value);
        await catalog.AddCouponAsync(coupon, ct);
        await unitOfWork.SaveChangesAsync(ct);

        audit.Record(Guid.Empty, "catalog.coupon_created",
            $"coupon={coupon.Code} kind={coupon.Kind} percentOff={coupon.PercentOff} " +
            $"amountOffInCents={coupon.AmountOffInCents} duration={coupon.Duration} months={coupon.DurationInMonths} " +
            $"stackable={coupon.IsStackable}");
        return CouponResponse.From(coupon);
    }
}
