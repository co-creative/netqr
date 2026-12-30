using System.Text.RegularExpressions;
using Net.Code.Qr.Tool;

namespace Net.Code.Qr.Tests;

public sealed class CommandLineTests
{
    private static readonly string[] Payment = ["epc", "--name", "Co-Creative BV", "--iban", "BE71 0961 2345 6769"];

    [Test]
    public async Task A_text_goes_to_standard_output_as_svg_when_it_is_redirected()
    {
        var (exit, output, error) = Run(["text", "https://co-creative.be"]);
        await Assert.That((exit, output.TrimEnd(), error)).IsEqualTo((0, QrCode.Encode("https://co-creative.be").ToSvg(), ""));
    }

    [Test]
    public async Task A_terminal_gets_a_drawing_of_every_module()
    {
        var code = QrCode.Encode("hello", new QrOptions { ErrorCorrection = QrErrorCorrection.High });
        var (_, output, _) = Run(["text", "hello", "--level", "H", "--quiet-zone", "0"], terminal: true);
        var lines = Regex.Replace(output, "\e\\[[0-9;]*m", "").TrimEnd('\r', '\n').ReplaceLineEndings("\n").Split('\n');

        var same = lines.Length == (code.Size + 1) / 2;
        for (var row = 0; same && row < code.Size; row++)
        {
            for (var column = 0; column < code.Size; column++)
            {
                same &= code[row, column] == (lines[row / 2][column] is '█' || lines[row / 2][column] == (row % 2 == 0 ? '▀' : '▄'));
            }
        }

        await Assert.That(same).IsTrue();
    }

    [Test]
    public async Task A_payment_is_written_as_png()
    {
        var file = Path.Combine(Path.GetTempPath(), $"netqr-{Guid.NewGuid():N}.png");
        try
        {
            var (exit, output, error) = Run([.. Payment, "--amount", "121.00", "--reference", "+++090/9337/55493+++", "-o", file]);
            await Assert.That((exit, output, error)).IsEqualTo((0, "", ""));
            await Assert.That(Decoder.ReadPng(File.ReadAllBytes(file)).Text).IsEqualTo("BCD\n002\n1\nSCT\n\nCo-Creative BV\nBE71096123456769\nEUR121.00\n\n+++090/9337/55493+++");
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Test]
    [Arguments("--amount", "1,50", "'1,50' is not an amount such as 121.00")]
    [Arguments("--amount", "0", "Amount must be from 0.01")]
    [Arguments("--bic", "GKCC", "'GKCC' is not a valid BIC")]
    [Arguments("--reference", "Invoice 7", "use --message for other text")]
    [Arguments("--output", "code.gif", "must end in .svg or .png")]
    [Arguments("--module-size", "0", "0 is not from 1 to 100")]
    [Arguments("--min-version", "14", "14 is not from 1 to 13")]
    [Arguments("--quiet-zone", "101", "101 is not from 0 to 100")]
    [Arguments("--unknown", "x", "--unknown")]
    public async Task A_wrong_option_gives_one_clear_line_and_no_code(string option, string value, string message)
    {
        var (exit, output, error) = Run([.. Payment, option, value]);
        await Assert.That((exit, output)).IsEqualTo((2, ""));
        await Assert.That(error).Contains(message);
        await Assert.That(error.TrimEnd().Contains('\n')).IsFalse();
    }

    [Test]
    public async Task A_logo_is_drawn_and_a_text_gets_the_room_for_it()
    {
        var folder = Directory.CreateTempSubdirectory("netqr-");
        try
        {
            var logo = Path.Combine(folder.FullName, "logo.png");
            var file = Path.Combine(folder.FullName, "code.png");
            File.WriteAllBytes(logo, TestPng.Solid(10, 10, 0, 0, 200));
            var image = new QrImageOptions { Logo = QrLogo.FromPng(File.ReadAllBytes(logo)) };

            await Assert.That(Run(["text", "netqr", "--logo", logo, "-o", file])).IsEqualTo((0, "", ""));
            var expected = QrCode.Encode("netqr", new QrOptions { ErrorCorrection = QrErrorCorrection.High, MinVersion = 6 });
            await Assert.That(File.ReadAllBytes(file).SequenceEqual(expected.ToPng(image))).IsTrue();
            await Assert.That(Decoder.ReadPng(File.ReadAllBytes(file)).Text).IsEqualTo("netqr");

            // What the person chooses is kept.
            var chosen = QrCode.Encode("netqr", new QrOptions { ErrorCorrection = QrErrorCorrection.Medium, MinVersion = 9 });
            await Assert.That(Run(["text", "netqr", "--logo", logo, "--level", "M", "--min-version", "9"]).Output.TrimEnd()).IsEqualTo(chosen.ToSvg(image));

            await Assert.That(Run([.. Payment, "--logo", logo, "-o", file])).IsEqualTo((0, "", ""));
            await Assert.That(Decoder.ReadPng(File.ReadAllBytes(file)).Text).StartsWith("BCD\n002");

            var (exit, output, error) = Run(["text", "netqr", "--logo", logo], terminal: true);
            await Assert.That((exit, output)).IsEqualTo((2, ""));
            await Assert.That(error).Contains("Use --output");
            await Assert.That(Run(["text", "a", "--logo", file + "x"]).Exit).IsEqualTo(2);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Test]
    public async Task An_invalid_iban_and_a_missing_name_are_reported()
    {
        await Assert.That(Run(["epc", "--name", "A", "--iban", "BE72 0961 2345 6769"]).Error).Contains("is not a valid IBAN");
        await Assert.That(Run(["epc", "--iban", "BE71 0961 2345 6769"]).Error).Contains("--name");
    }

    [Test]
    public async Task A_reference_and_a_message_together_are_refused()
    {
        var (exit, _, error) = Run([.. Payment, "--reference", "+++090/9337/55493+++", "--message", "Invoice 7"]);
        await Assert.That(exit).IsEqualTo(2);
        await Assert.That(error).Contains("not both");
    }

    [Test]
    public async Task Too_much_text_and_an_unwritable_file_are_reported()
    {
        await Assert.That(Run(["text", new string('a', 3000)]).Error).Contains("3000 bytes, and at most 2331 fit");
        await Assert.That(Run(["text", "a", "-o", Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "a.svg")]).Exit).IsEqualTo(2);
    }

    private static (int Exit, string Output, string Error) Run(string[] args, bool terminal = false)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = CommandLine.Run(args, output, error, terminal);
        return (exit, output.ToString(), error.ToString());
    }
}
