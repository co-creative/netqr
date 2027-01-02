using System.Diagnostics.CodeAnalysis;
using Net.Code.Identifiers;
using Net.Code.Identifiers.Belgium;

namespace Net.Code.EpcQr;

/// <summary>Kind of remittance information in an EPC payment.</summary>
public enum EpcRemittanceKind
{
    /// <summary>Free text, written to the unstructured remittance line (max 140 characters).</summary>
    Unstructured,

    /// <summary>ISO 11649 RF creditor reference, written to the structured remittance line.</summary>
    CreditorReference,

    /// <summary>Belgian structured communication (OGM/VCS, +++xxx/xxxx/xxxxx+++), written to the structured remittance line.</summary>
    StructuredCommunication,
}

/// <summary>
/// Remittance information of an EPC payment: either structured (RF creditor reference or Belgian structured
/// communication) or unstructured free text, never both.
/// </summary>
public sealed record EpcRemittance
{
    private EpcRemittance(EpcRemittanceKind kind, string value)
    {
        Kind = kind;
        Value = value;
    }

    /// <summary>The kind of remittance information.</summary>
    public EpcRemittanceKind Kind { get; }

    /// <summary>The value as written to the payload (normalized for structured references).</summary>
    public string Value { get; }

    /// <summary>True for an RF creditor reference or a Belgian structured communication.</summary>
    public bool IsStructured => Kind != EpcRemittanceKind.Unstructured;

    /// <summary>Free-text remittance information. Validated on <see cref="EpcPayment.Validate"/> (1 to 140 characters).</summary>
    public static EpcRemittance Unstructured(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new EpcRemittance(EpcRemittanceKind.Unstructured, text);
    }

    /// <summary>An ISO 11649 RF creditor reference, written in electronic format (no spaces).</summary>
    public static EpcRemittance Structured(CreditorReference reference)
    {
        if (reference.IsEmpty) throw new ArgumentException("The creditor reference is empty.", nameof(reference));
        return new EpcRemittance(EpcRemittanceKind.CreditorReference, reference.Value);
    }

    /// <summary>A Belgian structured communication, written as +++xxx/xxxx/xxxxx+++.</summary>
    public static EpcRemittance Structured(StructuredCommunication communication)
    {
        if (communication.IsEmpty) throw new ArgumentException("The structured communication is empty.", nameof(communication));
        return new EpcRemittance(EpcRemittanceKind.StructuredCommunication, communication.ToString("F"));
    }

    /// <summary>The reference as structured remittance information.</summary>
    /// <exception cref="ArgumentException">The reference is <c>default</c>.</exception>
    public static implicit operator EpcRemittance(CreditorReference reference) => Structured(reference);

    /// <summary>The communication as structured remittance information.</summary>
    /// <exception cref="ArgumentException">The communication is <c>default</c>.</exception>
    public static implicit operator EpcRemittance(StructuredCommunication communication) => Structured(communication);

    /// <summary>
    /// Parses a structured reference: a Belgian structured communication (+++xxx/xxxx/xxxxx+++, ***…***, or
    /// xxx/xxxx/xxxxx) or an RF creditor reference (RF18 5390 0754 7034).
    /// </summary>
    public static bool TryParseStructured(string? value, [NotNullWhen(true)] out EpcRemittance? remittance)
    {
        // Twelve digits without slashes can be any other number, such as that of an invoice.
        if (value?.Contains('/') == true && StructuredCommunication.TryParse(value, out var ogm))
        {
            remittance = Structured(ogm);
            return true;
        }

        if (CreditorReference.TryParse(value, out var rf))
        {
            remittance = Structured(rf);
            return true;
        }

        remittance = null;
        return false;
    }

    /// <summary>Parses a structured reference; see <see cref="TryParseStructured"/>.</summary>
    public static EpcRemittance ParseStructured(string value)
        => TryParseStructured(value, out var remittance)
            ? remittance
            : throw new FormatException("Not a valid Belgian structured communication or RF creditor reference.");
}
