using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Billing;

/// <summary>
/// A provider webhook event already handled (table <c>StripeWebhookEventsProcessed</c>). Its id is unique, so a
/// redelivered event is recognised and skipped. Platform data: an event is matched to a store only while handled.
/// </summary>
public sealed class StripeWebhookEvent : Entity
{
    public const int EventIdMaxLength = 255;
    public const int TypeMaxLength = 100;

    /// <summary>Stripe's <c>evt_…</c>.</summary>
    public string EventId { get; private set; } = string.Empty;
    public string Type { get; private set; } = string.Empty;
    public Guid? TenantId { get; private set; }
    public WebhookEventOutcome Outcome { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public DateTimeOffset ProcessedAt { get; private set; }

    private StripeWebhookEvent() : base(Guid.NewGuid()) { }

    public StripeWebhookEvent(string eventId, string type, Guid? tenantId, WebhookEventOutcome outcome,
        DateTimeOffset occurredAt, DateTimeOffset processedAt) : base(Guid.NewGuid())
    {
        EventId = eventId;
        Type = type.Length > TypeMaxLength ? type[..TypeMaxLength] : type;
        TenantId = tenantId;
        Outcome = outcome;
        OccurredAt = occurredAt;
        ProcessedAt = processedAt;
    }
}
