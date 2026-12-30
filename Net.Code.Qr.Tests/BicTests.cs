using System.ComponentModel;

namespace Net.Code.Qr.Tests;

public sealed class BicTests
{
    [Test]
    [Arguments("DEUTDEFF", true)] // 8 characters - Deutsche Bank, Frankfurt, Germany
    [Arguments("DEUTDEFF500", true)] // 11 characters - Deutsche Bank, Frankfurt, branch 500
    [Arguments("KREDBEBB", true)] // 8 characters - KBC Bank, Belgium
    [Arguments("GEBABEBB", true)] // 8 characters - BNP Paribas Fortis, Belgium
    [Arguments("BBRUBEBB", true)] // 8 characters - ING Belgium
    [Arguments("GKCCBEBB", true)] // 8 characters - Belfius Bank, Belgium
    [Arguments("BNAGBE22", true)] // 8 characters - Bank Nagelmackers, Belgium
    [Arguments("ABNANL2A", true)] // 8 characters - ABN AMRO Bank, Netherlands
    [Arguments("INGBNL2A", true)] // 8 characters - ING Bank N.V., Netherlands
    [Arguments("RABONL2U", true)] // 8 characters - Rabobank, Netherlands
    public async Task TryParse_WithValidBic_ShouldReturnTrue(string input, bool expected)
    {
        var result = Bic.TryParse(input, out var bic);

        await Assert.That(result).IsEqualTo(expected);
        if (expected)
        {
            await Assert.That(bic.IsValid()).IsTrue();
        }
    }

    [Test]
    [Arguments("LBTCUS44XXX", true)] // First BIC
    [Arguments("HOMSUS6SXXX", true)] // Second BIC
    [Arguments("HSBCGB22XXX", true)] // A well-known BIC from the list
    [Arguments("BARBGB22XXX", true)] // Another BIC from the list
    [Arguments("CLRBGB22XXX", true)] // Another BIC from the list
    public async Task TryParse_WithBicsFromEmbeddedList_ShouldReturnTrue(string input, bool expected)
    {
        var result = Bic.TryParse(input, out var bic);

        await Assert.That(result).IsEqualTo(expected);
        if (expected)
        {
            await Assert.That(bic.IsValid()).IsTrue();
            await Assert.That(bic.Value).IsEqualTo(input);
        }
    }

    [Test]
    [Arguments("DEUT DE FF", true)] // With spaces (should be normalized)
    [Arguments("deut de ff", true)] // Lowercase (should be normalized)
    [Arguments("DEUT-DE-FF", true)] // With dashes (should be normalized)
    [Arguments("  DEUTDEFF  ", true)] // With surrounding spaces
    public async Task TryParse_WithValidBicAndSpaces_ShouldReturnTrue(string input, bool expected)
    {
        var result = Bic.TryParse(input, out var bic);

        await Assert.That(result).IsEqualTo(expected);
        if (expected)
        {
            await Assert.That(bic.Value).IsEqualTo("DEUTDEFF");
            await Assert.That(bic.IsValid()).IsTrue();
        }
    }

    [Test]
    [Arguments("DEUT123F", false)] // Bank code contains digits
    [Arguments("1EUTDEFF", false)] // Bank code starts with digit
    [Arguments("DEUTD3FF", false)] // Country code contains digit
    [Arguments("DEUT3EFF", false)] // Country code contains digit
    [Arguments("DEUTXXFF", false)] // Invalid country code
    [Arguments("DEUTDE01", false)] // Location code 01 is reserved (testing)
    [Arguments("DEUTDE", false)] // Too short (6 characters)
    [Arguments("DEUTDEFFA", false)] // Too long but not 11 (9 characters)
    [Arguments("DEUTDEFF12", false)] // Too long but not 11 (10 characters)
    [Arguments("DEUTDEFF12345", false)] // Too long (13 characters)
    [Arguments("DEU", false)] // Too short (3 characters)
    [Arguments("", false)] // Empty string
    [Arguments(null, false)] // Null
    [Arguments("DEUT!EFF", false)] // Special characters in country code
    [Arguments("DEUTDE!F", false)] // Special characters in location code
    [Arguments("DEUTDEFF!@#", false)] // Special characters in branch code
    public async Task TryParse_WithInvalidBic_ShouldReturnFalse(string? input, bool expected)
    {
        var result = Bic.TryParse(input, out var bic);

        await Assert.That(result).IsEqualTo(expected);
        if (!expected)
        {
            await Assert.That(bic).IsEqualTo(default);
        }
    }

