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

Também gera em dist/ (nunca vai para o repositório):
  Navegador Conx Vendas <versão>.<dev|stable>.zip          kit, SEM senha do gestor (pode enviar)
  Navegador Conx Vendas <versão>.<dev|stable> instalador.zip  .exe zipado, SEM senha do gestor (pode enviar)
  Navegador Conx Vendas <versão>.<dev|stable> gestor.zip    kit COM a senha do gestor (só pendrive)
  Navegador Conx Vendas <versão>.<dev|stable> gestor instalador.zip  .exe COM a senha (só pendrive)
Sem a senha embutida, quem instala cria o acesso do gestor daquele computador.

  python3 ferramentas-dev/publicar.py instaladores estavel
      -> gera só os instaladores (dist/) da versão publicada no canal
         (estavel ou teste), a partir do pacote dela, com o instalar.ps1 atual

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
    m = re.search(r'AssemblyFileVersion\("(\d+)\.(\d+)\.(\d+)(?:\.(\d+))?', fonte)
    if not m:
        sys.exit("Não achei AssemblyFileVersion no código.")
    partes = [p for p in m.groups() if p is not None]
    if len(partes) == 4 and partes[3] == "0":
        partes = partes[:3]
    return ".".join(partes)   # 1.2.5 ou 1.2.5.1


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


def nome_dist(v, canal, ext, extra=""):
    return os.path.join(DIST, f"Navegador Conx Vendas {v}.{SUFIXO[canal]}{extra}.{ext}")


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


