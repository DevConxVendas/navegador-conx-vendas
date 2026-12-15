# =====================================================================
#  NAVEGADOR CONX VENDAS  -  instalador
#  Instalação no Windows 11 Home  -  rodar como ADMINISTRADOR
#
#  Modo normal: 1-INSTALAR.bat (faz as perguntas).
#  Modo atualização: -Atualizacao (usado pelo atualizador automático, sem
#  perguntas, repete as escolhas da primeira instalação).
#
#  Serve para computador novo e para quem já tem a versão 1 ou 2.
#  Não apaga a lista de corretores nem os arquivos deles.
#
#  Passos:
#   1. Copia os arquivos do Portal para C:\PortalConx
#   2. (Opcional) Cria o usuário corporativo "Corretor" - pergunta S/N no início
#   3. Confere o Microsoft Edge WebView2 (motor que exibe os sites)
#   4. Baixa da Microsoft (NuGet) os componentes do WebView2
#   5. Monta o aplicativo PortalConxVendas.exe neste computador
#   6. Remove sobras da versão 2 (atalhos do Edge, endereço conxportal:)
#   7. Abre o Navegador Conx Vendas sozinho quando o Corretor entra no Windows
#   8. Atalho "Navegador Conx Vendas" no menu Iniciar
#   9. (Opcional) Entrar direto na conta Corretor ao ligar
#  10. Atualização automática pelo GitHub (canal estável ou teste)
#  O que acontece fica registrado em C:\PortalConx\instalacao.log
# =====================================================================
param([switch]$Atualizacao)

$ErrorActionPreference = 'Stop'
$Destino   = 'C:\PortalConx'
$Origem    = Join-Path $PSScriptRoot 'programa'
$Cache     = Join-Path $PSScriptRoot 'componentes'
$Exe       = Join-Path $Destino 'PortalConxVendas.exe'
$Usuario   = 'Corretor'
$SID_ADM   = '*S-1-5-32-544'
$SID_SYS   = '*S-1-5-18'
$SID_USR   = '*S-1-5-32-545'
$Log       = Join-Path $env:TEMP 'portalconx-instalacao.log'
$BaseAtualizacoes = 'https://raw.githubusercontent.com/DevConxVendas/navegador-conx-vendas/main/atualizacoes/'
$ArqDecisoes = Join-Path $Destino 'atualizacao.json'

# versão deste kit (lida do próprio código do aplicativo)
$VersaoKit = '?'
try {
    $m = [regex]::Match((Get-Content (Join-Path $PSScriptRoot 'programa\fonte\PortalConx.cs') -Raw -Encoding UTF8), 'AssemblyFileVersion\("(\d+\.\d+\.\d+(?:\.[1-9]\d*)?)')
    if ($m.Success) { $VersaoKit = $m.Groups[1].Value }
} catch {}

# no modo atualização não há ninguém para responder: usa o padrão
function Perguntar($texto, $padrao) {
    if ($Atualizacao) { return $padrao }
    return (Read-Host $texto)
}

function Titulo($t){ Write-Host ""; Write-Host "== $t ==" -ForegroundColor DarkYellow; Add-Content $Log "== $t" }
function Info($t){ Write-Host $t; Add-Content $Log $t }

trap {
    Write-Host ""
    Write-Host "ERRO: $_" -ForegroundColor Red
    Add-Content $Log "ERRO: $_"
    try { Copy-Item $Log (Join-Path $Destino 'instalacao.log') -Force } catch {}
    if (-not $Atualizacao) { Read-Host "A instalação parou. Tire uma foto desta tela e pressione Enter para sair" }
    exit 1
}

Set-Content $Log ("Instalação da versão $VersaoKit iniciada em " + (Get-Date) + $(if ($Atualizacao) { ' (atualização automática)' } else { '' })) -Encoding UTF8
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$ProgressPreference = 'SilentlyContinue'

