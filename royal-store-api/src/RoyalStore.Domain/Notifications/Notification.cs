using System.Text.Json;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Notifications;

/// <summary>
/// Something that happened in a store and is worth telling its people, stored once. Who is told, on which
/// channel and when they read it are its <see cref="Deliveries"/>.
/// <para>
/// Its identity is the event, not the row: the same <see cref="Type"/> about the same <see cref="SourceId"/> on
/// the same <see cref="OccurredOn"/> is the same notification, and a unique index holds that. Whoever creates
/// notifications can therefore run again at any time.
/// </para>
/// </summary>
public sealed class Notification : Entity, IAuditableEntity
{
    private static readonly JsonSerializerOptions DataJson = new(JsonSerializerDefaults.Web);

    private readonly List<NotificationDelivery> _deliveries = [];

    public Guid TenantId { get; private set; }
    public NotificationType Type { get; private set; }

    /// <summary>With <see cref="SourceId"/>, the record that caused it and that opening it leads to.</summary>
    public NotificationSourceType SourceType { get; private set; }

    public Guid SourceId { get; private set; }

    /// <summary>The store's calendar day the event belongs to. A date, not an instant: a birthday is the same day
    /// in every time zone it is read from.</summary>
    public DateOnly OccurredOn { get; private set; }

    /// <summary>JSON object with what the text of this <see cref="Type"/> needs, as it was when the event
    /// happened. Never contact data: those stay encrypted in the source.</summary>
    public string Data { get; private set; } = "{}";

    public IReadOnlyList<NotificationDelivery> Deliveries => _deliveries.AsReadOnly();

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private Notification() : base(Guid.NewGuid()) { }

    private Notification(Guid tenantId, NotificationType type, NotificationSourceType sourceType, Guid sourceId,
        DateOnly occurredOn, string data)
        : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        Type = type;
        SourceType = sourceType;
        SourceId = sourceId;
        OccurredOn = occurredOn;
        Data = data;
    }

    /// <param name="hasPhone">Whether there is a number to call; the number itself is not kept here.</param>
    /// <param name="birthday">The day of this year's birthday, not the birth date.</param>
    public static Result<Notification> CustomerBirthday(
        Guid tenantId, Guid customerId, string customerName, bool hasPhone, DateOnly birthday) =>
        Create(tenantId, NotificationType.CustomerBirthday, NotificationSourceType.Customer, customerId, birthday,
            new { customerName, hasPhone });

    /// <param name="openedOn">The store's day the shift was opened, and closed at its end.</param>
    /// <param name="operatorName">Who operated it, for whoever confirms it in their place.</param>
    public static Result<Notification> CashShiftPendingValidation(
        Guid tenantId, Guid shiftId, DateOnly openedOn, string? operatorName) =>
        Create(tenantId, NotificationType.CashShiftPendingValidation, NotificationSourceType.CashShift, shiftId,
            openedOn, new { operatorName });

    private static Result<Notification> Create(Guid tenantId, NotificationType type,
        NotificationSourceType sourceType, Guid sourceId, DateOnly occurredOn, object data)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("notification.tenant_required", "Tenant identifier is required.");

        if (sourceId == Guid.Empty)
            return Error.Validation("notification.source_required", "The record that caused it is required.");

        return new Notification(tenantId, type, sourceType, sourceId, occurredOn,
            JsonSerializer.Serialize(data, DataJson));
    }

    /// <summary>Puts it in each person's in-app inbox, once. There is nothing to send, so it counts as sent now.</summary>
    public void DeliverInApp(IEnumerable<string> userIds, DateTimeOffset now)
    {
        var already = _deliveries.Where(d => d.Channel == NotificationChannel.InApp).Select(d => d.UserId).ToHashSet();

        foreach (var userId in userIds.Where(already.Add))
            _deliveries.Add(new NotificationDelivery(TenantId, Id, userId, NotificationChannel.InApp, sentAt: now));
    }
}
