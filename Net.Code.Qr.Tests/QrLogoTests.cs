using System.Xml.Linq;
using StbImageSharp;
using ZXing;

namespace Net.Code.Qr.Tests;

/// <summary>Reading a logo, compared with StbImageSharp, and codes with one, read back by ZXing.Net.</summary>
public sealed class QrLogoTests
{
    private const string Link = "https://co-creative.be";

    [Test]
    [Arguments(0, 1)]
    [Arguments(0, 2)]
    [Arguments(0, 4)]
    [Arguments(0, 8)]
    [Arguments(0, 16)]
    [Arguments(2, 8)]
    [Arguments(2, 16)]
    [Arguments(3, 1)]
    [Arguments(3, 2)]
    [Arguments(3, 4)]
    [Arguments(3, 8)]
    [Arguments(4, 8)]
    [Arguments(4, 16)]
    [Arguments(6, 8)]
    [Arguments(6, 16)]
    public async Task Every_form_of_png_is_read_as_another_reader_does(int colourType, int depth)
    {
        foreach (var interlaced in new[] { false, true })
        {
            foreach (var (width, height) in new[] { (1, 1), (3, 2), (17, 23), (64, 40) })
            {
                foreach (var transparency in colourType < 4 ? new[] { false, true } : [false])
                {
                    var png = TestPng.Random(width, height, depth, colourType, interlaced, transparency, seed: width);
                    var logo = QrLogo.FromPng(png);
                    var expected = ImageResult.FromMemory(png, ColorComponents.RedGreenBlueAlpha);

                    await Assert.That((logo.Width, logo.Height)).IsEqualTo((width, height));
                    await Assert.That(logo.Pixels.SequenceEqual(expected.Data)).IsTrue().Because($"{width}x{height}, interlaced {interlaced}, transparency {transparency}");
                }
            }
        }
    }

    [Test]
    public async Task Another_file_is_refused()
    {
        await Assert.That(() => QrLogo.FromPng("<svg/>"u8)).Throws<ArgumentException>().WithMessageContaining("not a PNG image");
        await Assert.That(() => QrLogo.FromPng([])).Throws<ArgumentException>().WithMessageContaining("not a PNG image");
    }

    [Test]
    public async Task A_file_that_is_cut_off_or_changed_gives_a_clear_error_or_an_image()
    {
        var png = TestPng.Random(9, 9, 8, 3, interlaced: true, transparency: true, seed: 1);
        for (var length = 8; length < png.Length; length++)
        {
            await Assert.That(() => QrLogo.FromPng(png.AsSpan(0, length))).ThrowsExactly<ArgumentException>();
        }

        var random = new Random(1);
        for (var i = 0; i < 5000; i++)
        {
            var changed = (byte[])png.Clone();
            changed[random.Next(8, png.Length)] = (byte)random.Next(256);
            try
            {
                QrLogo.FromPng(changed);
            }
            catch (ArgumentException)
            {
                // The only exception that is allowed.
            }
        }
    }

    [Test]
    public async Task An_image_that_is_too_large_is_refused_before_it_is_read()
    {
        var png = TestPng.Solid(1, 1, 0, 0, 0);
        png[16] = 0x01; // the width, now more than 16 million
        await Assert.That(() => QrLogo.FromPng(png)).Throws<ArgumentException>().WithMessageContaining("at most 4096 by 4096");
    }

    [Test]
    [MatrixDataSource]
    public async Task A_code_with_a_logo_is_read_back_at_every_version_and_level(
        [MatrixRange<int>(1, 40)] int version,
        [Matrix(QrErrorCorrection.Low, QrErrorCorrection.Medium, QrErrorCorrection.Quartile, QrErrorCorrection.High)] QrErrorCorrection level)
    {
        const string Text = "netqr";
        var code = QrCode.Encode(Text, new QrOptions { ErrorCorrection = level, MinVersion = version });
        await Assert.That(code.Version).IsEqualTo(version);

        // Dark, light, and noise: whatever the logo hides, it hides all of it.
        foreach (var png in new[] { TestPng.Solid(8, 8, 0, 0, 0), TestPng.Solid(8, 8, 255, 255, 255), TestPng.Random(60, 60, 8, 2, false, false, seed: version) })
        {
            var image = new QrImageOptions { ModuleSize = 4, Logo = QrLogo.FromPng(png) };
            if (!HasRoom(code, image))
            {
                await Assert.That(version).IsLessThanOrEqualTo(level switch { QrErrorCorrection.Low => 6, QrErrorCorrection.Medium => 4, _ => 3 });
                continue;
            }

            var result = Decoder.ReadPng(code.ToPng(image));
            await Assert.That(result.Text).IsEqualTo(Text);
            await Assert.That((int)result.ResultMetadata[ResultMetadataType.ERRORS_CORRECTED])
                .IsLessThanOrEqualTo(QrTables.Blocks(version, level) * (QrTables.BlockCorrection(version, level) / 4));
        }
    }