$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) {
    Write-Host "Este instalador precisa ser aberto como administrador." -ForegroundColor Red
    Perguntar "Pressione Enter para sair" '' | Out-Null; exit 1
}
if (-not (Test-Path (Join-Path $Origem 'fonte\PortalConx.cs'))) {
    throw "Não encontrei a pasta 'programa' ao lado do instalador. Extraia o ZIP inteiro antes de instalar."
}

# --- Tipo de instalação -------------------------------------------------
$ContaUso = $null
$AbrirAoLigar = $false
$Canal = $null
if ($Atualizacao) {
    # repete as escolhas da primeira instalação
    $dec = $null
    try { $dec = Get-Content $ArqDecisoes -Raw -Encoding UTF8 | ConvertFrom-Json } catch {}
    if ($dec) {
        $Corporativo  = [bool]$dec.corporativo
        $ContaUso     = [string]$dec.contaUso
        $AbrirAoLigar = [bool]$dec.abrirAoLigar
    } else {
        $Corporativo = [bool](Get-LocalUser -Name $Usuario -ErrorAction SilentlyContinue)
    }
    Add-Content $Log ("Atualização silenciosa | corporativo: $Corporativo | conta: $ContaUso")
} else {
    Write-Host ""
    Write-Host "NAVEGADOR CONX VENDAS - versão $VersaoKit - instalação" -ForegroundColor DarkYellow
    Write-Host ""
    Write-Host "Usuário corporativo = cria a conta 'Corretor' no Windows (para computadores"
    Write-Host "compartilhados do escritório). Responda N para instalar só na conta que você"
    Write-Host "já usa (computador pessoal ou sem conta nova)."
    $Corporativo = (Read-Host "Criar usuário corporativo? (S/N)") -match '^[sS]'

    # conta que vai usar o Navegador quando não houver usuário corporativo:
    # a pessoa logada na tela (mesmo que o instalador tenha pedido senha de outro administrador)
    if (-not $Corporativo) {
        try { $ContaUso = (Get-CimInstance Win32_ComputerSystem).UserName } catch {}
        if (-not $ContaUso) { $ContaUso = "$env:USERDOMAIN\$env:USERNAME" }
        $AbrirAoLigar = (Read-Host "Abrir o Navegador Conx Vendas sozinho quando $ContaUso entrar no Windows? (S/N)") -match '^[sS]'
    }

    Write-Host ""
    Write-Host "Atualizações automáticas: E = estável (recomendado para o escritório)"
    Write-Host "                          T = teste (recebe as versões novas primeiro)"
    # o kit .dev sugere Teste; o .stable sugere Estável (Enter aceita a sugestão)
    $sugestao = 'E'
    try { if ((Get-Content (Join-Path $PSScriptRoot 'canal-do-kit.txt') -Raw).Trim() -eq 'dev') { $sugestao = 'T' } } catch {}
    $resp = Read-Host "Canal de atualização? (E/T) [Enter = $sugestao]"
    if ([string]::IsNullOrWhiteSpace($resp)) { $resp = $sugestao }
    $Canal = if ($resp -match '^[tT]') { 'teste' } else { 'estavel' }
    Add-Content $Log ("Usuário corporativo: $Corporativo | conta: $ContaUso | canal: $Canal")
}

# --- 1. Arquivos -------------------------------------------------------
Titulo "1/10  Copiando o Navegador Conx Vendas para $Destino"
Get-Process -Name 'PortalConxVendas' -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1
New-Item -ItemType Directory -Path $Destino -Force | Out-Null
# sobras da versão 2 (o Portal agora fica em C:\PortalConx\app)
foreach ($velho in 'index.html','entrar.html','logo-conx.png','ferramentas\abrir.ps1','dados\perfis.js','app\config.js') {
    Remove-Item (Join-Path $Destino $velho) -Force -ErrorAction SilentlyContinue
}
Copy-Item -Path (Join-Path $Origem '*') -Destination $Destino -Recurse -Force
icacls $Destino /inheritance:r /grant:r "$($SID_ADM):(OI)(CI)F" "$($SID_SYS):(OI)(CI)F" "$($SID_USR):(OI)(CI)RX" | Out-Null
$dados = Join-Path $Destino 'dados'
New-Item -ItemType Directory -Path $dados -Force | Out-Null
icacls $dados /grant "$($SID_USR):(OI)(CI)M" | Out-Null

