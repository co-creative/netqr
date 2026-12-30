---
description: Rules specific to netqr, Net.Code.Qr (owned by this repository; compiled into AGENTS.md with the library rules)
applyTo: "**"
---

# netqr (Net.Code.Qr)

QR codes for .NET, SEPA payment codes included, as SVG or PNG and without dependencies. Package `Net.Code.Qr` on nuget.org; repository `co-creative/netqr`.

## Repository

- Library: `Net.Code.Qr` (`net10.0`, no dependencies). `QrCode` knows no format; a format, such as `Epc/`, is a type of its own with
  a `ToQrCode()`. The payment types (`Iban` and the like) are not part of one format.
- Command: `Net.Code.Qr.Tool` (`netqr`), a subcommand for each format. `tools/check-tool.ps1` (run by `tools/ci-extra.sh`) installs it
  and publishes it with native AOT.
- Tests (TUnit on Microsoft.Testing.Platform): `Net.Code.Qr.Tests`. `DocumentationSnippetTests` compiles every
  ```` ```csharp ```` block in `docs/` and runs those that state their output in `// ...` comments after a
  `Console.WriteLine`; mark an excerpt ```` ```csharp fragment ````. `AgentSkillTests` compares the agent skill with
  `docs/FOR_AGENTS.md`.
- Playground: `Net.Code.Qr.Playground` (Blazor WebAssembly). It uses the site's stylesheet and script (`../assets/`), so
  run it on the built site (`kit site`), whose header fills the `<!-- site:header -->` block of `wwwroot/index.html`.
- Site host: `Net.Code.Qr.Site` (`DocSite.Run`).

## Rules

- `docs/images/` is drawn by `Net.Code.Qr.Tests/Figures.cs`: never edit it. `FigureTests` compares it, and writes it when `NETQR_WRITE_FIGURES` is 1.
- The tests read codes with ZXing.Net and StbImageSharp, never with code of our own: we would repeat our own mistakes.
- A page in `docs/` with the comment `<!-- kit:unwritten -->` still has to be written; `kit release` refuses while there is one. Remove
  the comment and the note below it when the page is done.
