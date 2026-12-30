using System.Globalization;

namespace Net.Code.Qr.Tests;

public sealed class EpcPaymentTests
{
    private static EpcPayment Valid() => new() { Name = "Co-Creative BV", Iban = Iban.Parse("BE71 0961 2345 6769") };

    [Test]
    public async Task An_invoice_with_a_belgian_communication_is_read_back()
    {
        var payment = Valid() with { Amount = 121m, Remittance = BelgianStructuredCommunication.Parse("+++090/9337/55493+++") };

        var code = payment.ToQrCode();

        await Assert.That(Decoder.Read(code).Text).IsEqualTo("BCD\n002\n1\nSCT\n\nCo-Creative BV\nBE71096123456769\nEUR121.00\n\n+++090/9337/55493+++");
        await Assert.That(code.ErrorCorrection).IsEqualTo(QrErrorCorrection.Medium);
    }

    [Test]
    public async Task Every_field_has_its_line()
    {
        var payment = Valid() with
        {
            Version = EpcVersion.V001,
            Bic = Bic.Parse("GKCCBEBB"),
            Amount = 12.5m,
            Purpose = "GDDS",
            Remittance = EpcRemittance.Unstructured("Invoice 7"),
            Information = "Thank you",
        };

        await Assert.That(payment.ToPayload()).IsEqualTo("BCD\n001\n1\nSCT\nGKCCBEBB\nCo-Creative BV\nBE71096123456769\nEUR12.50\nGDDS\n\nInvoice 7\nThank you");
    }

    [Test]
    public async Task A_creditor_reference_is_structured()
    {
        var payment = Valid() with { Remittance = CreditorReference.Parse("RF18 5390 0754 7034") };
        await Assert.That(payment.ToPayload()).EndsWith("\n\n\nRF18539007547034");
    }

