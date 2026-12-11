<#
Generates the Scripture read-aloud clips with an offline Windows voice.
One WAV per Scripture card (S001.wav ...), read as
"<heading>. <reference>. <verse>". A recorded narrator can replace any file later
with the same name; nothing else changes.

Usage: pwsh tools/tts/generate_scripture.ps1 [-Voice "Microsoft Richard"] [-Rate -1]
#>
param(
    [string]$Voice = "Microsoft Richard",
    [int]$Rate = -1
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Speech
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$out = Join-Path $root "game/Assets/_Project/Resources/Audio/Scripture"
New-Item -ItemType Directory -Force $out | Out-Null

function Get-Spoken([string]$s) {
    # Read references naturally ("Psalm 119:11" -> "Psalm 119, verse 11") and keep
    # small-caps words like LORD from being spelled out.
    $s = [regex]::Replace($s, '(\d+):(\d+)\s*[-–]\s*(\d+)', '$1, verses $2 to $3')
    $s = [regex]::Replace($s, '(\d+):(\d+)', '$1, verse $2')
    $s = $s -replace '\bLORD\b', 'Lord' -replace '\bGOD\b', 'God' -replace '\bJESUS\b', 'Jesus'
    return $s
}

$synth = New-Object System.Speech.Synthesis.SpeechSynthesizer
$synth.SelectVoice($Voice)
$synth.Rate = $Rate
$fmt = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(22050, [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen, [System.Speech.AudioFormat.AudioChannel]::Mono)

function Write-Clip([string]$id, [string[]]$parts) {
    $pb = New-Object System.Speech.Synthesis.PromptBuilder
    foreach ($p in $parts) {
        if ([string]::IsNullOrWhiteSpace($p)) { continue }
        $pb.AppendText((Get-Spoken $p))
        $pb.AppendBreak([System.Speech.Synthesis.PromptBreak]::Medium)
    }
    $synth.SetOutputToWaveFile((Join-Path $out "$id.wav"), $fmt)
    $synth.Speak($pb)
    $synth.SetOutputToNull()
}

$scripture = Get-Content (Join-Path $root "data/cards/scripture.json") -Raw | ConvertFrom-Json
foreach ($c in $scripture.cards) { Write-Clip $c.id @($c.heading, $c.reference, $c.text) }
$synth.Dispose()
"Wrote $((Get-ChildItem $out -Filter *.wav).Count) clips to $out with $Voice"
