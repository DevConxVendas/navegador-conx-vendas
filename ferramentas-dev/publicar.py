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

Também gera em dist/ (com o acesso do gestor, que NUNCA vai para o repositório):
  Navegador Conx Vendas <versão>.<dev|stable>.zip   kit para pendrive
  Navegador Conx Vendas <versão>.<dev|stable>.exe   instalador de um arquivo só

Nomes: .dev = canal teste, .stable = canal estável.

Assinatura (opcional): com as variáveis ASSINAR_PFX (caminho do certificado
.pfx) e ASSINAR_SENHA definidas, o .exe sai assinado (osslsigncode).
"""
import datetime
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import zipfile

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
KIT = os.path.join(RAIZ, "kit")
ATUAL = os.path.join(RAIZ, "atualizacoes")
DIST = os.path.join(RAIZ, "dist")
PASTA_NO_ZIP = "Navegador-Conx-Vendas"
SUFIXO = {"teste": "dev", "estavel": "stable"}
NSI = os.path.join(RAIZ, "ferramentas-dev", "instalador.nsi")

# nunca entram no pacote público
FORA_DO_PACOTE = {os.path.join("programa", "gestor-padrao.json")}
PASTAS_FORA = {"componentes", "__pycache__"}


def versao_do_codigo():
    fonte = open(os.path.join(KIT, "programa", "fonte", "PortalConx.cs"), encoding="utf-8-sig").read()
    m = re.search(r'AssemblyFileVersion\("(\d+)\.(\d+)\.(\d+)', fonte)
    if not m:
        sys.exit("Não achei AssemblyFileVersion no código.")
    return ".".join(m.groups())


def montar_zip(destino, incluir_gestor, extras=None):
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
        for rel, conteudo in (extras or {}).items():
            info = zipfile.ZipInfo(f"{PASTA_NO_ZIP}/{rel}", (2026, 1, 1, 0, 0, 0))
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = 0o644 << 16
            z.writestr(info, conteudo)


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


def nome_pacote(v, canal):
    return f"Navegador-Conx-Vendas-{v}.{SUFIXO[canal]}.zip"


def nome_dist(v, canal, ext):
    return os.path.join(DIST, f"Navegador Conx Vendas {v}.{SUFIXO[canal]}.{ext}")


def assinar(arquivo):
    pfx, senha = os.environ.get("ASSINAR_PFX"), os.environ.get("ASSINAR_SENHA")
    if not pfx:
        return False
    tmp = arquivo + ".assinado"
    subprocess.run(["osslsigncode", "sign", "-pkcs12", pfx, "-pass", senha or "",
                    "-n", "Navegador Conx Vendas", "-i", "https://github.com/DevConxVendas/navegador-conx-vendas",
                    "-t", "http://timestamp.digicert.com", "-in", arquivo, "-out", tmp], check=True)
    os.replace(tmp, arquivo)
    return True


def gerar_exe(v, canal):
    if not shutil.which("makensis"):
        print("  (instalador .exe não gerado: instale o NSIS, 'apt install nsis')")
        return None
    saida = nome_dist(v, canal, "exe")
    os.makedirs(DIST, exist_ok=True)
    marca = os.path.join(DIST, "canal-do-kit.txt")
    with open(marca, "w") as f:
        f.write(SUFIXO[canal])
    subprocess.run(["makensis", "-V2", f"-DVERSAO={v}", f"-DSUFIXO={SUFIXO[canal]}", f"-DCANALTXT={marca}",
                    f"-DKIT={KIT}", f"-DSAIDA={saida}", NSI], check=True)
    os.remove(marca)
    return saida, assinar(saida)


def publicar(canal, notas):
    v = versao_do_codigo()
    nome = nome_pacote(v, canal)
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
    # kit completo para pendrive e instalador .exe (ficam só em dist/, ignorado pelo git)
    gestor = os.path.join(KIT, "programa", "gestor-padrao.json")
    kit = nome_dist(v, canal, "zip")
    montar_zip(kit, incluir_gestor=os.path.exists(gestor), extras={"canal-do-kit.txt": SUFIXO[canal]})
    exe = gerar_exe(v, canal)
    print(f"Versão {v}.{SUFIXO[canal]} publicada no canal {'estável e teste' if canal == 'estavel' else 'teste'}.")
    print(f"  pacote: {pacote} ({dados['tamanho'] / 1048576:.1f} MB, sha256 {dados['sha256'][:12]}...)")
    print(f"  kit pendrive: {kit}{'' if os.path.exists(gestor) else '  (SEM acesso do gestor: gestor-padrao.json não encontrado)'}")
    if exe:
        print(f"  instalador: {exe[0]} ({'assinado' if exe[1] else 'sem assinatura'})")


def promover():
    """A versão testada vai para o estável: mesmo conteúdo, nomes .stable."""
    dados = json.load(open(os.path.join(ATUAL, "teste", "versao.json"), encoding="utf-8"))
    v = ".".join(dados["versao"].split(".")[:3])
    origem = os.path.join(ATUAL, dados["pacote"])
    nome = nome_pacote(v, "estavel")
    if os.path.basename(origem) != nome:
        shutil.copyfile(origem, os.path.join(ATUAL, "pacotes", nome))
    dados["pacote"] = f"pacotes/{nome}"
    gravar_versao("estavel", dados)
    for ext in ("zip", "exe"):
        dev = nome_dist(v, "teste", ext)
        if os.path.exists(dev):
            shutil.copyfile(dev, nome_dist(v, "estavel", ext))
    print(f"Versão {v}.stable promovida para o canal estável (pacote {nome}).")


if __name__ == "__main__":
    if len(sys.argv) < 2 or sys.argv[1] not in ("teste", "estavel", "promover"):
        print(__doc__)
        sys.exit(1)
    if sys.argv[1] == "promover":
        promover()
    else:
        publicar(sys.argv[1], sys.argv[2:])
