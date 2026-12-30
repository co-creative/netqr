---
description: Rules specific to netqr, Net.Code.Qr (owned by this repository; compiled into AGENTS.md with the library rules)
applyTo: "**"
---

# netqr (Net.Code.Qr)

QR codes for .NET, SEPA payment codes included, as SVG or PNG and without dependencies. Package `Net.Code.Qr` on nuget.org; repository `co-creative/netqr`.

## Repository

- Library: `Net.Code.Qr` (`net10.0`).
- Tests (TUnit on Microsoft.Testing.Platform): `Net.Code.Qr.Tests`. `DocumentationSnippetTests` compiles every
  ```` ```csharp ```` block in `docs/` and runs those that state their output in `// ...` comments after a
  `Console.WriteLine`; mark an excerpt ```` ```csharp fragment ````. `AgentSkillTests` compares the agent skill with
  `docs/FOR_AGENTS.md`.
- Playground: `Net.Code.Qr.Playground` (Blazor WebAssembly). It uses the site's stylesheet and script (`../assets/`), so
  run it on the built site (`kit site`), whose header fills the `<!-- site:header -->` block of `wwwroot/index.html`.
- Site host: `Net.Code.Qr.Site` (`DocSite.Run`).

## Rules

- A page in `docs/` with the comment `<!-- kit:unwritten -->` still has to be written; `kit release` refuses while there is one. Remove
  the comment and the note below it when the page is done.
