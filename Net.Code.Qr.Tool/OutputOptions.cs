using System.CommandLine;
using System.Text;

namespace Net.Code.Qr.Tool;

/// <summary>Where the code goes and how large it is: the same options for every command.</summary>
internal sealed class OutputOptions
{
    private readonly Option<string?> _file = new("--output", "-o") { Description = "The file to write, .svg or .png. An existing file is replaced." };
    private readonly Option<int> _moduleSize = new("--module-size") { Description = "The size of a module in pixels.", DefaultValueFactory = _ => new QrImageOptions().ModuleSize };
    private readonly Option<int> _quietZone = new("--quiet-zone") { Description = "The white border, in modules.", DefaultValueFactory = _ => new QrImageOptions().QuietZone };
    private readonly Option<string?> _logo = new("--logo") { Description = "A PNG file to draw in the middle of the code." };
    private readonly Option<int> _minVersion;
    private readonly int _versionWithLogo;

    /// <param name="largestVersion">The largest version that this kind of code can have.</param>
    /// <param name="versionWithLogo">The smallest version for a code with a logo, unless the person chooses one.</param>
    public OutputOptions(int largestVersion, int versionWithLogo)
    {
        _versionWithLogo = versionWithLogo;
        _minVersion = new("--min-version") { Description = $"The smallest version (size) of the code, 1 to {largestVersion}.", DefaultValueFactory = _ => 1 };
        CheckRange(_minVersion, 1, largestVersion);
        _file.Validators.Add(result =>
        {
            var file = result.Tokens.Count == 1 ? result.Tokens[0].Value : "";
            if (Path.GetExtension(file).ToLowerInvariant() is not (".svg" or ".png"))
            {
                result.AddError($"--output: '{file}' must end in .svg or .png.");
            }
        });
        CheckRange(_moduleSize, 1, 100);
        CheckRange(_quietZone, 0, 100);
    }

    public void AddTo(Command command)
    {
        command.Options.Add(_file);
        command.Options.Add(_moduleSize);
        command.Options.Add(_quietZone);
        command.Options.Add(_logo);
        command.Options.Add(_minVersion);
    }

    /// <summary>The smallest version; larger with a logo, so there is room for it.</summary>
    public int MinVersion(ParseResult result) =>
        HasLogo(result) && result.GetResult(_minVersion) is not { Implicit: false } ? _versionWithLogo : result.GetValue(_minVersion);

    public bool HasLogo(ParseResult result) => result.GetValue(_logo) is not null;

    public void Write(QrCode code, ParseResult result, TextWriter stdout, bool terminal)
    {
        var options = new QrImageOptions
        {
            ModuleSize = result.GetValue(_moduleSize),
            QuietZone = result.GetValue(_quietZone),
            Logo = result.GetValue(_logo) is { } logo ? QrLogo.FromPng(File.ReadAllBytes(logo)) : null,
        };
        if (result.GetValue(_file) is not { } file)
        {
            if (terminal && options.Logo is not null)
            {
                throw new ArgumentException("--logo: a terminal can't show a logo. Use --output to write a file.");
            }

            stdout.WriteLine(terminal ? Draw(code, options.QuietZone) : code.ToSvg(options));
        }
        else if (Path.GetExtension(file).Equals(".png", StringComparison.OrdinalIgnoreCase))
        {
            File.WriteAllBytes(file, code.ToPng(options));
        }
        else
        {
            File.WriteAllText(file, code.ToSvg(options));
        }
    }

    /// <summary>
    /// The code in characters, two rows of modules in a line. It sets black on white itself, so it can be scanned in a
    /// dark and in a light terminal.
    /// </summary>
    internal static string Draw(QrCode code, int quietZone)
    {
        var text = new StringBuilder();
        for (var row = -quietZone; row < code.Size + quietZone; row += 2)
        {
            text.Append("\e[38;2;0;0;0;48;2;255;255;255m");
            for (var column = -quietZone; column < code.Size + quietZone; column++)
            {
                text.Append((Dark(row, column), Dark(row + 1, column)) switch
                {
                    (true, true) => '█',
                    (true, false) => '▀',
                    (false, true) => '▄',
                    _ => ' ',
                });
            }

            text.Append("\e[0m").AppendLine();
        }

        return text.ToString().TrimEnd('\r', '\n');

        bool Dark(int row, int column) =>
            row >= 0 && row < code.Size && column >= 0 && column < code.Size && code[row, column];
    }

    private static void CheckRange(Option<int> option, int least, int most) => option.Validators.Add(result =>
    {
        if (result.Tokens.Count == 1 && int.TryParse(result.Tokens[0].Value, out var value) && (value < least || value > most))
        {
            result.AddError($"{option.Name}: {value} is not from {least} to {most}.");
        }
    });
}
