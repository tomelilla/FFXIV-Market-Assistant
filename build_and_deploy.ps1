# Build and Deploy script
$ProjectDir = "g:\FF14-repo\FFXIV-Market-Assistant"
$TargetDir = "G:\ACTv3\Plugins\MarketAssistant"
$DllName = "MarketAssistant.dll"

# Generate BuildInfo
$NowText = Get-Date -Format "MM/dd HH:mm:ss"
$VersionFileContent = "namespace MarketAssistant { public static class BuildInfo { public static string Timestamp = ""$NowText""; } }"
$VersionFileContent | Out-File "$ProjectDir\MarketAssistant\BuildInfo.cs" -Encoding utf8

Write-Host ">>> Building MarketAssistant (Build: $NowText)..." -ForegroundColor Cyan
dotnet build "$ProjectDir\MarketAssistant\MarketAssistant.csproj" --configuration Debug

if ($LASTEXITCODE -ne 0) {
    Write-Host "!!! Build failed." -ForegroundColor Red
    exit $LASTEXITCODE
}

Write-Host ">>> Deploying to $TargetDir..." -ForegroundColor Cyan
try {
    Copy-Item "$ProjectDir\MarketAssistant\bin\Debug\net48\$DllName" "$TargetDir\$DllName" -Force -ErrorAction Stop
    Write-Host ">>> Deploy Finished!" -ForegroundColor Green
} catch {
    Write-Host "!!! Deploy Failed: File might be locked by ACT." -ForegroundColor Red
    exit 1
}
