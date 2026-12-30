using System.Globalization;
using System.Text;

namespace Net.Code.Qr.Tests;

/// <summary>
/// The figures of docs/HOW_QR_CODES_WORK.md, drawn from the codes that the library makes, so they show what it really does.
/// </summary>
internal static class Figures
{
    public const string Text = "https://co-creative.be";

    /// <summary>How many of the content codewords of <see cref="Example"/> are filling.</summary>
    public const int Filling = 4;

    private const string Dark = "#1f2937";
    private const string Font = "font-family=\"system-ui, 'Segoe UI', sans-serif\"";

    private static readonly (string Name, string Dark, string Light)[] Parts =
    [
        ("Finder patterns", "#5b3fd9", "#e6e1fb"),
        ("Timing patterns", "#b45309", "#fde3bd"),
        ("Alignment pattern", "#0b7a75", "#c9ece9"),
        ("Format information", "#be185d", "#fbd3e3"),
        ("Everything else", "#b6bbc4", "#ffffff"),
    ];

    public static QrCode Example { get; } = QrCode.Encode(Text);

    public static QrCode WithRoom { get; } = QrCode.Encode(Text, new QrOptions { ErrorCorrection = QrErrorCorrection.High, MinVersion = 6 });

    /// <summary>The mask that the example has, from the format bits next to the finder at the top left.</summary>
    public static int Mask
    {
        get
        {
            var bits = 0;
            for (var column = 2; column < 5; column++)
            {
                bits = bits << 1 | (Example[8, column] ? 1 : 0);
            }

            return bits ^ 0b101; // the fixed pattern over the format
        }
    }

    /// <summary>The mark of co-creative, two brackets, as an image with a transparent background.</summary>
    public static byte[] Logo() => TestPng.Draw(106, 110, (x, y) =>
        Bracket(105 - x, 109 - y) ? [0xA9, 0x4F, 0x5E, 255]
        : Bracket(x, y) ? [0x1F, 0x29, 0x37, 255]
        : [255, 255, 255, 0]);

    /// <summary>The bracket at the top left, which opens to the right; the other is the same, turned around.</summary>
    private static bool Bracket(int x, int y) => x < 66 && y < 86 && (x < 18 || y < 18 || y >= 68);
    /// <summary>The patterns that help a reader to find the grid.</summary>
    public static string DrawPatterns() => DrawParts("The patterns that help to find the grid", 0, 1, 2);

    public static string DrawFormat() => DrawParts("The format information", 3);

