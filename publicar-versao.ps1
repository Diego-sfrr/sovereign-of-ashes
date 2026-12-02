<#
.SYNOPSIS
  Gera uma nova versão do Sovereign of Ashes (Windows + Android) para os amigos em um comando só.

.EXAMPLE
  .\publicar-versao.ps1 -Version 0.4.0 -Notes "Novo chefe e ajustes de equilibrio"
  .\publicar-versao.ps1 -Version 0.4.0 -DownloadUrl "https://www.mediafire.com/file/xxxx/SovereignOfAshes-Windows.zip/file"
  .\publicar-versao.ps1 -Version 0.4.0 -ZipUrl "https://.../SovereignOfAshes-Windows.zip" -ApkUrl "https://.../SovereignOfAshes.apk"

.DESCRIPTION
  1. grava o número da versão no projeto;
  2. roda os testes (para se algum falhar);
  3. gera o build do Windows, copia para a área de trabalho e cria o SovereignOfAshes-Windows.zip;
  4. gera o APK do Android (some com -SkipApk) com o versionCode maior que o anterior, assinado com a mesma chave,
     para instalar POR CIMA do jogo que o amigo já tem (sem desinstalar, sem perder o progresso);
  5. calcula o SHA-256 e o tamanho do zip e do APK;
  6. escreve o version.json (o jogo lê esse arquivo, avisa "nova versão disponível" e, se houver links diretos + SHA-256,
     baixa e instala a atualização sozinho);
  7. se existir tools\release-repo.txt (uma linha "dono/repositorio" de um repositório PÚBLICO do GitHub), cria a release
     v<versão> com o zip, o APK e o version.json, e os links diretos saem sozinhos;
  8. se houver um gist configurado (tools\gist-id.txt), atualiza o version.json publicado.

  Sem links diretos (ZipUrl/ApkUrl ou repositório de releases) o jogo só mostra o botão de baixar pela página.
  O endereço fixo do version.json (para a constante SupportInfo.UpdateManifestUrl) com o repositório de releases é:
  https://github.com/<dono>/<repositorio>/releases/latest/download/version.json
#>
param(
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$DownloadUrl = "",
    [string]$ZipUrl = "",
    [string]$ApkUrl = "",
    [string]$Notes = "",
    [switch]$SkipTests,
    [switch]$SkipApk
)

$ErrorActionPreference = "Stop"
$project = $PSScriptRoot
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.8f1-x86_64\Editor\Unity.exe"
$desktop = [Environment]::GetFolderPath("Desktop")
$oneDriveDesktop = Join-Path $env:USERPROFILE "OneDrive\Desktop"
if (Test-Path $oneDriveDesktop) { $desktop = $oneDriveDesktop }
$logs = Join-Path $project "Logs"
New-Item -ItemType Directory -Force $logs | Out-Null

if ($Version -notmatch '^\d+(\.\d+){0,3}$') { throw "Versão inválida: use números separados por ponto, ex.: 0.4.0" }

# 1) versão no projeto
$settingsFile = Join-Path $project "ProjectSettings\ProjectSettings.asset"
$text = [IO.File]::ReadAllText($settingsFile)
$text = [regex]::Replace($text, '(?m)^(\s*bundleVersion:\s*).*$', "`${1}$Version")
[IO.File]::WriteAllText($settingsFile, $text)
Write-Host "Versão do projeto: $Version"

# O Unity Hub precisa estar aberto para o modo batch funcionar.
Start-Process "unityhub://"
Start-Sleep -Seconds 5

# 2) testes
if (-not $SkipTests) {
    $results = Join-Path $logs "testes.xml"
    & $unity -batchmode -nographics -projectPath $project -runTests -testPlatform EditMode -testResults $results -logFile (Join-Path $logs "testes.log") | Out-Null
    $run = Select-String -Path $results -Pattern '<test-run ' | Select-Object -First 1
    if ($run.Line -notmatch 'result="Passed"') { throw "Testes falharam. Veja Logs\testes.xml. Nada foi publicado." }
    Write-Host "Testes: OK"
}

# 3) Windows: build, cópia e zip
& $unity -batchmode -nographics -projectPath $project -executeMethod SovereignOfAshes.EditorTools.SovereignSetup.BuildWindows -quit -logFile (Join-Path $logs "build.log") | Out-Null
if (-not (Select-String -Path (Join-Path $logs "build.log") -Pattern 'Build Finished, Result: Success' -Quiet)) { throw "O build falhou. Veja Logs\build.log." }
Write-Host "Build do Windows: OK"

$source = Join-Path $project "Builds\Windows"
$target = Join-Path $desktop "SovereignOfAshes"
robocopy $source $target /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
$zip = Join-Path $desktop "SovereignOfAshes-Windows.zip"
if (Test-Path $zip) { Remove-Item $zip }
Compress-Archive -Path $target -DestinationPath $zip -CompressionLevel Optimal
Write-Host ("Zip: {0} ({1:N1} MB)" -f $zip, ((Get-Item $zip).Length / 1MB))