# acesso do gestor: senha guardada embaralhada; o corretor só consegue ler
$gestor = Join-Path $Destino 'gestor.json'
$gestorPadrao = Join-Path $Destino 'gestor-padrao.json'
# senha geral publicada pela Conx Vendas (GitHub; ou a cópia que veio no kit, sem internet)
function LerSenhaGeral {
    $txt = $null
    try {
        $url = ($BaseAtualizacoes -replace 'atualizacoes/$', '') + 'seguranca/gestor-override.json?t=' + [DateTime]::UtcNow.Ticks
        $r = Invoke-WebRequest -UseBasicParsing -Uri $url -TimeoutSec 20
        $txt = [Text.Encoding]::UTF8.GetString($r.RawContentStream.ToArray())
    } catch {
        try { $copia = Join-Path $PSScriptRoot 'senha-geral.json'; if (Test-Path $copia) { $txt = Get-Content $copia -Raw -Encoding UTF8 } } catch {}
    }
    if (-not $txt) { return $null }
    try {
        $o = $txt | ConvertFrom-Json
        if ([long]$o.versao -gt 0 -and ([Convert]::FromBase64String([string]$o.hash)).Length -eq 32 -and [int]$o.iteracoes -ge 100000) { return $o }
    } catch {}
    return $null
}
$senhaGeral = if ((Test-Path $gestor) -or $Atualizacao) { $null } else { LerSenhaGeral }

