# Remove o Navegador Conx Vendas (rodar como ADMINISTRADOR)
# Mantém: usuário "Corretor", pasta "Arquivos dos Corretores" e os logins salvos.
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) { Write-Host "Abra como administrador." -ForegroundColor Red; Read-Host "Enter para sair"; exit 1 }

Get-Process -Name 'PortalConxVendas' -ErrorAction SilentlyContinue | Stop-Process -Force
foreach ($t in 'Portal Conx Vendas - abrir ao entrar','Portal Conx Vendas - ajuste visual','Portal Conx - abrir ao entrar','Portal Conx - ajuste visual','Navegador Conx Vendas - atualizar','Navegador Conx Vendas - atualizar agora') {
    Unregister-ScheduledTask -TaskName $t -Confirm:$false -ErrorAction SilentlyContinue
}
foreach ($l in 'Navegador Conx Vendas.lnk','Portal Conx Vendas.lnk','Portal Conx.lnk') {
    Remove-Item "$env:ProgramData\Microsoft\Windows\Start Menu\Programs\$l" -Force -ErrorAction SilentlyContinue
}
Remove-Item 'HKLM:\SOFTWARE\Classes\conxportal' -Recurse -Force -ErrorAction SilentlyContinue

$wl = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon'
if ((Get-ItemProperty $wl -ErrorAction SilentlyContinue).DefaultUserName -eq 'Corretor') {
    Set-ItemProperty $wl -Name AutoAdminLogon -Value '0'
    Remove-ItemProperty $wl -Name DefaultPassword -ErrorAction SilentlyContinue
}
Remove-Item 'C:\PortalConx' -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path $env:ProgramData 'NavegadorConxVendas') -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "Navegador Conx Vendas removido. Usuário Corretor e arquivos dos corretores foram mantidos."
Read-Host "Pressione Enter para fechar"
