[CmdletBinding()]
param(
    [switch]$Test,
    [switch]$Package,
    [switch]$WithoutCursor,
    [string]$PointerRoot
)
$ErrorActionPreference = 'Stop'
if (!$PointerRoot) { $PointerRoot = Join-Path $PSScriptRoot '..\ShinkuPointer' }
if ($Package -and $WithoutCursor) { throw 'Distribution packages require the full pointer studio.' }
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path -LiteralPath "$fx\csc.exe")) {
    $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$cc = Join-Path $fx 'csc.exe'
Push-Location -LiteralPath $PSScriptRoot
$markup = $null
try {
    $flags = @('/nologo','/codepage:65001','/langversion:5','/platform:anycpu','/optimize+',
        '/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll',
        '/r:System.Security.dll','/r:System.Web.Extensions.dll',
        '/r:System.IO.Compression.dll','/win32icon:assets/shinku.ico','/win32manifest:src/app.manifest')
    foreach ($name in 'daily','dress','casual','special','typing','christmas','rest','feathers','reactions',
        'dress-ruffle','desktop-daily','desktop-dress','desktop-casual','desktop-christmas',
        'mouse-daily','mouse-dress','mouse-casual','mouse-christmas',
        'living','game-calm','game-focused','game-blink','game-bare') {
        $flags += "/resource:assets/$name.png,$name.png"
    }
    foreach ($file in Get-ChildItem -LiteralPath assets/poses -Filter '*.png' -File) {
        $flags += "/resource:$($file.FullName),pose-$($file.Name)"
    }
    $src = @(Get-ChildItem -LiteralPath src -Filter '*.cs' -File | Sort-Object Name | ForEach-Object { $_.FullName })
    foreach ($dir in 'dist','build') { [void][IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot $dir)) }
    $output = 'dist\ShinkuPet.exe'
    $appFlags = @()
    $testFlags = @()
    if ($WithoutCursor) {
        # Do not overwrite a complete local build with a source-only CI build.
        $output = 'build\ShinkuPet.Core.exe'
        $src = @($src | Where-Object { [IO.Path]::GetFileName($_) -ne 'CursorTool.cs' })
    } else {
        if (!(Test-Path -LiteralPath "$PointerRoot\src\Studio.cs")) {
            throw 'Pointer studio not found. Supply -PointerRoot or use -Test -WithoutCursor for the public source build.'
        }
        $pointer = (Resolve-Path -LiteralPath $PointerRoot).ProviderPath
        $revision = & .\tools\CursorRevision.ps1 -PointerRoot $pointer
        $markup = & .\tools\CursorMarkup.ps1 -PointerRoot $pointer -BuildRoot (Resolve-Path build).Path
        $src += @(Get-ChildItem -LiteralPath "$pointer\src" -Filter '*.cs' -File |
            Where-Object { $_.Name -notin 'Program.cs','Studio.cs' } | Sort-Object Name | ForEach-Object { $_.FullName })
        $src += $markup.Studio
        $flags += @('/define:SHINKU_CURSOR',"/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\PresentationCore.dll",
            "/r:$fx\WPF\PresentationFramework.dll","/r:$fx\System.Xaml.dll","/resource:$pointer\assets\stickers.png,stickers.png")
        $appFlags += $markup.Flags[0]
        $testFlags += $markup.Flags[1]
        Write-Host "Integrated pointer studio $revision"
    }
    & $cc @flags @appFlags /target:winexe /main:ShinkuPet.Program "/out:$output" @src
    if ($LASTEXITCODE) { throw 'Build failed' }
    Write-Host "Built $output"
    if ($Test -or $Package) {
        $tests = @(Get-ChildItem -LiteralPath tests -Filter '*.cs' -File | Sort-Object Name | ForEach-Object { $_.FullName })
        if ($WithoutCursor) { $tests = @($tests | Where-Object { [IO.Path]::GetFileName($_) -ne 'CursorTests.cs' }) }
        & $cc @flags @testFlags /target:exe /main:ShinkuPet.TestRunner /out:build/ShinkuPet.Tests.exe @src @tests
        if ($LASTEXITCODE) { throw 'Test compilation failed' }
        & .\build\ShinkuPet.Tests.exe
        if ($LASTEXITCODE) { throw 'Test failure' }
        $p = Start-Process -FilePath (Resolve-Path $output).Path -ArgumentList '--smoke-test' -WindowStyle Hidden -PassThru
        if (!$p.WaitForExit(15000)) { $p.Kill(); throw 'Window test timed out' }
        if ($p.ExitCode -ne 0) { throw "Window test failed ($($p.ExitCode))" }
        Write-Host 'Layered-window smoke test passed'
    }
    if ($Package) {
        if ($revision -ne (& .\tools\CursorRevision.ps1 -PointerRoot $pointer)) {
            throw 'Pointer source changed during the build. Rebuild before packaging.'
        }
        Copy-Item -LiteralPath .\docs\quickstart.txt -Destination .\dist\Readme.txt -Force
        $files = @('.\dist\ShinkuPet.exe','.\dist\ReadingTime.zip','.\dist\Readme.txt')
        Compress-Archive -LiteralPath $files -DestinationPath .\dist\ShinkuPet-Windows.zip -Force
        Get-FileHash -Algorithm SHA256 -LiteralPath .\dist\ShinkuPet-Windows.zip
        $tested = @{ pointer=$revision; exe=(Get-FileHash -LiteralPath .\dist\ShinkuPet.exe).Hash }
        [IO.File]::WriteAllText((Join-Path $PSScriptRoot 'build\tested-package.json'), ($tested | ConvertTo-Json))
    }
} finally {
    if ($markup -and (Test-Path -LiteralPath $markup.Studio)) { Remove-Item -LiteralPath $markup.Studio -Force }
    Pop-Location
}