if (Test-Path $gestor) {
    Remove-Item $gestorPadrao -Force -ErrorAction SilentlyContinue
    Info "Acesso do gestor mantido (senha atual preservada)."
} elseif ($senhaGeral) {
    Remove-Item $gestorPadrao -Force -ErrorAction SilentlyContinue
    $gj = [ordered]@{ usuario = 'conxvendas'; sal = [string]$senhaGeral.sal; hash = [string]$senhaGeral.hash; iteracoes = [int]$senhaGeral.iteracoes; override = [long]$senhaGeral.versao } | ConvertTo-Json
    [IO.File]::WriteAllText($gestor, $gj, (New-Object Text.UTF8Encoding($false)))
    Info "Área do gestor: senha geral da Conx Vendas aplicada."
} elseif (Test-Path $gestorPadrao) {
    Move-Item $gestorPadrao $gestor -Force
    Info "Acesso do gestor criado (usuário: conxvendas)."
} elseif (-not $Atualizacao) {
    # instalador sem senha embutida (o que pode ser enviado para outras pessoas):
    # quem instala cria o acesso do gestor deste computador agora
    Write-Host ""
    Write-Host "Este instalador não traz a senha da Área do gestor. Crie a senha de acesso deste computador:" -ForegroundColor DarkYellow
    $gUsuario = 'conxvendas'   # o acesso pede só a senha
    do {
        $b1 = [Runtime.InteropServices.Marshal]::SecureStringToBSTR((Read-Host "Senha do gestor (mínimo 8 caracteres)" -AsSecureString))
        $b2 = [Runtime.InteropServices.Marshal]::SecureStringToBSTR((Read-Host "Repita a senha" -AsSecureString))
        $s1 = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($b1); [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($b1)
        $s2 = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($b2); [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($b2)
        if ($s1 -ne $s2) { Write-Host "As senhas não são iguais. Tente de novo." -ForegroundColor Red }
        elseif ($s1.Length -lt 8) { Write-Host "Use pelo menos 8 caracteres." -ForegroundColor Red }
    } until ($s1 -eq $s2 -and $s1.Length -ge 8)
    $sal = New-Object byte[] 16
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($sal)
    $hash = ([Security.Cryptography.Rfc2898DeriveBytes]::new($s1, $sal, 100000)).GetBytes(32)
    $gj = @{ usuario = $gUsuario; sal = [Convert]::ToBase64String($sal); hash = [Convert]::ToBase64String($hash); iteracoes = 100000 } | ConvertTo-Json
    [IO.File]::WriteAllText($gestor, $gj, (New-Object Text.UTF8Encoding($false)))
    $s1 = $null; $s2 = $null
    Info "Senha de acesso da Área do gestor criada."
} else {
    Info "Aviso: sem acesso do gestor neste computador."
}

# 1.1.1: usuário do gestor passa de "Conx Vendas" para "conxvendas" (a senha continua a mesma)
if (Test-Path $gestor) {
    try {
        $g = Get-Content $gestor -Raw -Encoding UTF8 | ConvertFrom-Json
        if ([string]$g.usuario -eq 'Conx Vendas') {
            $g.usuario = 'conxvendas'
            [IO.File]::WriteAllText($gestor, ($g | ConvertTo-Json), (New-Object Text.UTF8Encoding($false)))
            Info "Usuário do gestor atualizado para 'conxvendas' (senha mantida)."
        }
    } catch { Info "Aviso: não consegui atualizar o usuário do gestor ($($_.Exception.Message))." }
}

# canal de atualização (o gestor pode trocar depois pela Área do gestor)
if ($Canal) {
    [IO.File]::WriteAllText((Join-Path $dados 'canal.txt'), $Canal, (New-Object Text.UTF8Encoding($false)))
}
# decisões desta instalação, para as atualizações repetirem
if (-not $Atualizacao) {
    $dec = [ordered]@{ base = $BaseAtualizacoes; corporativo = [bool]$Corporativo; contaUso = $ContaUso;
                       abrirAoLigar = [bool]$AbrirAoLigar; instaladoEm = (Get-Date -Format 's') }
    [IO.File]::WriteAllText($ArqDecisoes, ($dec | ConvertTo-Json), (New-Object Text.UTF8Encoding($false)))
}

# configuração do escritório (menu e avisos) do kit
# - atualização: NUNCA mexe (o que o gestor ajustou neste computador fica)
# - instalação nova: aplica
# - reinstalação: pergunta, com cópia de segurança do menu atual
$cfgKit = Join-Path $PSScriptRoot 'config-escritorio.json'
$cfgPc  = Join-Path $dados 'config.json'
if (-not (Test-Path $cfgKit)) {
    # kit sem configuração do escritório: nada a fazer
} elseif ($Atualizacao) {
    Info "Menu e configurações deste computador mantidos."
} elseif (-not (Test-Path $cfgPc)) {
    Copy-Item $cfgKit $cfgPc -Force
    Info "Configuração do escritório aplicada."
} else {
    $copia = Join-Path $dados ("config-antes-da-instalacao-" + (Get-Date -Format 'yyyyMMdd-HHmm') + ".json")
    Copy-Item $cfgPc $copia -Force
    Write-Host ""
    Write-Host "Este computador já tem um menu configurado (sistemas e botões que o gestor ajustou)."
    $r = Read-Host "Substituir pelo menu padrão do escritório? (S/N) [Enter = N, mantém o atual]"
    if ($r -match '^[sS]') {
        Copy-Item $cfgKit $cfgPc -Force
        Info "Configuração do escritório aplicada. O menu anterior ficou salvo em $copia"
    } else {
        Info "Menu deste computador mantido (cópia de segurança em $copia)."
    }
}
Info "OK"

# --- 2. Usuário Corretor ----------------------------------------------
Titulo "2/10  Usuário corporativo"
if (-not $Corporativo) {
    Info "Não criado. O Navegador Conx Vendas fica na conta $ContaUso."
} elseif (Get-LocalUser -Name $Usuario -ErrorAction SilentlyContinue) {
    Info "Já existe. Mantido como está."
} elseif ($Atualizacao) {
    Info "Usuário Corretor não encontrado; na atualização ele não é recriado."
} else {
    Write-Host "Defina uma senha para o usuário '$Usuario' (ou aperte Enter para deixar sem senha)."
    $senha = Read-Host "Senha" -AsSecureString
    if ($senha.Length -eq 0) {
        New-LocalUser -Name $Usuario -FullName 'Corretor Conx Vendas' -Description 'Navegador Conx Vendas' -NoPassword | Out-Null
    } else {
        New-LocalUser -Name $Usuario -FullName 'Corretor Conx Vendas' -Description 'Navegador Conx Vendas' -Password $senha -PasswordNeverExpires -UserMayNotChangePassword | Out-Null
    }
    Add-LocalGroupMember -Group (Get-LocalGroup -SID 'S-1-5-32-545') -Member $Usuario -ErrorAction SilentlyContinue
    Info "Criado como usuário PADRÃO (sem poderes de administrador)."
}

# --- 3. WebView2 Runtime ----------------------------------------------
Titulo "3/10  Motor de exibição dos sites (WebView2)"
$guid = '{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}'
$temRuntime = $false
foreach ($k in "HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\$guid", "HKLM:\SOFTWARE\Microsoft\EdgeUpdate\Clients\$guid") {
    $pv = (Get-ItemProperty $k -ErrorAction SilentlyContinue).pv
    if ($pv -and $pv -ne '0.0.0.0') { $temRuntime = $true; Info "Encontrado (versão $pv)." }
}
if (-not $temRuntime) {
    Info "Não encontrado. Baixando da Microsoft..."
    $boot = Join-Path $env:TEMP 'MicrosoftEdgeWebview2Setup.exe'
    Invoke-WebRequest -UseBasicParsing -Uri 'https://go.microsoft.com/fwlink/p/?LinkId=2124703' -OutFile $boot
    Start-Process -FilePath $boot -ArgumentList '/silent','/install' -Wait
    Info "Instalado."
}

# --- 4. Componentes do WebView2 (NuGet) --------------------------------
Titulo "4/10  Componentes do WebView2"
$precisos = 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','WebView2Loader.dll'
$temCache = ($precisos | Where-Object { -not (Test-Path (Join-Path $Cache $_)) }).Count -eq 0
if ($temCache) {
    Info "Usando os componentes já baixados (pasta 'componentes' do kit)."
    foreach ($f in $precisos) { Copy-Item (Join-Path $Cache $f) $Destino -Force }
} else {
    Info "Baixando da Microsoft (nuget.org)..."
    $idx = Invoke-RestMethod -UseBasicParsing -Uri 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/index.json'
    $versao = @($idx.versions | Where-Object { $_ -notmatch '-' })[-1]
    if (-not $versao) { throw "Não consegui descobrir a versão do WebView2 no NuGet." }
    Info "Versão $versao"
    $tmp = Join-Path $env:TEMP ("webview2-" + $versao)
    $zip = "$tmp.zip"
    Invoke-WebRequest -UseBasicParsing -Uri "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$versao/microsoft.web.webview2.$versao.nupkg" -OutFile $zip
    if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
    Expand-Archive -Path $zip -DestinationPath $tmp -Force
    $lib = Get-ChildItem (Join-Path $tmp 'lib') -Directory | Where-Object { $_.Name -like 'net4*' } | Sort-Object Name -Descending | Select-Object -First 1
    if (-not $lib) { throw "Pacote do WebView2 sem a pasta lib\net4x." }
    Copy-Item (Join-Path $lib.FullName 'Microsoft.Web.WebView2.Core.dll')     $Destino -Force
    Copy-Item (Join-Path $lib.FullName 'Microsoft.Web.WebView2.WinForms.dll') $Destino -Force
    Copy-Item (Join-Path $tmp 'runtimes\win-x64\native\WebView2Loader.dll')   $Destino -Force
    # guarda uma cópia no kit, para os próximos computadores não precisarem baixar
    try {
        New-Item -ItemType Directory -Path $Cache -Force | Out-Null
        foreach ($f in $precisos) { Copy-Item (Join-Path $Destino $f) $Cache -Force }
        Info "Cópia guardada em 'componentes' (próximas instalações não precisam baixar)."
    } catch { Info "Não consegui guardar a cópia no kit (pendrive protegido?). Sem problema." }
}

# --- 5. Monta o aplicativo --------------------------------------------
Titulo "5/10  Montando o aplicativo PortalConxVendas.exe"
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "Compilador do .NET Framework não encontrado em $csc" }
$argsCsc = @(
    '/nologo', '/target:winexe', '/platform:x64', '/optimize+',
    "/out:$Exe",
    "/win32icon:$(Join-Path $Destino 'conx.ico')",
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:System.Web.Extensions.dll',
    "/r:$(Join-Path $Destino 'Microsoft.Web.WebView2.Core.dll')",
    "/r:$(Join-Path $Destino 'Microsoft.Web.WebView2.WinForms.dll')",
    (Join-Path $Destino 'fonte\PortalConx.cs')
)
$ErrorActionPreference = 'Continue'
$saida = & $csc @argsCsc 2>&1 | Out-String
$codigo = $LASTEXITCODE
$ErrorActionPreference = 'Stop'
Add-Content $Log $saida
if ($codigo -ne 0 -or -not (Test-Path $Exe)) {
    Write-Host $saida
    throw "Não consegui montar o aplicativo (código $codigo). Mande a foto desta tela e o arquivo instalacao.log."
}
Info "OK"

# --- 6. Sobras da versão 2 ----------------------------------------------
Titulo "6/10  Limpando a versão anterior"
Remove-Item 'HKLM:\SOFTWARE\Classes\conxportal' -Recurse -Force -ErrorAction SilentlyContinue
$pol = 'HKLM:\SOFTWARE\Policies\Microsoft\Edge'
foreach ($n in 'HideFirstRunExperience','AutoLaunchProtocolsFromOrigins','ExternalProtocolDialogShowAlwaysOpenCheckbox','StartupBoostEnabled','BackgroundModeEnabled') {
    Remove-ItemProperty -Path $pol -Name $n -ErrorAction SilentlyContinue
}
foreach ($t in 'Portal Conx - abrir ao entrar','Portal Conx - ajuste visual') {
    Unregister-ScheduledTask -TaskName $t -Confirm:$false -ErrorAction SilentlyContinue
}
foreach ($l in 'Portal Conx.lnk','Portal Conx Vendas.lnk') { Remove-Item "$env:ProgramData\Microsoft\Windows\Start Menu\Programs\$l" -Force -ErrorAction SilentlyContinue }
Info "OK"

# --- 7. Abrir ao entrar no Windows ---------------------------------------
Titulo "7/10  Abrir o Navegador Conx Vendas ao entrar no Windows"
$config = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Seconds 0)
$tarefa   = 'Portal Conx Vendas - abrir ao entrar'
$tarefaAj = 'Portal Conx Vendas - ajuste visual'
Unregister-ScheduledTask -TaskName $tarefa   -Confirm:$false -ErrorAction SilentlyContinue
Unregister-ScheduledTask -TaskName $tarefaAj -Confirm:$false -ErrorAction SilentlyContinue