    [Test]
    public async Task Parse_WithValidInput_ShouldReturnBic()
    {
        var input = "DEUTDEFF";

        var bic = Bic.Parse(input);

        await Assert.That(bic.Value).IsEqualTo("DEUTDEFF");
        await Assert.That(bic.IsValid()).IsTrue();
    }

    [Test]
    public async Task Parse_WithInvalidInput_ShouldThrowFormatException()
    {
        var input = "invalid-format";

        await Assert.That(() => Bic.Parse(input)).Throws<FormatException>();
    }

    [Test]
    [Arguments("DEUT DE FF", "DEUTDEFF")]
    [Arguments("deutdeff", "DEUTDEFF")]
    [Arguments("  DEUTDEFF500  ", "DEUTDEFF500")]
    [Arguments("deut-de-ff-500", "DEUTDEFF500")]
    public async Task TryParse_ShouldNormalizeInput(string input, string expectedNormalized)
    {
        var result = Bic.TryParse(input, out var bic);

        await Assert.That(result).IsTrue();
        await Assert.That(bic.Value).IsEqualTo(expectedNormalized);
    }

    [Test]
    public async Task GetBankCode_ShouldReturnCorrectCode()
    {
        var bic = Bic.Parse("DEUTDEFF");

        var bankCode = bic.GetBankCode();

        await Assert.That(bankCode).IsEqualTo("DEUT");
    }

    [Test]
    public async Task GetCountryCode_ShouldReturnCorrectCode()
    {
        var bic = Bic.Parse("DEUTDEFF");

        var countryCode = bic.GetCountryCode();

        await Assert.That(countryCode).IsEqualTo("DE");
    }

    [Test]
    public async Task GetLocationCode_ShouldReturnCorrectCode()
    {
        var bic = Bic.Parse("DEUTDEFF");

        var locationCode = bic.GetLocationCode();

        await Assert.That(locationCode).IsEqualTo("FF");
    }

    [Test]
    [Arguments("DEUTDEFF", null)] // 8-character BIC has no branch code
    [Arguments("DEUTDEFF500", "500")] // 11-character BIC has branch code
    public async Task GetBranchCode_ShouldReturnCorrectCode(string input, string? expected)
    {
        var bic = Bic.Parse(input);

        var branchCode = bic.GetBranchCode();

        await Assert.That(branchCode).IsEqualTo(expected);
    }

    [Test]
    [Arguments("DEUTDE0F", true)] // Location code ending with 0 (test BIC)
    [Arguments("DEUTDEFF", false)] // Regular BIC
    public async Task IsTestBic_ShouldReturnCorrectValue(string input, bool expected)
    {
        var bic = Bic.Parse(input);

        var isTest = bic.IsTestBic();

        await Assert.That(isTest).IsEqualTo(expected);
    }

    [Test]
    [Arguments("DEUTDE1F", true)] // Location code ending with 1 (passive participant)
    [Arguments("DEUTDEFF", false)] // Regular BIC
    public async Task IsPassiveParticipant_ShouldReturnCorrectValue(string input, bool expected)
    {
        var bic = Bic.Parse(input);

        var isPassive = bic.IsPassiveParticipant();

        await Assert.That(isPassive).IsEqualTo(expected);
    }

    [Test]
    [Arguments("DEUTDE2F", true)] // Location code ending with 2 (reverse billing)
    [Arguments("DEUTDEFF", false)] // Regular BIC
    public async Task IsReverseBilling_ShouldReturnCorrectValue(string input, bool expected)
    {
        var bic = Bic.Parse(input);

        var isReverse = bic.IsReverseBilling();

        await Assert.That(isReverse).IsEqualTo(expected);
    }

