#Requires -Version 7.4
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$CapturePath,
    [Parameter(Mandatory)][ValidatePattern('^[1-9][0-9]*x[1-9][0-9]*$')][string]$ExpectedSize
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$capture = Assert-ReplayKitRealPath (Convert-Path -LiteralPath $CapturePath)
if (-not [IO.File]::Exists($capture)) { throw 'Choose an existing completed capture file.' }
$directory = Split-Path -Parent $capture
$sha256 = (Get-FileHash -LiteralPath $capture).Hash
$ffprobe = (Get-Command ffprobe -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$ffmpeg = (Get-Command ffmpeg -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source

$probe = Invoke-ReplayKitProcess $ffprobe @('-v','error','-show_entries','stream=codec_type,width,height:format=duration','-of','json',$capture) $directory ([TimeSpan]::FromSeconds(30)) -ResolveTrustedTool
if ($probe.Exit -ne 0) { throw "FFprobe could not inspect the completed capture (exit $($probe.Exit))." }
$media = $probe.Output | ConvertFrom-Json
$streams = @($media.streams)
if ($streams.Count -ne 1 -or $streams[0].codec_type -cne 'video') { throw 'Expected a silent capture with exactly one video stream.' }
$size = "$($streams[0].width)x$($streams[0].height)"
if ($size -cne $ExpectedSize) { throw "Expected capture size $ExpectedSize. Found $size." }
$duration = 0.0
if (-not [double]::TryParse($media.format.duration, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref]$duration) -or
    -not [double]::IsFinite($duration) -or $duration -le 0) {
    throw 'Expected a finite positive capture duration.'
}

$decode = Invoke-ReplayKitProcess $ffmpeg @(
    '-nostdin','-hide_banner','-v','info','-xerror','-err_detect','explode','-i',$capture,
    '-map','0:v:0','-vf','blackdetect=d=0.4:pix_th=0.02:pic_th=0.98',
    '-fps_mode','passthrough','-nostats','-progress','pipe:1','-f','null','-'
) $directory ([TimeSpan]::FromMinutes(5)) -ResolveTrustedTool
if ($decode.Exit -ne 0) { throw "FFmpeg could not decode the entire capture (exit $($decode.Exit))." }
$frames = [regex]::Matches($decode.Output, '(?m)^frame=([0-9]+)\r?$')
if (-not $frames.Count -or $decode.Output -notmatch '(?m)^progress=end\r?$' -or [long]$frames[-1].Groups[1].Value -le 0) {
    throw 'FFmpeg reported no completed frame decode.'
}
if ((Get-FileHash -LiteralPath $capture).Hash -cne $sha256) { throw 'The capture changed during verification.' }
$blackIntervals = [regex]::Matches($decode.Error, '(?m)black_start:(\S+) black_end:(\S+) black_duration:(\S+)')
if ($blackIntervals.Count) {
    $first = $blackIntervals[0]
    throw "Capture contains a nearly black interval from $($first.Groups[1].Value)s to $($first.Groups[2].Value)s. Inspect the capture source before recording the live run."
}
[pscustomobject]@{Passed=$true; Size=$size; Seconds=$duration; DecodedFrames=[long]$frames[-1].Groups[1].Value; Sha256=$sha256} |
    ConvertTo-Json
