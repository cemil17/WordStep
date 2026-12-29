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
            "find_text" {
                $res = Invoke-FindText -Query ([string]$body.query)
                $code = if ($res.ok) { 200 } else { 400 }
                Write-Json -ResponseContext $context -Payload $res -StatusCode $code
            }
            "apply_patch" {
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
            "verify_and_run" {
                $res = Invoke-VerifyAndRun
                Write-Json -ResponseContext $context -Payload $res -StatusCode 200
            }
            "sync_state" {
                $syncScript = Join-Path $RepoRoot "scripts\sync-island.ps1"
                $progressFile = Join-Path $RepoRoot "PROGRESS.md"
                $stamp = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")

                if (Test-Path $syncScript) {
                    & $syncScript | Out-Null
                }
                if (Test-Path $progressFile) {
                    Add-Content -Path $progressFile -Value "- [$stamp] HQ sync_state çalıştırıldı." -Encoding UTF8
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
