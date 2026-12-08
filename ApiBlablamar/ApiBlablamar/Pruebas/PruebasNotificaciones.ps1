# =====================================================================
#  Pruebas de la Fase 8 (notificaciones) contra la API local.
#  Requisitos: la API arrancada (F5) y al menos una notificación sin leer.
#  El token se pide al ejecutar (no se escribe en este archivo ni en el historial).
#
#  Uso:
#    powershell -ExecutionPolicy Bypass -File .\Pruebas\PruebasNotificaciones.ps1 -IdNotificacionAjena 12
#  -IdNotificacionAjena: id de una notificación de OTRO alumno (para probar el 403). Opcional.
# =====================================================================
param(
    [int]$IdNotificacionAjena = 0,
    [string]$Base = "https://localhost:7096"
)

# --- Token: se pide oculto ---
$seguro = Read-Host "Pega tu token (no se mostrará)" -AsSecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($seguro)
$token = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)
[Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
$token = $token.Trim()
if ($token.StartsWith("Bearer ")) { $token = $token.Substring(7) }
if ([string]::IsNullOrWhiteSpace($token)) { Write-Host "No has pegado ningún token." -ForegroundColor Red; exit 1 }

$script:ok = 0
$script:fallos = 0

# Hace la petición y devuelve código y cuerpo (sin lanzar excepción en 4xx)
function Invoke-Api([string]$Metodo, [string]$Ruta, [switch]$SinToken) {
    $headers = @{}
    if (-not $SinToken) { $headers["Authorization"] = "Bearer $token" }
    try {
        $r = Invoke-WebRequest -Uri "$Base$Ruta" -Method $Metodo -Headers $headers -UseBasicParsing
        return [pscustomobject]@{ Codigo = [int]$r.StatusCode; Cuerpo = [string]$r.Content }
    }
    catch {
        $resp = $_.Exception.Response
        if ($null -ne $resp) {
            return [pscustomobject]@{ Codigo = [int]$resp.StatusCode; Cuerpo = [string]$_.ErrorDetails.Message }
        }
        Write-Host "No se pudo conectar con $Base. ¿Está la API arrancada?" -ForegroundColor Red
        exit 1
    }
}

function Test-Resultado([string]$Nombre, [bool]$Correcto, [string]$Detalle) {
    if ($Correcto) { $script:ok++;     Write-Host "  OK    $Nombre" -ForegroundColor Green }
    else           { $script:fallos++; Write-Host "  FALLO $Nombre  ->  $Detalle" -ForegroundColor Red }
}

# Convierte un array JSON en lista de PowerShell.
# (En Windows PowerShell 5.1, ConvertFrom-Json devuelve el array como UN solo objeto:
#  hay que guardarlo primero en una variable y devolverlo con "," para que no se desenvuelva)
function ConvertTo-Lista([string]$Json) {
    $valor = $Json | ConvertFrom-Json
    return , @($valor)
}

function Get-NoLeidas {
    $r = Invoke-Api GET "/api/notificaciones/no-leidas"
    if ($r.Codigo -ne 200) { return -1 }
    return [int](($r.Cuerpo | ConvertFrom-Json).noLeidas)
}

Write-Host ""
Write-Host "Pruebas de notificaciones contra $Base" -ForegroundColor Cyan
Write-Host ""

# 1. Listado
$r = Invoke-Api GET "/api/notificaciones"
Test-Resultado "8.1 GET /api/notificaciones -> 200" ($r.Codigo -eq 200) "código $($r.Codigo)"
if ($r.Codigo -eq 401) { Write-Host "El token no es válido o ha caducado." -ForegroundColor Red; exit 1 }
$todas = ConvertTo-Lista $r.Cuerpo
Test-Resultado "8.1 cada notificación trae mensaje" (@($todas | Where-Object { [string]::IsNullOrEmpty($_.mensaje) }).Count -eq 0) "alguna sin mensaje"

# 2. Contador inicial
$inicial = Get-NoLeidas
Test-Resultado "8.2 GET /no-leidas -> 200" ($inicial -ge 0) "no devolvió 200"
Write-Host "        (no leídas al empezar: $inicial)"
if ($inicial -lt 1) {
    Write-Host ""
    Write-Host "No tienes notificaciones sin leer. Ejecuta en SSMS:" -ForegroundColor Yellow
    Write-Host "  UPDATE NOTIFICACIONES SET LEIDA = 0 WHERE IDDESTINATARIO = 172;" -ForegroundColor Yellow
    exit 1
}

# 3. Filtro soloNoLeidas
$r = Invoke-Api GET "/api/notificaciones?soloNoLeidas=true"
$noLeidas = ConvertTo-Lista $r.Cuerpo
Test-Resultado "8.1 ?soloNoLeidas=true solo trae no leídas" (@($noLeidas | Where-Object { $_.leida }).Count -eq 0) "trae alguna leída"
$idPrueba = $noLeidas[0].idNotificacion

# 4. Marcar una como leída
$r = Invoke-Api PUT "/api/notificaciones/$idPrueba/leida"
Test-Resultado "8.3 PUT /$idPrueba/leida -> 204" ($r.Codigo -eq 204) "código $($r.Codigo)"
$despues = Get-NoLeidas
Test-Resultado "8.2 el contador baja en 1 ($inicial -> $($inicial - 1))" ($despues -eq $inicial - 1) "ahora es $despues"

# 5. Repetir (idempotente)
$r = Invoke-Api PUT "/api/notificaciones/$idPrueba/leida"
Test-Resultado "8.3 repetir el mismo PUT -> 204" ($r.Codigo -eq 204) "código $($r.Codigo)"

# 6. No existe
$r = Invoke-Api PUT "/api/notificaciones/999999/leida"
Test-Resultado "8.3 PUT /999999/leida -> 404" ($r.Codigo -eq 404) "código $($r.Codigo)"

# 7. De otro alumno
if ($IdNotificacionAjena -gt 0) {
    $r = Invoke-Api PUT "/api/notificaciones/$IdNotificacionAjena/leida"
    Test-Resultado "8.3 PUT de una ajena ($IdNotificacionAjena) -> 403" ($r.Codigo -eq 403) "código $($r.Codigo)"
}
else {
    Write-Host "  --    8.3 403 no probado (pasa -IdNotificacionAjena)" -ForegroundColor DarkGray
}

# 8. Marcar todas
$r = Invoke-Api PUT "/api/notificaciones/leidas"
$marcadas = if ($r.Codigo -eq 200) { [int](($r.Cuerpo | ConvertFrom-Json).marcadas) } else { -1 }
Test-Resultado "8.4 PUT /leidas -> 200" ($r.Codigo -eq 200) "código $($r.Codigo)"
Test-Resultado "8.4 marcadas = $($inicial - 1)" ($marcadas -eq $inicial - 1) "marcadas $marcadas"
$final = Get-NoLeidas
Test-Resultado "8.2 el contador queda en 0" ($final -eq 0) "ahora es $final"

$r = Invoke-Api GET "/api/notificaciones?soloNoLeidas=true"
Test-Resultado "8.1 ?soloNoLeidas=true queda vacío" ((ConvertTo-Lista $r.Cuerpo).Count -eq 0) "aún hay no leídas"

# 9. Sin token
foreach ($p in @(
        @("GET", "/api/notificaciones"),
        @("GET", "/api/notificaciones/no-leidas"),
        @("PUT", "/api/notificaciones/$idPrueba/leida"),
        @("PUT", "/api/notificaciones/leidas"))) {
    $r = Invoke-Api $p[0] $p[1] -SinToken
    Test-Resultado "sin token $($p[0]) $($p[1]) -> 401" ($r.Codigo -eq 401) "código $($r.Codigo)"
}

Write-Host ""
$color = if ($script:fallos -eq 0) { "Green" } else { "Red" }
Write-Host "Resultado: $($script:ok) OK, $($script:fallos) fallos" -ForegroundColor $color