# 4) Android
$apk = Join-Path $desktop "SovereignOfAshes.apk"
$haveApk = $false
if (-not $SkipApk) {
    & $unity -batchmode -nographics -projectPath $project -executeMethod SovereignOfAshes.EditorTools.SovereignSetup.BuildAndroid -quit -logFile (Join-Path $logs "apk.log") | Out-Null
    if (-not (Select-String -Path (Join-Path $logs "apk.log") -Pattern 'APK gerado' -Quiet)) { throw "O build do APK falhou. Veja Logs\apk.log. (Use -SkipApk para publicar só o Windows.)" }
    Copy-Item (Join-Path $project "Builds\Android\SovereignOfAshes.apk") $apk -Force
    $haveApk = $true
    Write-Host (Select-String -Path (Join-Path $logs "apk.log") -Pattern 'APK versão' | Select-Object -First 1).Line
    Write-Host ("APK: {0} ({1:N1} MB)" -f $apk, ((Get-Item $apk).Length / 1MB))
}

# 5) impressões digitais
$zipHash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
$zipSize = (Get-Item $zip).Length
if ($haveApk) {
    $apkHash = (Get-FileHash $apk -Algorithm SHA256).Hash.ToLowerInvariant()
    $apkSize = (Get-Item $apk).Length
}

# 6) links diretos: informados à mão ou calculados pelo repositório público de releases (opt-in)
$toolsDir = Join-Path $project "tools"
New-Item -ItemType Directory -Force $toolsDir | Out-Null
$manifestFile = Join-Path $toolsDir "version.json"
$repoFile = Join-Path $toolsDir "release-repo.txt"
$repo = ""
if (Test-Path $repoFile) { $repo = (Get-Content $repoFile -Raw).Trim() }
if ($repo -and $repo -notmatch '^[\w.-]+/[\w.-]+$') { throw "tools\release-repo.txt deve ter uma linha 'dono/repositorio'." }
if ($repo) {
    $base = "https://github.com/$repo/releases/download/v$Version"
    if (-not $ZipUrl) { $ZipUrl = "$base/SovereignOfAshes-Windows.zip" }
    if (-not $ApkUrl -and $haveApk) { $ApkUrl = "$base/SovereignOfAshes.apk" }
    if (-not $DownloadUrl) { $DownloadUrl = "https://github.com/$repo/releases/tag/v$Version" }
}
if (-not $DownloadUrl -and (Test-Path $manifestFile)) { $DownloadUrl = (Get-Content $manifestFile -Raw | ConvertFrom-Json).url }
if (-not $DownloadUrl) { $DownloadUrl = "https://www.mediafire.com/" }

# 7) version.json (montado à mão: o ConvertTo-Json do Windows PowerShell 5.1 troca & e ' por \uXXXX)
function ConvertTo-JsonString([string]$value) {
    '"' + ($value -replace '\\', '\\' -replace '"', '\"' -replace "`r?`n", ' ') + '"'
}
$lines = @("  `"version`": $(ConvertTo-JsonString $Version)", "  `"url`": $(ConvertTo-JsonString $DownloadUrl)", "  `"notes`": $(ConvertTo-JsonString $Notes)")
if ($ZipUrl) {
    $lines += "  `"zipUrl`": $(ConvertTo-JsonString $ZipUrl)"
    $lines += "  `"zipSha256`": `"$zipHash`""
    $lines += "  `"zipSize`": $zipSize"
}
if ($ApkUrl -and $haveApk) {
    $lines += "  `"apkUrl`": $(ConvertTo-JsonString $ApkUrl)"
    $lines += "  `"apkSha256`": `"$apkHash`""
    $lines += "  `"apkSize`": $apkSize"
}
$manifest = "{`n" + ($lines -join ",`n") + "`n}`n"
[IO.File]::WriteAllText($manifestFile, $manifest, (New-Object Text.UTF8Encoding($false)))
Write-Host "version.json gravado em tools\version.json:"
Write-Host $manifest
if (-not $ZipUrl -and -not $ApkUrl) { Write-Host "Aviso: sem links diretos (-ZipUrl/-ApkUrl ou tools\release-repo.txt): o jogo só vai mostrar o botão de baixar pela página." }

# 8) release pública no GitHub (só se tools\release-repo.txt existir)
if ($repo) {
    $assets = @($zip, $manifestFile)
    if ($haveApk) { $assets += $apk }
    gh release create "v$Version" @assets --repo $repo --title "Sovereign of Ashes $Version" --notes "$Notes"
    Write-Host "Release v$Version criada em https://github.com/$repo/releases/tag/v$Version"
    Write-Host "Endereço fixo do version.json: https://github.com/$repo/releases/latest/download/version.json"
}

# 9) gist (opcional, legado)
$gistFile = Join-Path $toolsDir "gist-id.txt"
if (Test-Path $gistFile) {
    $gistId = (Get-Content $gistFile -Raw).Trim()
    gh gist edit $gistId -f version.json $manifestFile
    Write-Host "version.json publicado no gist."
}
elseif (-not $repo) {
    Write-Host "Sem repositório de releases nem gist configurados: publique tools\version.json no endereço que o jogo consulta."
}

Write-Host ""
Write-Host "Pronto! Zip e APK estão na área de trabalho. Avise o pessoal no Discord."