    [Test]
    [Arguments(QrErrorCorrection.Medium)]
    [Arguments(QrErrorCorrection.Quartile)]
    [Arguments(QrErrorCorrection.High)]
    public async Task A_code_with_a_logo_is_found_in_an_image_as_often_as_one_without(QrErrorCorrection level)
    {
        // ZXing.Net doesn't find about 5% of all codes in an image, its own included, so compare the numbers.
        int without = 0, with = 0, total = 0;
        foreach (var (width, height) in new[] { (100, 100), (160, 60), (40, 120) })
        {
            var logo = QrLogo.FromPng(TestPng.Solid(width, height, 91, 63, 217));
            for (var i = 0; i < 65; i++)
            {
                var text = $"{Link}/{i * 7919}";
                var code = QrCode.Encode(text, new QrOptions { ErrorCorrection = level, MinVersion = 5 + i % 13 });
                if (HasRoom(code, new QrImageOptions { Logo = logo }))
                {
                    total++;
                    without += Found(code, null) == text ? 1 : 0;
                    with += Found(code, logo) == text ? 1 : 0;
                }
            }
        }

        await Assert.That(total).IsGreaterThan(150);
        await Assert.That(with).IsGreaterThanOrEqualTo(without - total / 50);
        await Assert.That(with).IsGreaterThan(total * 9 / 10);

        static string? Found(QrCode code, QrLogo? logo) => Decoder.FindInPng(code.ToPng(new QrImageOptions { ModuleSize = 4, Logo = logo }))?.Text;
    }
    [Test]
    public async Task A_payment_carries_a_logo()
    {
        var code = new EpcPayment
        {
            Name = "Co-Creative BV",
            Iban = Iban.Parse("BE71 0961 2345 6769"),
            Amount = 121.00m,
            Remittance = BelgianStructuredCommunication.Parse("+++090/9337/55493+++"),
        }.ToQrCode(minVersion: 10);
        await Assert.That((code.Version, code.ErrorCorrection)).IsEqualTo((10, QrErrorCorrection.Medium));
        var png = code.ToPng(new QrImageOptions { Logo = QrLogo.FromPng(TestPng.Solid(100, 100, 91, 63, 217)) });
        await Assert.That(Decoder.FindInPng(png)!.Text).EndsWith("EUR121.00\n\n+++090/9337/55493+++");
    }

    [Test]
    public async Task More_correction_gives_a_larger_logo_and_the_shape_is_kept()
    {
        var sizes = Enum.GetValues<QrErrorCorrection>().Select(level => Area(level, 100, 100).Columns).ToList();
        await Assert.That(sizes.SequenceEqual(sizes.Order())).IsTrue();
        await Assert.That(sizes[^1]).IsGreaterThan(sizes[0]);

        var wide = Area(QrErrorCorrection.High, 300, 100);
        var high = Area(QrErrorCorrection.High, 100, 300);
        await Assert.That(wide.Columns).IsGreaterThan(2 * wide.Rows);
        await Assert.That(high.Rows).IsGreaterThan(2 * high.Columns);

        static LogoArea Area(QrErrorCorrection level, int width, int height) => LogoArea.Find(
            QrCode.Encode(Link, new QrOptions { ErrorCorrection = level, MinVersion = 10 }), QrLogo.FromPng(TestPng.Solid(width, height, 0, 0, 0)));
    }

