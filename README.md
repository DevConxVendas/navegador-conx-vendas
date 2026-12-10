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
| `ferramentas-dev/` | Scripts para empacotar e publicar versões |

## Versões

- Código: este repositório (privado).
- Pacotes publicados: [navegador-conx-vendas-atualizacoes](https://github.com/DevConxVendas/navegador-conx-vendas-atualizacoes) (público), de onde os computadores baixam as atualizações.

Histórico em [CHANGELOG.md](CHANGELOG.md).
