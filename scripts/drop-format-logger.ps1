# Todo2026 drop-format logger: records what a drag source puts on the drag data object (developer tool, NOT shipped).
#
# Why (D-21, research Pattern 1): classic Outlook drags a mail as a virtual .msg file (FileGroupDescriptorW + FileContents), and
# Todo2026 turns that into a managed .eml copy. What the NEW Outlook puts on a drag is undocumented; reports disagree (a JSON
# "Chromium Web Custom MIME Data Format" only, or temporary .eml/.msg files). Todo2026 currently answers such a drop with the
# notice "The email could not be added". This logger lets the USER find out, in about ten minutes, what the new Outlook really
# drags, so the finding can become a test fixture and a spec note.
#
# The USER's steps (optional UAT item):
#   1. Start the script: powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts\drop-format-logger.ps1
#   2. Open the new Outlook and sign in with any free account (outlook.com or Gmail; no Microsoft 365 licence is needed).
#   3. Drag ONE mail from the new Outlook onto the logger window. The window says where the log was written.
#   4. Close the window and send the log file (default: %TEMP%\Todo2026.DropFormats.log).
#
# What is logged, per drop: the time; every format name (GetFormats); the COM view of each format (clipboard id, TYMED, lindex);
# and for each format the type of what GetData returns: a string (its first 200 characters), a string array (each path, whether
# it exists and its size), a MemoryStream (its length and its first 64 bytes in hex; for a file group descriptor the entry names)
# or the error. It never logs more of a mail than those first bytes, never copies or opens a dropped file, writes nothing but the
# log file and makes no network request.
#
# -SelfTest builds a data object in memory (a file drop of this script, the text "https://example.com", a stream format and a
# group descriptor), runs the same logging function into -LogPath and checks that the log names those formats. It needs no
# desktop interaction. Windows PowerShell 5.1 compatible; the drag window needs a single-threaded apartment (the default of
# powershell.exe).
param(
    [string]$LogPath = (Join-Path $env:TEMP 'Todo2026.DropFormats.log'),
    [switch]$SelfTest
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

$MaxTextChars = 200
$MaxHexBytes = 64

# --- Formatting helpers ------------------------------------------------------

function Format-Hex {
    param([byte[]]$Bytes, [int]$Count)
    $take = [Math]::Min($Count, $Bytes.Length)
    if ($take -eq 0) { return '' }
    return (($Bytes[0..($take - 1)] | ForEach-Object { $_.ToString('X2') }) -join ' ')
}

function Format-Text {
    param([string]$Text)
    $short = if ($Text.Length -gt $MaxTextChars) { $Text.Substring(0, $MaxTextChars) + '...' } else { $Text }
    return ($short -replace "`r", '\r' -replace "`n", '\n' -replace "`t", '\t' -replace "`0", '\0')
}

# FILEGROUPDESCRIPTORW: UINT cItems, then cItems entries of 592 bytes, the WCHAR[260] name at offset 72.
# FILEGROUPDESCRIPTOR (ANSI): the same with entries of 332 bytes and a CHAR[260] name.
function Get-GroupNames {
    param([byte[]]$Bytes, [bool]$Unicode)
    if ($Bytes.Length -lt 4) { return @('(descriptor shorter than 4 bytes)') }
    $count = [BitConverter]::ToUInt32($Bytes, 0)
    $size = if ($Unicode) { 592 } else { 332 }
    $nameBytes = if ($Unicode) { 520 } else { 260 }
    if ($count -eq 0 -or (4 + $size * [long]$count) -gt $Bytes.Length) { return @("(malformed: $count entries)") }
    $names = @()
    for ($i = 0; $i -lt $count; $i++) {
        $start = 4 + $size * $i + 72
        $name = if ($Unicode) {
            [Text.Encoding]::Unicode.GetString($Bytes, $start, $nameBytes)
        } else {
            [Text.Encoding]::Default.GetString($Bytes, $start, $nameBytes)
        }
        $nul = $name.IndexOf([char]0)
        if ($nul -ge 0) { $name = $name.Substring(0, $nul) }
        $names += $name
    }
    return $names
}

# One line per value of a format: never more than the first bytes of the content.
function Describe-Value {
    param([string]$Format, $Value)
    if ($null -eq $Value) { return @('    (null)') }
    if ($Value -is [string]) {
        return @("    string, $($Value.Length) chars: $(Format-Text $Value)")
    }
    if ($Value -is [string[]]) {
        $lines = @("    string[], $($Value.Length) entries")
        foreach ($path in $Value) {
            $state = if ([IO.File]::Exists($path)) {
                'file, ' + ([IO.FileInfo]$path).Length + ' bytes'
            } elseif ([IO.Directory]::Exists($path)) {
                'folder'
            } else {
                'missing'
            }
            $lines += "      $path ($state)"
        }
        return $lines
    }
    if ($Value -is [IO.MemoryStream]) {
        $bytes = $Value.ToArray()
        $lines = @("    MemoryStream, $($bytes.Length) bytes: $(Format-Hex $bytes $MaxHexBytes)")
        if ($Format -eq 'FileGroupDescriptorW' -or $Format -eq 'FileGroupDescriptor') {
            foreach ($name in (Get-GroupNames $bytes ($Format -eq 'FileGroupDescriptorW'))) {
                $lines += "      entry: $name"
            }
        }
        return $lines
    }
    return @("    $($Value.GetType().FullName)")
}

# The COM view: every FORMATETC the source enumerates (name, TYMED, lindex). It shows whether FileContents is a storage (classic
# Outlook) or a stream; nothing is read.
function Describe-ComFormats {
    param($Data)
    $lines = @('  COM formats (EnumFormatEtc):')
    try {
        $com = [System.Runtime.InteropServices.ComTypes.IDataObject]$Data
        $enum = $com.EnumFormatEtc([System.Runtime.InteropServices.ComTypes.DATADIR]::DATADIR_GET)
        $one = New-Object 'System.Runtime.InteropServices.ComTypes.FORMATETC[]' 1
        $fetched = New-Object 'int[]' 1
        while ($enum.Next(1, $one, $fetched) -eq 0 -and $fetched[0] -eq 1) {
            $etc = $one[0]
            $id = [int]([uint16]($etc.cfFormat -band 0xFFFF))
            $name = [System.Windows.Forms.DataFormats]::GetFormat($id).Name
            $lines += "    $name (id $id): tymed $($etc.tymed), lindex $($etc.lindex), aspect $($etc.dwAspect)"
        }
    } catch {
        $lines += "    error: $($_.Exception.Message)"
    }
    return $lines
}

# Appends one drop to the log and returns the lines it wrote.
function Write-DropFormats {
    param($Data, [string]$Path, [string]$Title = 'Drop')
    $lines = @("=== $Title at $((Get-Date).ToString('yyyy-MM-dd HH:mm:ss.fff'))")
    $formats = @($Data.GetFormats($true))
    $lines += "  Formats (GetFormats): $($formats.Count)"
    foreach ($format in $formats) {
        $lines += "  [$format]"
        try {
            $lines += Describe-Value $format ($Data.GetData($format, $false))
        } catch {
            $lines += "    error: $($_.Exception.GetType().Name): $($_.Exception.Message)"
        }
    }
    $lines += Describe-ComFormats $Data
    $lines += ''
    $folder = Split-Path -Parent $Path
    if ($folder -and -not (Test-Path -LiteralPath $folder)) {
        New-Item -ItemType Directory -Path $folder | Out-Null
    }
    Add-Content -LiteralPath $Path -Value $lines -Encoding UTF8
    return $lines
}

# --- Self-test -----------------------------------------------------------------

if ($SelfTest) {
    try {
        $data = New-Object System.Windows.Forms.DataObject
        $data.SetData([System.Windows.Forms.DataFormats]::FileDrop, [string[]]@($PSCommandPath))
        $data.SetData([System.Windows.Forms.DataFormats]::UnicodeText, 'https://example.com')
        $data.SetData('Todo2026.SelfTest.Stream', (New-Object IO.MemoryStream (, [byte[]](0x54, 0x6F, 0x64, 0x6F))))
        $group = New-Object byte[] (4 + 592)
        [BitConverter]::GetBytes([uint32]1).CopyTo($group, 0)
        [Text.Encoding]::Unicode.GetBytes('Self test.msg').CopyTo($group, 4 + 72)
        $data.SetData('FileGroupDescriptorW', (New-Object IO.MemoryStream (, $group)))

        $written = Write-DropFormats $data $LogPath 'Self-test drop'
        $text = $written -join "`n"
        $logged = Get-Content -LiteralPath $LogPath -Raw -Encoding UTF8

        $expected = @('[FileDrop]', '[UnicodeText]', '[Todo2026.SelfTest.Stream]', 'https://example.com', 'entry: Self test.msg', '54 6F 64 6F')
        foreach ($needle in $expected) {
            if (-not $text.Contains($needle)) { throw "the log does not contain '$needle'" }
        }
        if (-not $text.Contains("$PSCommandPath (file,")) { throw 'the file drop path is not logged with its size' }
        if (-not $logged.Contains($written[0])) { throw "the log file $LogPath does not contain this run" }

        Write-Output "Log: $LogPath"
        Write-Output 'LOGGER SELFTEST PASSED'
        exit 0
    } catch {
        Write-Output "LOGGER SELFTEST FAILED: $($_.Exception.Message)"
        exit 1
    }
}

# --- Drag window -----------------------------------------------------------------

if ([Threading.Thread]::CurrentThread.GetApartmentState() -ne [Threading.ApartmentState]::STA) {
    Write-Output 'The drag window needs a single-threaded apartment: run it with powershell.exe -STA.'
    exit 1
}

$form = New-Object System.Windows.Forms.Form
$form.Text = 'Todo2026 drop-format logger - drop a mail here'
$form.Size = New-Object System.Drawing.Size(560, 260)
$form.StartPosition = 'CenterScreen'
$form.AllowDrop = $true

$label = New-Object System.Windows.Forms.Label
$label.Dock = 'Fill'
$label.TextAlign = 'MiddleCenter'
$label.Font = New-Object System.Drawing.Font('Segoe UI', 11)
$label.Text = "Drag ONE mail from the new Outlook onto this window.`n`nThe formats are written to:`n$LogPath"
$form.Controls.Add($label)

$form.Add_DragEnter({
    param($sender, $e)
    $e.Effect = [System.Windows.Forms.DragDropEffects]::Copy
})

$form.Add_DragDrop({
    param($sender, $e)
    try {
        $written = Write-DropFormats $e.Data $LogPath
        $label.Text = "Logged $($written.Count) lines to:`n$LogPath`n`nDrop another item, or close this window and send the log."
    } catch {
        $label.Text = "The drop could not be logged: $($_.Exception.Message)"
    }
})

[void][System.Windows.Forms.Application]::Run($form)
Write-Output "Log: $LogPath"
exit 0
