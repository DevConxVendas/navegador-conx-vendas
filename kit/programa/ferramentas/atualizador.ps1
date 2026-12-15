# =====================================================================
#  NAVEGADOR CONX VENDAS - atualizador automático
#  Roda como SYSTEM (tarefa agendada): ao ligar o computador, a cada 3 horas
#  e quando o gestor clica em "Atualizar agora" (parâmetro -Agora).
#
#  1. Lê o canal deste computador (estável ou teste) em C:\PortalConx\dados\canal.txt
#  2. Busca o versao.json do canal no GitHub da Conx Vendas
#  3. Se houver versão mais nova e o aplicativo estiver fechado:
#     baixa, confere a impressão digital (SHA-256), guarda a versão atual,
#     instala em silêncio e, se algo falhar, volta para a versão anterior.
#  Tudo fica registrado em C:\PortalConx\dados\atualizacao.log
# =====================================================================
param([switch]$Agora)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$Raiz     = 'C:\PortalConx'
$Dados    = Join-Path $Raiz 'dados'
$Exe      = Join-Path $Raiz 'PortalConxVendas.exe'
$Trabalho = Join-Path $env:ProgramData 'NavegadorConxVendas'
$Backup   = Join-Path $Trabalho 'anterior'
$LogArq   = Join-Path $Dados 'atualizacao.log'
$StatusArq= Join-Path $Dados 'atualizacao-status.json'
$PadraoBase = 'https://raw.githubusercontent.com/DevConxVendas/navegador-conx-vendas/main/atualizacoes/'

function Log($t) {
    try {
        New-Item -ItemType Directory -Path $Dados -Force | Out-Null
        Add-Content -Path $LogArq -Value ("{0:yyyy-MM-dd HH:mm:ss}  {1}" -f (Get-Date), $t) -Encoding UTF8
        # mantém o registro pequeno
        $linhas = Get-Content $LogArq -Encoding UTF8
        if ($linhas.Count -gt 500) { $linhas | Select-Object -Last 300 | Set-Content $LogArq -Encoding UTF8 }
    } catch {}
}

$script:status = [ordered]@{ ultimaVerificacao = (Get-Date -Format 's'); resultado = ''; mensagem = '';
                             versaoInstalada = ''; versaoDisponivel = ''; canal = '' }
function Status($resultado, $mensagem) {
    $script:status.resultado = $resultado
    $script:status.mensagem = $mensagem
    try {
        $json = $script:status | ConvertTo-Json
        [IO.File]::WriteAllText($StatusArq, $json, (New-Object Text.UTF8Encoding($false)))
    } catch {}
    Log "$resultado - $mensagem"
}

function VersaoDe($texto) {
    # sempre 4 partes: "1.1.1" e "1.1.1.0" são a mesma versão
    try {
        $p = @((($texto -replace '[^0-9.]', '').Trim('.')).Split('.') | Where-Object { $_ -ne '' } | ForEach-Object { [int]$_ })
        while ($p.Count -lt 4) { $p += 0 }
        return New-Object Version($p[0], $p[1], $p[2], $p[3])
    } catch { return New-Object Version(0, 0, 0, 0) }
}

function LerVersaoJson($base, $canal) {
    $url = $base + $canal + '/versao.json?t=' + [DateTime]::UtcNow.Ticks
    try {
        $r = Invoke-WebRequest -UseBasicParsing -Uri $url -TimeoutSec 60
        $txt = [Text.Encoding]::UTF8.GetString($r.RawContentStream.ToArray())
        $j = $txt | ConvertFrom-Json
        if (-not $j.versao -or -not $j.pacote -or -not $j.sha256) { throw "versao.json incompleto" }
        return $j
    } catch {
        Log "Não consegui ler $canal/versao.json: $($_.Exception.Message)"
        return $null
    }
}