def gerar_exe(v, canal, com_gestor):
    """Gera o .exe e o entrega zipado (navegadores e chats costumam barrar .exe solto)."""
    if not shutil.which("makensis"):
        print("  (instalador .exe não gerado: instale o NSIS, 'apt install nsis')")
        return None
    extra = " gestor" if com_gestor else ""
    exe = nome_dist(v, canal, "exe", extra)
    os.makedirs(DIST, exist_ok=True)
    marca = os.path.join(DIST, "canal-do-kit.txt")
    with open(marca, "w") as f:
        f.write(SUFIXO[canal])
    geral = os.path.join(RAIZ, "seguranca", "gestor-override.json")
    cmd = ["makensis", "-V2", f"-DVERSAO={v}", f"-DSUFIXO={SUFIXO[canal]}", f"-DCANALTXT={marca}",
           f"-DKIT={KIT}", f"-DSAIDA={exe}"]
    if not com_gestor:
        cmd.append("-DSEMGESTOR")
    if os.path.exists(geral):
        cmd.append(f"-DSENHAGERAL={geral}")
    subprocess.run(cmd + [NSI], check=True)
    os.remove(marca)
    assinado = assinar(exe)
    pacote = nome_dist(v, canal, "zip", extra + " instalador")
    with zipfile.ZipFile(pacote, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        z.write(exe, os.path.basename(exe))
    os.remove(exe)
    return pacote, assinado


def gerar_instaladores(v, canal):
    """Kits e instaladores .exe (ficam só em dist/, ignorado pelo git)."""
    gestor = os.path.join(KIT, "programa", "gestor-padrao.json")
    marca = {"canal-do-kit.txt": SUFIXO[canal]}
    geral = os.path.join(RAIZ, "seguranca", "gestor-override.json")
    if os.path.exists(geral):   # senha geral publicada: vai junto para instalar sem internet (já é pública no GitHub)
        marca["senha-geral.json"] = open(geral, "rb").read()
    gerados = [nome_dist(v, canal, "zip")]
    montar_zip(gerados[0], incluir_gestor=False, extras=marca)
    gerados.append(gerar_exe(v, canal, com_gestor=False))
    if os.path.exists(gestor):
        montar_zip(nome_dist(v, canal, "zip", " gestor"), incluir_gestor=True, extras=marca)
        gerados.append(nome_dist(v, canal, "zip", " gestor"))
        gerados.append(gerar_exe(v, canal, com_gestor=True))
    return gerados


def instaladores_do_canal(canal):
    """Instaladores da versão publicada no canal, montados a partir do próprio pacote dela."""
    global KIT
    import tempfile
    dados = json.load(open(os.path.join(ATUAL, canal, "versao.json"), encoding="utf-8"))
    v = re.sub(r"\.0$", "", dados["versao"])
    kit_atual = KIT
    with tempfile.TemporaryDirectory() as tmp:
        with zipfile.ZipFile(os.path.join(ATUAL, dados["pacote"])) as z:
            z.extractall(tmp)
        kit = os.path.join(tmp, PASTA_NO_ZIP)
        # o instalador mais novo (perguntas e acesso do gestor); o programa é o da versão publicada
        shutil.copyfile(os.path.join(kit_atual, "instalar.ps1"), os.path.join(kit, "instalar.ps1"))
        g = os.path.join(kit_atual, "programa", "gestor-padrao.json")
        if os.path.exists(g):
            shutil.copyfile(g, os.path.join(kit, "programa", "gestor-padrao.json"))
        KIT = kit
        try:
            gerados = gerar_instaladores(v, canal)
            print(f"Instaladores da versão {v}.{SUFIXO[canal]} (canal {canal}):")
            mostrar(gerados)
        finally:
            KIT = kit_atual


def publicar(canal, notas):
    v = versao_do_codigo()
    nome = nome_pacote(v, canal)
    pacote = os.path.join(ATUAL, "pacotes", nome)
    montar_zip(pacote, incluir_gestor=False)
    dados = {
        # 4 partes (1.1.1.0): o atualizador da 1.1.0 compara com a versão do arquivo .exe, que tem 4 partes
        "versao": v if v.count(".") == 3 else v + ".0",
        "pacote": f"pacotes/{nome}",
        "sha256": sha256(pacote),
        "tamanho": os.path.getsize(pacote),
        "data": datetime.date.today().isoformat(),
        "notas": notas,
    }
    gravar_versao("teste", dados)
    if canal == "estavel":
        gravar_versao("estavel", dados)
    gerados = gerar_instaladores(v, canal)
    print(f"Versão {v}.{SUFIXO[canal]} publicada no canal {'estável e teste' if canal == 'estavel' else 'teste'}.")
    print(f"  pacote: {pacote} ({dados['tamanho'] / 1048576:.1f} MB, sha256 {dados['sha256'][:12]}...)")
    mostrar(gerados)


def mostrar(gerados):
    gestor = os.path.join(KIT, "programa", "gestor-padrao.json")
    for g in gerados:
        if isinstance(g, tuple):
            print(f"  {os.path.basename(g[0])} ({'assinado' if g[1] else 'sem assinatura'})")
        elif g:
            print(f"  {os.path.basename(g)}")
    if not os.path.exists(gestor):
        print("  (versões 'gestor' não geradas: gestor-padrao.json não encontrado)")


def promover():
    """A versão testada vai para o estável: mesmo conteúdo, nomes .stable."""
    dados = json.load(open(os.path.join(ATUAL, "teste", "versao.json"), encoding="utf-8"))
    v = re.sub(r"\.0$", "", dados["versao"])
    origem = os.path.join(ATUAL, dados["pacote"])
    nome = nome_pacote(v, "estavel")
    if os.path.basename(origem) != nome:
        shutil.copyfile(origem, os.path.join(ATUAL, "pacotes", nome))
    dados["pacote"] = f"pacotes/{nome}"
    gravar_versao("estavel", dados)
    for extra in ("", " instalador", " gestor", " gestor instalador"):
        dev = nome_dist(v, "teste", "zip", extra)
        if os.path.exists(dev):
            shutil.copyfile(dev, nome_dist(v, "estavel", "zip", extra))
    print(f"Versão {v}.stable promovida para o canal estável (pacote {nome}).")


if __name__ == "__main__":
    if len(sys.argv) < 2 or sys.argv[1] not in ("teste", "estavel", "promover", "instaladores"):
        print(__doc__)
        sys.exit(1)
    if sys.argv[1] == "instaladores":
        instaladores_do_canal(sys.argv[2] if len(sys.argv) > 2 else "estavel")
    elif sys.argv[1] == "promover":
        promover()
    else:
        publicar(sys.argv[1], sys.argv[2:])
