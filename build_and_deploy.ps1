# Build and Deploy script
$ProjectDir = "g:\FF14-repo\FFXIV-Market-Assistant"
$TargetDir = "G:\ACTv3\Plugins\MarketAssistant"

Write-Host ">>> Building MarketAssistant..." -ForegroundColor Cyan
dotnet build "$ProjectDir\MarketAssistant\MarketAssistant.csproj" --configuration Debug

if ($LASTEXITCODE -ne 0) {
    Write-Host "!!! Build failed." -ForegroundColor Red
    exit $LASTEXITCODE
}

Write-Host ">>> Deploying to $TargetDir..." -ForegroundColor Cyan
if (!(Test-Path $TargetDir)) {
    New-Item -ItemType Directory -Path $TargetDir -Force | Out-Null
}

Copy-Item "$ProjectDir\MarketAssistant\bin\Debug\net48\MarketAssistant.dll" $TargetDir -Force
Copy-Item "$ProjectDir\MarketAssistant\bin\Debug\net48\MarketAssistant.pdb" $TargetDir -Force

Write-Host ">>> Deploy Finished!" -ForegroundColor Green