    /// <summary>The rows around the timing pattern at the top, with a number for each column.</summary>
    public static string DrawTiming()
    {
        const int Module = 28;
        var svg = Start(748, 178, "The timing pattern as a ruler");
        for (var column = 0; column < Example.Size; column++)
        {
            var timing = column is > 7 and < 17;
            var x = 24 + column * Module;
            svg.Append(CultureInfo.InvariantCulture, $"<text x=\"{x + Module / 2}\" y=\"30\" text-anchor=\"middle\" font-size=\"13\" font-weight=\"{(timing ? 700 : 400)}\" fill=\"{(timing ? "#b45309" : "#6b7280")}\" {Font}>{column + 1}</text>");
            for (var row = 4; row < 8; row++)
            {
                var part = Parts[Part(row, column) is var p && p == 3 ? 4 : p];
                Square(svg, x, 42 + (row - 4) * Module, Module, Example[row, column] ? part.Dark : part.Light);
            }
        }

        return End(svg);
    }

    /// <summary>The eight masks, each with the penalty points that the example would get.</summary>
    public static string DrawMasks()
    {
        const int Module = 6;
        var svg = Start(736, 430, "The eight masks");
        var map = QrMatrix.CodewordMap(Example.Version);
        for (var mask = 0; mask < 8; mask++)
        {
            var (left, top) = (20 + mask % 4 * 182, 20 + mask / 4 * 208);
            if (mask == Mask)
            {
                svg.Append(CultureInfo.InvariantCulture, $"<path fill=\"#e6e1fb\" d=\"M{left - 10} {top - 10}h170v202h-170z\"/>");
            }

            for (var row = 0; row < Example.Size; row++)
            {
                for (var column = 0; column < Example.Size; column++)
                {
                    var colour = map[row * Example.Size + column] < 0 ? "#d9dce1" : QrMatrix.Inverts(mask, row, column) ? "#5b3fd9" : "#fff";
                    Square(svg, left + column * Module, top + row * Module, Module, colour);
                }
            }

            Label(svg, left, top + 180, $"Mask {mask}: {Penalty(mask)} points");
        }

        return End(svg);
    }

    /// <summary>The penalty points of the example with a mask.</summary>
    public static int Penalty(int mask) => QrMatrix.PenaltyWith(
        mask, Example.Version, Example.ErrorCorrection, QrCodewords.Create(QrSegment.FromBytes(Encoding.UTF8.GetBytes(Text)), Example.Version, Example.ErrorCorrection));

    /// <summary>The example with some parts in their own colour, and the rest in grey.</summary>
    private static string DrawParts(string title, params int[] shown)
    {
        const int Module = 14;
        var svg = Start(680, 406, title);
        var code = Example;
        for (var row = 0; row < code.Size; row++)
        {
            for (var column = 0; column < code.Size; column++)
            {
                var part = Part(row, column);
                var colours = Parts[shown.Contains(part) ? part : 4];
                Square(svg, 28 + column * Module, 28 + row * Module, Module, code[row, column] ? colours.Dark : colours.Light);
            }
        }

        var legend = shown.Append(4).ToList();
        for (var i = 0; i < legend.Count; i++)
        {
            Square(svg, 420, 60 + i * 40, 18, Parts[legend[i]].Dark);
            Label(svg, 448, 74 + i * 40, Parts[legend[i]].Name);
        }

        return End(svg);
    }
    public static string DrawPath()
    {
        const int Module = 20;
        var svg = Start(780, 556, "The order of the bytes in a QR code");
        var size = Example.Size;
        var map = QrMatrix.CodewordMap(Example.Version);
        var content = QrTables.DataCodewords(Example.Version, Example.ErrorCorrection);
        for (var index = 0; index < map.Length; index++)
        {
            var colour = map[index] switch
            {
                -1 => "#c3c7cf",
                var c when c < content - Filling => "#bfd5fb",
                var c when c < content => "#fde3bd",
                _ => "#dcd3f9",
            };
            Square(svg, 28 + index % size * Module, 28 + index / size * Module, Module, colour);
        }

        // A line between two bytes.
        svg.Append("<path stroke=\"#fff\" stroke-width=\"2\" d=\"");
        for (var row = 0; row < size; row++)
        {
            for (var column = 0; column < size; column++)
            {
                var index = row * size + column;
                var (x, y) = (28 + column * Module, 28 + row * Module);
                if (column + 1 < size && map[index] != map[index + 1])
                {
                    svg.Append(CultureInfo.InvariantCulture, $"M{x + Module} {y}v{Module}");
                }

                if (row + 1 < size && map[index] != map[index + size])
                {
                    svg.Append(CultureInfo.InvariantCulture, $"M{x} {y + Module}h{Module}");
                }
            }
        }

        svg.Append("\"/><path fill=\"none\" stroke=\"").Append(Dark).Append("\" stroke-opacity=\".35\" stroke-width=\"1.5\" d=\"");
        var order = QrMatrix.ContentModules(Example.Version);
        for (var i = 0; i < order.Length; i++)
        {
            svg.Append(CultureInfo.InvariantCulture, $"{(i == 0 ? 'M' : 'L')}{38 + order[i] % size * Module} {38 + order[i] / size * Module}");
        }

        svg.Append("\"/>");
        for (var i = 0; i < order.Length; i += 8)
        {
            svg.Append(CultureInfo.InvariantCulture, $"<text x=\"{38 + order[i] % size * Module}\" y=\"{42 + order[i] / size * Module}\" text-anchor=\"middle\" font-size=\"11\" font-weight=\"700\" fill=\"{Dark}\" {Font}>{i / 8 + 1}</text>");
        }

        (string, string)[] legend =
        [
            ("#bfd5fb", $"Content: 1 to {content - Filling}"),
            ("#fde3bd", $"Filling: {content - Filling + 1} to {content}"),
            ("#dcd3f9", $"Correction: {content + 1} to {order.Length / 8}"),
            ("#c3c7cf", "Not for the text"),
        ];
        for (var i = 0; i < legend.Length; i++)
        {
            Square(svg, 562, 60 + i * 36, 18, legend[i].Item1);
            Label(svg, 590, 74 + i * 36, legend[i].Item2);
        }

        return End(svg);
    }

    /// <summary>A page that places the bits one by one, when a person presses Play. It is shown in a frame.</summary>
    public static string AnimatePath()
    {
        var size = Example.Size;
        var order = QrMatrix.ContentModules(Example.Version);
        var free = order.ToHashSet();
        var patterns = string.Concat(Enumerable.Range(0, size * size).Select(index =>
        {
            var part = Part(index / size, index % size);
            return free.Contains(index) ? '.' : part >= 3 ? 'r' : Example[index / size, index % size] ? 'd' : 'l';
        }));
        var content = QrTables.DataCodewords(Example.Version, Example.ErrorCorrection);
        return PathPage
            .Replace("$SIZE", size.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("$PATTERNS", patterns, StringComparison.Ordinal)
            .Replace("$ORDER", string.Join(',', order), StringComparison.Ordinal)
            .Replace("$BITS", PlacedBits(), StringComparison.Ordinal)
            .Replace("$TEXT", (content - Filling).ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("$CONTENT", content.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("$BYTES", (order.Length / 8).ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .ReplaceLineEndings("\n");
    }

    /// <summary>The bits as they are in the example, along the path and without the mask.</summary>
    public static string PlacedBits() => string.Concat(QrMatrix.ContentModules(Example.Version).Select(index =>
        Example[index / Example.Size, index % Example.Size] ^ QrMatrix.Inverts(Mask, index / Example.Size, index % Example.Size) ? '1' : '0'));

    private const string PathPage = """
        <!DOCTYPE html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width">
        <meta name="robots" content="noindex">
        <title>Placing the bytes of a QR code</title>
        <style>
        * { box-sizing: border-box; }
        body { margin: 0; padding: 14px; height: 100vh; display: flex; flex-direction: column; align-items: center; gap: 10px; background: #fff; color: #1f2937; font: 15px system-ui, "Segoe UI", sans-serif; }
        #grid { flex: 1; min-height: 0; width: 100%; }
        #status { min-height: 1.4em; text-align: center; }
        #bits { display: flex; gap: 3px; }
        #bits span { width: 28px; height: 28px; display: grid; place-items: center; border: 1px solid #c3c7cf; border-radius: 4px; font-weight: 700; }
        #bits .now { outline: 3px solid #be185d; }
        .controls { display: flex; flex-wrap: wrap; justify-content: center; align-items: center; gap: 8px; }
        button { min-width: 84px; padding: 7px 12px; border: 1px solid #6b7280; border-radius: 6px; background: #fff; color: inherit; font: inherit; cursor: pointer; }
        #play { border-color: #5b3fd9; background: #5b3fd9; color: #fff; }
        button:disabled { opacity: .5; cursor: default; }
        :focus-visible { outline: 3px solid #be185d; outline-offset: 2px; }
        input { width: 150px; accent-color: #5b3fd9; }
        </style>
        </head>
        <body>
        <svg id="grid" role="img" aria-label="The grid of the code, which fills with bits from the bottom right to the left"></svg>
        <div id="status"></div>
        <div id="bits" aria-hidden="true"></div>
        <div class="controls">
        <button id="play" type="button">Play</button>
        <button id="next" type="button">Next byte</button>
        <input id="at" type="range" min="0" max="$BYTES" value="0" aria-label="Bytes placed">
        </div>
        <script>
        const size = $SIZE, text = $TEXT, content = $CONTENT, bytes = $BYTES;
        const patterns = "$PATTERNS";
        const order = [$ORDER];
        const bits = "$BITS";
        const kinds = [
          { name: "text", colours: ["#d3e2fd", "#1d4ed8"] },
          { name: "filling", colours: ["#fde3bd", "#b45309"] },
          { name: "correction", colours: ["#e6e1fb", "#5b3fd9"] }];
        const kind = byte => kinds[byte < text ? 0 : byte < content ? 1 : 2];
        const fixed = { d: "#9aa0ab", l: "#eceef1", r: "#d3d6dc", ".": "#fff" };
        const $ = id => document.getElementById(id);
        const element = (name, attributes) => {
          const e = document.createElementNS("http://www.w3.org/2000/svg", name);
          for (const key in attributes) e.setAttribute(key, attributes[key]);
          return $("grid").appendChild(e);
        };

        $("grid").setAttribute("viewBox", `-.2 -.2 ${size + .4} ${size + .4}`);
        const modules = [...patterns].map((p, i) => element("rect", {
          x: i % size, y: Math.floor(i / size), width: 1, height: 1, fill: fixed[p], stroke: "#d3d6dc", "stroke-width": .04 }));
        const head = element("rect", { width: 1, height: 1, fill: "none", stroke: "#be185d", "stroke-width": .22 });
        const cells = Array.from({ length: 8 }, () => $("bits").appendChild(document.createElement("span")));

        let placed = 0, stop = 0, timer = 0;

        function colour(bit) {
          return kind(Math.floor(bit / 8)).colours[+bits[bit]];
        }

        function show(count) {
          for (let i = Math.min(placed, count); i < Math.max(placed, count); i++) {
            modules[order[i]].setAttribute("fill", i < count ? colour(i) : fixed["."]);
          }
          placed = count;
          const last = Math.max(placed - 1, 0), byte = Math.floor(last / 8);
          head.setAttribute("x", order[last] % size);
          head.setAttribute("y", Math.floor(order[last] / size));
          head.setAttribute("visibility", placed && placed < order.length ? "visible" : "hidden");
          cells.forEach((cell, i) => {
            const bit = byte * 8 + i, done = bit < placed;
            cell.textContent = bits[bit];
            cell.style.background = done ? colour(bit) : "#fff";
            cell.style.color = done && bits[bit] === "1" ? "#fff" : "#1f2937";
            cell.className = placed && bit === last ? "now" : "";
          });
          $("status").textContent = placed === 0 ? "The empty grid, and the bits of byte 1"
            : placed === order.length ? `All ${bytes} bytes are in their place`
            : `Byte ${byte + 1} of ${bytes}: ${kind(byte).name}`;
          $("at").value = Math.floor(placed / 8);
          $("next").disabled = placed === order.length;
          $("play").textContent = timer ? "Pause" : placed === order.length ? "Again" : "Play";
        }

        // Slow enough to follow the first bytes, and then faster.
        function wait() {
          return stop < order.length || placed < 16 ? 260 : placed < 64 ? 90 : 28;
        }

        function step() {
          timer = placed + 1 < stop ? setTimeout(step, wait()) : 0;
          show(placed + 1);
        }

        function pause() {
          clearTimeout(timer);
          timer = 0;
        }

        $("play").onclick = () => {
          if (timer) {
            pause();
            show(placed);
            return;
          }
          if (placed === order.length) show(0);
          stop = order.length;
          step();
        };
        $("next").onclick = () => {
          pause();
          stop = (Math.floor(placed / 8) + 1) * 8;
          step();
        };
        $("at").oninput = () => {
          pause();
          show($("at").value * 8);
        };
        show(0);
        </script>
        </body>
        </html>

        """;

    public static string DrawMask()
    {
        const int Module = 8;
        var svg = Start(712, 262, "A mask on a QR code");
        var size = Example.Size;
        var map = QrMatrix.CodewordMap(Example.Version);
        for (var row = 0; row < size; row++)
        {
            for (var column = 0; column < size; column++)
            {
                // The spare modules are masked too, but the map doesn't tell them from the fixed patterns.
                var free = map[row * size + column] >= 0;
                var inverted = free && QrMatrix.Inverts(Mask, row, column);
                var (x, y) = (16 + column * Module, 16 + row * Module);
                Square(svg, x, y, Module, Example[row, column] ^ inverted ? Dark : "#fff");
                Square(svg, x + 240, y, Module, !free ? "#e3e5e9" : inverted ? "#5b3fd9" : "#fff");
                Square(svg, x + 480, y, Module, Example[row, column] ? Dark : "#fff");
            }
        }

        string[] captions = ["Before", $"Mask {Mask}", "After"];
        for (var i = 0; i < 3; i++)
        {
            svg.Append(CultureInfo.InvariantCulture, $"<text x=\"{116 + i * 240}\" y=\"243\" text-anchor=\"middle\" font-size=\"15\" fill=\"{Dark}\" {Font}>{captions[i]}</text>");
        }

        return End(svg);
    }

    /// <summary>A code with a logo, and the same code with the bytes that the logo damages.</summary>
    public static string DrawLogo(byte[] logo)
    {
        const int Module = 8;
        var svg = Start(740, 392, "A logo and the bytes that it covers");
        var code = WithRoom;
        var image = new QrImageOptions { ModuleSize = Module, QuietZone = 0, Logo = QrLogo.FromPng(logo) };
        svg.Append(code.ToSvg(image).Replace("<svg ", "<svg x=\"24\" y=\"24\" ", StringComparison.Ordinal));

        var map = QrMatrix.CodewordMap(code.Version);
        var area = LogoArea.Find(code, image.Logo);
        var hit = Hits(area, code, map);
        for (var row = 0; row < code.Size; row++)
        {
            for (var column = 0; column < code.Size; column++)
            {
                var dark = code[row, column];
                var colour = area.Covers(row, column) ? "#a94f5e"
                    : hit.Contains(map[row * code.Size + column]) ? dark ? "#c98793" : "#f3dde1"
                    : dark ? "#9aa0ab" : "#fff";
                Square(svg, 388 + column * Module, 24 + row * Module, Module, colour);
            }
        }

        Label(svg, 24, 376, "The code");
        Label(svg, 388, 376, $"{hit.Count} of its {QrTables.TotalCodewords(code.Version)} bytes are damaged");
        return End(svg);
    }

    public static HashSet<int> Hits(LogoArea area, QrCode code, int[] map)
    {
        var hits = Enumerable.Range(0, map.Length).Where(i => area.Covers(i / code.Size, i % code.Size)).Select(i => map[i]).ToHashSet();
        hits.Remove(-1);
        return hits;
    }

    private static int Part(int row, int column)
    {
        var last = Example.Size - 1;
        var centre = QrTables.AlignmentCentres(Example.Version)[^1];
        if (row < 8 && (column < 8 || column > last - 8) || row > last - 8 && column < 8)
        {
            return 0;
        }

        if (row == 6 || column == 6)
        {
            return 1;
        }

        if (Math.Abs(row - centre) <= 2 && Math.Abs(column - centre) <= 2)
        {
            return 2;
        }

        return row == 8 && (column < 9 || column > last - 8) || column == 8 && (row < 9 || row > last - 8) ? 3 : 4;
    }

    private static StringBuilder Start(int width, int height, string title) => new StringBuilder()
        .Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\">")
        .Append(CultureInfo.InvariantCulture, $"<title>{title}</title><path fill=\"#fff\" d=\"M0 0h{width}v{height}H0z\"/><g shape-rendering=\"crispEdges\">");

    private static string End(StringBuilder svg) => svg.Append("</g></svg>\n").ToString();

    private static void Square(StringBuilder svg, int x, int y, int size, string colour) =>
        svg.Append(CultureInfo.InvariantCulture, $"<path fill=\"{colour}\" d=\"M{x} {y}h{size}v{size}h-{size}z\"/>");

    private static void Label(StringBuilder svg, int x, int y, string text) =>
        svg.Append(CultureInfo.InvariantCulture, $"<text x=\"{x}\" y=\"{y}\" font-size=\"15\" fill=\"{Dark}\" {Font}>{text}</text>");
}
