param(
  [string]$Servidor = ".\SQLEXPRESS",
  [string]$Origen = "WardrobeFlowDB",
  [string]$Copia = "WardrobeFlowDB_Capturas"
)
$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$tmp = Join-Path $env:TEMP "wf_capturas"
New-Item -ItemType Directory -Force $tmp | Out-Null

function Sql([string]$base, [string]$q) {
  & sqlcmd -S $Servidor -E -C -b -d $base -Q $q
  if ($LASTEXITCODE -ne 0) { throw "sqlcmd fallo: $q" }
}
function SqlArchivo([string]$base, [string]$archivo) {
  & sqlcmd -S $Servidor -E -C -b -I -f 65001 -d $base -i $archivo
  if ($LASTEXITCODE -ne 0) { throw "sqlcmd fallo: $archivo" }
}

$bak = "$(& sqlcmd -S $Servidor -E -C -h -1 -W -Q "SET NOCOUNT ON; SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(400))")".Trim()
$datos = "$(& sqlcmd -S $Servidor -E -C -h -1 -W -Q "SET NOCOUNT ON; SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(400))")".Trim()
$archivoBak = Join-Path $bak "$Copia.bak"

Sql "master" "BACKUP DATABASE [$Origen] TO DISK = N'$archivoBak' WITH COPY_ONLY, INIT, FORMAT"
Sql "master" "IF DB_ID(N'$Copia') IS NOT NULL BEGIN ALTER DATABASE [$Copia] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$Copia]; END"
Sql "master" ("RESTORE DATABASE [$Copia] FROM DISK = N'$archivoBak' WITH " +
              "MOVE N'$Origen' TO N'$(Join-Path $datos "$Copia.mdf")', " +
              "MOVE N'${Origen}_log' TO N'$(Join-Path $datos "${Copia}_log.ldf")', REPLACE")

$script = [System.IO.File]::ReadAllText((Join-Path $repo "BD\00_Instalacion_Completa.sql"), [System.Text.Encoding]::UTF8)
function Tramo([string]$desde, [string]$hasta) {
  $a = $script.IndexOf($desde); if ($a -lt 0) { throw "no se encontro: $desde" }
  $b = $script.IndexOf($hasta, $a); if ($b -lt 0) { throw "no se encontro: $hasta" }
  return $script.Substring($a, $b - $a)
}
function TramoProcedimiento() {
  $a = $script.IndexOf("IF OBJECT_ID('dbo.RestablecerDatosDemo', 'P') IS NOT NULL")
  $c = $script.IndexOf("CREATE PROCEDURE dbo.RestablecerDatosDemo", $a)
  $m = [regex]::new("(?m)^GO\s*$").Match($script, $c)
  if ($a -lt 0 -or $c -lt 0 -or -not $m.Success) { throw "no se encontro el procedimiento" }
  return $script.Substring($a, $m.Index + $m.Length - $a)
}
$migraciones = @(
  (Tramo "IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CHK_HistInteg_Origen'" "-- ClaveRecuperacion"),
  (Tramo "IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Cliente') AND name = 'Email'" "-- Prenda (refs Cliente"),
  (Tramo "IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Prenda_C')" "-- WardrobeFlow: 21z3b. DATOS DE DEMO"),
  ("SET QUOTED_IDENTIFIER ON;`r`nSET ANSI_NULLS ON;`r`nGO`r`n" + (TramoProcedimiento))
)
$i = 0
foreach ($m in $migraciones) {
  $i++
  $f = Join-Path $tmp "migracion$i.sql"
  [System.IO.File]::WriteAllText($f, $m, (New-Object System.Text.UTF8Encoding $false))
  SqlArchivo $Copia $f
}
Sql $Copia "EXEC dbo.RestablecerDatosDemo @Confirmacion = N'RESTABLECER'"
Sql $Copia "SET NOCOUNT ON; SELECT COUNT(*) AS Tablas FROM sys.tables; SELECT COUNT(*) AS Clientes, MAX(FechaAlta) AS UltimaAlta FROM Cliente; SELECT COUNT(*) AS VersionesPrenda FROM Prenda_C"
"Base de capturas lista: $Copia"