if ($Corporativo) {
    $principal = New-ScheduledTaskPrincipal -UserId "$env:COMPUTERNAME\$Usuario" -LogonType Interactive -RunLevel Limited
    $gat = New-ScheduledTaskTrigger -AtLogOn -User "$env:COMPUTERNAME\$Usuario"
    $gat.Delay = 'PT6S'
    Register-ScheduledTask -TaskName $tarefa -Action (New-ScheduledTaskAction -Execute $Exe -WorkingDirectory $Destino) -Trigger $gat -Principal $principal -Settings $config | Out-Null

    # deixa a área de trabalho do Corretor organizada no primeiro login
    $gatAj = New-ScheduledTaskTrigger -AtLogOn -User "$env:COMPUTERNAME\$Usuario"
    $gatAj.Delay = 'PT3S'
    $acaoAj = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument '-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "C:\PortalConx\ferramentas\ajustar.ps1" -Silencioso'
    Register-ScheduledTask -TaskName $tarefaAj -Action $acaoAj -Trigger $gatAj -Principal $principal -Settings $config | Out-Null
    Info "OK - abre sozinho na conta Corretor."
} elseif ($AbrirAoLigar) {
    $principal = New-ScheduledTaskPrincipal -UserId $ContaUso -LogonType Interactive -RunLevel Limited
    $gat = New-ScheduledTaskTrigger -AtLogOn -User $ContaUso
    $gat.Delay = 'PT6S'
    Register-ScheduledTask -TaskName $tarefa -Action (New-ScheduledTaskAction -Execute $Exe -WorkingDirectory $Destino) -Trigger $gat -Principal $principal -Settings $config | Out-Null
    Info "OK - abre sozinho na conta $ContaUso. A área de trabalho dessa conta não foi alterada."
} else {
    Info "Não vai abrir sozinho. Use o menu Iniciar > Navegador Conx Vendas."
}

