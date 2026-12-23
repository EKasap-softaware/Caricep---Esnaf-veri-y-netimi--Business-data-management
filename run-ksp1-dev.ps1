$ErrorActionPreference = 'Stop'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
Set-Location -LiteralPath (Join-Path $PSScriptRoot 'ksp1')
dotnet bin\Debug\net8.0\ksp1.dll --urls http://localhost:5282
