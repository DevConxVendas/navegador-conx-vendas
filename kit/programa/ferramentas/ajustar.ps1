# =====================================================================
#  PORTAL DO CORRETOR - CONX VENDAS
#  Ajuste visual da conta "Corretor".
#  Roda sozinho no primeiro login do Corretor (instalado pelo 1-INSTALAR)
#  e não roda de novo depois disso.
#
#  Deixa a tela mais limpa:
#   - mantém os ícones da área de trabalho (o corretor precisa dos arquivos)
#   - tira da barra de tarefas: pesquisa, visão de tarefas, widgets e Copilot
#   - papel de parede neutro, nas cores do portal
#  Nada é apagado. Para desfazer, rode desfazer-ajustes.ps1.
# =====================================================================

param([switch]$Silencioso)
$ErrorActionPreference = 'Continue'

$marca = 'HKCU:\Software\PortalConx'
if ($Silencioso -and (Get-ItemProperty $marca -Name Ajustado2 -ErrorAction SilentlyContinue)) { exit 0 }

function Definir($caminho, $nome, $valor){
    try {
        if (-not (Test-Path $caminho)) { New-Item -Path $caminho -Force | Out-Null }
        Set-ItemProperty -Path $caminho -Name $nome -Value $valor -Type DWord -Force -ErrorAction Stop
    } catch {
        Write-Host "  (não foi possível alterar '$nome' nesta versão do Windows; pode ignorar)" -ForegroundColor DarkGray
    }
}

$adv = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced'

Write-Host "Mostrando ícones da área de trabalho..."
Definir $adv 'HideIcons' 0
New-Item -ItemType Directory -Path (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Arquivos dos Corretores') -Force | Out-Null

Write-Host "Limpando a barra de tarefas..."
Definir 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Search' 'SearchboxTaskbarMode' 0
Definir $adv 'ShowTaskViewButton' 0
Definir $adv 'TaskbarDa' 0           # widgets
Definir $adv 'ShowCopilotButton' 0   # Copilot
Definir $adv 'TaskbarMn' 0           # Chat (versões antigas)

Write-Host "Aplicando papel de parede neutro..."
$fundo = 'C:\PortalConx\fundo.png'
if (Test-Path $fundo) {
    Add-Type @"
using System.Runtime.InteropServices;
public class Papel { [DllImport("user32.dll", CharSet=CharSet.Auto)] public static extern int SystemParametersInfo(int a,int b,string c,int d); }
"@
    Set-ItemProperty 'HKCU:\Control Panel\Desktop' -Name WallpaperStyle -Value '10'
    Set-ItemProperty 'HKCU:\Control Panel\Desktop' -Name TileWallpaper  -Value '0'
    [Papel]::SystemParametersInfo(20, 0, $fundo, 3) | Out-Null
}

Write-Host "Reiniciando a barra de tarefas..."
Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 2
if (-not (Get-Process explorer -ErrorAction SilentlyContinue)) { Start-Process explorer }

if (-not (Test-Path $marca)) { New-Item -Path $marca -Force | Out-Null }
Set-ItemProperty $marca -Name Ajustado2 -Value 1 -Type DWord

if (-not $Silencioso) {
    Write-Host ""
    Write-Host "Pronto!" -ForegroundColor Green
    Read-Host "Pressione Enter para fechar"
}
