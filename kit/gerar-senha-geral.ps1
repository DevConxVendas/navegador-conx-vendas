# =====================================================================
#  NAVEGADOR CONX VENDAS - gerar a senha geral da Área do gestor
#  Cria o arquivo gestor-override.json na Área de Trabalho.
#  Suba esse arquivo no GitHub, na pasta "seguranca" do repositório:
#  todos os computadores trocam a senha sozinhos na próxima verificação.
#  O arquivo guarda só a senha embaralhada (nunca a senha em si).
# =====================================================================
function Texto($seguro) {
    $b = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($seguro)
    try { [Runtime.InteropServices.Marshal]::PtrToStringBSTR($b) } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($b) }
}
Write-Host ""
Write-Host "Senha geral da Área do gestor (vale para todos os computadores)" -ForegroundColor DarkYellow
Write-Host "Use pelo menos 14 caracteres. Uma frase é o mais seguro e fácil de lembrar."
Write-Host "Não use a senha de nenhum outro sistema."
Write-Host ""
do {
    $s1 = Texto (Read-Host "Nova senha geral" -AsSecureString)
    $s2 = Texto (Read-Host "Repita a senha" -AsSecureString)
    if ($s1 -ne $s2) { Write-Host "As senhas não são iguais. Tente de novo." -ForegroundColor Red }
    elseif ($s1.Length -lt 14) { Write-Host "Use pelo menos 14 caracteres." -ForegroundColor Red }
} until ($s1 -eq $s2 -and $s1.Length -ge 14)

$iter = 600000
$sal = New-Object byte[] 16
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($sal)
$k = [Security.Cryptography.Rfc2898DeriveBytes]::new($s1, $sal, $iter)
$hash = $k.GetBytes(32)
$s1 = $null; $s2 = $null
$json = [ordered]@{
    versao    = [long](Get-Date -Format 'yyyyMMddHHmm')
    criado    = (Get-Date -Format 's')
    sal       = [Convert]::ToBase64String($sal)
    hash      = [Convert]::ToBase64String($hash)
    iteracoes = $iter
} | ConvertTo-Json
$destino = Join-Path ([Environment]::GetFolderPath('Desktop')) 'gestor-override.json'
[IO.File]::WriteAllText($destino, $json, (New-Object Text.UTF8Encoding($false)))
Write-Host ""
Write-Host "Pronto! Arquivo criado na Área de Trabalho: gestor-override.json" -ForegroundColor Green
Write-Host "Agora suba esse arquivo no GitHub, na pasta 'seguranca' do repositório"
Write-Host "(substituindo o anterior, se houver). Os computadores trocam a senha sozinhos"
Write-Host "em algumas horas, ou na hora com 'Instalar agora' na Área do gestor."
Read-Host "Pressione Enter para fechar"
