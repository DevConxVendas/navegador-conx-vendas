# Como publicar uma versão nova

As atualizações ficam na pasta [`atualizacoes/`](atualizacoes) deste repositório:

| Arquivo | Para que serve |
| --- | --- |
| `atualizacoes/estavel/versao.json` | Versão que os computadores do escritório (canal estável) instalam |
| `atualizacoes/teste/versao.json` | Versão que as máquinas de teste instalam primeiro |
| `atualizacoes/pacotes/*.zip` | Os pacotes de cada versão |

Cada computador lê o `versao.json` do seu canal ao ligar e a cada 3 horas. Se a versão for mais nova,
baixa o pacote, confere o `sha256` e instala com o aplicativo fechado.

## Passo a passo

1. Mude o código e suba o número em `kit/programa/fonte/PortalConx.cs`
   (`AssemblyVersion` e `AssemblyFileVersion`, por exemplo `1.1.2.0`).
2. Anote a novidade no [CHANGELOG.md](CHANGELOG.md).
3. Publique no canal de teste:
   `python3 ferramentas-dev/publicar.py teste "O que mudou"`
4. Envie: `git add -A && git commit -m "Versão 1.1.2" && git push`
5. Nas máquinas de teste: Área do gestor > Atualizações > **Verificar agora** > **Instalar agora**
   (ou espere até 3 horas / reinicie).
6. Testou e está bom? Promova para o escritório:
   `python3 ferramentas-dev/publicar.py promover`, depois `git commit` e `git push`.

## Cuidados

- **Nunca** envie `kit/programa/gestor-padrao.json` (senha do gestor). Ele está no `.gitignore`
  e o script não o coloca no pacote público; vai só no kit de pendrive, em `dist/`.
- A configuração do escritório (`kit/config-escritorio.json`) vai em todo pacote e substitui a
  configuração local dos computadores.
- Quem tem acesso de escrita a este repositório controla o que é instalado em todos os computadores:
  mantenha a verificação em duas etapas ligada na conta do GitHub.

## Nomes dos arquivos (a partir de 10/12/2026)

- `.dev` = canal teste, `.stable` = canal estável. Ex.: `Navegador Conx Vendas 1.2.1.dev.exe`.
- Pacotes de atualização (GitHub): `atualizacoes/pacotes/Navegador-Conx-Vendas-<versão>.<dev|stable>.zip`.
- `promover` copia o pacote testado com o nome `.stable` (conteúdo idêntico, mesma impressão digital).

## Instalador .exe

O `publicar.py` gera em `dist/` o `Navegador Conx Vendas <versão>.<dev|stable>.exe` (NSIS, `ferramentas-dev/instalador.nsi`):
um arquivo só, pede administrador uma vez e roda o mesmo `instalar.ps1` do pendrive. Contém o acesso do gestor:
**não publicar no GitHub**.

Assinatura: defina `ASSINAR_PFX` (certificado .pfx) e `ASSINAR_SENHA` antes de publicar e o .exe sai assinado.
