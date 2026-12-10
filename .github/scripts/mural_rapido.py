#!/usr/bin/env python3
"""
Mural rápido do Navegador Conx Vendas.

Cada foto ou vídeo solto em novidades/rapido/ vira uma novidade do mural
(com som e selo nos computadores), sem mexer no novidades.json à mão.

  novidades/rapido/Oferta Ativa - Monumental Santo Amaro.jpg
      etiqueta "Oferta Ativa", título "Monumental Santo Amaro"
  novidades/rapido/Oferta Ativa - Monumental Santo Amaro.txt   (opcional)
      texto que aparece embaixo do título
  novidades/rapido/teste/...
      aparece só nos computadores do canal teste

  novidades/rapido/Oferta Ativa - Monumental Santo Amaro.pdf     (opcional)
      botão "Abrir o PDF" (abre dentro do Navegador; versão 1.2.4 ou mais nova)
      um PDF sozinho, sem foto, vira um quadro só com título e botão

Fica no ar por 24 horas a partir de quando chegou; depois sai sozinha
(o arquivo é apagado da pasta). Para tirar antes, apague o arquivo.
Trocar a foto por outra com o mesmo nome conta como novidade nova.

Avisos (faixa escura do Início): novidades/rapido/avisos.txt, um aviso por
linha (linhas começando com # são ignoradas). Arquivo vazio = faixa some.
Sem o arquivo, valem os avisos escritos à mão no novidades.json.

Roda no GitHub Actions (.github/workflows/mural-rapido.yml).
"""
import datetime
import hashlib
import json
import os
import re
import shutil
import sys
import unicodedata
import urllib.parse
from zoneinfo import ZoneInfo

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
NOV = os.path.join(RAIZ, "novidades")
RAPIDO = os.path.join(NOV, "rapido")
ARQUIVOS = os.path.join(NOV, "arquivos")
REGISTRO = os.path.join(RAPIDO, ".registro.json")
JSON_MURAL = os.path.join(NOV, "novidades.json")

EXTENSOES = {".jpg", ".jpeg", ".png", ".webp", ".gif", ".mp4", ".webm"}
HORAS_NO_AR = 24
FUSO = ZoneInfo("America/Sao_Paulo")   # o aplicativo compara com o relógio do computador (Brasília)
PREFIXO = "rapido-"
RAW = "https://raw.githubusercontent.com/DevConxVendas/navegador-conx-vendas/main/novidades/"


def slug(texto, limite):
    t = unicodedata.normalize("NFKD", texto).encode("ascii", "ignore").decode().lower()
    t = re.sub(r"[^a-z0-9]+", "-", t).strip("-")
    return (t[:limite].strip("-")) or "novidade"


def ler_json(caminho, padrao):
    try:
        with open(caminho, encoding="utf-8") as f:
            return json.load(f)
    except FileNotFoundError:
        return padrao


def gravar_json(caminho, dados):
    texto = json.dumps(dados, ensure_ascii=False, indent=2) + "\n"
    try:
        if open(caminho, encoding="utf-8").read() == texto:
            return False
    except FileNotFoundError:
        pass
    with open(caminho, "w", encoding="utf-8") as f:
        f.write(texto)
    return True


def sha(caminho):
    h = hashlib.sha256()
    with open(caminho, "rb") as f:
        for bloco in iter(lambda: f.read(1 << 20), b""):
            h.update(bloco)
    return h.hexdigest()


def ler_texto(caminho):
    for cod in ("utf-8-sig", "cp1252"):   # bloco de notas antigo salva em ANSI
        try:
            with open(caminho, encoding=cod) as f:
                return f.read().strip()
        except UnicodeDecodeError:
            continue
        except FileNotFoundError:
            return ""
    return ""


