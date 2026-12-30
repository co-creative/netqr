using System.Globalization;
using System.Text;

namespace Net.Code.Qr;

internal static class SvgWriter
{
    public static string Write(QrCode code, QrImageOptions options)
    {
        var modules = code.Size + 2 * options.QuietZone;
        var pixels = modules * options.ModuleSize;
        var area = options.Logo is { } logo ? LogoArea.Find(code, logo) : default;
        var svg = new StringBuilder();
        svg.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{pixels}\" height=\"{pixels}\" viewBox=\"0 0 {modules} {modules}\" shape-rendering=\"crispEdges\">");
        svg.Append(CultureInfo.InvariantCulture, $"<path fill=\"#fff\" d=\"M0 0h{modules}v{modules}H0z\"/><path d=\"");

        // One rectangle for every run of dark modules in a row.
        for (var row = 0; row < code.Size; row++)
        {
            for (var column = 0; column < code.Size; column++)
            {
                var start = column;
                while (column < code.Size && code[row, column] && !area.Covers(row, column))
                {
                    column++;
                }

                if (column > start)
                {
                    var length = column - start;
                    svg.Append(CultureInfo.InvariantCulture, $"M{start + options.QuietZone} {row + options.QuietZone}h{length}v1h-{length}z");
                }
            }
        }

        svg.Append("\"/>");
        if (options.Logo is not null)
        {
            svg.Append(CultureInfo.InvariantCulture, $"<image x=\"{area.Column + 1 + options.QuietZone}\" y=\"{area.Row + 1 + options.QuietZone}\" width=\"{area.Columns - 2}\" height=\"{area.Rows - 2}\" href=\"{options.Logo.ToDataUri()}\"/>");
        }

        return svg.Append("</svg>").ToString();
    }
}
