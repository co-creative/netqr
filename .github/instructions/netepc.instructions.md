---
description: Rules specific to netepc, Net.Code.EpcQr (owned by this repository; compiled into AGENTS.md with the library rules)
applyTo: "**"
---

# netepc (Net.Code.EpcQr)

SEPA payments as a QR code (EPC069-12), as SVG or PNG. Package `Net.Code.EpcQr` on nuget.org; repository `co-creative/netepc`.

## Repository

- Library: `Net.Code.EpcQr` (`net10.0`). Only the rules of EPC069-12 are here. The QR code and its image are in Net.Code.Barcodes,
  and the number types in Net.Code.Identifiers: change them there.
- Command: `Net.Code.EpcQr.Tool` (`netepc`). `tools/check-tool.ps1` (run by `tools/ci-extra.sh`) installs it
  and publishes it with native AOT.
- Tests (TUnit on Microsoft.Testing.Platform): `Net.Code.EpcQr.Tests`. `DocumentationSnippetTests` compiles every
  ```` ```csharp ```` block in `docs/` and runs those that state their output in `// ...` comments after a
  `Console.WriteLine`; mark an excerpt ```` ```csharp fragment ````. `AgentSkillTests` compares the agent skill with
  `docs/FOR_AGENTS.md`.
- Playground: `Net.Code.EpcQr.Playground` (Blazor WebAssembly). It uses the site's stylesheet and script (`../assets/`), so
  run it on the built site (`kit site`), whose header fills the `<!-- site:header -->` block of `wwwroot/index.html`.
- Site host: `Net.Code.EpcQr.Site` (`DocSite.Run`).

## Rules

- The tests read codes with ZXing.Net and StbImageSharp, never with code of our own: we would repeat our own mistakes.
- A page in `docs/` with the comment `<!-- kit:unwritten -->` still has to be written; `kit release` refuses while there is one. Remove
  the comment and the note below it when the page is done.
