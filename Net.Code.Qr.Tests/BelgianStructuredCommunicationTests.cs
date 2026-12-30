using System.ComponentModel;

namespace Net.Code.Qr.Tests;

public sealed class BelgianStructuredCommunicationTests
{
    [Test]
    [Arguments("+++090/9337/55493+++", true)] // Correct checksum: 0909337554 % 97 = 93
    [Arguments("***090/9337/55493***", true)]
    [Arguments("090/9337/55493", true)] // Should normalize to +++format
    [Arguments("+++123/4567/89002+++", true)] // Valid checksum (1234567890 % 97 = 2, so checksum is 02)
    [Arguments("+++000/0000/09797+++", true)] // Edge case: 0000000097 % 97 = 0, but remainder 0 means checksum 97
    public async Task TryParse_WithValidBelgianSC_ShouldReturnTrue(string input, bool expected)
    {
        var result = BelgianStructuredCommunication.TryParse(input, out var sc);

        await Assert.That(result).IsEqualTo(expected);
        if (expected)
        {
            await Assert.That(sc.IsValid()).IsTrue();
        }
    }

    [Test]
    [Arguments("+++090/9337/55494+++", false)] // Invalid checksum (should be 93, not 94)
    [Arguments("+++090/9337/5549+++", false)] // Wrong format - too few digits in last group
    [Arguments("+++90/9337/55493+++", false)] // Wrong format - too few digits in first group
    [Arguments("invalid-format", false)]
    [Arguments("", false)]
    [Arguments(null, false)]
    [Arguments("090-9337-55493", false)] // Dashes not supported
    [Arguments("090 9337 55493", false)] // Spaces not supported
    public async Task TryParse_WithInvalidBelgianSC_ShouldReturnFalse(string? input, bool expected)
    {
        var result = BelgianStructuredCommunication.TryParse(input, out var sc);

        await Assert.That(result).IsEqualTo(expected);
        if (!expected)
        {
            await Assert.That(sc).IsEqualTo(default);
        }
    }

    [Test]
    public async Task Parse_WithValidInput_ShouldReturnBelgianSC()
    {
        var input = "+++090/9337/55493+++"; // Valid checksum

        var sc = BelgianStructuredCommunication.Parse(input);

        await Assert.That(sc.Value).IsEqualTo("+++090/9337/55493+++");
        await Assert.That(sc.IsValid()).IsTrue();
    }

    [Test]
    public async Task Parse_WithInvalidInput_ShouldThrowFormatException()
    {
        var input = "invalid-format";

        await Assert.That(() => BelgianStructuredCommunication.Parse(input)).Throws<FormatException>();
    }

    [Test]
    [Arguments("090/9337/55493", "+++090/9337/55493+++")]
    [Arguments("***090/9337/55493***", "+++090/9337/55493+++")]
    public async Task TryParse_ShouldNormalizeInput(string input, string expectedNormalized)
    {
        var result = BelgianStructuredCommunication.TryParse(input, out var sc);

        await Assert.That(result).IsTrue();
        await Assert.That(sc.Value).IsEqualTo(expectedNormalized);
    }

    [Test]
    public async Task GetReferenceNumber_ShouldReturnFirst10Digits()
    {
        var sc = BelgianStructuredCommunication.Parse("+++090/9337/55493+++");

        var referenceNumber = sc.GetReferenceNumber();

        await Assert.That(referenceNumber).IsEqualTo("0909337554"); // First 10 digits: 090 + 9337 + 554
    }

    [Test]
    public async Task GetCheckDigits_ShouldReturnLast2Digits()
    {
        var sc = BelgianStructuredCommunication.Parse("+++090/9337/55493+++");

        var checkDigits = sc.GetCheckDigits();

        await Assert.That(checkDigits).IsEqualTo("93");
    }

