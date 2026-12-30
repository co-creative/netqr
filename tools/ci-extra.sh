#!/usr/bin/env bash
# The hook that the library kit's workflows run after the tests; the checks themselves are in PowerShell.
set -euo pipefail
pwsh -NoProfile -File tools/check-tool.ps1
