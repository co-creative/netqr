using System.Text;
using System.Xml.Linq;
using StbImageSharp;
using ZXing;

namespace Net.Code.Qr.Tests;

/// <summary>The codes, read back by ZXing.Net.</summary>
public sealed class QrCodeTests
{
    [Test]
    [Arguments("https://co-creative.be")]
    [Arguments("Café € 5")]
    [Arguments("Ελληνικά, 日本語 and 🙂")]
    [Arguments("0123456789")]
    [Arguments("12345678901")]
    [Arguments("HELLO WORLD $%*+-./:")]
    [Arguments("A")]
    [Arguments("7")]
    public async Task A_text_is_read_back(string text)
    {
        await Assert.That(Decoder.Read(QrCode.Encode(text)).Text).IsEqualTo(text);
    }

    [Test]
    [MatrixDataSource]
    public async Task Every_version_and_level_is_read_back(
        [MatrixRange<int>(1, 40)] int version,
        [Matrix(QrErrorCorrection.Low, QrErrorCorrection.Medium, QrErrorCorrection.Quartile, QrErrorCorrection.High)] QrErrorCorrection level)
    {
        // As full as the version allows, in each of the three modes: one more doesn't fit.
        foreach (var characters in new[] { "0123456789", "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:", "abcdefghijklmnopqrstuvwxyz,;!?" })
        {
            var length = Largest(version, level, characters);
            var text = Text(characters, length, seed: version);
            var code = QrCode.Encode(text, new QrOptions { ErrorCorrection = level });

            await Assert.That(code.Version).IsEqualTo(version);
            await Assert.That(code.Size).IsEqualTo(17 + 4 * version);
            var result = Decoder.Read(code);
            await Assert.That(result.Text).IsEqualTo(text);
            await Assert.That(result.ResultMetadata[ResultMetadataType.ERROR_CORRECTION_LEVEL].ToString()).IsEqualTo("LMQH"[(int)level].ToString());
            await Assert.That(ErrorsCorrected(result)).IsEqualTo(0);
        }
    }

    [Test]
    [Arguments(QrErrorCorrection.Low, 7089, 4296, 2953)]
    [Arguments(QrErrorCorrection.Medium, 5596, 3391, 2331)]
    [Arguments(QrErrorCorrection.Quartile, 3993, 2420, 1663)]
    [Arguments(QrErrorCorrection.High, 3057, 1852, 1273)]
    public async Task The_largest_code_holds_what_the_standard_says(QrErrorCorrection level, int digits, int characters, int bytes)
    {
        await Assert.That(Largest(40, level, "0")).IsEqualTo(digits);
        await Assert.That(Largest(40, level, "A")).IsEqualTo(characters);
        await Assert.That(Largest(40, level, "a")).IsEqualTo(bytes);
    }

    [Test]
    public async Task Too_much_content_says_how_much_there_is_and_how_much_fits()
    {
        await Assert.That(() => QrCode.Encode(new string('a', 2332))).Throws<ArgumentException>().WithMessageContaining("2332 bytes, and at most 2331 fit in version 40");
        await Assert.That(() => QrCode.Encode(new string('1', 35), new QrOptions { MaxVersion = 1 })).Throws<ArgumentException>().WithMessageContaining("35 digits, and at most 34 fit in version 1 ");
    }

    [Test]
    public async Task Bytes_are_kept_as_they_are()
    {
        var data = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();
        var segments = (IList<byte[]>)Decoder.Read(QrCode.Encode(data)).ResultMetadata[ResultMetadataType.BYTE_SEGMENTS];
        await Assert.That(segments.Single().SequenceEqual(data)).IsTrue();
    }

    [Test]
    public async Task An_empty_text_makes_a_code()
    {
        await Assert.That(QrCode.Encode("").Version).IsEqualTo(1);
    }

    [Test]
    public async Task Text_that_is_not_unicode_is_refused()
    {
        await Assert.That(() => QrCode.Encode("a\uD800")).Throws<ArgumentException>();
    }

