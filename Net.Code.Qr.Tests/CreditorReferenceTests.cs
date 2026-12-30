using System.ComponentModel;

namespace Net.Code.Qr.Tests;

public sealed class CreditorReferenceTests
{
    [Test]
    [Arguments("RF18539007547034", true)] // Example from ISO spec
    [Arguments("RF18000000000539007547034", true)] // Padded version from ISO spec
    [Arguments("RF18 5390 0754 7034", true)] // With spaces (should be normalized)
    [Arguments("rf18539007547034", true)] // Lowercase (should be normalized)
    [Arguments("RF741", true)] // Minimum valid: RF + check digits + 1 reference char (correct checksum for "1")
    public async Task TryParse_WithValidCreditorReference_ShouldReturnTrue(string input, bool expected)
    {
        var result = CreditorReference.TryParse(input, out var cr);

        await Assert.That(result).IsEqualTo(expected);
        if (expected)
        {
            await Assert.That(cr.IsValid()).IsTrue();
        }
    }

    [Test]
    [Arguments("RF19539007547034", false)] // Invalid checksum (should be RF18)
    [Arguments("RF00539007547034", false)] // Invalid check digits (00-01 not allowed)
    [Arguments("RF01539007547034", false)] // Invalid check digits (00-01 not allowed)
    [Arguments("RF99539007547034", false)] // Invalid check digits (99 not allowed)
    [Arguments("AB18539007547034", false)] // Must start with RF
    [Arguments("RF18", false)] // Too short (no reference part)
    [Arguments("RF18539007547034ABCDEFGHIJK", false)] // Too long (>25 chars)
    [Arguments("RF1X539007547034", false)] // Invalid check digit format
    [Arguments("RF18!@#$%^&*()", false)] // Invalid characters in reference
    [Arguments("", false)]
    [Arguments(null, false)]
    public async Task TryParse_WithInvalidCreditorReference_ShouldReturnFalse(string? input, bool expected)
    {
        var result = CreditorReference.TryParse(input, out var cr);

        await Assert.That(result).IsEqualTo(expected);
        if (!expected)
        {
            await Assert.That(cr).IsEqualTo(default);
        }
    }

    [Test]
    public async Task Parse_WithValidInput_ShouldReturnCreditorReference()
    {
        var input = "RF18539007547034";

        var cr = CreditorReference.Parse(input);

        await Assert.That(cr.Value).IsEqualTo("RF18539007547034");
        await Assert.That(cr.IsValid()).IsTrue();
    }

    [Test]
    public async Task Parse_WithInvalidInput_ShouldThrowFormatException()
    {
        var input = "invalid-format";

        await Assert.That(() => CreditorReference.Parse(input)).Throws<FormatException>();
    }

    [Test]
    [Arguments("RF18 5390 0754 7034", "RF18539007547034")]
    [Arguments("rf18539007547034", "RF18539007547034")]
    [Arguments("  RF18  539007547034  ", "RF18539007547034")]
    public async Task TryParse_ShouldNormalizeInput(string input, string expectedNormalized)
    {
        var result = CreditorReference.TryParse(input, out var cr);

        await Assert.That(result).IsTrue();
        await Assert.That(cr.Value).IsEqualTo(expectedNormalized);
    }

    [Test]
    public async Task GetCheckDigits_ShouldReturnCorrectDigits()
    {
        var cr = CreditorReference.Parse("RF18539007547034");

        var checkDigits = cr.GetCheckDigits();

        await Assert.That(checkDigits).IsEqualTo("18");
    }

    [Test]
    public async Task GetReference_ShouldReturnReferencePartOnly()
    {
        var cr = CreditorReference.Parse("RF18539007547034");

        var reference = cr.GetReference();

        await Assert.That(reference).IsEqualTo("539007547034");
    }

    [Test]
    [Arguments("F", "RF18 5390 0754 7034")]
    [Arguments("N", "RF18539007547034")]
    [Arguments(null, "RF18539007547034")]
    public async Task ToString_WithFormat_ShouldReturnCorrectFormat(string? format, string expected)
    {
        var cr = CreditorReference.Parse("RF18539007547034");

        var result = cr.ToString(format);

        await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    public async Task IsValid_WithValidCreditorReference_ShouldReturnTrue()
    {
        var validRef = "RF18539007547034";

        var result = CreditorReference.IsValid(validRef);

        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task IsValid_WithInvalidCreditorReference_ShouldReturnFalse()
    {
        var invalidRef = "RF19539007547034"; // Wrong checksum

        var result = CreditorReference.IsValid(invalidRef);

        await Assert.That(result).IsFalse();
    }

    [Test]
    [Arguments("1", 74)] // Correct calculation: "1RF00" -> "1271500" -> 1271500 % 97 = 24 -> 98 - 24 = 74
    public async Task CalculateCheckDigits_ShouldReturnCorrectValue(string reference, int expectedCheckDigits)
    {
        // This tests the internal checksum calculation logic
        // We create a reference with "RF00" + reference and verify the checksum is calculated correctly
        var testInput = $"RF{expectedCheckDigits:D2}{reference}";

        var result = CreditorReference.IsValid(testInput);

        await Assert.That(result).IsTrue().Because($"Expected RF{expectedCheckDigits:D2}{reference} to be valid");
    }

    [Test]
    public async Task TypeConverter_ShouldConvertFromString()
    {
        var converter = TypeDescriptor.GetConverter(typeof(CreditorReference));
        var input = "RF18539007547034";

        var result = converter.ConvertFrom(input);

        await Assert.That(result).IsTypeOf<CreditorReference>();
        await Assert.That(((CreditorReference)result!).Value).IsEqualTo(input);
    }

    [Test]
    public async Task TypeConverter_ShouldConvertToString()
    {
        var converter = TypeDescriptor.GetConverter(typeof(CreditorReference));
        var cr = CreditorReference.Parse("RF18539007547034");

        var result = converter.ConvertTo(cr, typeof(string));

        await Assert.That(result).IsEqualTo("RF18 5390 0754 7034");
    }

    [Test]
    public async Task FormatForDisplay_ShouldAddSpacesCorrectly()
    {
        // Test with the known valid ISO example
        var cr = CreditorReference.Parse("RF18539007547034");
        var result = cr.ToString("F");

        // Should format as: RF18 5390 0754 7034
        await Assert.That(result).IsEqualTo("RF18 5390 0754 7034");
    }

    [Test]
    public async Task EdgeCases_ShouldBeHandledCorrectly()
    {
        // Test the known valid example
        await Assert.That(CreditorReference.IsValid("RF18539007547034")).IsTrue();

        // Test minimum length should be at least 4 characters (RF + 2 digits)
        await Assert.That(CreditorReference.IsValid("RF1")).IsFalse(); // Too short
        await Assert.That(CreditorReference.IsValid("RF")).IsFalse(); // Too short
    }

    [Test]
    public async Task Debug_KnownExampleFromISO_ShouldWork()
    {
        // Test the known example from ISO 11649 specification
        var knownValid = "RF18539007547034";

        // This should be valid according to ISO spec
        var result = CreditorReference.TryParse(knownValid, out var cr);

        await Assert.That(result).IsTrue().Because($"Expected {knownValid} to be valid according to ISO 11649");
    }
}
