#!/usr/bin/env python3
"""
Empacota e publica uma versão do Navegador Conx Vendas.

  python3 ferramentas-dev/publicar.py teste "Novidade 1" "Novidade 2"
      -> gera o pacote da versão do código, grava em atualizacoes/pacotes/
         e aponta atualizacoes/teste/versao.json para ele

  python3 ferramentas-dev/publicar.py promover
      -> copia atualizacoes/teste/versao.json para atualizacoes/estavel/
         (a versão testada vai para o escritório inteiro)

  python3 ferramentas-dev/publicar.py estavel "Novidade"
      -> publica direto no canal estável (e no teste, para não ficar para trás)

Depois: git add atualizacoes CHANGELOG.md && git commit && git push.
Os computadores baixam de
https://raw.githubusercontent.com/DevConxVendas/navegador-conx-vendas/main/atualizacoes/<canal>/versao.json

Também gera em dist/ o kit completo para pendrive (com o acesso do gestor,
que NUNCA vai para o repositório).
"""
import datetime
import hashlib
import json
import os
import re
import shutil
import sys
import zipfile

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
KIT = os.path.join(RAIZ, "kit")
ATUAL = os.path.join(RAIZ, "atualizacoes")
DIST = os.path.join(RAIZ, "dist")
PASTA_NO_ZIP = "Navegador-Conx-Vendas"

# nunca entram no pacote público
FORA_DO_PACOTE = {os.path.join("programa", "gestor-padrao.json")}
PASTAS_FORA = {"componentes", "__pycache__"}


def versao_do_codigo():
    fonte = open(os.path.join(KIT, "programa", "fonte", "PortalConx.cs"), encoding="utf-8-sig").read()
    m = re.search(r'AssemblyFileVersion\("(\d+)\.(\d+)\.(\d+)', fonte)
    if not m:
        sys.exit("Não achei AssemblyFileVersion no código.")
    return ".".join(m.groups())


def montar_zip(destino, incluir_gestor):
    os.makedirs(os.path.dirname(destino), exist_ok=True)
    with zipfile.ZipFile(destino, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for pasta, subpastas, arquivos in os.walk(KIT):
            subpastas[:] = sorted(d for d in subpastas if d not in PASTAS_FORA)
            for nome in sorted(arquivos):
                cheio = os.path.join(pasta, nome)
                rel = os.path.relpath(cheio, KIT)
                if rel in FORA_DO_PACOTE and not incluir_gestor:
                    continue
                info = zipfile.ZipInfo(os.path.join(PASTA_NO_ZIP, rel).replace(os.sep, "/"), (2026, 1, 1, 0, 0, 0))
                info.compress_type = zipfile.ZIP_DEFLATED
                info.external_attr = 0o644 << 16
                with open(cheio, "rb") as f:
                    z.writestr(info, f.read())


def sha256(caminho):
    h = hashlib.sha256()
    with open(caminho, "rb") as f:
        for bloco in iter(lambda: f.read(1 << 20), b""):
            h.update(bloco)
    return h.hexdigest()


def gravar_versao(canal, dados):
    os.makedirs(os.path.join(ATUAL, canal), exist_ok=True)
    with open(os.path.join(ATUAL, canal, "versao.json"), "w", encoding="utf-8") as f:
        json.dump(dados, f, ensure_ascii=False, indent=2)
        f.write("\n")


def publicar(canal, notas):
    v = versao_do_codigo()
    nome = f"Navegador-Conx-Vendas-{v}.zip"
    pacote = os.path.join(ATUAL, "pacotes", nome)
    montar_zip(pacote, incluir_gestor=False)
    dados = {
        # 4 partes (1.1.1.0): o atualizador da 1.1.0 compara com a versão do arquivo .exe, que tem 4 partes
        "versao": v + ".0",
        "pacote": f"pacotes/{nome}",
        "sha256": sha256(pacote),
        "tamanho": os.path.getsize(pacote),
        "data": datetime.date.today().isoformat(),
        "notas": notas,
    }
    gravar_versao("teste", dados)
    if canal == "estavel":
        gravar_versao("estavel", dados)
    # kit completo para pendrive (fica só em dist/, ignorado pelo git)
    gestor = os.path.join(KIT, "programa", "gestor-padrao.json")
    kit = os.path.join(DIST, f"Navegador-Conx-Vendas-{v}-kit-pendrive.zip")
    montar_zip(kit, incluir_gestor=os.path.exists(gestor))
    print(f"Versão {v} publicada no canal {'estável e teste' if canal == 'estavel' else 'teste'}.")
    print(f"  pacote: {pacote} ({dados['tamanho'] / 1048576:.1f} MB, sha256 {dados['sha256'][:12]}...)")
    print(f"  kit pendrive: {kit}{'' if os.path.exists(gestor) else '  (SEM acesso do gestor: gestor-padrao.json não encontrado)'}")


def promover():
    origem = os.path.join(ATUAL, "teste", "versao.json")
    dados = json.load(open(origem, encoding="utf-8"))
    gravar_versao("estavel", dados)
    print(f"Versão {dados['versao']} promovida para o canal estável.")


if __name__ == "__main__":
    if len(sys.argv) < 2 or sys.argv[1] not in ("teste", "estavel", "promover"):
        print(__doc__)
        sys.exit(1)
    if sys.argv[1] == "promover":
        promover()
    else:
        publicar(sys.argv[1], sys.argv[2:])