    [Test]
    [Arguments(0)]
    [Arguments(41)]
    public async Task A_version_that_does_not_exist_is_refused(int version)
    {
        await Assert.That(() => QrCode.Encode("a", new QrOptions { MaxVersion = version })).Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task A_smallest_version_makes_a_larger_code()
    {
        var code = QrCode.Encode("A", new QrOptions { MinVersion = 5 });
        await Assert.That(code.Version).IsEqualTo(5);
        await Assert.That(Decoder.Read(code).Text).IsEqualTo("A");
        await Assert.That(QrCode.Encode(new string('a', 500), new QrOptions { MinVersion = 5 }).Version).IsGreaterThan(5);
        await Assert.That(() => QrCode.Encode("A", new QrOptions { MinVersion = 0 })).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => QrCode.Encode("A", new QrOptions { MinVersion = 5, MaxVersion = 4 })).Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task A_module_outside_the_code_is_refused()
    {
        var code = QrCode.Encode("a");
        await Assert.That(() => code[0, 21]).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => code[-1, 0]).Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    [Arguments(10, 4, 290)]
    [Arguments(3, 4, 87)]
    [Arguments(7, 1, 161)]
    public async Task A_png_has_the_right_size_and_is_read_back(int moduleSize, int quietZone, int pixels)
    {
        var png = QrCode.Encode("netqr").ToPng(new QrImageOptions { ModuleSize = moduleSize, QuietZone = quietZone });
        var image = ImageResult.FromMemory(png);

        await Assert.That((image.Width, image.Height)).IsEqualTo((pixels, pixels));
        await Assert.That(Decoder.ReadPng(png).Text).IsEqualTo("netqr");
    }

    [Test]
    public async Task Every_chunk_of_a_png_has_the_right_checksum()
    {
        // StbImageSharp doesn't check them; other readers refuse the image.
        var png = QrCode.Encode("netqr").ToPng();
        for (var position = 8; position < png.Length;)
        {
            var length = (int)System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(position));
            var expected = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(position + 8 + length));
            await Assert.That(System.IO.Hashing.Crc32.HashToUInt32(png.AsSpan(position + 4, 4 + length))).IsEqualTo(expected);
            position += 12 + length;
        }
    }

    [Test]
    public async Task A_data_uri_holds_the_png()
    {
        var code = QrCode.Encode("netqr");
        await Assert.That(code.ToDataUri()).IsEqualTo("data:image/png;base64," + Convert.ToBase64String(code.ToPng()));
    }

    [Test]
    public async Task The_svg_draws_exactly_the_dark_modules()
    {
        var code = QrCode.Encode("https://co-creative.be");
        var svg = XDocument.Parse(code.ToSvg(new QrImageOptions { ModuleSize = 5, QuietZone = 2 })).Root!;
        await Assert.That(svg.Attribute("viewBox")!.Value).IsEqualTo($"0 0 {code.Size + 4} {code.Size + 4}");
        await Assert.That(svg.Attribute("width")!.Value).IsEqualTo(((code.Size + 4) * 5).ToString(System.Globalization.CultureInfo.InvariantCulture));

        var drawn = new bool[code.Size, code.Size];
        foreach (System.Text.RegularExpressions.Match run in System.Text.RegularExpressions.Regex.Matches(svg.Elements().Last().Attribute("d")!.Value, @"M(\d+) (\d+)h(\d+)v1h-\3z"))
        {
            for (var i = 0; i < Number(run, 3); i++)
            {
                drawn[Number(run, 2) - 2, Number(run, 1) - 2 + i] = true;
            }
        }

        var same = true;
        for (var row = 0; row < code.Size; row++)
        {
            for (var column = 0; column < code.Size; column++)
            {
                same &= drawn[row, column] == code[row, column];
            }
        }

        await Assert.That(same).IsTrue();

        static int Number(System.Text.RegularExpressions.Match match, int group) =>
            int.Parse(match.Groups[group].Value, System.Globalization.CultureInfo.InvariantCulture);
    }

    [Test]
    [Arguments(0, 4)]
    [Arguments(101, 4)]
    [Arguments(10, -1)]
    [Arguments(10, 101)]
    public async Task An_impossible_size_is_refused(int moduleSize, int quietZone)
    {
        var code = QrCode.Encode("a");
        var options = new QrImageOptions { ModuleSize = moduleSize, QuietZone = quietZone };
        await Assert.That(() => code.ToPng(options)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => code.ToSvg(options)).Throws<ArgumentOutOfRangeException>();
    }

    private static int ErrorsCorrected(Result result) =>
        result.ResultMetadata.TryGetValue(ResultMetadataType.ERRORS_CORRECTED, out var count) ? (int)count : 0;

    /// <summary>The most characters that fit, found by trying: the capacity in an error message is not trusted here.</summary>
    private static int Largest(int version, QrErrorCorrection level, string characters)
    {
        var options = new QrOptions { ErrorCorrection = level, MaxVersion = version };
        int fits = 1, tooLong = 8000;
        while (tooLong - fits > 1)
        {
            var middle = (fits + tooLong) / 2;
            if (Fits(Text(characters, middle, seed: 1), options))
            {
                fits = middle;
            }
            else
            {
                tooLong = middle;
            }
        }

        return fits;
    }

    private static bool Fits(string text, QrOptions options)
    {
        try
        {
            QrCode.Encode(text, options);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static string Text(string characters, int length, int seed)
    {
        var random = new Random(seed);
        var text = new StringBuilder(length);
        for (var i = 0; i < length; i++)
        {
            text.Append(characters[random.Next(characters.Length)]);
        }

        return text.ToString();
    }
}
