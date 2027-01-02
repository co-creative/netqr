using System.Text;
using Net.Code.EpcQr.Tool;

// The blocks of a code in the terminal, and the text of an SVG, whatever the console code page.
Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

return CommandLine.Run(args, Console.Out, Console.Error, terminal: !Console.IsOutputRedirected);
