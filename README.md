# Navegador Conx Vendas

Aplicativo dos corretores da Conx Vendas para os computadores do escritório (Windows 11):
uma janela só, com menu lateral, os sistemas (Sigavi, Salesforce, Anapro, Conxflix, WhatsApp...)
abertos dentro do aplicativo, navegador com abas, "Meus arquivos", perfis por corretor e
Área do gestor.

## Estrutura

| Pasta | O que é |
| --- | --- |
| `kit/` | O kit de instalação (o que vai no pendrive e nas atualizações) |
| `kit/programa/fonte/PortalConx.cs` | Código do aplicativo (C# 5, compilado no próprio PC pelo instalador) |
| `kit/programa/app/` | Telas (HTML/CSS/JS) e configuração padrão |
| `kit/programa/ferramentas/` | Scripts que rodam no PC (ajustes, atualizador) |
| `kit/instalar.ps1` | Instalador (também usado em modo silencioso pelas atualizações) |
| `kit/programa/ferramentas/atualizador.ps1` | Atualizador automático (roda no PC como SYSTEM) |
| `atualizacoes/` | Versões publicadas: `estavel/` e `teste/` (versao.json) e `pacotes/` |
| `novidades/` | Mural de novidades e avisos do Início — veja [MURAL.md](MURAL.md) |
| `ferramentas-dev/publicar.py` | Empacota e publica uma versão — veja [PUBLICAR.md](PUBLICAR.md) |

## Versões

O código e as versões publicadas ficam neste repositório. Os computadores baixam as atualizações da pasta
`atualizacoes/` — veja [PUBLICAR.md](PUBLICAR.md).

Histórico em [CHANGELOG.md](CHANGELOG.md).
