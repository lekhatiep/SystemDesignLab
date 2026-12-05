# Runs one measurement: warm up, reset data, load, check data, save result.
# Usage: .\scenarios\01-flash-sale\run.ps1 -Stock 100 -Rate 500 -DurationSeconds 30
param(
    [Parameter(Mandatory)] [int]$Stock,
    [Parameter(Mandatory)] [int]$Rate,
    [Parameter(Mandatory)] [int]$DurationSeconds,
    [string]$ApiUrl = "http://192.168.78.10:8080"
)

$ErrorActionPreference = "Stop"
$repo = (Resolve-Path "$PSScriptRoot\..\..").Path
$warmupStock = 1000000
$warmupRate = 50
$warmupSeconds = 30

function Invoke-Load([int]$LoadRate, [int]$LoadSeconds) {
    $summaryFile = [IO.Path]::GetTempFileName()
    k6 run --quiet -e "API_URL=$ApiUrl" -e "RATE=$LoadRate" -e "DURATION_SECONDS=$LoadSeconds" -e "SUMMARY_FILE=$summaryFile" "$PSScriptRoot\load.js" | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "k6 failed with exit code $LASTEXITCODE."
    }
    $summary = Get-Content $summaryFile -Raw | ConvertFrom-Json
    Remove-Item $summaryFile
    return $summary
}

# Read the strategy from the running container, because .env may have changed since it started.
$strategy = docker compose --project-directory $repo exec -T api printenv Orders__Strategy
if ($LASTEXITCODE -ne 0) {
    throw "API is not running. Run: docker compose up --build -d"
}

Write-Output "Strategy: $strategy"
Write-Output "Warming up for $warmupSeconds seconds..."
& "$repo\scripts\reset.ps1" -Stock $warmupStock
Invoke-Load $warmupRate $warmupSeconds | Out-Null

& "$repo\scripts\reset.ps1" -Stock $Stock
Write-Output "Measuring: $Rate requests/s for $DurationSeconds seconds..."
$load = Invoke-Load $Rate $DurationSeconds
$data = & "$repo\scripts\check.ps1"

$now = Get-Date
$result = [ordered]@{
    time            = $now.ToString("yyyy-MM-dd HH:mm:ss")
    commit          = git -C $repo describe --always --dirty
    strategy        = $strategy
    stock           = $Stock
    rate            = $Rate
    durationSeconds = $DurationSeconds
    load            = $load
    data            = $data
}

$fileName = "{0}-{1}-stock{2}-rate{3}.json" -f $now.ToString("yyyyMMdd-HHmmss"), $strategy, $Stock, $Rate
$file = Join-Path "$PSScriptRoot\results" $fileName
[IO.File]::WriteAllText($file, ($result | ConvertTo-Json))

$load | Format-List | Out-Host
$data | Format-List | Out-Host
Write-Output "Saved: $file"
