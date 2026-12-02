<#
.SYNOPSIS
  Atualiza o jogo no celular Android conectado por cima da versão instalada: sem desinstalar e sem perder o progresso.

.EXAMPLE
  .\atualizar-celular.ps1                  # instala o APK que já está em Builds\Android
  .\atualizar-celular.ps1 -Build           # gera um APK novo antes (Unity Hub aberto) e instala
  .\atualizar-celular.ps1 -Device R9QYA04NALP -Apk C:\pasta\outro.apk

.DESCRIPTION
  1. acha o celular (depuração USB ligada e autorizada);
  2. mostra a versão instalada (versionName/versionCode e a data da primeira instalação);
  3. roda "adb install -r": o Android troca o app por cima, mantendo os dados, desde que a assinatura seja a mesma
     (o Unity assina com a chave de depuração desta máquina, em %USERPROFILE%\.android\debug.keystore) e o versionCode
     não diminua (cada APK gerado pelo projeto sobe o número sozinho);
  4. confere que a primeira instalação continua a mesma (prova de que nada foi desinstalado) e abre o jogo, se o
     celular estiver desbloqueado. O script nunca mexe na tela de bloqueio.

  Se a assinatura for diferente o Android recusa (INSTALL_FAILED_UPDATE_INCOMPATIBLE). O script NÃO desinstala sozinho,
  porque isso apagaria o progresso do jogador.
#>
param(
    [switch]$Build,
    [string]$Apk = "",
    [string]$Device = "",
    [switch]$NoLaunch,
    [switch]$AllowDowngrade
)

$ErrorActionPreference = "Stop"
$project = $PSScriptRoot
$package = "com.diego.sovereignofashes"
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.8f1-x86_64\Editor\Unity.exe"
$adb = "C:\Program Files\Unity\Hub\Editor\6000.6.8f1-x86_64\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
if (-not (Test-Path $adb)) {
    $found = Get-Command adb -ErrorAction SilentlyContinue
    if (-not $found) { throw "adb não encontrado. Instale o módulo Android do Unity ou o platform-tools." }
    $adb = $found.Source
}
if (-not $Apk) { $Apk = Join-Path $project "Builds\Android\SovereignOfAshes.apk" }

# Roda o adb capturando saída e erros juntos (o adb escreve mensagens de falha no stderr). Não usa "Start-Process -Wait":
# ele esperaria também o servidor do adb (que fica rodando em segundo plano) e o script nunca terminaria.
function Invoke-Adb {
    param([string[]]$Arguments, [int]$TimeoutSeconds = 240)
    $quoted = $Arguments | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } }
    $out = [IO.Path]::GetTempFileName()
    $err = [IO.Path]::GetTempFileName()
    try {
        $proc = Start-Process -FilePath $adb -ArgumentList ($quoted -join ' ') -NoNewWindow -PassThru -RedirectStandardOutput $out -RedirectStandardError $err
        $null = $proc.Handle
        if (-not $proc.WaitForExit($TimeoutSeconds * 1000)) {
            try { $proc.Kill() } catch { }
            throw "O adb não respondeu em $TimeoutSeconds s ($($Arguments -join ' '))."
        }
        $text = ((Get-Content $out -Raw) + "`n" + (Get-Content $err -Raw)).Trim()
        return [pscustomobject]@{ ExitCode = $proc.ExitCode; Text = $text }
    }
    finally { Remove-Item $out, $err -ErrorAction SilentlyContinue }
}

# Liga o servidor do adb sem esperar por ele (ele continua rodando em segundo plano).
Start-Process -FilePath $adb -ArgumentList "start-server" -WindowStyle Hidden
Start-Sleep -Seconds 3

# 1) celular
$list = Invoke-Adb @("devices")
$devices = @($list.Text -split "`n" | Where-Object { $_ -match "^\S+\s+(device|unauthorized|offline)\s*$" } | ForEach-Object { ($_ -split "\s+")[0] + "|" + ($_ -split "\s+")[1] })
if ($devices.Count -eq 0) { throw "Nenhum celular encontrado. Conecte o cabo, ligue a depuração USB e aceite o pedido de autorização na tela." }
if ($Device) { $devices = @($devices | Where-Object { $_ -like "$Device|*" }) }
if ($devices.Count -eq 0) { throw "O celular '$Device' não está conectado." }
if ($devices.Count -gt 1) { throw ("Mais de um celular conectado ({0}). Use -Device <serial>." -f (($devices | ForEach-Object { ($_ -split '\|')[0] }) -join ", ")) }
$serial, $state = $devices[0] -split '\|'
if ($state -ne "device") { throw "O celular $serial está '$state'. Desbloqueie-o e aceite a autorização de depuração USB." }
Write-Host "Celular: $serial"

