param(
    [int]$Port = 8787,
    [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
)

$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$listener = [System.Net.HttpListener]::new()
$prefix = "http://127.0.0.1:$Port/"
$listener.Prefixes.Add($prefix)
$listener.Start()

Write-Host "WordStep HQ Bridge dinleniyor: $prefix (RepoRoot: $RepoRoot)"

function Write-Json {
    param(
        [Parameter(Mandatory = $true)]$ResponseContext,
        [Parameter(Mandatory = $true)]$Payload,
        [int]$StatusCode = 200
    )

    $json = $Payload | ConvertTo-Json -Depth 10 -Compress
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($json)

    $ResponseContext.Response.StatusCode = $StatusCode
    $ResponseContext.Response.ContentType = "application/json; charset=utf-8"
    $ResponseContext.Response.Headers["Access-Control-Allow-Origin"] = "*"
    $ResponseContext.Response.Headers["Access-Control-Allow-Methods"] = "POST, OPTIONS"
    $ResponseContext.Response.Headers["Access-Control-Allow-Headers"] = "Content-Type"
    $ResponseContext.Response.ContentLength64 = $bytes.Length
    $ResponseContext.Response.OutputStream.Write($bytes, 0, $bytes.Length)
    $ResponseContext.Response.OutputStream.Close()
}

function Resolve-SafeRepoPath {
    param([string]$RelativePath)

    if ([string]::IsNullOrWhiteSpace($RelativePath)) {
        throw "Dosya yolu boş olamaz."
    }

    $normalized = $RelativePath.Replace('/', '\').TrimStart('\')
    $fullRoot = [System.IO.Path]::GetFullPath($RepoRoot)
    $fullTarget = [System.IO.Path]::GetFullPath((Join-Path $fullRoot $normalized))

    if (-not $fullTarget.StartsWith($fullRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Geçersiz dosya yolu: $RelativePath"
    }

    return $fullTarget
}

function Test-LeadApproval {
    param($Body)
    $role = [string]$Body.role
    $approvedByLead = [bool]$Body.approvedByLead
    return ($role -eq "lead" -and $approvedByLead)
}

function Invoke-GetContext {
    param($Body)

    $manifestPath = Join-Path $PSScriptRoot "repo-manifest.json"
    $files = @()
    $manifestSummary = ""

    if (Test-Path $manifestPath) {
        try {
            $manifest = Get-Content -Path $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
            if ($manifest -is [System.Array]) {
                $files = @($manifest | ForEach-Object { [string]$_.path })
                $manifestSummary = "Toplam dosya: $($files.Count)"
            }
        }
        catch { }
    }

    if ($files.Count -eq 0) {
        $files = @(
            Get-ChildItem -Path $RepoRoot -Recurse -File -Include *.xaml, *.cs, *.md, *.json, *.ps1 |
            Where-Object { $_.FullName -notmatch "\\(bin|obj|node_modules)\\" } |
            Select-Object -First 80 |
            ForEach-Object { $_.FullName.Substring($RepoRoot.Length).TrimStart('\', '/') -replace '\\', '/' }
        )
    }

    $snippet = ""
    $requestedFile = [string]$Body.file
    if (-not [string]::IsNullOrWhiteSpace($requestedFile)) {
        try {
            $target = Resolve-SafeRepoPath -RelativePath $requestedFile
            if (Test-Path $target) {
                $startLine = if ($Body.startLine) { [Math]::Max(1, [int]$Body.startLine) } else { 1 }
                $lineCount = if ($Body.lineCount) { [Math]::Min(400, [Math]::Max(1, [int]$Body.lineCount)) } else { 200 }
                $lines = Get-Content -Path $target -Encoding UTF8
                $slice = $lines[($startLine - 1)..([Math]::Min($lines.Length - 1, $startLine + $lineCount - 2))]
                $snippet = ($slice -join "`n")
            }
        }
        catch { }
    }

    return @{
        ok              = $true
        files           = $files
        manifestSummary = $manifestSummary
        snippet         = $snippet
    }
}

function Invoke-FindText {
    param([string]$Query)

    if ([string]::IsNullOrWhiteSpace($Query)) {
        return @{ ok = $false; error = "Aranacak metin (query) boş olamaz." }
    }

    $searchRoot = Join-Path $RepoRoot "src"
    if (-not (Test-Path $searchRoot)) {
        $searchRoot = $RepoRoot
    }

    $files = Get-ChildItem -Path $searchRoot -Recurse -File -Include *.xaml, *.cs, *.json, *.resx |
    Where-Object { $_.FullName -notmatch "\\(bin|obj)\\" }

    $foundMatches = [System.Collections.Generic.List[hashtable]]::new()
    foreach ($file in $files) {
        $hits = Select-String -Path $file.FullName -Pattern $Query -SimpleMatch -Encoding UTF8 -ErrorAction SilentlyContinue
        foreach ($hit in $hits) {
            $relPath = $file.FullName.Substring($RepoRoot.Length).TrimStart('\', '/') -replace '\\', '/'
            $foundMatches.Add(@{
                    file    = $relPath
                    line    = $hit.LineNumber
                    content = $hit.Line
                })
            if ($foundMatches.Count -ge 15) { break }
        }
        if ($foundMatches.Count -ge 15) { break }
    }

    return @{
        ok      = $true
        query   = $Query
        count   = $foundMatches.Count
        matches = $foundMatches.ToArray()
    }
}

function Invoke-ApplyPatch {
    param($Body)

    $targetPath = Resolve-SafeRepoPath -RelativePath ([string]$Body.file)
    if (-not (Test-Path $targetPath)) {
        return @{ ok = $false; error = "Dosya bulunamadı: $($Body.file)" }
    }

    $search = [string]$Body.search
    $replace = [string]$Body.replace
    if ([string]::IsNullOrEmpty($search)) {
        return @{ ok = $false; error = "SEARCH bloğu boş olamaz." }
    }

    $content = [System.IO.File]::ReadAllText($targetPath, [System.Text.Encoding]::UTF8)

    if ($content.Contains($search)) {
        $updated = $content.Replace($search, $replace)
        [System.IO.File]::WriteAllText($targetPath, $updated, $utf8NoBom)
        return @{ ok = $true; file = $Body.file; mode = "exact" }
    }

    $lines = $content -split "`r?`n"
    $needle = $search.Trim()
    $matchedIndices = [System.Collections.Generic.List[int]]::new()
    for ($i = 0; $i -lt $lines.Length; $i++) {
        if ($lines[$i].Trim() -eq $needle) {
            $matchedIndices.Add($i)
        }
    }

    if ($matchedIndices.Count -eq 1) {
        $idx = $matchedIndices[0]
        $indent = [regex]::Match($lines[$idx], '^\s*').Value
        $replacementLines = ($replace -split "`r?`n") | ForEach-Object {
            if ($_.TrimStart() -eq $_.Trim()) { "$indent$_" } else { $_ }
        }
        $before = if ($idx -gt 0) { $lines[0..($idx - 1)] } else { @() }
        $after = if ($idx + 1 -lt $lines.Length) { $lines[($idx + 1)..($lines.Length - 1)] } else { @() }
        $newContent = (@($before) + @($replacementLines) + @($after)) -join [Environment]::NewLine

        [System.IO.File]::WriteAllText($targetPath, $newContent, $utf8NoBom)
        return @{ ok = $true; file = $Body.file; mode = "trimmed-line" }
    }

    return @{ ok = $false; error = "SEARCH bloğu dosyada bulunamadı." }
}

function Invoke-AddButton {
    param($Body)

    $relFile = if ([string]::IsNullOrWhiteSpace([string]$Body.file)) {
        "src/WordStep.Mobile/Views/DashboardPage.xaml"
    }
    else {
        [string]$Body.file
    }

    $targetPath = Resolve-SafeRepoPath -RelativePath $relFile
    if (-not (Test-Path $targetPath)) {
        return @{ ok = $false; error = "Dosya bulunamadı: $relFile" }
    }

    $actor = if ([string]::IsNullOrWhiteSpace([string]$Body.actor)) { "Ece" } else { [string]$Body.actor }
    $buttonXml = "        <Button Text=""Bu butonu $actor ekledi"" AutomationId=""HqButton_$actor"" />"

    $content = [System.IO.File]::ReadAllText($targetPath, [System.Text.Encoding]::UTF8)
    $anchor = "</VerticalStackLayout>"
    if (-not $content.Contains($anchor)) {
        $anchor = "</ContentPage>"
    }
    if (-not $content.Contains($anchor)) {
        return @{ ok = $false; error = "Buton eklenecek kapanış etiketi bulunamadı: $relFile" }
    }

    $updated = $content.Replace($anchor, "$buttonXml`n$anchor")
    [System.IO.File]::WriteAllText($targetPath, $updated, $utf8NoBom)
    return @{ ok = $true; file = $relFile; output = "Buton eklendi: $actor" }
}

function Invoke-AppendNote {
    param($Body)

    $relFile = if ([string]::IsNullOrWhiteSpace([string]$Body.file)) { "PROGRESS.md" } else { [string]$Body.file }
    $line = [string]$Body.line
    if ([string]::IsNullOrWhiteSpace($line)) {
        return @{ ok = $false; error = "Eklenecek not boş olamaz." }
    }

    $targetPath = Resolve-SafeRepoPath -RelativePath $relFile
    if (-not (Test-Path $targetPath)) {
        return @{ ok = $false; error = "Dosya bulunamadı: $relFile" }
    }

    $stamp = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
    [System.IO.File]::AppendAllText($targetPath, "`r`n- [$stamp] $line", $utf8NoBom)
    return @{ ok = $true; file = $relFile; output = "Not eklendi: $relFile" }
}

function Invoke-CreateFile {
    param($Body)

    $relFile = [string]$Body.file
    $content = [string]$Body.content
    if ([string]::IsNullOrWhiteSpace($relFile)) {
        return @{ ok = $false; error = "Dosya yolu (file) boş olamaz." }
    }

    $normalized = $relFile.Replace('\', '/').TrimStart('/')
    $allowedPrefixes = @("docs/", "wordstep-hq/docs/", "design/")
    $isAllowed = $false
    foreach ($prefix in $allowedPrefixes) {
        if ($normalized.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)) {
            $isAllowed = $true
            break
        }
    }
    if (-not $isAllowed) {
        return @{ ok = $false; error = "create_file yalnızca docs/, wordstep-hq/docs/ veya design/ altında çalışır." }
    }

    $targetPath = Resolve-SafeRepoPath -RelativePath $relFile
    $parentDir = Split-Path -Path $targetPath -Parent
    if (-not (Test-Path $parentDir)) {
        New-Item -ItemType Directory -Path $parentDir -Force | Out-Null
    }

    [System.IO.File]::WriteAllText($targetPath, $content, $utf8NoBom)
    return @{ ok = $true; file = $normalized; output = "Dosya oluşturuldu: $normalized" }
}

function Invoke-RunTests {
    param($Body)

    $testProj = Join-Path $RepoRoot "tests\WordStep.UnitTests\WordStep.UnitTests.csproj"
    $dotnetArgs = @("test", $testProj, "--no-restore")
    $filter = [string]$Body.filter
    if (-not [string]::IsNullOrWhiteSpace($filter)) {
        $dotnetArgs += @("--filter", $filter)
    }

    $testOut = & dotnet @dotnetArgs 2>&1
    if ($LASTEXITCODE -ne 0) {
        return @{
            ok     = $false
            stage  = "test_failed"
            output = ($testOut -join "`n")
        }
    }

    return @{
        ok     = $true
        stage  = "tests_passed"
        output = ($testOut -join "`n")
    }
}

function Invoke-VerifyAndRun {
    $testProj = Join-Path $RepoRoot "tests\WordStep.UnitTests\WordStep.UnitTests.csproj"
    $testOut = & dotnet test $testProj --no-restore 2>&1
    if ($LASTEXITCODE -ne 0) {
        return @{
            ok     = $false
            stage  = "test_failed"
            output = ($testOut -join "`n")
        }
    }

    $mobileCsproj = Join-Path $RepoRoot "src\WordStep.Mobile\WordStep.Mobile.csproj"
    $buildOut = & dotnet build $mobileCsproj -f net10.0-windows10.0.19041.0 --no-restore 2>&1
    if ($LASTEXITCODE -ne 0) {
        return @{
            ok     = $false
            stage  = "build_failed"
            output = ($buildOut -join "`n")
        }
    }

    Start-Process -FilePath "dotnet" -ArgumentList @("run", "--project", $mobileCsproj, "-f", "net10.0-windows10.0.19041.0", "--no-build") -WorkingDirectory $RepoRoot | Out-Null

    return @{
        ok     = $true
        stage  = "launched"
        output = "Testler geçti ve WordStep.Mobile başlatıldı."
    }
}

while ($listener.IsListening) {
    $context = $listener.GetContext()
    try {
        if ($context.Request.HttpMethod -eq "OPTIONS") {
            Write-Json -ResponseContext $context -Payload @{ ok = $true } -StatusCode 200
            continue
        }

        $reader = [System.IO.StreamReader]::new($context.Request.InputStream, [System.Text.Encoding]::UTF8)
        $rawBody = $reader.ReadToEnd()
        $reader.Close()

        $body = if ([string]::IsNullOrWhiteSpace($rawBody)) { [PSCustomObject]@{} } else { $rawBody | ConvertFrom-Json }
        $action = [string]$body.action

        switch ($action) {
            "get_context" {
                $res = Invoke-GetContext -Body $body
                Write-Json -ResponseContext $context -Payload $res -StatusCode 200
            }
            "lead_review" {
                if (-not (Test-LeadApproval -Body $body)) {
                    Write-Json -ResponseContext $context -Payload @{ ok = $false; error = "Lead review yetkisi gerekli." } -StatusCode 403
                    continue
                }
                Write-Host "[LEAD_REVIEW] $($body.subActor) -> $($body.tier): $($body.summary)"
                Write-Json -ResponseContext $context -Payload @{ ok = $true; stage = "user_approval" } -StatusCode 200
            }
            "find_text" {
                $res = Invoke-FindText -Query ([string]$body.query)
                $code = if ($res.ok) { 200 } else { 400 }
                Write-Json -ResponseContext $context -Payload $res -StatusCode $code
            }
            "apply_patch" {
                if (-not (Test-LeadApproval -Body $body)) {
                    Write-Json -ResponseContext $context -Payload @{ ok = $false; error = "Team Leader onayı olmadan apply_patch çalıştırılamaz." } -StatusCode 403
                    continue
                }
                $res = Invoke-ApplyPatch -Body $body
                if ($res.ok -and [bool]$body.verifyBuild) {
                    $verify = Invoke-VerifyAndRun
                    $res.verify = $verify
                    if (-not $verify.ok) {
                        Write-Json -ResponseContext $context -Payload @{ ok = $false; error = $verify.output; stage = $verify.stage } -StatusCode 200
                        continue
                    }
                }
                $code = if ($res.ok) { 200 } else { 400 }
                Write-Json -ResponseContext $context -Payload $res -StatusCode $code
            }
            "add_button" {
                if (-not (Test-LeadApproval -Body $body)) {
                    Write-Json -ResponseContext $context -Payload @{ ok = $false; error = "Team Leader onayı olmadan add_button çalıştırılamaz." } -StatusCode 403
                    continue
                }
                $res = Invoke-AddButton -Body $body
                $code = if ($res.ok) { 200 } else { 400 }
                Write-Json -ResponseContext $context -Payload $res -StatusCode $code
            }
            "append_note" {
                if (-not (Test-LeadApproval -Body $body)) {
                    Write-Json -ResponseContext $context -Payload @{ ok = $false; error = "Team Leader onayı olmadan append_note çalıştırılamaz." } -StatusCode 403
                    continue
                }
                $res = Invoke-AppendNote -Body $body
                $code = if ($res.ok) { 200 } else { 400 }
                Write-Json -ResponseContext $context -Payload $res -StatusCode $code
            }
            "create_file" {
                if (-not (Test-LeadApproval -Body $body)) {
                    Write-Json -ResponseContext $context -Payload @{ ok = $false; error = "Team Leader onayı olmadan create_file çalıştırılamaz." } -StatusCode 403
                    continue
                }
                $res = Invoke-CreateFile -Body $body
                $code = if ($res.ok) { 200 } else { 400 }
                Write-Json -ResponseContext $context -Payload $res -StatusCode $code
            }
            "run_tests" {
                if (-not (Test-LeadApproval -Body $body)) {
                    Write-Json -ResponseContext $context -Payload @{ ok = $false; error = "Team Leader onayı olmadan run_tests çalıştırılamaz." } -StatusCode 403
                    continue
                }
                $res = Invoke-RunTests -Body $body
                Write-Json -ResponseContext $context -Payload $res -StatusCode 200
            }
            "verify_and_run" {
                if (-not (Test-LeadApproval -Body $body)) {
                    Write-Json -ResponseContext $context -Payload @{ ok = $false; error = "Team Leader onayı olmadan verify_and_run çalıştırılamaz." } -StatusCode 403
                    continue
                }
                $res = Invoke-VerifyAndRun
                Write-Json -ResponseContext $context -Payload $res -StatusCode 200
            }
            "sync_state" {
                if (-not (Test-LeadApproval -Body $body)) {
                    Write-Json -ResponseContext $context -Payload @{ ok = $false; error = "Team Leader onayı olmadan sync_state çalıştırılamaz." } -StatusCode 403
                    continue
                }
                $syncScript = Join-Path $PSScriptRoot "sync-island.ps1"
                if (-not (Test-Path $syncScript)) {
                    $syncScript = Join-Path $RepoRoot "scripts\sync-island.ps1"
                }
                $progressFile = Join-Path $RepoRoot "PROGRESS.md"
                $stamp = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")

                if (Test-Path $syncScript) {
                    & $syncScript | Out-Null
                }
                if (Test-Path $progressFile) {
                    [System.IO.File]::AppendAllText($progressFile, "`r`n- [$stamp] HQ sync_state çalıştırıldı.", $utf8NoBom)
                }
                Write-Json -ResponseContext $context -Payload @{ ok = $true; syncedAt = $stamp } -StatusCode 200
            }
            default {
                Write-Json -ResponseContext $context -Payload @{ ok = $false; error = "Bilinmeyen aksiyon: $action" } -StatusCode 400
            }
        }
    }
    catch {
        Write-Json -ResponseContext $context -Payload @{ ok = $false; error = $_.Exception.Message } -StatusCode 500
    }
}
