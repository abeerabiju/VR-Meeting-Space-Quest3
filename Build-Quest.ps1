param(
    [string]$UnityPath = 'C:\Program Files\Unity\Hub\Editor\6000.3.24f1\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
    throw "Unity editor not found at $UnityPath. Install Unity 6000.3.24f1 with Android Build Support, SDK/NDK and OpenJDK, or pass -UnityPath."
}
$buildLog = Join-Path $PSScriptRoot 'Logs/QuestBuild.log'
New-Item -ItemType Directory -Path (Split-Path $buildLog) -Force | Out-Null
$unityArgs = @('-batchmode', '-quit', '-projectPath', $PSScriptRoot, '-buildTarget', 'Android', '-executeMethod', 'QuestApkBuild.Build', '-logFile', $buildLog)
& $UnityPath @unityArgs | Out-Host
if ($LASTEXITCODE -ne 0) {
    throw "Unity build failed with exit code $LASTEXITCODE. See $buildLog"
}
$apkPath = Join-Path $PSScriptRoot 'Builds/Android/MRQ-Quest.apk'
if (-not (Test-Path -LiteralPath $apkPath -PathType Leaf)) {
    throw "Unity did not produce the APK. See $buildLog"
}
Write-Output "APK: $apkPath"
