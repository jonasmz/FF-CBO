# Detiene y quita el servicio del agente de impresión. Se ejecuta con desinstalar.cmd.
$ErrorActionPreference = 'Stop'

$name = 'BuenaOndaPrintAgent'
$target = Join-Path $env:ProgramFiles 'BuenaOnda\PrintAgent'

$service = Get-Service -Name $name -ErrorAction SilentlyContinue

if ($service) {
    if ($service.Status -ne 'Stopped') {
        Stop-Service -Name $name -Force
        $service.WaitForStatus('Stopped', [TimeSpan]::FromSeconds(30))
    }

    sc.exe delete $name | Out-Null
}

if (Test-Path $target) {
    Remove-Item -Path $target -Recurse -Force
}

Write-Host 'Agente desinstalado.'
