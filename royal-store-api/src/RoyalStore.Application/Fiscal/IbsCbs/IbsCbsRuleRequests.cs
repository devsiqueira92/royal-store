using MediatR;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Security;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Application.Fiscal.IbsCbs;

public sealed record GetIbsCbsRulesQuery : IRequest<Result<IReadOnlyList<IbsCbsRuleResponse>>>;

/// <param name="Operation">Name of a <see cref="FiscalOperation"/>: <c>sale</c>, <c>saleReturn</c>, <c>gift</c>,
/// <c>transfer</c>.</param>
/// <param name="TaxProfileTemplateId">Null applies to any tax profile.</param>
/// <param name="NcmPrefix">2 to 8 digits; null applies to any NCM.</param>
/// <param name="ClassificationCode">The <c>cClassTrib</c>. The CST comes with it.</param>
public sealed record CreateIbsCbsRuleCommand(
    string Operation, Guid? TaxProfileTemplateId, string? NcmPrefix, string ClassificationCode)
    : IRequest<Result<IbsCbsRuleResponse>>;

/// <inheritdoc cref="CreateIbsCbsRuleCommand"/>
public sealed record UpdateIbsCbsRuleCommand(
    Guid Id, string Operation, Guid? TaxProfileTemplateId, string? NcmPrefix, string ClassificationCode)
    : IRequest<Result<IbsCbsRuleResponse>>;

public sealed record DeleteIbsCbsRuleCommand(Guid Id) : IRequest<Result>;

public sealed class IbsCbsRuleRequestsHandler(
    IIbsCbsRepository repository,
    ITaxProfileTemplateRepository taxProfileRepository,
    IUnitOfWork unitOfWork,
    IUniqueConstraintDetector uniqueConstraintDetector,
    ISecurityAuditService auditService,
    ITenantContext tenantContext,
    ICurrentUserService currentUserService,
    TimeProvider timeProvider)
    : IRequestHandler<GetIbsCbsRulesQuery, Result<IReadOnlyList<IbsCbsRuleResponse>>>,
        IRequestHandler<CreateIbsCbsRuleCommand, Result<IbsCbsRuleResponse>>,
        IRequestHandler<UpdateIbsCbsRuleCommand, Result<IbsCbsRuleResponse>>,
        IRequestHandler<DeleteIbsCbsRuleCommand, Result>
{
    public async Task<Result<IReadOnlyList<IbsCbsRuleResponse>>> Handle(
        GetIbsCbsRulesQuery query, CancellationToken cancellationToken)
    {
        var rules = await repository.GetRulesAsync(ct: cancellationToken);
        return Result<IReadOnlyList<IbsCbsRuleResponse>>.Success([.. rules.Select(IbsCbsRuleResponse.From)]);
    }

    public async Task<Result<IbsCbsRuleResponse>> Handle(
        CreateIbsCbsRuleCommand command, CancellationToken cancellationToken)
    {
        // An unknown name becomes a value the domain refuses.
        ApiNames.TryParse<FiscalOperation>(command.Operation, out var operation);
        var rule = IbsCbsRule.Create(tenantContext.TenantId, operation, command.TaxProfileTemplateId, command.NcmPrefix,
            command.ClassificationCode);
        if (rule.IsFailure)
            return rule.Error;

        await repository.AddRuleAsync(rule.Value, cancellationToken);
        return await SaveAsync(rule.Value, "created", cancellationToken);
    }

    public async Task<Result<IbsCbsRuleResponse>> Handle(
        UpdateIbsCbsRuleCommand command, CancellationToken cancellationToken)
    {
        var rule = await repository.GetRuleAsync(command.Id, cancellationToken);
        if (rule is null)
            return IbsCbsRuleErrors.NotFound;

        ApiNames.TryParse<FiscalOperation>(command.Operation, out var operation);
        var updated = rule.Update(
            operation, command.TaxProfileTemplateId, command.NcmPrefix, command.ClassificationCode);
        if (updated.IsFailure)
            return updated.Error;

        return await SaveAsync(rule, "updated", cancellationToken);
    }

    public async Task<Result> Handle(DeleteIbsCbsRuleCommand command, CancellationToken cancellationToken)
    {
        var rule = await repository.GetRuleAsync(command.Id, cancellationToken);
        if (rule is null)
            return Result.Failure(IbsCbsRuleErrors.NotFound);

        repository.RemoveRule(rule);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await AuditAsync(rule, "deleted", cancellationToken);
        return Result.Success();
    }

    private async Task<Result<IbsCbsRuleResponse>> SaveAsync(
        IbsCbsRule rule, string action, CancellationToken cancellationToken)
    {
        // The repository only sees this store's profiles; the foreign key would take any.
        if (rule.TaxProfileTemplateId is { } profileId
            && await taxProfileRepository.GetByIdAsync(profileId, cancellationToken) is null)
            return Error.Validation("ibs_cbs_rule.tax_profile_not_found", "Tax profile template not found.");

        if (!await repository.IsUsableFromAsync(
                rule.ClassificationCode, FiscalDay.Of(timeProvider.GetUtcNow()), cancellationToken))
            return Error.Validation("ibs_cbs_rule.classification_not_in_force",
                $"The cClassTrib {rule.ClassificationCode} does not exist or is no longer in force.");

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (
            uniqueConstraintDetector.IsUniqueViolation(ex, IbsCbsRuleErrors.ConditionsIndex))
        {
            return IbsCbsRuleErrors.Duplicated;
        }

        await AuditAsync(rule, action, cancellationToken);
        return IbsCbsRuleResponse.From(rule);
    }

    private Task AuditAsync(IbsCbsRule rule, string action, CancellationToken cancellationToken) =>
        auditService.RecordAsync(
            $"ibs_cbs_rule.{action}",
            tenantContext.TenantId,
            $"IBS/CBS rule '{rule.Id}' {action}: {rule.Operation}, cClassTrib {rule.ClassificationCode}.",
            currentUserService.CurrentUserId ?? "unknown",
            cancellationToken);
}
