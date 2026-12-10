# Mural de novidades — como lançar

O mural aparece na tela de **Início** do Navegador Conx Vendas (versão 1.2.0 ou mais nova).
Tudo é lido do arquivo [`novidades/novidades.json`](novidades/novidades.json) deste repositório,
**a cada 5 minutos**, sem atualizar o aplicativo. Quando entra uma novidade nova, o Navegador
toca um som e mostra um selo no botão **Início**.

## Jeito mais fácil
Mande no chat do Claude: a arte (imagem ou vídeo curto), o texto e, se quiser, o botão
("abrir o Omni", um link...). Ele publica.

## Pelo site do GitHub
1. **Arte:** abra a pasta `novidades/arquivos` > **Add file > Upload files** > arraste a imagem
   (`.jpg`, `.png`, `.webp`) ou o vídeo curto (`.mp4`, até ~20 MB) > **Commit changes**.
   Use um nome novo e sem espaços/acentos a cada lançamento, por exemplo `oferta-ativa-2026-12-15.jpg`.
2. **Texto:** abra `novidades/novidades.json` > lápis (**Edit**) > edite > **Commit changes**.

```json
{
  "avisos": [
    "Frase curta da faixa escura (até 10 frases, trocam a cada 8 segundos)"
  ],
  "novidades": [
    {
      "id": "oferta-ativa-2026-12-15",
      "etiqueta": "Oferta Ativa",
      "titulo": "Autoral Moema: comissão dobrada",
      "texto": "Unidades acima de 70 m². Só hoje, até as 20h.",
      "midia": { "arquivo": "arquivos/oferta-ativa-2026-12-15.jpg" },
      "botao": { "texto": "Abrir o Omni", "sistema": "omni" },
      "inicio": "2026-12-15T08:00",
      "fim": "2026-12-15T20:00",
      "destaque": true
    }
  ]
}
```

| Campo | Obrigatório | O que é |
| --- | --- | --- |
| `id` | sim | Nome único, só letras minúsculas, números e `-`. Um `id` novo = toca o som de novo |
| `etiqueta` | não | Selo laranja (ex.: "Oferta Ativa", "Comunicado") |
| `titulo`, `texto` | um dos dois | Texto do quadro (o texto aceita quebra de linha `\n`) |
| `midia.arquivo` | não | `arquivos/nome.jpg` ou `arquivos/nome.mp4` |
| `botao` | não | `{"texto": "...", "sistema": "omni"}` (id de um sistema do menu, `navegador` ou `arquivos`) **ou** `{"texto": "...", "link": "https://..."}` |
| `inicio`, `fim` | não | Período em que aparece (horário de Brasília). Fora dele, some sozinho |
| `destaque` | não | `true` = aparece grande primeiro |
| `somenteTeste` | não | `true` = só nas máquinas do canal teste |

Para tirar uma novidade, apague o bloco dela (ou deixe vencer pelo `fim`). Cuidado com as vírgulas
entre os blocos: um JSON inválido faz o mural ser ignorado (os computadores mantêm o que já tinham).

## Mural rápido (sem mexer no JSON)

Suba a foto ou o vídeo em `novidades/rapido/` (ou `novidades/rapido/teste/`, só canal teste) pelo site do GitHub
(**Add file → Upload files**). O robô do GitHub (`.github/workflows/mural-rapido.yml`) monta a novidade sozinho:

- nome `Etiqueta - Título.jpg` → etiqueta e título; sem ` - `, a etiqueta é "Novidade";
- `.txt` com o mesmo nome → texto;
- `.pdf` com o mesmo nome → botão "Abrir o PDF" (abre numa aba do Navegador a partir da 1.2.4; versões antigas baixam o arquivo); PDF sozinho vira quadro sem imagem;
- etiqueta começando com "Oferta" (e sem PDF) → botão "Abrir o Omni de Leads";
- fica 24 horas e sai sozinha (o arquivo é apagado); apagar o arquivo tira na hora.

As novidades do mural rápido têm id começando com `rapido-` dentro do `novidades.json`: não edite esses blocos à mão
(o robô reescreve). Os blocos feitos à mão continuam valendo normalmente.

### Avisos pelo mural rápido

`novidades/rapido/avisos.txt`: um aviso por linha (até 10), linhas com `#` são ignoradas. Com o arquivo presente,
ele manda na lista `avisos` do `novidades.json` (vazio = faixa some). Os avisos não expiram e valem para todos os canais.