# senha geral da Área do gestor publicada no GitHub (seguranca/gestor-override.json)
function AplicarSenhaGeral($base) {
    try {
        $repo = if ($base -match 'atualizacoes/$') { $base -replace 'atualizacoes/$', '' } else { $PadraoBase -replace 'atualizacoes/$', '' }
        $url = $repo + 'seguranca/gestor-override.json?t=' + [DateTime]::UtcNow.Ticks
        try { $r = Invoke-WebRequest -UseBasicParsing -Uri $url -TimeoutSec 30 }
        catch { return }   # sem arquivo publicado (ou sem internet): nada a fazer
        $o = [Text.Encoding]::UTF8.GetString($r.RawContentStream.ToArray()) | ConvertFrom-Json
        $versao = [long]$o.versao
        $sal = [Convert]::FromBase64String([string]$o.sal)
        $hash = [Convert]::FromBase64String([string]$o.hash)
        $iter = [int]$o.iteracoes
        if ($versao -le 0 -or $sal.Length -lt 16 -or $hash.Length -ne 32 -or $iter -lt 100000 -or $iter -gt 3000000) {
            Log "Senha geral ignorada: arquivo inválido."; return
        }
        $arq = Join-Path $Raiz 'gestor.json'
        $atual = 0L
        try { $g = Get-Content $arq -Raw -Encoding UTF8 | ConvertFrom-Json; if ($g.override) { $atual = [long]$g.override } } catch {}
        if ($versao -le $atual) { return }
        $novo = [ordered]@{ usuario = 'conxvendas'; sal = [string]$o.sal; hash = [string]$o.hash; iteracoes = $iter; override = $versao } | ConvertTo-Json
        $tmp = $arq + '.novo'
        [IO.File]::WriteAllText($tmp, $novo, (New-Object Text.UTF8Encoding($false)))
        Move-Item $tmp $arq -Force
        Log "Senha geral da Área do gestor aplicada (versão $versao)."
    } catch { Log "Não consegui aplicar a senha geral: $($_.Exception.Message)" }
}

# --- uma execução por vez ---------------------------------------------
$trava = New-Object Threading.Mutex($false, 'Global\NavegadorConxVendasAtualizador')
if (-not $trava.WaitOne(0)) { exit 0 }

