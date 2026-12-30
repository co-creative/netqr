using System.Text;

namespace Net.Code.Qr.Tests;

/// <summary>
/// Compares the figures in docs/images with what the library makes now, and checks the numbers in the text around them.
/// Set <c>NETQR_WRITE_FIGURES</c> to 1 to write the figures instead.
/// </summary>
public sealed class FigureTests
{
    private static readonly string Folder = Path.Combine(Repository.Docs, "images");

    [Test]
    public async Task The_figures_are_up_to_date()
    {
        var write = Environment.GetEnvironmentVariable("NETQR_WRITE_FIGURES") == "1";
        var logo = Path.Combine(Folder, "logo.png");
        if (write)
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(logo, Figures.Logo());
        }

        // Another version of zlib may compress the same image to other bytes, so compare the pixels.
        var bytes = File.ReadAllBytes(logo);
        await Assert.That(QrLogo.FromPng(bytes).Pixels.SequenceEqual(QrLogo.FromPng(Figures.Logo()).Pixels)).IsTrue();

        foreach (var (name, svg) in new[]
        {
            ("qr-patterns.svg", Figures.DrawPatterns()),
            ("qr-timing.svg", Figures.DrawTiming()),
            ("qr-format.svg", Figures.DrawFormat()),
            ("qr-masks.svg", Figures.DrawMasks()),
            ("qr-path.svg", Figures.DrawPath()),
            ("qr-placing.html", Figures.AnimatePath()),
            ("qr-mask.svg", Figures.DrawMask()),
            ("qr-logo.svg", Figures.DrawLogo(bytes)),
        })
        {
            var file = Path.Combine(Folder, name);
            if (write)
            {
                File.WriteAllText(file, svg);
            }

            await Assert.That(File.ReadAllText(file).ReplaceLineEndings("\n") == svg).IsTrue().Because($"{name} is out of date: run the tests with NETQR_WRITE_FIGURES=1");
        }
    }

    [Test]
    public async Task The_page_gives_the_right_numbers()
    {
        var page = File.ReadAllText(Path.Combine(Repository.Docs, "HOW_QR_CODES_WORK.md"));

        var code = Figures.Example;
        var data = QrTables.DataCodewords(code.Version, code.ErrorCorrection);
        var correction = QrTables.BlockCorrection(code.Version, code.ErrorCorrection);
        var length = Encoding.UTF8.GetByteCount(Figures.Text);
        await Assert.That(QrTables.Blocks(code.Version, code.ErrorCorrection)).IsEqualTo(1);

        // A mode of 4 bits, a length of 8, and an end of 4.
        await Assert.That((4 + 8 + length * 8 + 4) / 8 + Figures.Filling).IsEqualTo(data);
        await Assert.That(page).Contains($"Our text has {length} characters");
        await Assert.That(page).Contains($"Together that is {data - Figures.Filling} bytes.");
        await Assert.That(page).Contains($"version {code.Version} has room for {data} bytes and {correction} extra bytes");
        await Assert.That(page).Contains($"so {Figures.Filling} bytes of filling");
        await Assert.That(page).Contains($"any {correction / 2} wrong bytes");
        await Assert.That(page).Contains($"the {data + correction} bytes: {data} for the text with its filling, and {correction} for the correction");
        await Assert.That(page).Contains($"{Spare(code)} modules that are left over");

        // The library picks the mask with the fewest points, and the format information says the same.
        await Assert.That(Enumerable.Range(0, 8).MinBy(Figures.Penalty)).IsEqualTo(Figures.Mask);
        await Assert.That(page).Contains($"that is mask {Figures.Mask}, with {Figures.Penalty(Figures.Mask)} points");
        await Assert.That(page).Contains($"`{Convert.ToString(Figures.Mask, 2).PadLeft(3, '0')}` for mask {Figures.Mask}");

        var large = Figures.WithRoom;
        var area = LogoArea.Find(large, QrLogo.FromPng(Figures.Logo()));
        var map = QrMatrix.CodewordMap(large.Version);
        await Assert.That(page).Contains($"at level H, in version {large.Version} to make more room. It has {QrTables.TotalCodewords(large.Version)} bytes in {QrTables.Blocks(large.Version, large.ErrorCorrection)} blocks");
        await Assert.That(page).Contains($"{QrTables.BlockCorrection(large.Version, large.ErrorCorrection) / 2} wrong bytes in each block");
        await Assert.That(page).Contains($"The logo hits {Figures.Hits(area, large, map).Count} bytes, and at most {area.MostHits(large, map)} in one block");

        static int Spare(QrCode code)
        {
            // Every module, without the 3 finders with their border, the timing and alignment patterns, the format and the bytes.
            return code.Size * code.Size - 3 * 64 - 2 * (code.Size - 16) - 25 - 31 - 8 * QrTables.TotalCodewords(code.Version);
        }
    }

    [Test]
    public async Task The_animation_places_the_bytes_of_the_text()
    {
        var code = Figures.Example;
        var bytes = QrCodewords.Create(QrSegment.FromBytes(Encoding.UTF8.GetBytes(Figures.Text)), code.Version, code.ErrorCorrection);
        await Assert.That(Figures.PlacedBits()).IsEqualTo(string.Concat(bytes.Select(b => Convert.ToString(b, 2).PadLeft(8, '0'))));

        // The mode, the length and the first letter, as in the table on the page.
        await Assert.That(Figures.PlacedBits()).StartsWith("0100" + "00010110" + "01101000");
    }

    [Test]
    public async Task The_table_of_sizes_says_what_fits()
    {
        var rows = File.ReadLines(Path.Combine(Repository.Docs, "HOW_QR_CODES_WORK.md"))
            .Select(line => System.Text.RegularExpressions.Regex.Match(line, @"^\| (\d+) \| (\d+) x \2 \| ([LMQH]) \| (\d+) \| (\d+) \| (\d+) \|$"))
            .Where(match => match.Success)
            .ToList();
        await Assert.That(rows.Count).IsEqualTo(8);
        foreach (var row in rows)
        {
            var options = new QrOptions
            {
                MaxVersion = Number(row, 1),
                ErrorCorrection = (QrErrorCorrection)"LMQH".IndexOf(row.Groups[3].Value, StringComparison.Ordinal),
            };
            await Assert.That(Number(row, 2)).IsEqualTo(17 + 4 * options.MaxVersion);
            foreach (var (character, most) in new[] { ('1', Number(row, 4)), ('A', Number(row, 5)), ('a', Number(row, 6)) })
            {
                await Assert.That(QrCode.Encode(new string(character, most), options).Version).IsEqualTo(options.MaxVersion);
                await Assert.That(() => QrCode.Encode(new string(character, most + 1), options)).Throws<ArgumentException>();
            }
        }

        static int Number(System.Text.RegularExpressions.Match match, int group) =>
            int.Parse(match.Groups[group].Value, System.Globalization.CultureInfo.InvariantCulture);
    }
    [Test]
    public async Task The_figure_with_a_logo_shows_a_code_that_is_read()
    {
        var png = Figures.WithRoom.ToPng(new QrImageOptions { Logo = QrLogo.FromPng(Figures.Logo()) });
        await Assert.That(Decoder.FindInPng(png)!.Text).IsEqualTo(Figures.Text);
    }
}
