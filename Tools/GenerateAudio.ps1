param(
    [string]$OutputDirectory = "$PSScriptRoot\..\Assets\Resources\Audio"
)

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null

function Write-PcmWave {
    param(
        [string]$Path,
        [double]$Duration,
        [scriptblock]$SampleGenerator,
        [int]$SampleRate = 22050
    )

    $sampleCount = [int][Math]::Round($Duration * $SampleRate)
    $stream = [System.IO.File]::Open($Path, [System.IO.FileMode]::Create)
    $writer = [System.IO.BinaryWriter]::new($stream)
    try {
        $dataSize = $sampleCount * 2
        $writer.Write([Text.Encoding]::ASCII.GetBytes('RIFF'))
        $writer.Write([int](36 + $dataSize))
        $writer.Write([Text.Encoding]::ASCII.GetBytes('WAVE'))
        $writer.Write([Text.Encoding]::ASCII.GetBytes('fmt '))
        $writer.Write([int]16)
        $writer.Write([int16]1)
        $writer.Write([int16]1)
        $writer.Write([int]$SampleRate)
        $writer.Write([int]($SampleRate * 2))
        $writer.Write([int16]2)
        $writer.Write([int16]16)
        $writer.Write([Text.Encoding]::ASCII.GetBytes('data'))
        $writer.Write([int]$dataSize)

        for ($i = 0; $i -lt $sampleCount; $i++) {
            $t = $i / [double]$SampleRate
            $value = [double](& $SampleGenerator $t $Duration)
            $value = [Math]::Max(-0.98, [Math]::Min(0.98, $value))
            $writer.Write([int16][Math]::Round($value * 32767))
        }
    }
    finally {
        $writer.Dispose()
        $stream.Dispose()
    }
}

$twoPi = [Math]::PI * 2
$notes = @(261.63, 329.63, 392.00, 329.63, 293.66, 349.23, 440.00, 392.00, 261.63, 329.63, 392.00, 523.25, 440.00, 392.00, 329.63, 293.66)
Write-PcmWave -Path (Join-Path $OutputDirectory 'forest-theme.wav') -Duration 16 -SampleGenerator {
    param($t, $duration)
    $beatLength = 1.0
    $beat = [int][Math]::Floor($t / $beatLength) % $notes.Count
    $local = ($t % $beatLength) / $beatLength
    $envelope = [Math]::Pow([Math]::Sin([Math]::PI * $local), 0.65)
    $note = $notes[$beat]
    $bass = if ($beat -lt 8) { 130.81 } else { 146.83 }
    $pad = 0.18 * [Math]::Sin($twoPi * $bass * $t) + 0.06 * [Math]::Sin($twoPi * ($bass / 2) * $t)
    $melody = $envelope * (0.23 * [Math]::Sin($twoPi * $note * $t) + 0.055 * [Math]::Sin($twoPi * $note * 2 * $t))
    $shimmer = 0.018 * [Math]::Sin($twoPi * 1046.5 * $t) * (0.5 + 0.5 * [Math]::Sin($twoPi * 0.18 * $t))
    $fade = [Math]::Min(1, [Math]::Min($t / 0.45, ($duration - $t) / 0.45))
    ($pad + $melody + $shimmer) * $fade
}

Write-PcmWave -Path (Join-Path $OutputDirectory 'ui-click.wav') -Duration 0.14 -SampleGenerator {
    param($t, $duration)
    $p = $t / $duration
    [Math]::Sin($twoPi * (620 + 420 * $p) * $t) * [Math]::Sin([Math]::PI * $p) * 0.62
}

Write-PcmWave -Path (Join-Path $OutputDirectory 'place.wav') -Duration 0.28 -SampleGenerator {
    param($t, $duration)
    $p = $t / $duration
    ([Math]::Sin($twoPi * (260 + 390 * $p) * $t) + 0.35 * [Math]::Sin($twoPi * 920 * $t)) * [Math]::Sin([Math]::PI * $p) * 0.46
}

Write-PcmWave -Path (Join-Path $OutputDirectory 'shot.wav') -Duration 0.16 -SampleGenerator {
    param($t, $duration)
    $p = $t / $duration
    [Math]::Sin($twoPi * (900 - 330 * $p) * $t) * (1 - $p) * 0.68
}

Write-PcmWave -Path (Join-Path $OutputDirectory 'hit.wav') -Duration 0.18 -SampleGenerator {
    param($t, $duration)
    $p = $t / $duration
    ([Math]::Sin($twoPi * 120 * $t) + 0.45 * [Math]::Sin($twoPi * 73 * $t)) * (1 - $p) * 0.58
}

Write-PcmWave -Path (Join-Path $OutputDirectory 'warning.wav') -Duration 0.42 -SampleGenerator {
    param($t, $duration)
    $p = $t / $duration
    ([Math]::Sin($twoPi * 620 * $t) + 0.55 * [Math]::Sin($twoPi * 760 * $t)) * [Math]::Sin([Math]::PI * $p) * 0.44
}

Write-PcmWave -Path (Join-Path $OutputDirectory 'reward.wav') -Duration 0.72 -SampleGenerator {
    param($t, $duration)
    $rewardNotes = @(523.25, 659.25, 783.99, 1046.50)
    $part = [Math]::Min(3, [int][Math]::Floor($t / 0.18))
    $local = ($t % 0.18) / 0.18
    [Math]::Sin($twoPi * $rewardNotes[$part] * $t) * [Math]::Sin([Math]::PI * $local) * 0.66
}

Write-PcmWave -Path (Join-Path $OutputDirectory 'victory.wav') -Duration 0.88 -SampleGenerator {
    param($t, $duration)
    $victoryNotes = @(392.00, 523.25, 659.25, 783.99)
    $part = [Math]::Min(3, [int][Math]::Floor($t / 0.22))
    $local = ($t % 0.22) / 0.22
    ([Math]::Sin($twoPi * $victoryNotes[$part] * $t) + 0.28 * [Math]::Sin($twoPi * $victoryNotes[$part] * 2 * $t)) * [Math]::Sin([Math]::PI * $local) * 0.54
}

Get-ChildItem -LiteralPath $OutputDirectory -Filter '*.wav' | Select-Object Name, Length
