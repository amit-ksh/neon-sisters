<#
.SYNOPSIS
Puts a film of somebody playing into the demo video, right after the title.

.EXAMPLE
pwsh submission/add_player_clip.ps1 C:\clips\me-playing.mp4
#>
param(
    [Parameter(Mandatory)][string]$Clip,
    # Where the clip goes in, in seconds: the end of the title.
    [double]$At = 4.0
)

$ErrorActionPreference = 'Stop'
$video = Join-Path $PSScriptRoot 'video\neon-sisters-demo.mp4'
$out = Join-Path $PSScriptRoot 'video\neon-sisters-demo-with-player.mp4'
foreach ($file in $Clip, $video) {
    if (-not (Test-Path -LiteralPath $file)) { throw "There is no file at '$file'." }
}

# A clip from a phone may have no sound: then silence stands in for it.
$hasSound = [bool](ffprobe -v error -select_streams a -show_entries stream=index -of csv=p=0 $Clip)
$inputs = @('-i', $video, '-i', $Clip)
$clipSound = '[1:a]'
if (-not $hasSound) {
    $length = ffprobe -v error -show_entries format=duration -of csv=p=0 $Clip
    $inputs += @('-f', 'lavfi', '-t', $length, '-i', 'anullsrc=r=48000:cl=stereo')
    $clipSound = '[2:a]'
}

$time = $At.ToString([cultureinfo]::InvariantCulture)
$filter = @(
    "[0:v]split[v0][v2]", "[0:a]asplit[a0][a2]",
    "[v0]trim=0:$time,setpts=PTS-STARTPTS[first]", "[a0]atrim=0:$time,asetpts=PTS-STARTPTS[firsts]",
    "[1:v]scale=1920:1080:force_original_aspect_ratio=decrease,pad=1920:1080:-1:-1,fps=60,setsar=1,format=yuv420p[mid]",
    "${clipSound}aresample=48000,aformat=channel_layouts=stereo[mids]",
    "[v2]trim=start=$time,setpts=PTS-STARTPTS[last]", "[a2]atrim=start=$time,asetpts=PTS-STARTPTS[lasts]",
    "[first][firsts][mid][mids][last][lasts]concat=n=3:v=1:a=1[v][a]"
) -join ';'

ffmpeg -y -v error @inputs -filter_complex $filter -map '[v]' -map '[a]' -c:v libx264 -preset medium -crf 18 -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart $out
if ($LASTEXITCODE -ne 0) { throw 'ffmpeg could not build the video. The lines above say why.' }
Write-Output "Written: $out"
