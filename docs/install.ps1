# Installs or updates the `graph` command-line tool (NuGet package Net.Code.Graph.Tool).
# Usage: irm https://jhgbrt.github.io/graph/install.ps1 | iex
# The script block keeps its settings out of the caller's session.
& {
    $ErrorActionPreference = 'Stop'
    $package = 'Net.Code.Graph.Tool'
    $requiredMajor = 11

    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        Write-Error "The .NET SDK was not found. Install the .NET $requiredMajor SDK from https://dot.net/download and run this script again."
    }

    $sdks = & dotnet --list-sdks | ForEach-Object { [int]($_ -split '\.')[0] }
    if (-not ($sdks | Where-Object { $_ -ge $requiredMajor })) {
        Write-Error "The graph tool needs the .NET $requiredMajor SDK or later. Install it from https://dot.net/download and run this script again."
    }

    $installed = & dotnet tool list --global | Select-String -SimpleMatch -Pattern $package.ToLowerInvariant()
    if ($installed) {
        Write-Host "Updating $package..."
        & dotnet tool update --global $package --prerelease
    } else {
        Write-Host "Installing $package..."
        & dotnet tool install --global $package --prerelease
    }
    if ($LASTEXITCODE -ne 0) { throw "dotnet tool exited with code $LASTEXITCODE." }

    $toolsDir = Join-Path $HOME '.dotnet' 'tools'
    if (-not (($env:PATH -split [IO.Path]::PathSeparator) -contains $toolsDir)) {
        Write-Host "Add $toolsDir to your PATH, or open a new terminal, to run 'graph'."
    }
    Write-Host "Done. Try: graph --help"
}
