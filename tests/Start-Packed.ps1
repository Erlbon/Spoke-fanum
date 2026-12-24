# Checks the packed program before a release, as Roda uses it: starts fanum.exe, takes real grabs, and makes a save fail.
# Keeps pictures of what it shows. It writes to the clipboard and to a temporary folder only.
param([Parameter(Mandatory)][string]$Zip, [Parameter(Mandatory)][string]$Version, [Parameter(Mandatory)][string]$Pictures)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing, System.Windows.Forms

$dir = Join-Path ([IO.Path]::GetTempPath()) "fanum-$([guid]::NewGuid().ToString('N'))"
Expand-Archive $Zip $dir
New-Item -ItemType Directory -Force $Pictures | Out-Null
$has = (Get-Item (Join-Path $dir 'fanum.exe')).VersionInfo.FileVersion
if ($has -ne $Version) { throw "fanum.exe has version $has, not $Version" }

$utf8 = New-Object Text.UTF8Encoding $false
$start = New-Object Diagnostics.ProcessStartInfo (Join-Path $dir 'fanum.exe'), "serve --host $PID --keys"
$start.UseShellExecute = $false
$start.RedirectStandardInput = $start.RedirectStandardOutput = $start.RedirectStandardError = $true
$start.StandardInputEncoding = $start.StandardOutputEncoding = $start.StandardErrorEncoding = $utf8

function Send($message) { $p.StandardInput.WriteLine((ConvertTo-Json $message -Compress -Depth 5)); $p.StandardInput.Flush() }

# The next message of this kind; other messages are passed over.
function Wait-Event([string]$name) {
    $until = (Get-Date).AddSeconds(30)
    while ($true) {
        if (-not $script:line) { $script:line = $p.StandardOutput.ReadLineAsync() }
        $left = [int]($until - (Get-Date)).TotalMilliseconds
        if ($left -le 0 -or -not $script:line.Wait($left)) { throw "Fanum did not say '$name' in 30 seconds" }
        $text = $script:line.Result
        $script:line = $null
        if ($null -eq $text) { throw "Fanum ended before it said '$name'" }
        $said = ConvertFrom-Json $text
        if ($said.event -eq $name) { return $said }
    }
}

function Save-Screen([string]$name) {
    try {
        $r = [Windows.Forms.Screen]::PrimaryScreen.Bounds
        $picture = New-Object Drawing.Bitmap $r.Width, $r.Height
        [Drawing.Graphics]::FromImage($picture).CopyFromScreen($r.Left, $r.Top, 0, 0, $picture.Size)
        $picture.Save((Join-Path $Pictures "$name.png"), [Drawing.Imaging.ImageFormat]::Png)
    }
    catch { Write-Warning "No picture of ${name}: $_" }
}

$p = [Diagnostics.Process]::Start($start)
$log = $p.StandardError.ReadToEndAsync()
try {
    $ready = Wait-Event 'ready'
    if ($ready.texts -notcontains 'Could not save the picture') { throw 'Fanum did not send its texts' }
    Write-Host "Fanum is ready: keys $($ready.keys), text reader $($ready.readers.available)"

    Send @{ op = 'grab'; kind = 'screen'; to = 'picture' }
    $grab = Wait-Event 'picture'
    $image = [Drawing.Image]::FromStream([IO.MemoryStream]::new([Convert]::FromBase64String($grab.image)))
    if ($image.Width -lt 100 -or $image.Height -lt 100) { throw "The grab is only $($image.Width) x $($image.Height)" }
    Write-Host "Grabbed the screen: $($image.Width) x $($image.Height)"
    Start-Sleep -Milliseconds 500

    Send @{ op = 'grab'; kind = 'screen'; to = 'clipboard'; options = @{ after = 'copyOnly' } }
    Wait-Event 'offer' | Out-Null
    Send @{ op = 'panel'; taken = $false }
    Start-Sleep -Seconds 2
    Save-Screen 'corner-picture'
    Write-Host 'Copied a grab.'

    $good = Join-Path $dir 'saved'
    Send @{ op = 'grab'; kind = 'screen'; to = 'clipboard'; options = @{ after = 'saveAndCopy'; format = 'jpg'; saveFolder = $good } }
    Wait-Event 'folder' | Out-Null
    if (-not (Get-ChildItem $good -Filter *.jpg)) { throw 'The saved grab is not in its folder' }
    Write-Host 'Saved a grab.'
    Start-Sleep -Seconds 4

    # A folder below a file cannot be made, so these two saves fail
    $bad = Join-Path $dir 'LICENSE\no folder'
    Send @{ op = 'grab'; kind = 'screen'; to = 'clipboard'; options = @{ after = 'saveAndCopy'; saveFolder = $bad } }
    Start-Sleep -Milliseconds 2200
    Save-Screen 'copied-not-saved'
    Start-Sleep -Seconds 3
    Send @{ op = 'save'; image = $grab.image; name = 'check'; options = @{ saveFolder = $bad } }
    Start-Sleep -Milliseconds 1500
    Save-Screen 'not-saved'

    $p.StandardInput.Close()
    if (-not $p.WaitForExit(10000)) { throw 'Fanum did not end when its input ended' }
    if ($p.ExitCode -ne 0) { throw "Fanum ended with code $($p.ExitCode)" }
    $failed = [regex]::Matches($log.Result, 'Screen grabber: save failed').Count
    if ($failed -ne 2) { throw "Expected 2 failed saves in the log, not $failed" }
    Write-Host 'Two saves failed, as they had to, and Fanum ended by itself.'
}
finally {
    if (-not $p.HasExited) { $p.Kill(); $p.WaitForExit() }
    Write-Host "Fanum's log:`n$($log.Result)"
}