def main(agora=None):
    agora = agora or datetime.datetime.now(FUSO).replace(tzinfo=None, second=0, microsecond=0)
    os.makedirs(ARQUIVOS, exist_ok=True)
    registro = ler_json(REGISTRO, {})
    novo_registro, itens, mudancas = {}, [], []

    for pasta, so_teste in ((RAPIDO, False), (os.path.join(RAPIDO, "teste"), True)):
        if not os.path.isdir(pasta):
            continue
        nomes = sorted(os.listdir(pasta))
        com_midia = {os.path.splitext(n)[0] for n in nomes if os.path.splitext(n)[1].lower() in EXTENSOES}
        for nome in nomes:
            caminho = os.path.join(pasta, nome)
            base, ext = os.path.splitext(nome)
            if not os.path.isfile(caminho):
                continue
            so_pdf = ext.lower() == ".pdf" and base not in com_midia
            if ext.lower() not in EXTENSOES and not so_pdf:
                continue
            rel = os.path.relpath(caminho, RAPIDO).replace(os.sep, "/")
            impressao = sha(caminho)[:6]
            # o mesmo arquivo pode estar em rapido/ e em rapido/teste/: ids diferentes
            id_ = f"{PREFIXO}{'teste-' if so_teste else ''}{slug(base, 40)}-{impressao}"
            anterior = registro.get(rel)
            if anterior and anterior.get("id") == id_:
                inicio = datetime.datetime.fromisoformat(anterior["inicio"])
            else:
                inicio = agora
                mudancas.append(f"nova: {rel}")
            fim = inicio + datetime.timedelta(hours=HORAS_NO_AR)
            txt = os.path.join(pasta, base + ".txt")
            pdf = next((os.path.join(pasta, n) for n in nomes
                        if os.path.splitext(n)[0] == base and os.path.splitext(n)[1].lower() == ".pdf"), None)
            if agora >= fim:
                for extra in (caminho, txt, pdf):
                    if extra and os.path.exists(extra):
                        os.remove(extra)
                mudancas.append(f"saiu (24 h): {rel}")
                continue

            # "Etiqueta - Título" no nome do arquivo; sem o " - ", tudo vira título
            if " - " in base:
                etiqueta, titulo = (x.strip() for x in base.split(" - ", 1))
            else:
                etiqueta, titulo = "Novidade", base.strip()
            titulo = re.sub(r"[_]+", " ", titulo)
            item_id_arq = f"{PREFIXO}{slug(base, 40)}-{impressao}"
            midia = None
            if not so_pdf:
                midia = item_id_arq + ext.lower()
                shutil.copyfile(caminho, os.path.join(ARQUIVOS, midia))
            anexo = None
            if pdf:
                anexo = f"{PREFIXO}{slug(base, 40)}-{sha(pdf)[:6]}.pdf"
                shutil.copyfile(pdf, os.path.join(ARQUIVOS, anexo))

            item = {
                "id": id_,
                "etiqueta": etiqueta[:30],
                "titulo": titulo[:90],
                "texto": ler_texto(txt)[:700],
                "midia": {"arquivo": f"arquivos/{midia}"} if midia else None,
                "inicio": inicio.strftime("%Y-%m-%dT%H:%M"),
                "fim": fim.strftime("%Y-%m-%dT%H:%M"),
            }
            if not item["texto"]:
                del item["texto"]
            if not item["midia"]:
                del item["midia"]
            if anexo:
                # "link" é para as versões antigas (até 1.2.3): baixam o PDF em vez de abrir
                item["botao"] = {"texto": "Abrir o PDF", "arquivo": f"arquivos/{anexo}",
                                 "link": RAW + "arquivos/" + urllib.parse.quote(anexo)}
            elif etiqueta.lower().startswith("oferta"):
                item["botao"] = {"texto": "Abrir o Omni de Leads", "sistema": "omni"}
            if so_teste:
                item["somenteTeste"] = True
            itens.append(item)
            novo_registro[rel] = {"id": id_, "inicio": inicio.isoformat(timespec="minutes")}

    # cópias de mídia que não servem mais
    usados = {os.path.basename(i["midia"]["arquivo"]) for i in itens if "midia" in i}
    usados |= {os.path.basename(i["botao"]["arquivo"]) for i in itens if "arquivo" in i.get("botao", {})}
    for nome in os.listdir(ARQUIVOS):
        if nome.startswith(PREFIXO) and nome not in usados:
            os.remove(os.path.join(ARQUIVOS, nome))

    # junta com as novidades feitas à mão (essas não são tocadas)
    mural = ler_json(JSON_MURAL, {"avisos": [], "novidades": []})
    manuais = [n for n in mural.get("novidades", []) if not str(n.get("id", "")).startswith(PREFIXO)]
    itens.sort(key=lambda i: i["inicio"], reverse=True)   # a mais nova primeiro
    mural["novidades"] = itens + manuais

    # avisos.txt manda na faixa de avisos (não expira)
    arq_avisos = os.path.join(RAPIDO, "avisos.txt")
    if os.path.exists(arq_avisos):
        linhas = [l.strip() for l in ler_texto(arq_avisos).splitlines()]
        mural["avisos"] = [l[:200] for l in linhas if l and not l.startswith("#")][:10]

    alterou = gravar_json(JSON_MURAL, mural)
    alterou = gravar_json(REGISTRO, novo_registro) or alterou
    for m in mudancas:
        print(m)
    print("mural atualizado" if alterou else "nada mudou")
    return alterou


if __name__ == "__main__":
    agora = None
    if len(sys.argv) > 1:   # para testar: mural_rapido.py 2026-12-11T15:00
        agora = datetime.datetime.fromisoformat(sys.argv[1])
    main(agora)