    [Test]
    [Arguments("F", "DEUT DE FF")]
    [Arguments("N", "DEUTDEFF")]
    [Arguments(null, "DEUTDEFF")]
    public async Task ToString_WithFormat_ShouldReturnCorrectFormat(string? format, string expected)
    {
        var bic = Bic.Parse("DEUTDEFF");

        var result = bic.ToString(format);

        await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    [Arguments("DEUTDEFF500", "DEUT DE FF 500")] // 11-character BIC with branch
    [Arguments("DEUTDEFF", "DEUT DE FF")] // 8-character BIC without branch
    public async Task ToString_FormattedDisplay_ShouldAddSpacesCorrectly(string input, string expected)
    {
        var bic = Bic.Parse(input);

        var result = bic.ToString("F");

        await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    public async Task IsValid_WithValidBic_ShouldReturnTrue()
    {
        var validBic = "DEUTDEFF";

        var result = Bic.IsValid(validBic);

        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task IsValid_WithInvalidBic_ShouldReturnFalse()
    {
        var invalidBic = "INVALID";

        var result = Bic.IsValid(invalidBic);

        await Assert.That(result).IsFalse();
    }

    [Test]
    public async Task TypeConverter_ShouldConvertFromString()
    {
        var converter = TypeDescriptor.GetConverter(typeof(Bic));
        var input = "DEUTDEFF";

        var result = converter.ConvertFrom(input);

        await Assert.That(result).IsTypeOf<Bic>();
        await Assert.That(((Bic)result!).Value).IsEqualTo(input);
    }

    [Test]
    public async Task TypeConverter_ShouldConvertToString()
    {
        var converter = TypeDescriptor.GetConverter(typeof(Bic));
        var bic = Bic.Parse("DEUTDEFF");

        var result = converter.ConvertTo(bic, typeof(string));

        await Assert.That(result).IsEqualTo("DEUTDEFF");
    }

    [Test]
    [Arguments("BE")] // Belgium
    [Arguments("DE")] // Germany
    [Arguments("FR")] // France
    [Arguments("NL")] // Netherlands
    [Arguments("GB")] // United Kingdom
    [Arguments("US")] // United States
    [Arguments("JP")] // Japan
    public async Task ValidCountryCodes_ShouldBeRecognized(string countryCode)
    {
        var testBic = $"TEST{countryCode}FF";

        var result = Bic.IsValid(testBic);

        await Assert.That(result).IsTrue().Because($"Country code {countryCode} should be valid");
    }

    [Test]
    [Arguments("XX")] // Invalid country code
    [Arguments("ZZ")] // Invalid country code
    [Arguments("00")] // Numbers not allowed in country code
    [Arguments("A1")] // Mixed characters not allowed in country code
    public async Task InvalidCountryCodes_ShouldBeRejected(string countryCode)
    {
        var testBic = $"TEST{countryCode}FF";

        var result = Bic.IsValid(testBic);

        await Assert.That(result).IsFalse().Because($"Country code {countryCode} should be invalid");
    }

    [Test]
    [Arguments("AA")] // Letters only
    [Arguments("A1")] // Letter + digit
    [Arguments("1A")] // Digit + letter
    [Arguments("12")] // Digits only
    [Arguments("FF")] // Letters only
    [Arguments("00")] // Digits only (but not 01)
    [Arguments("99")] // Digits only
    public async Task ValidLocationCodes_ShouldBeAccepted(string locationCode)
    {
        var testBic = $"TESTDE{locationCode}";

        var result = Bic.IsValid(testBic);

        await Assert.That(result).IsTrue().Because($"Location code {locationCode} should be valid");
    }

    [Test]
    public async Task ReservedLocationCode_01_ShouldBeRejected()
    {
        var testBic = "TESTDE01";

        var result = Bic.IsValid(testBic);

        await Assert.That(result).IsFalse().Because("Location code 01 should be rejected as it's reserved for testing");
    }

    [Test]
    [Arguments("ABC")] // Letters only
    [Arguments("123")] // Digits only
    [Arguments("A12")] // Mixed
    [Arguments("1AB")] // Mixed
    [Arguments("500")] // Real example
    public async Task ValidBranchCodes_ShouldBeAccepted(string branchCode)
    {
        var testBic = $"TESTDEFF{branchCode}";

        var result = Bic.IsValid(testBic);

        await Assert.That(result).IsTrue().Because($"Branch code {branchCode} should be valid");
    }
}
