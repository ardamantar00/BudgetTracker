$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

Write-Host "1/2 Solution derleniyor..." -ForegroundColor Cyan
dotnet build BudgetTracker.slnx
if ($LASTEXITCODE -ne 0) {
    Write-Host "Derleme basarisiz oldu. Acik eski WebApi/WebUI pencerelerini kapatip tekrar deneyin." -ForegroundColor Red
    exit 1
}

Write-Host "2/2 BudgetTracker Web API (http://localhost:5050) ve Web UI (http://localhost:5051) baslatiliyor..." -ForegroundColor Green
Start-Process powershell -ArgumentList "-NoExit", "-Command", "Set-Location '$root'; dotnet run --no-build --project BudgetTracker.WebApi"
Start-Sleep -Seconds 2
Start-Process powershell -ArgumentList "-NoExit", "-Command", "Set-Location '$root'; dotnet run --no-build --project BudgetTracker.WebUI"
