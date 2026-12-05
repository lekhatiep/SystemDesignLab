# Checks the three data conditions in docs/architecture.md for product 1.
# Usage: .\scripts\check.ps1
$sql = @"
SELECT i.initial_quantity, i.available_quantity, count(o.id), coalesce(sum(o.quantity), 0)
FROM inventory i
LEFT JOIN orders o ON o.product_id = i.product_id
WHERE i.product_id = 1
GROUP BY i.product_id;
"@

$row = docker compose --project-directory "$PSScriptRoot\.." exec -T postgres psql -v ON_ERROR_STOP=1 -At -F "," -c $sql
if ($LASTEXITCODE -ne 0) {
    throw "Cannot read data from PostgreSQL."
}
if (-not $row) {
    throw "Product 1 does not exist. Run scripts\reset.ps1 first."
}

$values = $row.Split(",")
$initial = [long]$values[0]
$available = [long]$values[1]
$orders = [long]$values[2]
$ordered = [long]$values[3]

[pscustomobject]@{
    initialQuantity    = $initial
    availableQuantity  = $available
    orderCount         = $orders
    orderedQuantity    = $ordered
    stockNotNegative   = $available -ge 0
    notOversold        = $ordered -le $initial
    stockMatchesOrders = $initial -eq ($available + $ordered)
}
