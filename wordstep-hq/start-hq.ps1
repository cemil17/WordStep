param(
    [int[]]$CandidatePorts = @(5579, 5580, 5581, 5578, 5577)
)

$ErrorActionPreference = "Stop"
$hqDir = $PSScriptRoot
$bridgeScript = Join-Path $hqDir "hq-bridge.ps1"
$portFile = Join-Path $hqDir "hq-bridge.port.json"

# 1) Eski hq-bridge süreçlerini zorla kapat (mevcut PID hariç)
Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" -ErrorAction SilentlyContinue |
Where-Object {
    $_.ProcessId -ne $PID -and
    $_.CommandLine -and
    $_.CommandLine -like "*hq-bridge.ps1*"
} | ForEach-Object {
    try { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue } catch { }
}

# 2) Boş ilk portu bul
$chosenPort = $null
foreach ($p in $CandidatePorts) {
    $inUse = Get-NetTCPConnection -LocalPort $p -State Listen -ErrorAction SilentlyContinue
    if (-not $inUse) {
        $probe = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, $p)
        try {
            $probe.Start()
            $probe.Stop()
            $chosenPort = $p
            break
        }
        catch { }
    }
}

if (-not $chosenPort) {
    throw "Uygun boş port bulunamadı."
}

# 3) Portu HTML'in okuyabilmesi için yaz
@{ port = $chosenPort; url = "http://127.0.0.1:$chosenPort/"; updatedAt = (Get-Date).ToString("o") } |
ConvertTo-Json | Set-Content -Path $portFile -Encoding UTF8

# 4) Köprüyü yeni pencerede başlat
Start-Process powershell -ArgumentList @(
    "-NoExit",
    "-ExecutionPolicy", "Bypass",
    "-File", "`"$bridgeScript`"",
    "-Port", $chosenPort
)

Write-Host "HQ hazır -> http://127.0.0.1:$chosenPort/ (port dosyası güncellendi)"
