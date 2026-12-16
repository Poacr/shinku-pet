[CmdletBinding()]
param([switch]$Test,[switch]$Package)
$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path -LiteralPath "$fx\csc.exe")) {
    $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$cc = Join-Path $fx 'csc.exe'
Push-Location -LiteralPath $PSScriptRoot
try {
    $flags = @('/nologo','/codepage:65001','/langversion:5','/platform:anycpu','/optimize+',
        '/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll',
        '/r:System.Security.dll','/r:System.Web.Extensions.dll',
        '/r:System.IO.Compression.dll','/win32icon:assets/shinku.ico','/win32manifest:src/app.manifest')
    foreach ($name in 'daily','dress','casual','special','typing','christmas','rest') {
        $flags += "/resource:assets/$name.png,$name.png"
    }
    $src = @(Get-ChildItem -LiteralPath src -Filter '*.cs' -File | Sort-Object Name | ForEach-Object { $_.FullName })
    foreach ($dir in 'dist','build') { [void][IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot $dir)) }
    & $cc @flags /target:winexe /main:ShinkuPet.Program /out:dist/ShinkuPet.exe @src
    if ($LASTEXITCODE) { throw 'Build failed' }
    Write-Host 'Built dist/ShinkuPet.exe'
    if ($Test -or $Package) {
        $tests = @(Get-ChildItem -LiteralPath tests -Filter '*.cs' -File | Sort-Object Name | ForEach-Object { $_.FullName })
        & $cc @flags /target:exe /main:ShinkuPet.TestRunner /out:build/ShinkuPet.Tests.exe @src @tests
        if ($LASTEXITCODE) { throw 'Test compilation failed' }
        & .\build\ShinkuPet.Tests.exe
        if ($LASTEXITCODE) { throw 'Test failure' }
        $p = Start-Process -FilePath (Resolve-Path .\dist\ShinkuPet.exe).Path -ArgumentList '--smoke-test' -WindowStyle Hidden -PassThru
        if (!$p.WaitForExit(15000)) { $p.Kill(); throw 'Window test timed out' }
        if ($p.ExitCode -ne 0) { throw "Window test failed ($($p.ExitCode))" }
        Write-Host 'Layered-window smoke test passed'
    }
    if ($Package) {
        Copy-Item -LiteralPath .\docs\quickstart.txt -Destination .\dist\Readme.txt -Force
        $files = @('.\dist\ShinkuPet.exe','.\dist\ReadingTime.zip','.\dist\Readme.txt')
        Compress-Archive -LiteralPath $files -DestinationPath .\dist\ShinkuPet-Windows.zip -Force
        Get-FileHash -Algorithm SHA256 -LiteralPath .\dist\ShinkuPet-Windows.zip
    }
} finally { Pop-Location }
