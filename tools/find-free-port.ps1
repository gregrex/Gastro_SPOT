<#
.SYNOPSIS
    Znajduje wolny port TCP na lokalnej maszynie.

.PARAMETER StartPort
    Port startowy (domyślnie: 5000).

.PARAMETER EndPort
    Port końcowy (domyślnie: 9000).

.EXAMPLE
    .\find-free-port.ps1
    .\find-free-port.ps1 -StartPort 8000 -EndPort 9000
#>
param(
    [int]$StartPort = 5000,
    [int]$EndPort   = 9000
)

function Test-PortFree([int]$port) {
    try {
        $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, $port)
        $listener.Start()
        $listener.Stop()
        return $true
    } catch {
        return $false
    }
}

for ($p = $StartPort; $p -le $EndPort; $p++) {
    if (Test-PortFree $p) {
        Write-Output $p
        exit 0
    }
}

Write-Error "Brak wolnych portów w zakresie $StartPort–$EndPort"
exit 1
