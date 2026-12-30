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
            ("qr-parts.svg", Figures.DrawParts()),
            ("qr-path.svg", Figures.DrawPath()),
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
        await Assert.That(page).Contains($"version {code.Version}, with {code.Size} by {code.Size} modules");
        await Assert.That(page).Contains($"{length} characters");
        await Assert.That(page).Contains($"{data - Figures.Filling} bytes. This code has room for {data}");
        await Assert.That(page).Contains($"{correction} correction bytes to the {data} bytes");
        await Assert.That(page).Contains($"any {correction / 2} wrong bytes");
        await Assert.That(page).Contains($"mask {Figures.Mask}");

        var large = Figures.WithRoom;
        var area = LogoArea.Find(large, QrLogo.FromPng(Figures.Logo()));
        var map = QrMatrix.CodewordMap(large.Version);
        await Assert.That(page).Contains($"version {large.Version} at level H has {QrTables.TotalCodewords(large.Version)} bytes in {QrTables.Blocks(large.Version, large.ErrorCorrection)} blocks");
        await Assert.That(page).Contains($"{QrTables.BlockCorrection(large.Version, large.ErrorCorrection) / 2} wrong bytes in each block");
        await Assert.That(page).Contains($"touches {Figures.Hits(area, large, map).Count} bytes, and at most {area.MostHits(large, map)} in one block");
    }

    [Test]
    public async Task The_figure_with_a_logo_shows_a_code_that_is_read()
    {
        var png = Figures.WithRoom.ToPng(new QrImageOptions { Logo = QrLogo.FromPng(Figures.Logo()) });
        await Assert.That(Decoder.FindInPng(png)!.Text).IsEqualTo(Figures.Text);
    }
}
