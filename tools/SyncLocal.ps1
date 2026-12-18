[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string]$PointerRoot,
    # First run explicitly identifies the installed copies. Later builds use
    # the registered paths and hashes, never a search for matching filenames.
    [string[]]$Register
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$statePath = Join-Path $root 'build\sync.local.json'
$marker = Join-Path $root 'build\tested-package.json'
$source = Join-Path $root 'dist\ShinkuPet.exe'
$pointer = (Resolve-Path -LiteralPath $PointerRoot).ProviderPath
$revision = & "$PSScriptRoot\CursorRevision.ps1" -PointerRoot $pointer
if ($Register) {
    $targets = @($Register | ForEach-Object {
        $file = Get-Item -LiteralPath $_
        if ($file.Extension -ne '.exe' -or $file.VersionInfo.ProductName -ne 'Shinku Pet' -or
            $file.FullName -eq $source) { throw 'Register only installed copies of Shinku Pet.' }
        [pscustomobject]@{ path=$file.FullName; hash=(Get-FileHash -LiteralPath $file.FullName).Hash }
    })
} else {
    if (!(Test-Path -LiteralPath $statePath)) { return }
    $previous = [IO.File]::ReadAllText($statePath) | ConvertFrom-Json
    if ($pointer -ne $previous.root) { throw 'The paired pointer checkout has changed.' }
    if ($revision -eq $previous.revision) { Write-Host 'Pet already uses this cursor revision.'; return }
    $targets = @($previous.targets)
    & "$root\build.ps1" -Package -PointerRoot $pointer
}

$tested = [IO.File]::ReadAllText($marker) | ConvertFrom-Json
if ($tested.pointer -ne $revision -or (Get-FileHash -LiteralPath $source).Hash -ne $tested.exe -or
    $revision -ne (& "$PSScriptRoot\CursorRevision.ps1" -PointerRoot $pointer)) {
    throw 'Run a matching full package build before deploying.'
}
if (!$targets.Count -or ($targets.path | Sort-Object -Unique | Measure-Object).Count -ne $targets.Count) {
    throw 'Invalid target list.'
}
foreach ($target in $targets) {
    if ((Get-FileHash -LiteralPath $target.path).Hash -ne $target.hash) {
        throw "An installed copy has changed. Preserving $($target.path)"
    }
}

# The pet is a no-activate tool window. Process.MainWindowHandle may be zero.
if (!('ShinkuLocalWindow' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class ShinkuLocalWindow {
    private delegate bool Visitor(IntPtr h, IntPtr state);
    [DllImport("user32.dll")] private static extern bool EnumWindows(Visitor cb, IntPtr state);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out int id);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] private static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindowEnabled(IntPtr h);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    public static IntPtr Find(int pid) {
        IntPtr found=IntPtr.Zero;
        EnumWindows(delegate(IntPtr h,IntPtr unused) {
            int owner;
            GetWindowThreadProcessId(h,out owner);
            if(owner!=pid) return true;
            var title=new StringBuilder(128);
            GetWindowText(h,title,title.Capacity);
            if(title.ToString()!="\u771f\u7ea2\u684c\u5ba0") return true;
            found=h;
            return false;
        },IntPtr.Zero);
        return found;
    }
    public static void Replace(string temp, string dest) { System.IO.File.Replace(temp,dest,null); }
    public static bool Close(IntPtr h) { return PostMessage(h,0x10,IntPtr.Zero,IntPtr.Zero); }
}
'@
}
$names = @($targets | ForEach-Object { [IO.Path]::GetFileNameWithoutExtension($_.path) })
$active = @(Get-Process -Name $names -ErrorAction SilentlyContinue | Where-Object {
    $_.Path -in $targets.path -and $_.SessionId -eq [Diagnostics.Process]::GetCurrentProcess().SessionId
})
if ($active.Count -gt 1) { throw 'More than one running copy. No changes made.' }
$restart = $null
$new = $null
$hidden = $false
if ($active.Count) {
    $window = [ShinkuLocalWindow]::Find($active[0].Id)
    if ($window -eq [IntPtr]::Zero -or ![ShinkuLocalWindow]::IsWindowEnabled($window)) {
        throw 'The pet has an open dialog or is starting. Retry after it is idle.'
    }
    $restart = $active[0].Path
    $hidden = ![ShinkuLocalWindow]::IsWindowVisible($window)
}

