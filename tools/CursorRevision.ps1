param([Parameter(Mandatory)] [string]$PointerRoot)
$ErrorActionPreference = 'Stop'
# Include uncommitted edits, including art-only changes and new rendering code.
$version = (Get-Content -Raw -LiteralPath "$PointerRoot\VERSION").Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Unexpected cursor version.' }
$files = @(Get-ChildItem -LiteralPath "$PointerRoot\src" -File | Where-Object {
    $_.Extension -in '.cs','.xaml' -and $_.Name -ne 'Program.cs'
} | Sort-Object Name)
$files += Get-Item -LiteralPath "$PointerRoot\assets\stickers.png"
$contents = foreach ($file in $files) {
    $file.Name + ':' + (Get-FileHash -Algorithm SHA256 -LiteralPath $file.FullName).Hash
}
$hash = [Security.Cryptography.SHA256]::Create()
try {
    $value = $hash.ComputeHash([Text.Encoding]::UTF8.GetBytes(($contents -join "`n")))
    $version + '-' + [BitConverter]::ToString($value).Replace('-','').ToLowerInvariant()
} finally { $hash.Dispose() }