# --- 8. Atalho no menu Iniciar -----------------------------------------
Titulo "8/10  Atalho 'Navegador Conx Vendas' no menu Iniciar"
$ws  = New-Object -ComObject WScript.Shell
$lnk = $ws.CreateShortcut("$env:ProgramData\Microsoft\Windows\Start Menu\Programs\Navegador Conx Vendas.lnk")
$lnk.TargetPath       = $Exe
$lnk.WorkingDirectory = $Destino
$lnk.IconLocation     = "$Exe,0"
$lnk.Description      = 'Navegador Conx Vendas'
$lnk.Save()
Info "OK"

# --- 9. Entrar direto ao ligar (opcional) ------------------------------
Titulo "9/10  Entrar direto na conta Corretor ao ligar"
$wl = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon'
$atual = Get-ItemProperty $wl -ErrorAction SilentlyContinue
if (-not $Corporativo) {
    Info "Não se aplica (sem usuário corporativo)."
} elseif ($Atualizacao) {
    Info "Mantido como está (atualização)."
} elseif ($atual.AutoAdminLogon -eq '1' -and $atual.DefaultUserName -eq $Usuario) {
    Info "Já está ativado."
} else {
    Write-Host "Funciona só se a conta Corretor estiver SEM senha."
    $resp = Read-Host "Ativar? (S/N)"
    if ($resp -match '^[sS]') {
        Set-ItemProperty $wl -Name AutoAdminLogon    -Value '1'
        Set-ItemProperty $wl -Name DefaultUserName   -Value $Usuario
        Set-ItemProperty $wl -Name DefaultDomainName -Value $env:COMPUTERNAME
        Set-ItemProperty $wl -Name DefaultPassword   -Value ''
        Info "Ativado."
    } else { Info "Mantido como está." }
}