$backup = [IO.Directory]::CreateDirectory((Join-Path $root ('build\upgrades\' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff')))).FullName
$changed = @()
$staged = @()
function Start-PairedPet {
    $opts = @{ FilePath=$restart; WindowStyle='Hidden'; PassThru=$true; WorkingDirectory=(Split-Path -Parent $restart) }
    if ($hidden) { $opts.ArgumentList='--start-hidden' }
    Start-Process @opts
}
try {
    foreach ($target in $targets) {
        $old = Join-Path $backup ($staged.Count.ToString() + '.exe')
        Copy-Item -LiteralPath $target.path -Destination $old
        if ((Get-FileHash -LiteralPath $old).Hash -ne $target.hash) { throw 'Backup mismatch.' }
        $stage = $target.path + '.' + [guid]::NewGuid().ToString('N') + '.new'
        $staged += [pscustomobject]@{target=$target; original=$old; temp=$stage}
        Copy-Item -LiteralPath $source -Destination $stage
        if ((Get-FileHash -LiteralPath $stage).Hash -ne $tested.exe) { throw 'Staging mismatch.' }
    }
    [IO.File]::WriteAllText((Join-Path $backup 'copies.json'),(ConvertTo-Json -InputObject $targets))
    if ($revision -ne (& "$PSScriptRoot\CursorRevision.ps1" -PointerRoot $pointer)) { throw 'Pointer changed while staging.' }
    if ($restart) {
        if (![ShinkuLocalWindow]::Close($window) -or !$active[0].WaitForExit(10000)) {
            throw 'Shinku Pet did not exit normally. No forced shutdown.'
        }
    }
    foreach ($item in $staged) {
        if ((Get-FileHash -LiteralPath $item.target.path).Hash -ne $item.target.hash) { throw 'Installed copy changed.' }
        [ShinkuLocalWindow]::Replace($item.temp,$item.target.path)
        $changed += $item
        if ((Get-FileHash -LiteralPath $item.target.path).Hash -ne $tested.exe) { throw 'Verification failed.' }
        $item.target.hash = $tested.exe
    }
    if ($restart) {
        $new = Start-PairedPet
        for ($i=0; $i -lt 80; $i++) {
            Start-Sleep -Milliseconds 150
            if ($new.HasExited) { throw 'Pet exited on startup.' }
            $hwnd = [ShinkuLocalWindow]::Find($new.Id)
            if ($hwnd -ne [IntPtr]::Zero -and [ShinkuLocalWindow]::IsWindowVisible($hwnd) -ne $hidden) { break }
        }
        if ($i -eq 80) { throw 'Pet did not resume the previous visibility.' }
        Write-Host "Restarted $restart (PID $($new.Id))"
    }
    $record = @{root=$pointer;revision=$revision;targets=$targets} | ConvertTo-Json -Depth 4
    [IO.File]::WriteAllText($statePath,$record)
    Write-Host "Paired $($targets.Count) executables. Verified backups in $backup"
} catch {
    if ($new -and !$new.HasExited) {
        $h = [ShinkuLocalWindow]::Find($new.Id)
        if ($h -ne [IntPtr]::Zero) { [void][ShinkuLocalWindow]::Close($h); [void]$new.WaitForExit(5000) }
    }
    foreach ($item in $changed) {
        if ((Get-FileHash -LiteralPath $item.target.path).Hash -eq $tested.exe) {
            Copy-Item -LiteralPath $item.original -Destination $item.target.path -Force
        }
    }
    if ($restart -and $active[0].HasExited -and (!$new -or $new.HasExited)) { [void](Start-PairedPet) }
    throw
} finally {
    foreach ($item in $staged) {
        if (Test-Path -LiteralPath $item.temp) { Remove-Item -LiteralPath $item.temp -Force }
    }
}
