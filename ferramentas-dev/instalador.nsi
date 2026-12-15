; Instalador .exe do Navegador Conx Vendas
; Gerado pelo publicar.py:  makensis -DVERSAO=1.2.1 -DSUFIXO=dev -DKIT=<pasta do kit> -DSAIDA=<arquivo.exe> instalador.nsi
;
; O .exe é só um "envelope": guarda o kit inteiro, pede permissão de administrador
; uma vez e roda o mesmo instalar.ps1 do pendrive (as mesmas perguntas S/N e E/T).

Unicode true
SetCompressor /SOLID lzma
RequestExecutionLevel admin
SilentInstall silent
ManifestDPIAware true

Name "Navegador Conx Vendas ${VERSAO}.${SUFIXO}"
OutFile "${SAIDA}"
Icon "${KIT}\programa\conx.ico"

VIProductVersion "${VERSAO}.0"
VIAddVersionKey "ProductName" "Navegador Conx Vendas"
VIAddVersionKey "CompanyName" "Conx Vendas"
VIAddVersionKey "FileDescription" "Instalador do Navegador Conx Vendas"
VIAddVersionKey "FileVersion" "${VERSAO}.${SUFIXO}"
VIAddVersionKey "ProductVersion" "${VERSAO}.${SUFIXO}"
VIAddVersionKey "LegalCopyright" "Conx Vendas"

Section
  InitPluginsDir
  SetOutPath "$PLUGINSDIR\kit"
!ifdef SEMGESTOR
  ; versão para enviar a outras pessoas: sem a senha do gestor (quem instala cria uma)
  File /r /x componentes /x __pycache__ /x gestor-padrao.json "${KIT}\*.*"
!else
  File /r /x componentes /x __pycache__ "${KIT}\*.*"
!endif
  File "/oname=canal-do-kit.txt" "${CANALTXT}"
!ifdef SENHAGERAL
  File "/oname=senha-geral.json" "${SENHAGERAL}"   ; senha geral publicada (para instalar sem internet)
!endif   ; .dev sugere o canal Teste na instalação

  ; o instalador do NSIS é 32 bits: "Sysnative" garante o PowerShell de 64 bits
  StrCpy $0 "$WINDIR\Sysnative\WindowsPowerShell\v1.0\powershell.exe"
  IfFileExists $0 +2 0
    StrCpy $0 "$SYSDIR\WindowsPowerShell\v1.0\powershell.exe"

  ExecWait '"$0" -NoProfile -ExecutionPolicy Bypass -File "$PLUGINSDIR\kit\instalar.ps1"' $1
  SetOutPath "$TEMP"   ; libera a pasta temporária para ser apagada
  SetErrorLevel $1
SectionEnd
