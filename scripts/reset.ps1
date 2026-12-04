# Deletes all orders and restores product 1 to the given stock.
# Usage: .\scripts\reset.ps1 -Stock 100
param(
    [ValidateRange(0, [int]::MaxValue)]
    [int]$Stock = 100
)

$sql = @"
TRUNCATE orders;
INSERT INTO products (id, name, price)
VALUES (1, 'Flash sale product', 100000)
ON CONFLICT (id) DO NOTHING;
INSERT INTO inventory (product_id, initial_quantity, available_quantity)
VALUES (1, $Stock, $Stock)
ON CONFLICT (product_id) DO UPDATE
SET initial_quantity = EXCLUDED.initial_quantity,
    available_quantity = EXCLUDED.available_quantity;
"@

docker compose --project-directory "$PSScriptRoot\.." exec -T postgres psql --quiet -v ON_ERROR_STOP=1 -c $sql
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Write-Output "Product 1 reset to stock $Stock, all orders deleted."