function Get-AppInfo {
    $r = Invoke-Adb @("-s", $serial, "shell", "dumpsys", "package", $package)
    $get = { param($p) $m = [regex]::Match($r.Text, $p); if ($m.Success) { $m.Groups[1].Value.Trim() } else { $null } }
    return [pscustomobject]@{
        Installed = $r.Text -match "versionName="
        VersionName = & $get 'versionName=(\S+)'
        VersionCode = & $get 'versionCode=(\d+)'
        FirstInstall = & $get 'firstInstallTime=([^\r\n]+)'
        LastUpdate = & $get 'lastUpdateTime=([^\r\n]+)'
    }
}

# 2) build opcional
if ($Build) {
    Write-Host "Gerando o APK (pode levar alguns minutos)..."
    Start-Process "unityhub://"
    Start-Sleep -Seconds 4
    $log = Join-Path $project "Logs\apk.log"
    New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null
    & $unity -batchmode -nographics -projectPath $project -executeMethod SovereignOfAshes.EditorTools.SovereignSetup.BuildAndroid -quit -logFile $log | Out-Null
    if (-not (Select-String -Path $log -Pattern "APK gerado" -Quiet)) { throw "O build do APK falhou. Veja Logs\apk.log." }
    Write-Host (Select-String -Path $log -Pattern "APK versão" | Select-Object -First 1).Line
}
if (-not (Test-Path $Apk)) { throw "APK não encontrado: $Apk (use -Build para gerar)." }
Write-Host ("APK: {0} ({1:N1} MB)" -f $Apk, ((Get-Item $Apk).Length / 1MB))

# 3) antes
$before = Get-AppInfo
if ($before.Installed) { Write-Host ("Instalado agora: versão {0}, versionCode {1}, primeira instalação {2}" -f $before.VersionName, $before.VersionCode, $before.FirstInstall) }
else { Write-Host "O jogo ainda não está instalado neste celular (será uma instalação nova)." }

# 4) instala por cima
$installArgs = @("-s", $serial, "install", "-r")
if ($AllowDowngrade) { $installArgs += "-d" }
$installArgs += $Apk
$result = Invoke-Adb $installArgs
if ($result.Text -notmatch "Success") {
    Write-Host $result.Text
    if ($result.Text -match "UPDATE_INCOMPATIBLE") {
        throw "O app instalado foi assinado com OUTRA chave, então o Android não deixa trocar por cima. Só desinstalando (o que apaga o progresso do jogo). Nada foi alterado."
    }
    if ($result.Text -match "VERSION_DOWNGRADE") { throw "O APK é mais antigo que o instalado. Gere um APK novo (-Build) ou use -AllowDowngrade (pode apagar os dados)." }
    if ($result.Text -match "INSUFFICIENT_STORAGE") { throw "Sem espaço no celular." }
    throw "A instalação falhou."
}

# 5) depois
$after = Get-AppInfo
Write-Host ("Agora: versão {0}, versionCode {1}, última atualização {2}" -f $after.VersionName, $after.VersionCode, $after.LastUpdate)
if ($before.Installed) {
    if ($before.FirstInstall -eq $after.FirstInstall) { Write-Host "OK: atualizado POR CIMA (mesma primeira instalação, nada foi desinstalado; o progresso fica guardado)." }
    else { Write-Warning "A data da primeira instalação mudou: o app foi reinstalado, não atualizado por cima." }
}

# 6) abre o jogo (só se o celular estiver aceso e desbloqueado)
if (-not $NoLaunch) {
    $power = (Invoke-Adb @("-s", $serial, "shell", "dumpsys", "power")).Text
    $window = (Invoke-Adb @("-s", $serial, "shell", "dumpsys", "window")).Text
    $awake = $power -match "mWakefulness=Awake"
    $locked = $window -match "isKeyguardShowing=true"
    if ($awake -and -not $locked) {
        Invoke-Adb @("-s", $serial, "shell", "monkey", "-p", $package, "-c", "android.intent.category.LAUNCHER", "1") | Out-Null
        Write-Host "Jogo aberto no celular."
    }
    else { Write-Host "O celular está apagado ou bloqueado: desbloqueie e abra o jogo (o script não mexe na tela de bloqueio)." }
}