# --- 10. Atualização automática -----------------------------------------
Titulo "10/10  Atualização automática"
$tAtual = 'Navegador Conx Vendas - atualizar'
$tAgora = 'Navegador Conx Vendas - atualizar agora'
$existe = Get-ScheduledTask -TaskName $tAtual -ErrorAction SilentlyContinue
if ($Atualizacao -and $existe) {
    Info "Tarefas de atualização mantidas."
} else {
    $acaoAt  = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument '-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "C:\PortalConx\ferramentas\atualizador.ps1"'
    $acaoAg  = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument '-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "C:\PortalConx\ferramentas\atualizador.ps1" -Agora'
    $pSys    = New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest
    $cfgAt   = New-ScheduledTaskSettingsSet -StartWhenAvailable -RunOnlyIfNetworkAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Hours 1) -MultipleInstances IgnoreNew
    $gIni    = New-ScheduledTaskTrigger -AtStartup
    $gIni.Delay = 'PT2M'
    $gDia    = New-ScheduledTaskTrigger -Daily -At '07:00'
    $gDia.Repetition = (New-ScheduledTaskTrigger -Once -At '07:00' -RepetitionInterval (New-TimeSpan -Hours 3) -RepetitionDuration (New-TimeSpan -Hours 21)).Repetition
    Unregister-ScheduledTask -TaskName $tAtual -Confirm:$false -ErrorAction SilentlyContinue
    Unregister-ScheduledTask -TaskName $tAgora -Confirm:$false -ErrorAction SilentlyContinue
    Register-ScheduledTask -TaskName $tAtual -Action $acaoAt -Trigger @($gIni, $gDia) -Principal $pSys -Settings $cfgAt | Out-Null
    Register-ScheduledTask -TaskName $tAgora -Action $acaoAg -Principal $pSys -Settings $cfgAt | Out-Null
    # deixa o botão "Atualizar agora" (Área do gestor) acionar a tarefa sem ser administrador
    try {
        $svc = New-Object -ComObject Schedule.Service
        $svc.Connect()
        $t = $svc.GetFolder('\').GetTask($tAgora)
        $sd = $t.GetSecurityDescriptor(4)
        if ($sd -notmatch ';;;AU\)') { $t.SetSecurityDescriptor($sd + '(A;;GRGX;;;AU)', 0) }
        Info "OK - verifica ao ligar e a cada 3 horas (canal: $(if ($Canal) { $Canal } else { 'mantido' }))."
    } catch {
        Info "Atualização automática ligada. Aviso: o botão 'Atualizar agora' pode não funcionar neste PC ($($_.Exception.Message))."
    }
}