try {
    # pedido do gestor: o aplicativo fecha sozinho em seguida; espera ele fechar
    if ($Agora) {
        $ate = (Get-Date).AddSeconds(60)
        while ((Get-Process -Name 'PortalConxVendas' -ErrorAction SilentlyContinue) -and (Get-Date) -lt $ate) { Start-Sleep -Seconds 2 }
    }
    if (-not (Test-Path $Exe)) { Status 'erro' 'Navegador Conx Vendas não está instalado.'; exit 1 }

    # configuração gravada pelo instalador
    $cfg = $null
    try { $cfg = Get-Content (Join-Path $Raiz 'atualizacao.json') -Raw -Encoding UTF8 | ConvertFrom-Json } catch {}
    $base = if ($cfg -and $cfg.base) { [string]$cfg.base } else { $PadraoBase }
    if (-not $base.EndsWith('/')) { $base += '/' }
    AplicarSenhaGeral $base

    $canal = 'estavel'
    try { $c = (Get-Content (Join-Path $Dados 'canal.txt') -Raw -Encoding UTF8).Trim().ToLower(); if ($c -eq 'teste') { $canal = 'teste' } } catch {}
    $script:status.canal = $canal

    $instalada = VersaoDe ((Get-Item $Exe).VersionInfo.FileVersion)
    $script:status.versaoInstalada = $instalada.ToString()

    # canal teste também olha o estável e fica com a versão mais nova
    $alvo = LerVersaoJson $base $canal
    if ($canal -eq 'teste') {
        $est = LerVersaoJson $base 'estavel'
        if ($est -and (-not $alvo -or (VersaoDe $est.versao) -gt (VersaoDe $alvo.versao))) { $alvo = $est }
    }
    if (-not $alvo) { Status 'sem-conexao' 'Não foi possível consultar o GitHub agora. Tento de novo mais tarde.'; exit 0 }

    $nova = VersaoDe $alvo.versao
    $script:status.versaoDisponivel = $nova.ToString()
    if ($nova -le $instalada) { Status 'em-dia' "Versão $instalada já é a mais recente do canal $canal."; exit 0 }

    # só atualiza com o aplicativo fechado
    $espera = if ($Agora) { 180 } else { 0 }
    $limite = (Get-Date).AddSeconds($espera)
    while (Get-Process -Name 'PortalConxVendas' -ErrorAction SilentlyContinue) {
        if ((Get-Date) -ge $limite) { Status 'aguardando' "Versão $nova disponível. Será instalada quando o Navegador Conx Vendas estiver fechado."; exit 0 }
        Start-Sleep -Seconds 3
    }

    Log "Atualizando de $instalada para $nova (canal $canal)."

    # baixa e confere
    New-Item -ItemType Directory -Path $Trabalho -Force | Out-Null
    $zip = Join-Path $Trabalho 'pacote.zip'
    $novo = Join-Path $Trabalho 'novo'
    Remove-Item $zip -Force -ErrorAction SilentlyContinue
    Remove-Item $novo -Recurse -Force -ErrorAction SilentlyContinue
    Invoke-WebRequest -UseBasicParsing -Uri ($base + [string]$alvo.pacote) -OutFile $zip -TimeoutSec 900
    $hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
    if ($hash -ne ([string]$alvo.sha256).ToLower()) {
        Remove-Item $zip -Force -ErrorAction SilentlyContinue
        Status 'erro' "O pacote $nova chegou diferente do publicado (impressão digital não confere). Nada foi alterado."
        exit 1
    }
    Expand-Archive -Path $zip -DestinationPath $novo -Force
    $instalador = Get-ChildItem $novo -Recurse -Filter 'instalar.ps1' | Select-Object -First 1
    if (-not $instalador) { Status 'erro' "Pacote $nova sem instalar.ps1. Nada foi alterado."; exit 1 }
    $kit = $instalador.Directory.FullName

    # reaproveita os componentes do WebView2 já instalados (não precisa baixar do NuGet)
    $comp = Join-Path $kit 'componentes'
    New-Item -ItemType Directory -Path $comp -Force | Out-Null
    foreach ($f in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','WebView2Loader.dll') {
        if (Test-Path (Join-Path $Raiz $f)) { Copy-Item (Join-Path $Raiz $f) $comp -Force }
    }

    # guarda a versão atual (menos os dados dos corretores)
    & robocopy.exe $Raiz $Backup /MIR /XD $Dados /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { Status 'erro' "Não consegui guardar a versão atual (robocopy $LASTEXITCODE). Nada foi alterado."; exit 1 }

    # instala em silêncio
    $saida = & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $instalador.FullName -Atualizacao 2>&1 | Out-String
    $codigo = $LASTEXITCODE
    Log ("Instalador terminou com código $codigo")
    $depois = if (Test-Path $Exe) { VersaoDe ((Get-Item $Exe).VersionInfo.FileVersion) } else { [Version]'0.0' }

    if ($codigo -ne 0 -or $depois -ne $nova) {
        Log ("Saída do instalador:`r`n" + $saida)
        & robocopy.exe $Backup $Raiz /MIR /XD $Dados /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
        $script:status.versaoInstalada = $instalada.ToString()
        Status 'erro' "A versão $nova não instalou direito. Voltei para a $instalada. Veja atualizacao.log."
        exit 1
    }

    $script:status.versaoInstalada = $nova.ToString()
    Status 'atualizado' "Atualizado de $instalada para $nova."

} catch {
    Status 'erro' ("Falha na atualização: " + $_.Exception.Message)
    exit 1
} finally {
    try { Remove-Item (Join-Path $Trabalho 'novo') -Recurse -Force -ErrorAction SilentlyContinue } catch {}
    try { Remove-Item (Join-Path $Trabalho 'pacote.zip') -Force -ErrorAction SilentlyContinue } catch {}
    try { $trava.ReleaseMutex() } catch {}
    # pedido do gestor: o aplicativo foi fechado para atualizar; abre de novo para quem está usando
    if ($Agora -and -not (Get-Process -Name 'PortalConxVendas' -ErrorAction SilentlyContinue)) {
        & schtasks.exe /Run /TN 'Portal Conx Vendas - abrir ao entrar' 2>$null | Out-Null
    }
}
exit 0