    [Test]
    public async Task No_room_for_a_logo_says_what_to_do()
    {
        var code = QrCode.Encode("a");
        var image = new QrImageOptions { Logo = QrLogo.FromPng(TestPng.Solid(8, 8, 0, 0, 0)) };
        await Assert.That(() => code.ToPng(image)).Throws<ArgumentException>().WithMessageContaining("Use a higher ErrorCorrection or a larger MinVersion");
        await Assert.That(() => code.ToSvg(image)).Throws<ArgumentException>();
        await Assert.That(() => code.ToDataUri(image)).Throws<ArgumentException>();
    }

    [Test]
    public async Task The_png_shows_the_logo_in_the_middle_with_a_light_border()
    {
        var code = QrCode.Encode(Link, new QrOptions { ErrorCorrection = QrErrorCorrection.High, MinVersion = 6 });
        var logo = QrLogo.FromPng(TestPng.Solid(5, 5, 200, 0, 0, alpha: 128));
        var area = LogoArea.Find(code, logo);
        var image = ImageResult.FromMemory(code.ToPng(new QrImageOptions { ModuleSize = 10, QuietZone = 4, Logo = logo }), ColorComponents.RedGreenBlue);

        for (var row = 0; row < code.Size; row++)
        {
            for (var column = 0; column < code.Size; column++)
            {
                var inLogo = row > area.Row && row < area.Row + area.Rows - 1 && column > area.Column && column < area.Column + area.Columns - 1;
                var expected = inLogo ? (227, 127, 127) : area.Covers(row, column) || !code[row, column] ? (255, 255, 255) : (0, 0, 0);
                await Assert.That(Pixel(column, row, 0)).IsEqualTo(expected);
                await Assert.That(Pixel(column, row, 9)).IsEqualTo(expected);
            }
        }

        (int, int, int) Pixel(int column, int row, int offset)
        {
            var index = (((row + 4) * 10 + offset) * image.Width + (column + 4) * 10 + offset) * 3;
            return (image.Data[index], image.Data[index + 1], image.Data[index + 2]);
        }
    }

    [Test]
    public async Task The_svg_holds_the_logo_in_the_same_place_and_no_modules_under_it()
    {
        XNamespace xmlns = "http://www.w3.org/2000/svg";
        var code = QrCode.Encode(Link, new QrOptions { ErrorCorrection = QrErrorCorrection.High, MinVersion = 6 });
        var png = TestPng.Solid(30, 20, 200, 0, 0);
        var logo = QrLogo.FromPng(png);
        var area = LogoArea.Find(code, logo);
        var svg = XDocument.Parse(code.ToSvg(new QrImageOptions { QuietZone = 4, Logo = logo })).Root!;

        var image = svg.Element(xmlns + "image")!;
        await Assert.That(image.Attribute("href")!.Value).IsEqualTo("data:image/png;base64," + Convert.ToBase64String(png));
        await Assert.That(string.Join(' ', new[] { "x", "y", "width", "height" }.Select(name => image.Attribute(name)!.Value)))
            .IsEqualTo($"{area.Column + 5} {area.Row + 5} {area.Columns - 2} {area.Rows - 2}");

        var dark = 0;
        for (var row = 0; row < code.Size; row++)
        {
            for (var column = 0; column < code.Size; column++)
            {
                dark += code[row, column] && !area.Covers(row, column) ? 1 : 0;
            }
        }

        var drawn = System.Text.RegularExpressions.Regex.Matches(svg.Elements(xmlns + "path").Last().Attribute("d")!.Value, @"h(\d+)v1")
            .Sum(match => int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
        await Assert.That(drawn).IsEqualTo(dark);
    }

    [Test]
    [Arguments(100, 100, 30, 30)]
    [Arguments(7, 3, 50, 50)]
    [Arguments(400, 10, 30, 5)]
    public async Task A_logo_keeps_its_colour_at_another_size(int width, int height, int boxWidth, int boxHeight)
    {
        var drawn = QrLogo.FromPng(TestPng.Solid(width, height, 10, 20, 30)).Draw(boxWidth, boxHeight);
        var colours = drawn.Chunk(3).Select(p => (p[0], p[1], p[2])).Distinct().ToList();
        await Assert.That(colours.All(c => c == (10, 20, 30) || c == (255, 255, 255))).IsTrue();
        await Assert.That(colours).Contains(((byte)10, (byte)20, (byte)30));
    }

    private static bool HasRoom(QrCode code, QrImageOptions options)
    {
        try
        {
            LogoArea.Find(code, options.Logo!);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
