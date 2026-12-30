#!/usr/bin/env pwsh
# Checks the netqr command as a person gets it (packed and installed from a local feed), and as a native AOT program,
# where any trim or AOT warning in the library or the command fails the check. Run it from the repository root:
# pwsh tools/check-tool.ps1. On Windows, native AOT needs the C++ build tools.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$project = Join-Path (Get-Location) 'Net.Code.Qr.Tool/Net.Code.Qr.Tool.csproj'
$work = Join-Path ([IO.Path]::GetTempPath()) "netqr-check-$([Guid]::NewGuid().ToString('N'))"
$cache = $env:NUGET_PACKAGES
$payment = 'epc', '--name', 'Co-Creative BV', '--iban', 'BE71 0961 2345 6769', '--amount', '121.00', '--reference', '+++090/9337/55493+++'
if ($IsWindows) {
    # The linker is found with vswhere, which is not on the path outside a developer prompt.
    $env:PATH += ";${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer"
}

try {
    $null = New-Item -ItemType Directory $work
    dotnet pack $project -c Release -o (Join-Path $work 'feed') -v q -nologo
    Set-Content (Join-Path $work 'nuget.config') '<configuration><packageSources><clear /><add key="local" value="feed" /></packageSources></configuration>'
    $env:NUGET_PACKAGES = Join-Path $work 'cache' # the version is the same as that of an earlier build
    dotnet tool install Net.Code.Qr.Tool --prerelease --tool-path (Join-Path $work 'tool') --configfile (Join-Path $work 'nuget.config')
    $env:NUGET_PACKAGES = $cache

    # Into its own folder, so the ordinary build output stays as it is.
    dotnet publish $project -c Release -p:PublishAot=true -p:PackAsTool=false -p:TreatWarningsAsErrors=true --use-current-runtime --artifacts-path (Join-Path $work 'build') -o (Join-Path $work 'aot') -v q -nologo

    $files = foreach ($kind in 'tool', 'aot') {
        $file = Join-Path $work "$kind.svg"
        & (Join-Path $work "$kind/netqr") @payment --logo docs/images/logo.png -o $file
        Get-Content -Raw $file
    }
    if ($files.Count -ne 2 -or $files[0] -ne $files[1] -or -not $files[0].StartsWith('<svg ')) {
        throw 'The installed command and the native program do not make the same code.'
    }
    Write-Host 'The netqr command installs, runs as a native program, and makes the same code both ways.'
}
finally {
    $env:NUGET_PACKAGES = $cache
    for ($attempt = 1; (Test-Path $work) -and $attempt -le 5; $attempt++) {
        Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
        if (Test-Path $work) { Start-Sleep -Seconds 1 }
    }
}
