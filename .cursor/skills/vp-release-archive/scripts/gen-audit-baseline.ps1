param(
    [string]$Root = $env:AUDIT_ROOT
)

if ([string]::IsNullOrWhiteSpace($Root)) {
    throw 'AUDIT_ROOT or -Root is required.'
}
$Root = (Resolve-Path -LiteralPath $Root).Path
$hashFile = Join-Path $Root 'audit-baseline.json'
$items = @()

Get-ChildItem -LiteralPath $Root -Recurse -File | Where-Object {
    $_.Extension -in '.cs', '.csproj', '.sln' -and
    $_.FullName -notmatch '\\(bin|obj|\.git|packages|TestResults|_refactor_backup|audit-build)\\' -and
    $_.Name -ne 'audit-baseline.json'
} | ForEach-Object {
    $items += [pscustomobject]@{
        path   = $_.FullName.Substring($Root.Length + 1).Replace('\', '/')
        sha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $_.FullName).Hash
    }
}

$items | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath $hashFile -Encoding UTF8
Write-Host "COUNT=$($items.Count)"