Copy-Item $Log (Join-Path $Destino 'instalacao.log') -Force -ErrorAction SilentlyContinue
if ($Atualizacao) { exit 0 }

Write-Host ""
Write-Host "Instalação concluída!" -ForegroundColor Green
if ($Corporativo) { Write-Host "Reinicie o computador para ver o Navegador Conx Vendas." }
else { Write-Host "Abra pelo menu Iniciar > Navegador Conx Vendas (dica: fixe na barra de tarefas)." }

# Controle Inteligente de Aplicativos ligado bloqueia o Portal (programa sem assinatura digital)
$sac = (Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\CI\Policy' -ErrorAction SilentlyContinue).VerifiedAndReputablePolicyState
Add-Content $Log ("Controle Inteligente de Aplicativos: " + $sac)
if ($sac -eq 1) {
    Write-Host ""
    Write-Host "ATENÇÃO: o 'Controle Inteligente de Aplicativos' do Windows está LIGADO neste computador" -ForegroundColor Yellow
    Write-Host "e vai bloquear o Navegador Conx Vendas. Para liberar:" -ForegroundColor Yellow
    Write-Host "  Segurança do Windows > Controle de aplicativos e do navegador >"
    Write-Host "  Controle Inteligente de Aplicativos > Desativado"
    Write-Host "  (o antivírus do Windows continua ligado)."
    $abrir = Read-Host "Abrir essa tela agora? (S/N)"
    if ($abrir -match '^[sS]') { Start-Process 'windowsdefender://appbrowser' -ErrorAction SilentlyContinue }
}
Write-Host "Lembrete: na primeira vez, cada corretor faz login de novo nos sistemas (o Navegador Conx Vendas guarda tudo dentro dele)."
Read-Host "Pressione Enter para fechar"
