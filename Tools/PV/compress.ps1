# Makes the copy that goes in Assets: GitHub refuses single files over 100 MB, and the master is 186 MB.
# Uses the transcoder built into Windows, so nothing is downloaded.
param([string]$Src, [string]$Folder, [string]$Name, [int]$VideoBps = 6500000)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null = [Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime]
$null = [Windows.Storage.StorageFolder, Windows.Storage, ContentType = WindowsRuntime]
$null = [Windows.Media.Transcoding.MediaTranscoder, Windows.Media, ContentType = WindowsRuntime]
$null = [Windows.Media.MediaProperties.MediaEncodingProfile, Windows.Media, ContentType = WindowsRuntime]

$ext = [System.WindowsRuntimeSystemExtensions].GetMethods()
$opM = $ext | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } | Select-Object -First 1
$prM = $ext | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncActionWithProgress`1' } | Select-Object -First 1
function Await($op, [Type]$t) { $task = $opM.MakeGenericMethod($t).Invoke($null, @($op)); $null = $task.Wait(-1); $task.Result }

$input_ = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($Src)) ([Windows.Storage.StorageFile])
$dir = Await ([Windows.Storage.StorageFolder]::GetFolderFromPathAsync($Folder)) ([Windows.Storage.StorageFolder])
$output = Await ($dir.CreateFileAsync($Name, [Windows.Storage.CreationCollisionOption]::ReplaceExisting)) ([Windows.Storage.StorageFile])

# keep the source's own format so no frame-rate converter is inserted; only the bitrate changes
$profile_ = Await ([Windows.Media.MediaProperties.MediaEncodingProfile]::CreateFromFileAsync($input_)) ([Windows.Media.MediaProperties.MediaEncodingProfile])
"source: {0}x{1} {2}/{3} fps, profile {4}, {5} bps" -f $profile_.Video.Width, $profile_.Video.Height, $profile_.Video.FrameRate.Numerator, $profile_.Video.FrameRate.Denominator, $profile_.Video.ProfileId, $profile_.Video.Bitrate
$profile_.Video.Bitrate = $VideoBps

$tc = New-Object Windows.Media.Transcoding.MediaTranscoder
$tc.HardwareAccelerationEnabled = $false   # the software encoder holds grain better at this rate
$tc.AlwaysReencode = $true
$prep = Await ($tc.PrepareFileTranscodeAsync($input_, $output, $profile_)) ([Windows.Media.Transcoding.PrepareTranscodeResult])
if (-not $prep.CanTranscode) { throw "cannot transcode: $($prep.FailureReason)" }

$sw = [Diagnostics.Stopwatch]::StartNew()
$task = $prM.MakeGenericMethod([double]).Invoke($null, @($prep.TranscodeAsync()))
$null = $task.Wait(-1)
if ($task.IsFaulted) { throw $task.Exception }
$bytes = (Get-Item (Join-Path $Folder $Name)).Length
"done {0:N1} MB in {1:N0} s" -f ($bytes / 1MB), $sw.Elapsed.TotalSeconds
