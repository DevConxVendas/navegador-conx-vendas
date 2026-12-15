# Histórico de versões

## 1.2.6.7 — 15/12/2026 (canal teste)
- Mesmo conteúdo da 1.2.6.6, com o Simulador de vendas liberado. É a versão que libera o simulador no estável.

## 1.2.6.6 — 15/12/2026 (estável)
- Primeira estável da linha 1.2.6: Área do gestor só com senha, senha geral pelo GitHub, menu preservado nas atualizações, versão com o canal no nome.
- Simulador de vendas no menu como "Em breve" (pacote com `app/recursos.json` = `{"simulador": false}`), para validar a troca de senha antes de liberar o simulador.

## 1.2.6.5 — 15/12/2026 (canal teste)
- Instalação nova já sai com a senha geral publicada (busca no GitHub; sem internet, usa a cópia do kit). Só pergunta a senha se não houver senha geral nem senha do escritório no kit.

## 1.2.6.4 — 15/12/2026 (canal teste)
- Senha geral da Área do gestor: GERAR-SENHA-GERAL.bat cria o arquivo `gestor-override.json`; publicado em `seguranca/` no GitHub, o atualizador aplica a senha nova em todos os computadores (inclusive nos instalados depois). Ver `seguranca/LEIA-ME.md`.

## 1.2.6.3 — 15/12/2026 (canal teste)
- Área do gestor: acesso só com a senha; o campo de usuário saiu da tela, do instalador e do TROCAR-SENHA-GESTOR. A senha atual de cada computador continua valendo.

## 1.2.6.2 — 15/12/2026 (canal teste)
- Simulador: "Entrada em atos" e o fluxo automático viraram o **Fluxo de pagamento**: ato, mensais, semestrais, anuais e nas chaves, com quantidade e valor de cada um.
- Quadro do fluxo ao lado do resultado, com total, banco e quanto falta (ou sobra) para fechar; botão "Montar fluxo sugerido".

## 1.2.6.1 — 15/12/2026 (canal teste)
- Simulador: sem a faixa laranja no topo; começa sempre em branco.
- Simulador: propostas salvas por corretor, com o nome do cliente (a mesma pessoa substitui a proposta anterior); reabrir ou excluir pela lista "Propostas salvas".

## 1.2.6 — 15/12/2026 (canal teste)
- Novo: Simulador de vendas no menu (abaixo do Início). MCMV pela tabela da Credilar (23/04), Pró-Cotista e SBPE; composição de renda com até 4 compradores (registrado ou autônomo), dependentes, SAC ou Price, prazo com aviso de limites, entrada em atos (ato/30/60/90), fluxo com a construtora (mensais e intermediárias) e resumo para o WhatsApp.

## 1.2.5.1 — 10/12/2026 (canal teste)
- Versão de teste do fluxo de atualização: só muda o número (versões com 4 partes passam a ser aceitas).

## 1.2.5 — 10/12/2026 (estável)
- Correção: a atualização automática não substitui mais o menu que o gestor ajustou no computador (antes, cada atualização voltava o menu para o padrão do escritório).
- Reinstalação pelo .exe/kit pergunta antes de trocar o menu (Enter mantém) e guarda uma cópia do menu anterior em C:\PortalConx\dados.

## 1.2.4 — 10/12/2026 (canal teste)
- Mural: botão que abre um PDF (tabela, book, dica) numa aba do Navegador; o PDF fica guardado no computador.

## 1.2.3 — 10/12/2026 (canal teste)
- No Início, o botão "Atualizar" busca o mural no GitHub na hora (antes esperava a conferência de 5 minutos).

## 1.2.2 — 10/12/2026 (canal teste)
- O aplicativo mostra a versão com o canal: `1.2.2.dev` enquanto está em teste, `1.2.2.stable` quando é liberada para o escritório (muda sozinho na promoção).
- Área do gestor deixa claro qual é o canal do computador.
- Instalador `.dev` sugere o canal Teste; o `.stable`, o Estável (Enter aceita).
- Instalador sem senha embutida, para enviar a outras pessoas: quem instala cria o acesso do gestor do computador.

## 1.2.1 — 10/12/2026 (canal teste)
- Mural: a novidade que chega (ou que o corretor ainda não viu) passa a ocupar o quadro grande e vai para a frente da fila.
- Arquivos com o canal no nome (`1.2.1.dev`, `1.1.1.stable`) e instalador `.exe` de um arquivo só.

## 1.2.0 — 10/12/2026 (canal teste)
- Tela de Início vira o **Mural de novidades**: só a faixa de avisos e o quadro com imagem ou vídeo curto, título, texto e botão opcional.
- Avisos e novidades lançados sob demanda pelo arquivo `novidades/novidades.json` (sem atualizar o aplicativo); o Navegador confere a cada 5 minutos.
- Novidade nova: som de notificação, selo no botão Início e marca na faixa do menu recolhido.
- Imagens e vídeos ficam guardados no computador (abrem rápido e sem internet depois).

## 1.1.1 — 10/12/2026 (estável)
- Menu lateral recolhe sozinho fora do Início e reaparece com o mouse na borda esquerda.
- Usuário da Área do gestor passa a ser "conxvendas" (senha mantida; a atualização converte sozinha).
- Aviso novo na tela de Início para conferir que a atualização automática chegou.

## 1.1.0 — 10/12/2026
- Atualização automática pelo GitHub: ao ligar o computador e a cada 3 horas, com o aplicativo fechado.
- Canais estável e teste, escolhidos na instalação e trocáveis na Área do gestor.
- Área do gestor > Atualizações: versão instalada, canal, última verificação, "Verificar agora" e "Instalar agora".
- Volta sozinho para a versão anterior se uma atualização falhar.
- A versão mostrada nas telas passa a vir do próprio programa.

## 1.0.1 — 10/12/2026
- Novo nome: Navegador Conx Vendas (antes Portal do Corretor) e ícone da Conx Vendas.
- Versão visível na tela de entrada, no menu e na Área do gestor.
- Instalador pergunta "Criar usuário corporativo? (S/N)".
- Guia em vídeo de primeiro acesso na tela de entrada.
- Navegador com abas, Omni de Leads em segundo plano, nome na empresa, Área do gestor.
