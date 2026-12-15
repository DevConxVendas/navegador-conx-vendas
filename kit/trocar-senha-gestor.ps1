# =====================================================================
#  PORTAL CONX VENDAS - trocar a senha da Área do gestor
#  Rodar como ADMINISTRADOR em cada computador
#  (a senha fica guardada embaralhada em C:\PortalConx\gestor.json)
# =====================================================================
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) { Write-Host "Abra como administrador." -ForegroundColor Red; Read-Host "Enter para sair"; exit 1 }
if (-not (Test-Path 'C:\PortalConx')) { Write-Host "O Navegador Conx Vendas não está instalado neste computador." -ForegroundColor Red; Read-Host "Enter para sair"; exit 1 }

function Texto($seguro) {
    $p = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($seguro)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($p) } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($p) }
}

Write-Host "Trocar a senha de acesso da Área do gestor" -ForegroundColor DarkYellow
$usuario = 'conxvendas'   # mantido no arquivo por compatibilidade; o acesso pede só a senha
do {
    $s1 = Texto (Read-Host "Nova senha (mínimo 8 caracteres)" -AsSecureString)
    $s2 = Texto (Read-Host "Repita a nova senha" -AsSecureString)
    if ($s1 -ne $s2) { Write-Host "As senhas não são iguais. Tente de novo." -ForegroundColor Red }
    elseif ($s1.Length -lt 8) { Write-Host "Use pelo menos 8 caracteres." -ForegroundColor Red }
} until ($s1 -eq $s2 -and $s1.Length -ge 8)

$sal = New-Object byte[] 16
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($sal)
$k = [Security.Cryptography.Rfc2898DeriveBytes]::new($s1, $sal, 100000)
$hash = $k.GetBytes(32)
# mantém a marca da última senha geral aplicada: a troca local vale até sair uma senha geral nova
$ov = 0; try { $ov = [long]((Get-Content 'C:\PortalConx\gestor.json' -Raw -Encoding UTF8 | ConvertFrom-Json).override) } catch {}
$json = [ordered]@{ usuario = $usuario; sal = [Convert]::ToBase64String($sal); hash = [Convert]::ToBase64String($hash); iteracoes = 100000; override = $ov } | ConvertTo-Json
[IO.File]::WriteAllText('C:\PortalConx\gestor.json', $json, (New-Object Text.UTF8Encoding($false)))
$s1 = $null; $s2 = $null
Write-Host ""
Write-Host "Pronto! Novo acesso do gestor salvo neste computador." -ForegroundColor Green
Write-Host "Repita em cada computador do escritório."
Read-Host "Pressione Enter para fechar"
