$docsDir = ".\docs"
$rootProgress = "..\PROGRESS.md"
$outputFile = ".\dashboard-state.json"

# .env dosyasından GEMINI_API_KEY oku
if (Test-Path ".\.env") {
    Get-Content ".\.env" | ForEach-Object {
        if ($_ -match '^\s*GEMINI_API_KEY\s*=\s*(.+)$') {
            $env:GEMINI_API_KEY = $matches[1].Trim().Trim('"').Trim("'")
        }
    }
}

$buckets = @{
    engineering = @{ id = "engineering"; name = "Mühendislik"; color = "#3b82f6"; lead = "Deniz"; file = "PROGRESS.md"; tasks = @() }
    security    = @{ id = "security"; name = "Güvenlik Kulesi"; color = "#ef4444"; lead = "Sarp"; file = "SECURITY.md"; tasks = @() }
    design      = @{ id = "design"; name = "Tasarım Stüdyosu"; color = "#ec4899"; lead = "Zeynep"; file = "DESIGN.md"; tasks = @() }
    qa          = @{ id = "qa"; name = "Test & Release (QA)"; color = "#10b981"; lead = "Melis"; file = "PROGRESS.md"; tasks = @() }
    radar       = @{ id = "radar"; name = "Gap & Risk Radarı"; color = "#f59e0b"; lead = "Sinan"; file = "IDEAS.md"; tasks = @() }
}

$alerts = @()
$seenSteps = @{}

function Classify-Task([string]$text, [string]$sourceFile) {
    $lower = $text.ToLower()
    if ($lower -match "\b(security|nu1903|ghsa|vibrate|permission|vulnerability|sqlitepclraw)\b|#guvenlik") { return "security" }
    if ($lower -match "\b(design|stitch|ui|flag|svg|appicon|icon|branding|logo|layout|color|splash)\b|#tasarim") { return "design" }
    if ($lower -match "\b(test|xunit|apk|publish|adb|samsung|smoke-test|qa|build|android sdk)\b") { return "qa" }
    if ($lower -match "\b(duplicate|cleanup|optional|pending|re-seed|normalize)\b|#fikir|#risk") { return "radar" }
    if ($sourceFile.ToUpper() -eq "SECURITY.MD") { return "security" }
    if ($sourceFile.ToUpper() -eq "DESIGN.MD") { return "design" }
    if ($sourceFile.ToUpper() -eq "IDEAS.MD") { return "radar" }
    return "engineering"
}

function Process-MdFile([string]$filePath, [string]$fileName) {
    if (-not (Test-Path $filePath)) { return }
    $lines = Get-Content -Path $filePath -Encoding UTF8

    foreach ($line in $lines) {
        if ($line -match '^- \[[ xX]\] (Step \d+)') {
            $stepName = $matches[1]
            if ($seenSteps.ContainsKey($stepName)) {
                $script:alerts += @{
                    dept  = "Gap & Risk Radarı"
                    lead  = "Sinan"
                    level = "warning"
                    text  = "Tekrar eden başlık tespit edildi: $stepName ($fileName)"
                }
            }
            $seenSteps[$stepName] = $true
        }

        if ($line -match '^- \[( |x|X)\]\s+(.+)$') {
            $done = $matches[1].ToLower() -eq "x"
            $rawText = $matches[2].Trim()
            $bucketKey = Classify-Task $rawText $fileName
            $cleanText = ($rawText -replace '#[a-zA-ZçğıöşüÇĞİÖŞÜ0-9_-]+', '').Trim()

            $buckets[$bucketKey].tasks += @{ text = $cleanText; done = $done; tags = @($bucketKey) }

            if (-not $done) {
                $level = if ($bucketKey -eq "security" -or $rawText -match "duplicate|adb|apk|test|risk|priority") { "critical" } else { "warning" }
                $shortText = if ($cleanText.Length -gt 110) { $cleanText.Substring(0, 107) + "..." } else { $cleanText }
                $script:alerts += @{
                    dept  = $buckets[$bucketKey].name
                    lead  = $buckets[$bucketKey].lead
                    level = $level
                    text  = $shortText
                }
            }
        }
    }
}

Process-MdFile $rootProgress "PROGRESS.md"

if (Test-Path $docsDir) {
    Get-ChildItem -Path $docsDir -Filter "*.md" | ForEach-Object {
        if ($_.Name.ToUpper() -ne "PROGRESS.MD") {
            Process-MdFile $_.FullName $_.Name
        }
    }
}

$departments = @()
foreach ($key in @("engineering", "security", "design", "qa", "radar")) {
    $d = $buckets[$key]
    $total = $d.tasks.Count
    $doneCount = ($d.tasks | Where-Object { $_.done }).Count
    $progress = if ($total -eq 0) { 0 } else { [math]::Round(($doneCount / $total) * 100) }
    $departments += @{
        id        = $d.id
        name      = $d.name
        color     = $d.color
        lead      = $d.lead
        file      = $d.file
        total     = $total
        doneCount = $doneCount
        openCount = $total - $doneCount
        progress  = $progress
        tasks     = $d.tasks
    }
}

# Gemini API çağrısı JSON yazılmadan ÖNCE çalışır ki uyarılar dosyaya kaydedilsin
if ($env:GEMINI_API_KEY) {
    $summary = ($departments | ForEach-Object { "$($_.name): %$($_.progress) ($($_.openCount) açık)" }) -join "`n"
    $prompt = "WordStep projesi için şu departman özetine bakarak en kritik 3 kısa Türkçe risk veya öneri üret. Sadece madde işaretli 3 satır yaz:`n$summary"

    $body = @{
        contents = @(@{ parts = @(@{ text = $prompt }) })
    } | ConvertTo-Json -Depth 5

    try {
        $uri = "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent?key=$($env:GEMINI_API_KEY)"

        $bodyBytes = [System.Text.Encoding]::UTF8.GetBytes($body)
        $res = Invoke-RestMethod -Uri $uri -Method Post -ContentType "application/json; charset=utf-8" -Body $bodyBytes
        $aiText = $res.candidates[0].content.parts[0].text
        foreach ($line in ($aiText -split "`r?`n")) {
            $clean = ($line -replace '^[\-\*\d\.\s]+', '').Trim()
            if ($clean) {
                $alerts += @{
                    dept  = "Gap & Risk Radarı"
                    lead  = "Sinan"
                    level = "warning"
                    text  = "[AI] $clean"
                }
            }
        }
        Write-Host "Gemini AI önerileri radara eklendi." -ForegroundColor Cyan
    }
    catch {
        Write-Host "Gemini API çağrısı atlandı: $($_.Exception.Message)" -ForegroundColor Yellow
    }
}
else {
    Write-Host "GEMINI_API_KEY tanımlı değil; sadece .md analizi yapıldı." -ForegroundColor DarkGray
}

$payload = @{
    project     = "WordStep HQ"
    updatedAt   = (Get-Date).ToUniversalTime().ToString("o")
    departments = $departments
    alerts      = $alerts
}

# JSON'u her zaman EN SONDA, UTF-8 (BOM'suz) olarak kaydet
$json = $payload | ConvertTo-Json -Depth 6
[System.IO.File]::WriteAllText((Join-Path $PWD $outputFile), $json, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "dashboard-state.json güncellendi ($($departments.Count) departman, $($alerts.Count) aktif uyarı)." -ForegroundColor Green
