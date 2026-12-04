# Carga las funciones del módulo; cada fichero de Private/ agrupa una responsabilidad.
Get-ChildItem (Join-Path $PSScriptRoot 'Private') -Filter *.ps1 | Sort-Object Name | ForEach-Object { . $_.FullName }
