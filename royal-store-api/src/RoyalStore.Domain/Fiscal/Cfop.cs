using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Fiscal;

/// <summary>
/// A CFOP (Código Fiscal de Operações e Prestações) of the official table, with the indicators the invoice layout
/// publishes for it. Global reference data, as <see cref="IbsCbsCst"/>: no TenantId, loaded straight into the database
/// (see specs/074-cfop/load.sql). The application only reads it.
/// </summary>
public sealed class Cfop : Entity
{
    public const int CodeLength = 4;

    public string Code { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;

    /// <summary>The explanatory note: which operations are classified under the code.</summary>
    public string Note { get; private set; } = string.Empty;

    public DateOnly EffectiveStart { get; private set; }

    /// <summary>Last day it can be used; null while there is no end.</summary>
    public DateOnly? EffectiveEnd { get; private set; }

    /// <summary><c>indNFe</c>: may go on an NF-e/NFC-e (false for communication and transport services).</summary>
    public bool IsNfe { get; private set; }

    /// <summary><c>indComunica</c>: provision of a communication service.</summary>
    public bool IsCommunication { get; private set; }

    /// <summary><c>indTransp</c>: provision of a transport service.</summary>
    public bool IsTransport { get; private set; }

    /// <summary><c>indDevol</c>: return of goods (devolução).</summary>
    public bool IsDevolution { get; private set; }

    /// <summary><c>indRetor</c>: goods coming back (retorno).</summary>
    public bool IsReturn { get; private set; }

    /// <summary><c>indAnula</c>: annulment of an amount invoiced by mistake.</summary>
    public bool IsAnnulment { get; private set; }

    /// <summary><c>indRemes</c>: shipment that is not a sale (remessa).</summary>
    public bool IsShipment { get; private set; }

    /// <summary><c>indComb</c>, as published: 0 when the code is not about fuel, 1 or 2 when it is.</summary>
    public short FuelIndicator { get; private set; }

    /// <summary><c>indExcIBSCBS</c>: the operation is outside IBS/CBS.</summary>
    public bool IsIbsCbsExcluded { get; private set; }

    private Cfop() : base(Guid.NewGuid()) { }

    public bool IsInForceOn(DateOnly day) => EffectiveStart <= day && (EffectiveEnd is null || EffectiveEnd >= day);

    public static Result<Cfop> Create(string code, string title, string note, DateOnly effectiveStart,
        DateOnly? effectiveEnd = null, bool isNfe = true)
    {
        if (code is not { Length: CodeLength } || !code.All(char.IsAsciiDigit))
            return Error.Validation("cfop.code_invalid", "The CFOP must have 4 digits.");

        if (string.IsNullOrWhiteSpace(title))
            return Error.Validation("cfop.title_required", "Title is required.");

        if (effectiveEnd < effectiveStart)
            return Error.Validation("cfop.period_invalid", "Effective end must not be before effective start.");

        return new Cfop
        {
            Code = code,
            Title = title.Trim(),
            Note = note.Trim(),
            EffectiveStart = effectiveStart,
            EffectiveEnd = effectiveEnd,
            IsNfe = isNfe,
        };
    }
}
