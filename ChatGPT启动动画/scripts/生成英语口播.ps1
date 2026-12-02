$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$voiceDir = Join-Path (Split-Path $PSScriptRoot -Parent) 'app\资源\口播'
New-Item -ItemType Directory -Path $voiceDir -Force | Out-Null
$lines = @(
    @{file='opening.wav'; text='Everything begins with an idea.'},
    @{file='understand.wav'; text='Understand first. Then move forward.'},
    @{file='build.wav'; text='Make ideas real. One step at a time.'},
    @{file='together.wav'; text="Together, let's create what comes next."},
    @{file='ready.wav'; text="Let's turn the next step into reality."}
)
$voice = New-Object System.Speech.Synthesis.SpeechSynthesizer
try {
    $voice.SelectVoice('Microsoft Zira Desktop')
    $voice.Rate = 0
    $voice.Volume = 90
    foreach ($line in $lines) {
        $file = Join-Path $voiceDir $line.file
        $voice.SetOutputToWaveFile($file, (New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(24000,[System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen,[System.Speech.AudioFormat.AudioChannel]::Mono)))
        if ($line.file -eq 'opening.wav') {
            $voice.SpeakSsml('<speak version="1.0" xmlns="http://www.w3.org/2001/10/synthesis" xml:lang="en-US"><prosody rate="-6%">Everything begins with an idea.</prosody></speak>')
        } else { $voice.Speak($line.text) }
        $voice.SetOutputToNull()
        $bytes = [System.IO.File]::ReadAllBytes($file)
        $offset = 12
        $byteRate = 0
        $dataLength = 0
        while ($offset + 8 -le $bytes.Length) {
            $chunk = [System.Text.Encoding]::ASCII.GetString($bytes,$offset,4)
            $length = [BitConverter]::ToUInt32($bytes,$offset+4)
            if ($chunk -eq 'fmt ') { $byteRate = [BitConverter]::ToUInt32($bytes,$offset+16) }
            if ($chunk -eq 'data') { $dataLength = $length; break }
            $offset += 8 + $length + ($length % 2)
        }
        if ($byteRate -eq 0 -or $dataLength -eq 0) { throw "Invalid speech asset: $file" }
        $sampleStart = $offset + 8
        $peak = 0
        for ($i = $sampleStart; $i -lt $sampleStart + $dataLength; $i += 2) { $peak = [Math]::Max($peak,[Math]::Abs([int][BitConverter]::ToInt16($bytes,$i))) }
        if ($peak -eq 0) { throw "Silent speech asset: $file" }
        $gain = 27852 / $peak
        for ($i = $sampleStart; $i -lt $sampleStart + $dataLength; $i += 2) { [BitConverter]::GetBytes([int16][Math]::Round([BitConverter]::ToInt16($bytes,$i) * $gain)).CopyTo($bytes,$i) }
        [IO.File]::WriteAllBytes($file,$bytes)
        $line.duration = [Math]::Round($dataLength / $byteRate,3)
    }
} finally { $voice.Dispose() }
$json = ConvertTo-Json -InputObject @($lines) -Depth 4
$utf8 = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText((Join-Path $voiceDir '口播台词.json'), $json, $utf8)
[System.IO.File]::WriteAllText((Join-Path $voiceDir '口播配置.js'), ('window.PROLOGUE_VOICE_LINES = ' + $json + ';'), $utf8)
$lines | ForEach-Object { [pscustomobject]@{File=$_.file;Seconds=$_.duration;Text=$_.text} } | ConvertTo-Json