    [Test]
    [Arguments("F", "+++090/9337/55493+++")]
    [Arguments("*", "***090/9337/55493***")]
    [Arguments("U", "090/9337/55493")]
    [Arguments("N", "090933755493")]
    [Arguments(null, "+++090/9337/55493+++")]
    public async Task ToString_WithFormat_ShouldReturnCorrectFormat(string? format, string expected)
    {
        var sc = BelgianStructuredCommunication.Parse("+++090/9337/55493+++");

        var result = sc.ToString(format);

        await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    public async Task IsValid_WithValidChecksum_ShouldReturnTrue()
    {
        // Arrange - Calculate a valid checksum: 1234567890 % 97 = 2, so checksum is 02
        var sc = "+++123/4567/89002+++";

        var result = BelgianStructuredCommunication.IsValid(sc);

        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task IsValid_WithChecksumZero_ShouldUse97()
    {
        // Arrange - When remainder is 0, checksum should be 97
        // Find a number that gives remainder 0: 97, 194, 291, etc.
        // 0000000097 % 97 = 0, so checksum should be 97
        var sc = "+++000/0000/09797+++";

        var result = BelgianStructuredCommunication.IsValid(sc);

        await Assert.That(result).IsTrue();
    }

    [Test]
    [Arguments("0909337554", "93", true)]  // 0909337554 % 97 = 93
    [Arguments("0909337554", "94", false)] // Wrong checksum
    [Arguments("0000000097", "97", true)]  // 97 % 97 = 0, so checksum is 97
    [Arguments("0000000097", "00", false)] // Should be 97, not 00
    public async Task ValidateChecksum_ShouldCalculateCorrectly(string referenceNumber, string checkDigits, bool expected)
    {
        var sc = $"+++{referenceNumber.Substring(0, 3)}/{referenceNumber.Substring(3, 4)}/{referenceNumber.Substring(7, 3)}{checkDigits}+++";

        var result = BelgianStructuredCommunication.IsValid(sc);

        await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    public async Task TypeConverter_ShouldConvertFromString()
    {
        var converter = TypeDescriptor.GetConverter(typeof(BelgianStructuredCommunication));
        var input = "+++090/9337/55493+++";

        var result = converter.ConvertFrom(input);

        await Assert.That(result).IsTypeOf<BelgianStructuredCommunication>();
        await Assert.That(((BelgianStructuredCommunication)result!).Value).IsEqualTo(input);
    }

    [Test]
    public async Task TypeConverter_ShouldConvertToString()
    {
        var converter = TypeDescriptor.GetConverter(typeof(BelgianStructuredCommunication));
        var sc = BelgianStructuredCommunication.Parse("+++090/9337/55493+++");

        var result = converter.ConvertTo(sc, typeof(string));

        await Assert.That(result).IsEqualTo("+++090/9337/55493+++");
    }

    [Test]
    public async Task CalculateCorrectChecksum_Examples()
    {
        // Test some manually calculated checksums
        // 0909337554 % 97 = 93
        await Assert.That(BelgianStructuredCommunication.IsValid("+++090/9337/55493+++")).IsTrue();

        // 1234567890 % 97 = 2
        await Assert.That(BelgianStructuredCommunication.IsValid("+++123/4567/89002+++")).IsTrue();

        // 0000000097 % 97 = 0, special case -> 97
        await Assert.That(BelgianStructuredCommunication.IsValid("+++000/0000/09797+++")).IsTrue();
    }

    [Test]
    public async Task TryParse_WithSupportedFormats_ShouldWork()
    {
        // Test the three exact supported formats
        await Assert.That(BelgianStructuredCommunication.TryParse("+++090/9337/55493+++", out _)).IsTrue();
        await Assert.That(BelgianStructuredCommunication.TryParse("***090/9337/55493***", out _)).IsTrue();
        await Assert.That(BelgianStructuredCommunication.TryParse("090/9337/55493", out _)).IsTrue();
    }

    [Test]
    public async Task TryParse_WithTrimmedUnformattedInput_ShouldWork()
    {
        // Test that exact unformatted input works (with trimming)
        await Assert.That(BelgianStructuredCommunication.TryParse("  090/9337/55493  ", out var sc)).IsTrue();
        await Assert.That(sc.Value).IsEqualTo("+++090/9337/55493+++");
    }

    [Test]
    public async Task ReferenceNumber_ShouldReturnCorrectValue()
    {
        var sc = BelgianStructuredCommunication.Parse("+++090/9337/55493+++");

        await Assert.That(sc.ReferenceNumber).IsEqualTo(909337554L);
    }

    [Test]
    public async Task CheckDigits_ShouldCalculateCorrectly()
    {
        var sc1 = BelgianStructuredCommunication.Parse("+++090/9337/55493+++");
        var sc2 = BelgianStructuredCommunication.Parse("+++000/0000/09797+++");

        await Assert.That(sc1.CheckDigits).IsEqualTo(93); // 909337554 % 97 = 93
        await Assert.That(sc2.CheckDigits).IsEqualTo(97); // 97 % 97 = 0, special case -> 97
    }

    [Test]
    public async Task Create_WithValidReferenceNumber_ShouldWork()
    {
        // Arrange & Act
        var sc = BelgianStructuredCommunication.Create(909337554L);

        await Assert.That(sc.ReferenceNumber).IsEqualTo(909337554L);
        await Assert.That(sc.CheckDigits).IsEqualTo(93);
        await Assert.That(sc.ToString()).IsEqualTo("+++090/9337/55493+++");
    }

    [Test]
    public async Task TryCreate_WithInvalidReferenceNumber_ShouldFail()
    {
        await Assert.That(BelgianStructuredCommunication.TryCreate(-1, out _)).IsFalse(); // Negative
        await Assert.That(BelgianStructuredCommunication.TryCreate(10000000000L, out _)).IsFalse(); // Too large
    }

    [Test]
    public async Task TryParse_WithMixedMarkers_ShouldWork()
    {
        // Test mixed marker formats (which are now accepted)
        await Assert.That(BelgianStructuredCommunication.TryParse("+++090/9337/55493", out var sc1)).IsTrue();
        await Assert.That(sc1.ToString()).IsEqualTo("+++090/9337/55493+++");

        await Assert.That(BelgianStructuredCommunication.TryParse("090/9337/55493+++", out var sc2)).IsTrue();
        await Assert.That(sc2.ToString()).IsEqualTo("+++090/9337/55493+++");

        await Assert.That(BelgianStructuredCommunication.TryParse("***090/9337/55493+++", out var sc3)).IsTrue();
        await Assert.That(sc3.ToString()).IsEqualTo("+++090/9337/55493+++");
    }
}
