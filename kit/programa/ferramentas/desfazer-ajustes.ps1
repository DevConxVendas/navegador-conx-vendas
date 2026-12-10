# Desfaz os ajustes visuais da conta Corretor (rodar logado como Corretor)
$adv = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced'
Set-ItemProperty $adv 'HideIcons' 0 -Type DWord -ErrorAction SilentlyContinue
Set-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Search' 'SearchboxTaskbarMode' 1 -Type DWord -ErrorAction SilentlyContinue
Set-ItemProperty $adv 'ShowTaskViewButton' 1 -Type DWord -ErrorAction SilentlyContinue
Set-ItemProperty $adv 'TaskbarDa' 1 -Type DWord -ErrorAction SilentlyContinue
Set-ItemProperty $adv 'ShowCopilotButton' 1 -Type DWord -ErrorAction SilentlyContinue
Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 2
if (-not (Get-Process explorer -ErrorAction SilentlyContinue)) { Start-Process explorer }
Write-Host "Ajustes desfeitos."
Read-Host "Pressione Enter para fechar"
