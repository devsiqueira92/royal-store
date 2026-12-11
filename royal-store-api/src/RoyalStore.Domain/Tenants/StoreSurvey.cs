using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Tenants;

public enum StoreSegment
{
    Clothing = 0,
    Footwear = 1,
    Accessories = 2,
    KidsWear = 3,
    Lingerie = 4,
    Cosmetics = 5,
    Gifts = 6,
    Other = 7,
}

/// <summary>How the store keeps track of its stock before the platform.</summary>
public enum InventoryControlMethod
{
    Spreadsheet = 0,
    Paper = 1,
    ManagementSystem = 2,
    None = 3,
}

/// <summary>Where the store heard of the platform.</summary>
public enum AcquisitionChannel
{
    SocialMedia = 0,
    Referral = 1,
    Google = 2,
    Other = 3,
}

/// <summary>
/// What the store told about itself during onboarding (beta: commercial validation of the product). One per tenant;
/// answering again replaces the answers.
/// </summary>
public sealed class StoreSurvey : Entity, IAuditableEntity
{
    public const int CurrentSystemMaxLength = 100;

    public Guid TenantId { get; private set; }
    public StoreSegment Segment { get; private set; }
    public InventoryControlMethod InventoryControl { get; private set; }
    public bool UsesManagementSystem { get; private set; }

    /// <summary>Which system, when <see cref="UsesManagementSystem"/> and the store said it.</summary>
    public string? CurrentSystem { get; private set; }

    public AcquisitionChannel AcquisitionChannel { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private StoreSurvey() : base(Guid.NewGuid()) { }

    public static Result<StoreSurvey> Create(Guid tenantId, StoreSegment segment,
        InventoryControlMethod inventoryControl, bool usesManagementSystem, string? currentSystem,
        AcquisitionChannel acquisitionChannel)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("store_survey.tenant_required", "Tenant identifier is required.");

        var survey = new StoreSurvey { TenantId = tenantId };
        var update = survey.Update(segment, inventoryControl, usesManagementSystem, currentSystem, acquisitionChannel);
        return update.IsSuccess ? survey : update.Error;
    }

    public Result Update(StoreSegment segment, InventoryControlMethod inventoryControl, bool usesManagementSystem,
        string? currentSystem, AcquisitionChannel acquisitionChannel)
    {
        if (!Enum.IsDefined(segment) || !Enum.IsDefined(inventoryControl) || !Enum.IsDefined(acquisitionChannel))
            return Result.Failure(Error.Validation("store_survey.invalid_answer", "One of the answers is not an option."));

        currentSystem = usesManagementSystem && !string.IsNullOrWhiteSpace(currentSystem) ? currentSystem.Trim() : null;
        if (currentSystem?.Length > CurrentSystemMaxLength)
            return Result.Failure(Error.Validation("store_survey.current_system_too_long",
                $"The system name must not exceed {CurrentSystemMaxLength} characters."));

        Segment = segment;
        InventoryControl = inventoryControl;
        UsesManagementSystem = usesManagementSystem;
        CurrentSystem = currentSystem;
        AcquisitionChannel = acquisitionChannel;
        return Result.Success();
    }
}
