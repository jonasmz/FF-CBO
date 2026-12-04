# Instala o actualiza el agente de impresión como servicio de Windows: arranca con la PC y se reinicia si falla.
# Se ejecuta con instalar.cmd, que pide los permisos de administrador.
$ErrorActionPreference = 'Stop'

$name = 'BuenaOndaPrintAgent'
$program = 'buena-onda-print-agent'
$target = Join-Path $env:ProgramFiles 'BuenaOnda\PrintAgent'

$service = Get-Service -Name $name -ErrorAction SilentlyContinue

if ($service -and $service.Status -ne 'Stopped') {
    Stop-Service -Name $name -Force
    $service.WaitForStatus('Stopped', [TimeSpan]::FromSeconds(30))
}

New-Item -ItemType Directory -Force -Path $target | Out-Null
Get-ChildItem -Path $PSScriptRoot -Exclude '*.cmd', '*.ps1' | Copy-Item -Destination $target -Recurse -Force
Get-ChildItem -Path $target -Recurse -File | Unblock-File

# El servicio registra sus mensajes en el Visor de eventos; el origen se crea con permisos de administrador.
if (-not [System.Diagnostics.EventLog]::SourceExists($program)) {
    New-EventLog -LogName Application -Source $program
}

if (-not $service) {
    New-Service -Name $name `
        -BinaryPathName ('"{0}"' -f (Join-Path $target "$program.exe")) `
        -DisplayName 'Buena Onda - Agente de impresión' `
        -Description 'Envía los tickets de la aplicación web a la impresora de esta PC. Solo atiende en 127.0.0.1:17845.' `
        -StartupType Automatic | Out-Null
}

# Cuenta Servicio local: sin privilegios, pero puede imprimir en las impresoras instaladas en la PC.
$result = Get-CimInstance Win32_Service -Filter "Name='$name'" |
    Invoke-CimMethod -MethodName Change -Arguments @{ StartName = 'NT AUTHORITY\LocalService'; StartPassword = '' }

if ($result.ReturnValue -ne 0) {
    throw "No se pudo configurar la cuenta del servicio (código $($result.ReturnValue))."
}

sc.exe failure $name reset= 86400 actions= restart/5000/restart/5000/restart/60000 | Out-Null
Set-Service -Name $name -StartupType Automatic
Start-Service -Name $name

Write-Host "Agente instalado en $target y corriendo como servicio $name."
