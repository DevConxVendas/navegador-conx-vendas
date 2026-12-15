# Senha geral da Área do gestor

Para trocar a senha da Área do gestor em **todos** os computadores de uma vez:

1. No seu computador, abra a pasta do kit do Navegador Conx Vendas e dê dois cliques em **GERAR-SENHA-GERAL.bat**.
2. Digite a senha nova duas vezes (mínimo 14 caracteres; uma frase é o ideal). O arquivo `gestor-override.json` aparece na Área de Trabalho.
3. Suba esse arquivo **nesta pasta** (`seguranca/`) pelo site do GitHub: **Add file → Upload files** (substitui o anterior).

Os computadores aplicam a senha nova na próxima verificação do atualizador (ao ligar e a cada 3 horas), ou na hora com **Instalar agora** na Área do gestor. Instalações novas já saem com a senha geral: o instalador busca o arquivo no GitHub (e, sem internet, usa a cópia que vai dentro do kit gerado depois da publicação).

- O arquivo guarda só a senha embaralhada (PBKDF2), nunca a senha em si. Mesmo assim, use uma senha longa: o repositório é público.
- Apagar o arquivo daqui **não** volta a senha antiga: cada computador mantém a última senha aplicada.
- Trocar a senha só num computador (TROCAR-SENHA-GESTOR.bat) vale até você publicar uma senha geral nova.
- Funciona a partir da versão 1.2.6.5 do Navegador (computadores já instalados) e em toda instalação nova feita com o kit ou o instalador 1.2.6.5 ou mais novo.
