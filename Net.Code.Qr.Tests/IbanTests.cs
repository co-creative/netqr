namespace Net.Code.Qr.Tests;

public sealed class IbanTests
{
    [Test]
    [Arguments("DE89370400440532013000", true)]
    [Arguments("GB82WEST12345698765432", true)]
    [Arguments("FR1420041010050500013M02606", true)]
    [Arguments("AD1200012030200359100100", true)]
    [Arguments("invalid-iban", false)]
    [Arguments("", false)]
    [Arguments(null, false)]
    [Arguments("DE89370400440532013001", false)] // Invalid checksum
    public async Task TryParse_ShouldReturnCorrectResult(string? input, bool expectedValid)
    {
        var result = Iban.TryParse(input, out var iban);

        await Assert.That(result).IsEqualTo(expectedValid);
        if (expectedValid)
        {
            await Assert.That(iban.IsValid()).IsTrue();
        }
    }

    [Test]
    [Arguments("de89370400440532013000", "DE89370400440532013000")] // Normalize to uppercase
    [Arguments("DE89 3704 0044 0532 0130 00", "DE89370400440532013000")] // Remove spaces
    public async Task TryParse_ShouldNormalizeInput(string input, string expectedNormalized)
    {
        var result = Iban.TryParse(input, out var iban);

        await Assert.That(result).IsTrue();
        await Assert.That(iban.Value).IsEqualTo(expectedNormalized);
    }

    [Test]
    public async Task Parse_WithValidIban_ShouldReturnIban()
    {
        var validIban = "DE89370400440532013000";

        var iban = Iban.Parse(validIban);

        await Assert.That(iban.Value).IsEqualTo(validIban);
        await Assert.That(iban.IsValid()).IsTrue();
    }

    [Test]
    public async Task Parse_WithInvalidIban_ShouldThrowFormatException()
    {
        var invalidIban = "invalid-iban";

        await Assert.That(() => Iban.Parse(invalidIban)).Throws<FormatException>();
    }

    [Test]
    [Arguments("DE89370400440532013000", "F", "DE89 3704 0044 0532 0130 00")]
    [Arguments("DE89370400440532013000", "N", "DE89370400440532013000")]
    [Arguments("DE89370400440532013000", null, "DE89370400440532013000")]
    public async Task ToString_WithDifferentFormats_ShouldReturnExpectedFormat(string ibanValue, string? format, string expected)
    {
        var iban = new Iban(ibanValue);

        var result = format != null ? iban.ToString(format) : iban.ToString();

        await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    [Arguments("DE89370400440532013000")]
    [Arguments("GB82WEST12345698765432")]
    [Arguments("FR1420041010050500013M02606")]
    public async Task IsValid_WithValidIban_ShouldReturnTrue(string validIban)
    {
        var result = Iban.IsValid(validIban);

        await Assert.That(result).IsTrue();
    }

    [Test]
    [Arguments("invalid-iban")]
    [Arguments("DE89370400440532013001")] // Invalid checksum
    [Arguments("")]
    public async Task IsValid_WithInvalidIban_ShouldReturnFalse(string invalidIban)
    {
        var result = Iban.IsValid(invalidIban);

        await Assert.That(result).IsFalse();
    }
}
