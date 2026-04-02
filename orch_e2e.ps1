param()
Set-Location C:\projekty\GASTRO_SPOT
$appProc = $null
$finalExit = 0
try {
    $null = New-Item -ItemType Directory -Force -Path "artifacts\e2e"
    Write-Host "==> Starting app on http://127.0.0.1:5115 ..."
    $appProc = Start-Process -NoNewWindow -PassThru -FilePath "dotnet" `
        -ArgumentList "run","--no-launch-profile","--project","GastroSpot.Web\GastroSpot.Web.csproj","--urls","http://127.0.0.1:5115" `
        -RedirectStandardOutput "artifacts\e2e\app-buildrun-5115.log" `
        -RedirectStandardError  "artifacts\e2e\app-buildrun-5115.err"
    Write-Host "App PID: $($appProc.Id)"
    Write-Host "==> Polling http://127.0.0.1:5115/health ..."
    $healthy = $false
    $deadline = (Get-Date).AddSeconds(180)
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Seconds 2
        try {
            $r = Invoke-WebRequest -Uri "http://127.0.0.1:5115/health" -TimeoutSec 3 -UseBasicParsing -ErrorAction Stop
            if ($r.StatusCode -eq 200) { $healthy = $true; break }
        } catch { }
        if ($appProc.HasExited) {
            Write-Host "App exited early! Code=$($appProc.ExitCode)"
            Write-Host "ERR:"; Get-Content "artifacts\e2e\app-buildrun-5115.err" -ErrorAction SilentlyContinue | Select-Object -Last 20
            break
        }
        $left = [int]($deadline-(Get-Date)).TotalSeconds
        Write-Host "  waiting... ($left s left)"
    }
    if (-not $healthy) { throw "App never became healthy" }
    Write-Host "==> App healthy!"
    $env:GASTROSPOT_BASE_URL = "http://127.0.0.1:5115"
    $null = New-Item -ItemType Directory -Force -Path ".\tests\results"
    Write-Host "==> Running E2E tests..."
    dotnet test tests\GastroSpot.Tests.E2E\ --logger "trx;LogFileName=e2e_full_5115_after_fix_buildrun.trx" --results-directory ".\tests\results" --no-build 2>&1
    $finalExit = $LASTEXITCODE
    Write-Host "==> dotnet test exit: $finalExit"
} catch {
    Write-Host "ORCH ERROR: $_"
    $finalExit = 99
} finally {
    if ($appProc -and -not $appProc.HasExited) {
        Write-Host "==> Stopping app PID $($appProc.Id)..."
        $appProc.Kill($true)
        $appProc.WaitForExit(8000) | Out-Null
        Write-Host "App stopped."
    }
}
$trx = ".\tests\results\e2e_full_5115_after_fix_buildrun.trx"
if (Test-Path $trx) {
    [xml]$x = Get-Content $trx -Raw
    $ns = @{ t = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010" }
    $c = (Select-Xml -Xml $x -XPath "//t:ResultSummary/t:Counters" -Namespace $ns).Node
    Write-Host "====== TRX SUMMARY ======"
    Write-Host "Total :$($c.total)  Passed:$($c.passed)  Failed:$($c.failed)  Skipped:$($c.notExecuted)"
    if ([int]$c.failed -gt 0) {
        Write-Host "--- FAILING TESTS ---"
        Select-Xml -Xml $x -XPath "//t:UnitTestResult[@outcome='Failed']" -Namespace $ns | ForEach-Object {
            $n = $_.Node; Write-Host "FAIL: $($n.testName)"; Write-Host "  $($n.Output.ErrorInfo.Message)" }
    }
    Write-Host "========================="
} else { Write-Host "No TRX at $trx" }
Write-Host "FINAL_EXIT=$finalExit"
exit $finalExit
