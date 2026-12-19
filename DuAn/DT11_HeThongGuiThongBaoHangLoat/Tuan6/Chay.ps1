Set-Location $PSScriptRoot
docker compose up -d --build
if ($LASTEXITCODE) { throw "Docker compose failed" }
foreach ($i in 1..60) {
    try { $null=Invoke-RestMethod "http://localhost:18106/campaigns" -TimeoutSec 2; break }
    catch { if($i -eq 60){throw}; Start-Sleep 1 }
}
dotnet run --project Client