    [Test]
    public async Task The_amount_is_the_same_in_every_culture()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("nl-BE");
            await Assert.That((Valid() with { Amount = 1234.5m }).ToPayload()).EndsWith("EUR1234.50");
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Test]
    public async Task Every_character_set_is_written_in_its_own_bytes()
    {
        foreach (var characterSet in Enum.GetValues<EpcCharacterSet>())
        {
            await Assert.That((Valid() with { CharacterSet = characterSet }).ToQrCode().Version).IsLessThanOrEqualTo(13);
        }

        var payment = Valid() with { Name = "Café", CharacterSet = EpcCharacterSet.Iso8859_1 };
        var bytes = ((IList<byte[]>)Decoder.Read(payment.ToQrCode()).ResultMetadata[ZXing.ResultMetadataType.BYTE_SEGMENTS]).Single();
        await Assert.That(bytes.Contains((byte)0xE9)).IsTrue();
    }

    [Test]
    public async Task Every_error_is_reported_at_once()
    {
        var errors = (Valid() with { Iban = default, Amount = 0 }).Validate();
        await Assert.That(errors.Select(e => $"{e.Field} {e.Code}")).IsEquivalentTo(["Iban Required", "Amount OutOfRange"]);
    }

    [Test]
    public async Task An_invalid_payment_never_becomes_a_code()
    {
        await Assert.That(() => (Valid() with { Name = " " }).ToQrCode()).Throws<EpcValidationException>().WithMessageContaining("Name is required");
    }

    [Test]
    [Arguments("0.01", null)]
    [Arguments("999999999.99", null)]
    [Arguments("12.5000", null)]
    [Arguments("0", EpcValidationErrorCode.OutOfRange)]
    [Arguments("0.009", EpcValidationErrorCode.OutOfRange)]
    [Arguments("-1", EpcValidationErrorCode.OutOfRange)]
    [Arguments("1000000000", EpcValidationErrorCode.OutOfRange)]
    [Arguments("1.005", EpcValidationErrorCode.InvalidFormat)]
    public async Task The_amount_is_checked(string amount, EpcValidationErrorCode? code)
    {
        await Assert.That(Only(Valid() with { Amount = decimal.Parse(amount, CultureInfo.InvariantCulture) })).IsEqualTo(code);
    }

    [Test]
    public async Task Texts_are_checked()
    {
        await Assert.That(Only(Valid() with { Name = new string('a', 70) })).IsNull();
        await Assert.That(Only(Valid() with { Name = new string('a', 71) })).IsEqualTo(EpcValidationErrorCode.TooLong);
        await Assert.That(Only(Valid() with { Name = "a\nb" })).IsEqualTo(EpcValidationErrorCode.UnsupportedCharacters);
        await Assert.That(Only(Valid() with { Name = "Ω", CharacterSet = EpcCharacterSet.Iso8859_1 })).IsEqualTo(EpcValidationErrorCode.UnsupportedCharacters);
        await Assert.That(Only(Valid() with { Remittance = EpcRemittance.Unstructured(new string('x', 140)) })).IsNull();
        await Assert.That(Only(Valid() with { Remittance = EpcRemittance.Unstructured(new string('x', 141)) })).IsEqualTo(EpcValidationErrorCode.TooLong);
        await Assert.That(Only(Valid() with { Remittance = EpcRemittance.Unstructured(" ") })).IsEqualTo(EpcValidationErrorCode.Required);
        await Assert.That(Only(Valid() with { Information = new string('x', 71) })).IsEqualTo(EpcValidationErrorCode.TooLong);
        await Assert.That(Only(Valid() with { Purpose = "GDDSX" })).IsEqualTo(EpcValidationErrorCode.InvalidFormat);
    }

    [Test]
    public async Task Values_made_without_a_check_are_found()
    {
        await Assert.That(Only(Valid() with { Iban = new Iban("BE72096123456769") })).IsEqualTo(EpcValidationErrorCode.InvalidFormat);
        await Assert.That(Only(Valid() with { Bic = new Bic("GKCC") })).IsEqualTo(EpcValidationErrorCode.InvalidFormat);
        await Assert.That(() => EpcRemittance.Structured(new CreditorReference("RF00"))).Throws<ArgumentException>();
    }

    [Test]
    public async Task Only_version_001_requires_a_bic()
    {
        await Assert.That(Only(Valid())).IsNull();
        await Assert.That(Only(Valid() with { Version = EpcVersion.V001 })).IsEqualTo(EpcValidationErrorCode.Required);
        await Assert.That(Only(Valid() with { Version = (EpcVersion)3 })).IsEqualTo(EpcValidationErrorCode.UnsupportedValue);
        await Assert.That(Only(Valid() with { CharacterSet = (EpcCharacterSet)9 })).IsEqualTo(EpcValidationErrorCode.UnsupportedValue);
    }

    [Test]
    public async Task A_payload_of_more_than_331_bytes_is_refused()
    {
        var payment = Valid() with { Name = new string('é', 70), Remittance = EpcRemittance.Unstructured(new string('é', 140)) };
        await Assert.That(Only(payment)).IsEqualTo(EpcValidationErrorCode.PayloadTooLarge);
    }

    [Test]
    [Arguments("+++090/9337/55493+++", EpcRemittanceKind.BelgianStructuredCommunication)]
    [Arguments("RF18 5390 0754 7034", EpcRemittanceKind.CreditorReference)]
    [Arguments("Invoice 7", null)]
    [Arguments(null, null)]
    public async Task A_structured_reference_is_recognized(string? text, EpcRemittanceKind? kind)
    {
        await Assert.That(EpcRemittance.TryParseStructured(text, out var remittance)).IsEqualTo(kind is not null);
        await Assert.That(remittance?.Kind).IsEqualTo(kind);
    }

    [Test]
    public async Task The_default_values_are_not_valid_and_have_no_text()
    {
        await Assert.That((default(Iban).IsValid(), default(Bic).IsValid(), default(CreditorReference).IsValid())).IsEqualTo((false, false, false));
        await Assert.That($"{default(Iban)}{default(Iban):F}{default(Bic)}{default(CreditorReference):F}").IsEqualTo("");
    }

    private static EpcValidationErrorCode? Only(EpcPayment payment) => payment.Validate().SingleOrDefault()?.Code;
}
