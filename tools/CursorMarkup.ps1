[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $PointerRoot,
    [Parameter(Mandatory)] [string] $BuildRoot
)

$ErrorActionPreference = 'Stop'
$source = (Resolve-Path -LiteralPath (Join-Path $PointerRoot 'src')).ProviderPath
$work = [IO.Directory]::CreateDirectory((Join-Path $BuildRoot 'CursorMarkup')).FullName
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path -LiteralPath "$framework\MSBuild.exe")) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}

# Only the compiled page enters the executable. Never fall back to an XML
# resource when the private project's loader or WPF dependencies change.
$markup = Join-Path $source 'Main.xaml'
$resources = Join-Path $work 'Cursor.g.resources'
& "$framework\MSBuild.exe" "$PSScriptRoot\CursorMarkup.proj" /nologo /v:minimal "/p:SourceMarkup=$markup" "/p:OutputDir=$work" | Out-Host
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $resources)) {
    throw 'Cursor BAML compilation failed.'
}

$studio = [IO.File]::ReadAllText((Join-Path $source 'Studio.cs'))
$loader = [regex]'(?m)^[ \t]*using\s*\([^\r\n]*"Main\.xaml"[^\r\n]*XamlReader\.Load\([^\r\n]*;'
if ($loader.Matches($studio).Count -ne 1) {
    throw 'Cursor studio loader changed. Review the BAML adapter before packaging.'
}
$replacement = '            Window = (Window)System.Windows.Application.LoadComponent(new Uri("/CursorStudio.xaml", UriKind.Relative));'
$generated = Join-Path $work 'Studio.g.cs'
[IO.File]::WriteAllText($generated, $loader.Replace($studio, $replacement), [Text.UTF8Encoding]::new($false))

# WPF resolves pages against the entry assembly's resource basename.
[pscustomobject]@{
    Studio = $generated
    Flags = [string[]]@(
        "/resource:$resources,ShinkuPet.g.resources"
        "/resource:$resources,ShinkuPet.Tests.g.resources"
    )
}
