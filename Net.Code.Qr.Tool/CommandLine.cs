using System.CommandLine;
using System.Globalization;

namespace Net.Code.Qr.Tool;

/// <summary>The command line of <c>netqr</c>: a subcommand for each kind of code, with the same options for the result.</summary>
internal static class CommandLine
{
    /// <summary>The code was made.</summary>
    public const int Success = 0;

    /// <summary>No code was made: a wrong argument, invalid content or a file that can't be written.</summary>
    public const int Failed = 2;

    /// <summary>Runs netqr. Errors go to <paramref name="stderr"/>, and <paramref name="stdout"/> then stays empty.</summary>
    /// <param name="args">The arguments.</param>
    /// <param name="stdout">Gets the code when there is no output file.</param>
    /// <param name="stderr">Gets the errors.</param>
    /// <param name="terminal">Whether a person sees the output: the code is then drawn, and is SVG otherwise.</param>
    public static int Run(string[] args, TextWriter stdout, TextWriter stderr, bool terminal)
    {
        var result = Root(stdout, terminal).Parse(args);
        if (result.Errors.Count > 0)
        {
            var messages = result.Errors.Select(e => e.Message.ReplaceLineEndings(" ")).Distinct();
            stderr.WriteLine($"netqr: {string.Join(" ", messages)} Run 'netqr --help' for usage.");
            return Failed;
        }

        try
        {
            return result.Invoke(new InvocationConfiguration { Output = stdout, Error = stderr, EnableDefaultExceptionHandler = false });
        }
        catch (EpcValidationException e)
        {
            foreach (var error in e.Errors)
            {
                stderr.WriteLine($"netqr: {error.Field}: {error.Message}");
            }

            return Failed;
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException)
        {
            stderr.WriteLine($"netqr: {e.Message.ReplaceLineEndings(" ")}");
            return Failed;
        }
    }

    private static RootCommand Root(TextWriter stdout, bool terminal) =>
        new("Makes QR codes: in the terminal, or as an SVG or PNG file.")
        {
            Text(stdout, terminal),
            Epc(stdout, terminal),
        };

    private static Command Text(TextWriter stdout, bool terminal)
    {
        var text = new Argument<string>("text") { Description = "The text or the web address in the code." };
        var level = new Option<string>("--level", "-l") { Description = "The error correction: L, M, Q or H, from little to much.", DefaultValueFactory = _ => "M" };
        level.AcceptOnlyFromAmong("L", "M", "Q", "H");
        var output = new OutputOptions(largestVersion: 40, versionWithLogo: 6);

        var command = new Command("text", "Makes a code of a text, such as a web address.") { text, level };
        output.AddTo(command);
        command.SetAction(result =>
        {
            // A logo needs more correction, unless the person chose the level.
            var options = new QrOptions
            {
                ErrorCorrection = output.HasLogo(result) && result.GetResult(level) is not { Implicit: false }
                    ? QrErrorCorrection.High
                    : (QrErrorCorrection)"LMQH".IndexOf(result.GetRequiredValue(level), StringComparison.Ordinal),
                MinVersion = output.MinVersion(result),
            };
            output.Write(QrCode.Encode(result.GetRequiredValue(text), options), result, stdout, terminal);
            return Success;
        });
        return command;
    }

    private static Command Epc(TextWriter stdout, bool terminal)
    {
        var name = new Option<string>("--name") { Description = "The name of the beneficiary.", Required = true };
        var iban = Value<Iban>("--iban", "The account of the beneficiary.", Iban.TryParse, "a valid IBAN");
        iban.Required = true;
        var bic = Value<Bic?>("--bic", "The bank of the beneficiary; optional within the EEA.", (string? s, out Bic? value) =>
        {
            var valid = Bic.TryParse(s, out var parsed);
            value = parsed;
            return valid;
        }, "a valid BIC");
        var amount = Value<decimal?>("--amount", "The amount in euro, such as 121.00. Without it, the payer fills it in.", (string? s, out decimal? value) =>
        {
            // No thousands separators: 1,50 must not become 150.
            var valid = decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsed);
            value = parsed;
            return valid;
        }, "an amount such as 121.00, with a point");
        var reference = Value<EpcRemittance?>("--reference", "A structured reference: +++090/9337/55493+++ or RF18 5390 0754 7034.", EpcRemittance.TryParseStructured, "a valid structured reference; use --message for other text");
        var message = new Option<string?>("--message") { Description = "What the payment is for, as free text." };
        var purpose = new Option<string?>("--purpose") { Description = "The ISO 20022 purpose code, such as GDDS." };
        var output = new OutputOptions(largestVersion: 13, versionWithLogo: 10);
        var command = new Command("epc", "Makes a SEPA payment code (EPC069-12), for a banking app to scan.") { name, iban, bic, amount, reference, message, purpose };
        output.AddTo(command);
        command.Validators.Add(result =>
        {
            if (result.GetResult(reference) is not null && result.GetResult(message) is not null)
            {
                result.AddError("Use --reference or --message, not both.");
            }
        });
        command.SetAction(result =>
        {
            var payment = new EpcPayment
            {
                Name = result.GetRequiredValue(name),
                Iban = result.GetRequiredValue(iban),
                Bic = result.GetValue(bic),
                Amount = result.GetValue(amount),
                Remittance = result.GetValue(reference) ?? (result.GetValue(message) is { } text ? EpcRemittance.Unstructured(text) : null),
                Purpose = result.GetValue(purpose),
            };
            output.Write(payment.ToQrCode(output.MinVersion(result)), result, stdout, terminal);
            return Success;
        });
        return command;
    }

    private delegate bool TryParse<T>(string? text, out T value);

    private static Option<T> Value<T>(string name, string description, TryParse<T> tryParse, string expected) => new(name)
    {
        Description = description,
        CustomParser = result =>
        {
            var text = result.Tokens.Count == 1 ? result.Tokens[0].Value : null;
            if (!tryParse(text, out var value))
            {
                result.AddError($"{name}: '{text}' is not {expected}.");
            }

            return value;
        },
    };
}
