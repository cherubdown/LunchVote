Write-Host "Building Solution..."
dotnet build
if ($LASTEXITCODE -ne 0) {
    Write-Error "Build failed. Exiting."
    exit
}

Write-Host "Starting LunchVote.Api..."
Start-Process dotnet -ArgumentList "run --project LunchVote.Api" -WorkingDirectory $PSScriptRoot

Write-Host "Starting LunchVote.Web..."
Start-Process dotnet -ArgumentList "run --project LunchVote.Web" -WorkingDirectory $PSScriptRoot

Write-Host "LunchVote System Started."
Write-Host "Web: https://localhost:7193 (check console for actual port)"
Write-Host "API: https://localhost:7214 (check console for actual port)"
