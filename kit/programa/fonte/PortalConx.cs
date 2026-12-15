﻿// =====================================================================
//  NAVEGADOR CONX VENDAS - aplicativo do corretor
//  Janela única: menu lateral + sistemas, navegador com abas e arquivos
//  abertos dentro do aplicativo.
//
//  Compilado no próprio computador pelo instalador, com o compilador
//  que já vem no Windows (.NET Framework 4.x, C# 5).
//  Motor dos sites: Microsoft Edge WebView2 (já vem no Windows 11).
//
//  Modos:
//    PortalConxVendas.exe                  -> tela "Quem está usando?" (+ área do gestor)
//    PortalConxVendas.exe --perfil "Nome"  -> portal do corretor
// =====================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: AssemblyTitle("Navegador Conx Vendas")]
[assembly: AssemblyDescription("Navegador Conx Vendas")]
[assembly: AssemblyProduct("Navegador Conx Vendas")]
[assembly: AssemblyCompany("Conx Vendas")]
[assembly: AssemblyVersion("1.2.6.7")]
[assembly: AssemblyFileVersion("1.2.6.7")]

namespace PortalConx
{
    static class Programa
    {
        public const string Raiz = @"C:\PortalConx";
        public const string Host = "portal.conx";
        public const string Origem = "https://portal.conx/";
        public const string PaginaInicialWeb = "https://www.google.com/";
        public static readonly Color CorFundo = Color.FromArgb(246, 242, 236);
        public static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
        static Mutex mutex;

        public static string PastaApp { get { return Path.Combine(Raiz, "app"); } }

        // recursos ligados/desligados por versão (app\recursos.json, ex.: {"simulador": false}); sem o arquivo, tudo ligado
        static Dictionary<string, object> recursos;
        public static Dictionary<string, object> Recursos
        {
            get
            {
                if (recursos == null)
                {
                    try { recursos = Json.Deserialize<Dictionary<string, object>>(File.ReadAllText(Path.Combine(PastaApp, "recursos.json"), Encoding.UTF8)); }
                    catch { }
                    if (recursos == null) recursos = new Dictionary<string, object>();
                }
                return recursos;
            }
        }
        public static bool Recurso(string nome) { object v; return !Recursos.TryGetValue(nome, out v) || !(v is bool) || (bool)v; }
        public static string Versao
        {
            get { Version v = Assembly.GetExecutingAssembly().GetName().Version; return v.Major + "." + v.Minor + "." + v.Build + (v.Revision > 0 ? "." + v.Revision : ""); }
        }
        // versão com o canal: 1.2.1.dev (ainda em teste) ou 1.2.1.stable (já liberada para o escritório)
        public static string VersaoExibida { get { return Versao + "." + Atualizacao.SufixoVersao(); } }
        public static string PastaDados { get { return Path.Combine(Raiz, "dados"); } }
        public static string PastaLocal
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PortalConx"); }
        }

        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);

        [STAThread]
        static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            Json.MaxJsonLength = 8 * 1024 * 1024;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Erro(e.Exception); };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { Erro(e.ExceptionObject as Exception); };

            string nome = null;
            bool reinicio = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--perfil" && i + 1 < args.Length) nome = args[i + 1];
                if (args[i] == "--reinicio") reinicio = true;
            }

            bool dono;
            mutex = new Mutex(false, "Local\\PortalConx");
            try { dono = mutex.WaitOne(reinicio ? 20000 : 0); }
            catch (AbandonedMutexException) { dono = true; }
            if (!dono) { TrazerParaFrente(); return; }

            try
            {
                try { CoreWebView2Environment.GetAvailableBrowserVersionString(); }
                catch (Exception)
                {
                    MessageBox.Show("Falta o componente Microsoft Edge WebView2 neste computador.\n\n" +
                        "Peça ao responsável para rodar o instalador do Navegador Conx Vendas novamente.",
                        "Navegador Conx Vendas", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                Atualizacao.ConferirEstavelAoAbrir();
                if (nome != null) nome = Nomes.Limpar(nome);
                Form f;
                if (string.IsNullOrEmpty(nome) || nome.Replace(" ", "").Length < 2) f = new FormEntrada();
                else f = new FormPrincipal(nome);
                Application.Run(f);
            }
            finally
            {
                try { mutex.ReleaseMutex(); } catch { }
            }
        }

        public static void Reiniciar(string nome)
        {
            string a = "--reinicio";
            if (!string.IsNullOrEmpty(nome)) a += " --perfil \"" + nome.Replace("\"", "") + "\"";
            try { mutex.ReleaseMutex(); } catch { }
            Process.Start(Application.ExecutablePath, a);
            Application.Exit();
        }

        static void TrazerParaFrente()
        {
            try
            {
                Process atual = Process.GetCurrentProcess();
                foreach (Process p in Process.GetProcessesByName(atual.ProcessName))
                {
                    if (p.Id == atual.Id || p.MainWindowHandle == IntPtr.Zero) continue;
                    if (IsIconic(p.MainWindowHandle)) ShowWindow(p.MainWindowHandle, 9);
                    SetForegroundWindow(p.MainWindowHandle);
                    break;
                }
            }
            catch { }
        }

        public static void Registrar(string msg)
        {
            try
            {
                Directory.CreateDirectory(PastaLocal);
                File.AppendAllText(Path.Combine(PastaLocal, "registro.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }

        public static void Erro(Exception ex)
        {
            Registrar("ERRO: " + (ex == null ? "(desconhecido)" : ex.ToString()));
            try
            {
                MessageBox.Show("Algo deu errado no Navegador Conx Vendas.\n\nFeche e abra de novo. Se continuar, chame o suporte.\n\n" +
                    (ex == null ? "" : ex.Message), "Navegador Conx Vendas", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch { }
        }

        public static void Icone(Form f)
        {
            try { f.Icon = new Icon(Path.Combine(Raiz, "conx.ico")); } catch { }
        }

        public static async Task<CoreWebView2Environment> Ambiente(string pasta)
        {
            Directory.CreateDirectory(pasta);
            CoreWebView2EnvironmentOptions op = new CoreWebView2EnvironmentOptions();
            op.Language = "pt-BR";
            // sistemas em segundo plano (Omni de Leads, WhatsApp) continuam recebendo notificações
            op.AdditionalBrowserArguments = "--disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows";
            return await CoreWebView2Environment.CreateAsync(null, pasta, op);
        }

        // páginas do próprio portal: recebem a configuração antes de carregar
        public static async Task PrepararInterno(CoreWebView2 c)
        {
            c.SetVirtualHostNameToFolderMapping(Host, PastaApp, CoreWebView2HostResourceAccessKind.Allow);
            c.Settings.AreDevToolsEnabled = false;
            c.Settings.AreDefaultContextMenusEnabled = false;
            c.Settings.IsZoomControlEnabled = false;
            c.Settings.IsStatusBarEnabled = false;
            await c.AddScriptToExecuteOnDocumentCreatedAsync(
                "if (location.origin === 'https://portal.conx') { window.CONFIG = " + Config.Texto() +
                "; window.VERSAO_APP = " + Json.Serialize(VersaoExibida) + "; window.RECURSOS = " + Json.Serialize(Recursos) + "; }");
        }

        public static Dictionary<string, object> Ler(CoreWebView2WebMessageReceivedEventArgs e)
        {
            try { return Json.Deserialize<Dictionary<string, object>>(e.WebMessageAsJson); }
            catch { return null; }
        }

        public static string S(Dictionary<string, object> d, string k)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null) return Convert.ToString(v, CultureInfo.InvariantCulture);
            return "";
        }

        public static bool B(Dictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return false;
            if (v is bool) return (bool)v;
            return Convert.ToString(v, CultureInfo.InvariantCulture).ToLowerInvariant() == "true";
        }

        public static bool Interno(CoreWebView2WebMessageReceivedEventArgs e)
        {
            return e.Source != null && e.Source.StartsWith(Origem, StringComparison.OrdinalIgnoreCase);
        }

        public static void Responder(object s, object msg)
        {
            CoreWebView2 c = s as CoreWebView2;
            try { if (c != null) c.PostWebMessageAsJson(Json.Serialize(msg)); } catch { }
        }
    }

    // ------------------------------------------------------------------
    //  Configuração do escritório (sistemas, avisos, ajuda)
    //  padrão: app\config-padrao.json | editada pelo gestor: dados\config.json
    // ------------------------------------------------------------------
    static class Config
    {
        static string Editada { get { return Path.Combine(Programa.PastaDados, "config.json"); } }
        static string Padrao { get { return Path.Combine(Programa.PastaApp, "config-padrao.json"); } }

        public static readonly string[] Icones = { "casa", "nuvem", "pessoas", "play", "conversa", "sino", "lista",
            "globo", "pasta", "documento", "calculadora", "grafico", "calendario", "mapa", "estrela", "chave" };
        static readonly string[] Reservados = { "inicio", "arquivos", "navegador", "simulador" };

        public static Dictionary<string, object> Ler()
        {
            foreach (string arq in new[] { Editada, Padrao })
            {
                try
                {
                    if (!File.Exists(arq)) continue;
                    var d = Programa.Json.Deserialize<Dictionary<string, object>>(File.ReadAllText(arq, Encoding.UTF8));
                    string erro;
                    var limpo = Validar(d, out erro);
                    if (limpo != null) return limpo;
                    Programa.Registrar("config inválida em " + arq + ": " + erro);
                }
                catch (Exception ex) { Programa.Registrar("config " + arq + ": " + ex.Message); }
            }
            var vazio = new Dictionary<string, object>();
            vazio["sistemas"] = new List<object>();
            vazio["avisos"] = new List<object>();
            vazio["whatsappSuporte"] = "";
            vazio["mensagemAjuda"] = "Chame a coordenação ou o responsável pelo suporte.";
            return vazio;
        }

        public static string Texto() { return Programa.Json.Serialize(Ler()); }

        public static List<Dictionary<string, object>> Sistemas(Dictionary<string, object> cfg)
        {
            var r = new List<Dictionary<string, object>>();
            object v;
            if (cfg != null && cfg.TryGetValue("sistemas", out v) && v is System.Collections.IEnumerable)
                foreach (object o in (System.Collections.IEnumerable)v)
                {
                    var d = o as Dictionary<string, object>;
                    if (d != null) r.Add(d);
                }
            return r;
        }

        public static Dictionary<string, object> Sistema(Dictionary<string, object> cfg, string id)
        {
            return Sistemas(cfg).FirstOrDefault(x => Programa.S(x, "id") == id);
        }

        static string Corta(string s, int max) { s = (s ?? "").Trim(); return s.Length > max ? s.Substring(0, max) : s; }

        // confere tudo o que o gestor mandou antes de gravar
        public static Dictionary<string, object> Validar(Dictionary<string, object> d, out string erro)
        {
            erro = null;
            if (d == null) { erro = "configuração vazia"; return null; }
            var saida = new Dictionary<string, object>();
            var lista = new List<object>();
            var ids = new HashSet<string>();
            var entrada = Sistemas(d);
            if (entrada.Count > 40) { erro = "no máximo 40 sistemas"; return null; }

            foreach (var s in entrada)
            {
                string nome = Corta(Programa.S(s, "nome"), 40);
                string link = Corta(Programa.S(s, "link"), 600);
                if (nome.Length == 0) { erro = "há um sistema sem nome"; return null; }
                Uri u;
                if (!Uri.TryCreate(link, UriKind.Absolute, out u) || u.Scheme != "https")
                { erro = "o link de \"" + nome + "\" precisa começar com https://"; return null; }
                string id = Regex.Replace(Programa.S(s, "id").ToLowerInvariant(), "[^a-z0-9-]", "");
                if (id.Length == 0) id = Nomes.Apelido(nome);
                if (id.Length > 30) id = id.Substring(0, 30).Trim('-');
                if (Reservados.Contains(id) || id.StartsWith("web-")) id = "s-" + id;
                string baseId = id; int n = 2;
                while (ids.Contains(id)) id = baseId + "-" + (n++);
                ids.Add(id);
                string icone = Programa.S(s, "icone");
                if (!Icones.Contains(icone)) icone = "globo";
                var x = new Dictionary<string, object>();
                x["id"] = id;
                x["nome"] = nome;
                x["descricao"] = Corta(Programa.S(s, "descricao"), 60);
                x["icone"] = icone;
                x["link"] = u.AbsoluteUri;
                x["pai"] = Regex.Replace(Programa.S(s, "pai").ToLowerInvariant(), "[^a-z0-9-]", "");
                x["abrirFora"] = Programa.B(s, "abrirFora");
                x["abrirAoEntrar"] = Programa.B(s, "abrirAoEntrar");
                lista.Add(x);
            }
            // "fica abaixo de": só um nível, e o pai precisa existir
            var principais = new HashSet<string>(lista.Cast<Dictionary<string, object>>()
                .Where(x => (string)x["pai"] == "").Select(x => (string)x["id"]));
            foreach (Dictionary<string, object> x in lista)
                if ((string)x["pai"] != "" && (!principais.Contains((string)x["pai"]) || (string)x["pai"] == (string)x["id"])) x["pai"] = "";

            saida["sistemas"] = lista;
            var avisos = new List<object>();
            object av;
            if (d.TryGetValue("avisos", out av) && av is System.Collections.IEnumerable && !(av is string))
                foreach (object o in (System.Collections.IEnumerable)av)
                {
                    string t = Corta(Convert.ToString(o, CultureInfo.InvariantCulture), 200);
                    if (t.Length > 0 && avisos.Count < 10) avisos.Add(t);
                }
            saida["avisos"] = avisos;
            saida["whatsappSuporte"] = Corta(Regex.Replace(Programa.S(d, "whatsappSuporte"), "[^0-9]", ""), 15);
            string msg = Corta(Programa.S(d, "mensagemAjuda"), 400);
            saida["mensagemAjuda"] = msg.Length > 0 ? msg : "Chame a coordenação ou o responsável pelo suporte.";
            return saida;
        }

        public static bool Salvar(Dictionary<string, object> d, out string erro)
        {
            var limpo = Validar(d, out erro);
            if (limpo == null) return false;
            try
            {
                Directory.CreateDirectory(Programa.PastaDados);
                File.WriteAllText(Editada, Programa.Json.Serialize(limpo), new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex) { erro = "não consegui gravar: " + ex.Message; return false; }
        }

        public static void Restaurar()
        {
            try { if (File.Exists(Editada)) File.Delete(Editada); } catch { }
        }
    }

    // ------------------------------------------------------------------
    //  Atualizações (o atualizador roda como SYSTEM; aqui só consultamos e acionamos)
    // ------------------------------------------------------------------
    static class Mural
    {
        const string PadraoBase = "https://raw.githubusercontent.com/DevConxVendas/navegador-conx-vendas/main/novidades/";
        public const string HostMidia = "midia.conx";
        static readonly string[] Extensoes = { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".mp4", ".webm" };

        public static string PastaMidia
        {
            get { string p = Path.Combine(Programa.PastaLocal, "midia"); Directory.CreateDirectory(p); return p; }
        }

        // mesmo endereço das atualizações, trocando a pasta
        static string Base()
        {
            try
            {
                var d = Programa.Json.Deserialize<Dictionary<string, object>>(
                    File.ReadAllText(Path.Combine(Programa.Raiz, "atualizacao.json"), Encoding.UTF8));
                string b = Programa.S(d, "base");
                if (b.StartsWith("https://") && b.Contains("/atualizacoes/")) return b.Replace("/atualizacoes/", "/novidades/");
            }
            catch { }
            return PadraoBase;
        }

        public static async Task<Dictionary<string, object>> Buscar()
        {
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                string url = Base() + "novidades.json?t=" + DateTime.UtcNow.Ticks;
                string txt = await Task.Run(() =>
                {
                    using (var wc = new WebClient()) { wc.Encoding = Encoding.UTF8; return wc.DownloadString(url); }
                });
                return Programa.Json.Deserialize<Dictionary<string, object>>(txt);
            }
            catch (Exception ex) { Programa.Registrar("mural: " + ex.Message); return null; }
        }

        static string Corta(string t, int max) { t = (t ?? "").Trim(); return t.Length > max ? t.Substring(0, max) : t; }

        static DateTime? Data(string t)
        {
            DateTime d;
            if (string.IsNullOrWhiteSpace(t)) return null;
            if (DateTime.TryParse(t, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out d)) return d;
            return null;
        }

        // confere cada novidade (o arquivo vem da internet: nada é usado sem checar)
        public static List<Dictionary<string, object>> Validar(Dictionary<string, object> raw, string canal,
            Dictionary<string, object> cfg, out List<object> avisos, out bool temAvisos)
        {
            var lista = new List<Dictionary<string, object>>();
            avisos = new List<object>();
            temAvisos = false;
            object v;
            if (raw != null && raw.TryGetValue("avisos", out v) && v is System.Collections.IEnumerable && !(v is string))
            {
                temAvisos = true;
                foreach (object o in (System.Collections.IEnumerable)v)
                {
                    string t = Corta(Convert.ToString(o, CultureInfo.InvariantCulture), 200);
                    if (t.Length > 0 && avisos.Count < 10) avisos.Add(t);
                }
            }
            if (raw == null || !raw.TryGetValue("novidades", out v) || !(v is System.Collections.IEnumerable)) return lista;
            DateTime agora = DateTime.Now;
            var ids = new HashSet<string>();
            foreach (object o in (System.Collections.IEnumerable)v)
            {
                var n = o as Dictionary<string, object>;
                if (n == null) continue;
                string id = Programa.S(n, "id").ToLowerInvariant();
                if (!Regex.IsMatch(id, "^[a-z0-9-]{1,60}$") || ids.Contains(id)) continue;
                if (Programa.B(n, "somenteTeste") && canal != "teste") continue;
                DateTime? ini = Data(Programa.S(n, "inicio")), fim = Data(Programa.S(n, "fim"));
                if (ini.HasValue && agora < ini.Value) continue;
                if (fim.HasValue && agora > fim.Value) continue;
                var x = new Dictionary<string, object>();
                x["id"] = id;
                x["titulo"] = Corta(Programa.S(n, "titulo"), 90);
                x["texto"] = Corta(Programa.S(n, "texto"), 700);
                x["etiqueta"] = Corta(Programa.S(n, "etiqueta"), 30);
                x["destaque"] = Programa.B(n, "destaque");
                x["inicio"] = ini.HasValue ? ini.Value.ToString("s") : "";
                if (((string)x["titulo"]).Length == 0 && ((string)x["texto"]).Length == 0) continue;

                object m;
                if (n.TryGetValue("midia", out m) && m is Dictionary<string, object>)
                {
                    var md = (Dictionary<string, object>)m;
                    string arq = Programa.S(md, "arquivo").Replace('\\', '/');
                    string ext = Path.GetExtension(arq).ToLowerInvariant();
                    if (Regex.IsMatch(arq, "^arquivos/[A-Za-z0-9._-]{1,80}$") && Extensoes.Contains(ext))
                    {
                        var mm = new Dictionary<string, object>();
                        mm["tipo"] = ext == ".mp4" || ext == ".webm" ? "video" : "imagem";
                        mm["arquivo"] = arq;
                        mm["url"] = "";
                        x["midia"] = mm;
                    }
                }
                object bt;
                if (n.TryGetValue("botao", out bt) && bt is Dictionary<string, object>)
                {
                    var b = (Dictionary<string, object>)bt;
                    string texto = Corta(Programa.S(b, "texto"), 30);
                    string sistema = Programa.S(b, "sistema").ToLowerInvariant();
                    string link = Programa.S(b, "link");
                    string anexo = Programa.S(b, "arquivo").Replace('\\', '/');
                    Uri u;
                    var bb = new Dictionary<string, object>();
                    if (texto.Length > 0 && Regex.IsMatch(anexo, "^arquivos/[A-Za-z0-9._-]{1,80}\\.pdf$", RegexOptions.IgnoreCase))
                    {
                        // PDF baixado para o computador e aberto numa aba do Navegador
                        bb["texto"] = texto; bb["arquivo"] = anexo; bb["url"] = "";
                        if (Uri.TryCreate(link, UriKind.Absolute, out u) && u.Scheme == "https") bb["link"] = u.AbsoluteUri;
                        x["botao"] = bb;
                    }
                    else if (texto.Length > 0 && sistema.Length > 0 && (sistema == "arquivos" || sistema == "navegador" || sistema == "simulador" || Config.Sistema(cfg, sistema) != null))
                    { bb["texto"] = texto; bb["sistema"] = sistema; x["botao"] = bb; }
                    else if (texto.Length > 0 && Uri.TryCreate(link, UriKind.Absolute, out u) && u.Scheme == "https")
                    { bb["texto"] = texto; bb["link"] = u.AbsoluteUri; x["botao"] = bb; }
                }
                ids.Add(id);
                lista.Add(x);
                if (lista.Count >= 12) break;
            }
            // destaque primeiro; depois as mais recentes
            return lista.OrderByDescending(x => (bool)x["destaque"]).ThenByDescending(x => (string)x["inicio"]).ToList();
        }

        // baixa imagens e vídeos para o computador (abrem rápido e funcionam sem internet depois)
        public static async Task BaixarMidias(List<Dictionary<string, object>> lista)
        {
            string b = Base();
            foreach (var n in lista)
            {
                await BaixarAnexo(n, b);
                if (!n.ContainsKey("midia")) continue;
                var m = (Dictionary<string, object>)n["midia"];
                string nome = Path.GetFileName((string)m["arquivo"]);
                string destino = Path.Combine(PastaMidia, nome);
                try
                {
                    if (!File.Exists(destino) || new FileInfo(destino).Length == 0)
                    {
                        string tmp = destino + ".baixando";
                        string url = b + (string)m["arquivo"];
                        await Task.Run(() => { using (var wc = new WebClient()) wc.DownloadFile(url, tmp); });
                        if (File.Exists(destino)) File.Delete(destino);
                        File.Move(tmp, destino);
                    }
                    m["url"] = "https://" + HostMidia + "/" + Uri.EscapeDataString(nome);
                }
                catch (Exception ex)
                {
                    Programa.Registrar("mural, mídia " + nome + ": " + ex.Message);
                    n.Remove("midia");
                }
            }
        }

        static async Task BaixarAnexo(Dictionary<string, object> n, string b)
        {
            if (!n.ContainsKey("botao")) return;
            var bt = (Dictionary<string, object>)n["botao"];
            if (!bt.ContainsKey("arquivo")) return;
            string nome = Path.GetFileName((string)bt["arquivo"]);
            string destino = Path.Combine(PastaMidia, nome);
            try
            {
                if (!File.Exists(destino) || new FileInfo(destino).Length == 0)
                {
                    string tmp = destino + ".baixando";
                    string url = b + (string)bt["arquivo"];
                    await Task.Run(() => { using (var wc = new WebClient()) wc.DownloadFile(url, tmp); });
                    if (File.Exists(destino)) File.Delete(destino);
                    File.Move(tmp, destino);
                }
                bt["url"] = "https://" + HostMidia + "/" + Uri.EscapeDataString(nome);
            }
            catch (Exception ex)
            {
                Programa.Registrar("mural, anexo " + nome + ": " + ex.Message);
                bt.Remove("arquivo"); bt.Remove("url");
                if (!bt.ContainsKey("link")) n.Remove("botao");   // sem o PDF e sem link: some o botão
            }
        }

        // quais novidades cada corretor já viu
        static string ArqVistos(string nome)
        {
            string p = Path.Combine(Programa.PastaLocal, "vistos");
            Directory.CreateDirectory(p);
            return Path.Combine(p, Nomes.Apelido(nome) + ".json");
        }

        public static HashSet<string> LerVistos(string nome)
        {
            try { return new HashSet<string>(Programa.Json.Deserialize<List<string>>(File.ReadAllText(ArqVistos(nome), Encoding.UTF8)) ?? new List<string>()); }
            catch { return new HashSet<string>(); }
        }

        public static void SalvarVistos(string nome, HashSet<string> vistos)
        {
            try { File.WriteAllText(ArqVistos(nome), Programa.Json.Serialize(vistos.Take(300).ToList()), new UTF8Encoding(false)); }
            catch { }
        }

        public static void TocarSom()
        {
            try { using (var sp = new System.Media.SoundPlayer(Path.Combine(Programa.PastaApp, @"sons\novidade.wav"))) sp.Play(); }
            catch (Exception ex) { Programa.Registrar("som: " + ex.Message); }
        }
    }

    static class Atualizacao
    {
        const string PadraoBase = "https://raw.githubusercontent.com/DevConxVendas/navegador-conx-vendas/main/atualizacoes/";
        public const string TarefaAgora = "Navegador Conx Vendas - atualizar agora";

        static string ArqCanal { get { return Path.Combine(Programa.PastaDados, "canal.txt"); } }

        public static string Canal()
        {
            try { if (File.ReadAllText(ArqCanal, Encoding.UTF8).Trim().ToLowerInvariant() == "teste") return "teste"; }
            catch { }
            return "estavel";
        }

        public static bool DefinirCanal(string canal)
        {
            try
            {
                File.WriteAllText(ArqCanal, canal == "teste" ? "teste" : "estavel", new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex) { Programa.Registrar("canal: " + ex.Message); return false; }
        }

        // última versão publicada no canal estável (guardada para funcionar sem internet)
        static string ArqEstavel { get { return Path.Combine(Programa.PastaDados, "versao-estavel.txt"); } }

        public static string SufixoVersao()
        {
            try
            {
                if (File.Exists(ArqEstavel))
                    return V(Programa.Versao) <= V(File.ReadAllText(ArqEstavel, Encoding.UTF8)) ? "stable" : "dev";
            }
            catch { }
            return Canal() == "teste" ? "dev" : "stable";
        }

        static void GuardarEstavel(string versao)
        {
            try
            {
                if (V(versao).Major == 0 && V(versao).Minor == 0) return;
                File.WriteAllText(ArqEstavel, versao, new UTF8Encoding(false));
            }
            catch { }
        }

        static string BaixarVersaoJson(string canal)
        {
            using (var wc = new WebClient())
            {
                wc.Encoding = Encoding.UTF8;
                return wc.DownloadString(Base() + canal + "/versao.json?t=" + DateTime.UtcNow.Ticks);
            }
        }

        public static void ConferirEstavelAoAbrir()
        {
            Task.Run(() =>
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                    var d = Programa.Json.Deserialize<Dictionary<string, object>>(BaixarVersaoJson("estavel"));
                    GuardarEstavel(Programa.S(d, "versao"));
                }
                catch { }
            });
        }

        static string Base()
        {
            try
            {
                var d = Programa.Json.Deserialize<Dictionary<string, object>>(
                    File.ReadAllText(Path.Combine(Programa.Raiz, "atualizacao.json"), Encoding.UTF8));
                string b = Programa.S(d, "base");
                if (b.StartsWith("https://")) return b.EndsWith("/") ? b : b + "/";
            }
            catch { }
            return PadraoBase;
        }

        public static Dictionary<string, object> Status()
        {
            var r = new Dictionary<string, object>();
            try
            {
                string arq = Path.Combine(Programa.PastaDados, "atualizacao-status.json");
                if (File.Exists(arq))
                    r = Programa.Json.Deserialize<Dictionary<string, object>>(File.ReadAllText(arq, Encoding.UTF8)) ?? r;
            }
            catch { }
            r["versaoApp"] = Programa.VersaoExibida;
            r["canalAtual"] = Canal();
            r["tarefa"] = TarefaExiste();
            return r;
        }

        static bool TarefaExiste()
        {
            try
            {
                var psi = new ProcessStartInfo("schtasks.exe", "/Query /TN \"" + TarefaAgora + "\"");
                psi.CreateNoWindow = true; psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
                using (var p = Process.Start(psi)) { p.WaitForExit(5000); return p.ExitCode == 0; }
            }
            catch { return false; }
        }

        // sempre 4 partes: "1.1.1" e "1.1.1.0" são a mesma versão
        static Version V(string t)
        {
            try
            {
                var p = Regex.Replace(t ?? "", "[^0-9.]", "").Trim('.').Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => int.Parse(x)).ToList();
                while (p.Count < 4) p.Add(0);
                return new Version(p[0], p[1], p[2], p[3]);
            }
            catch { return new Version(0, 0, 0, 0); }
        }

        // consulta o GitHub sem instalar nada
        public static async Task<Dictionary<string, object>> Verificar()
        {
            var r = new Dictionary<string, object>();
            string canal = Canal();
            r["canal"] = canal;
            r["instalada"] = Programa.VersaoExibida;
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                string b = Base();
                Version melhor = new Version(0, 0);
                string notas = "";
                foreach (string c in canal == "teste" ? new[] { "teste", "estavel" } : new[] { "estavel" })
                {
                    try
                    {
                        string txt = await Task.Run(() => BaixarVersaoJson(c));
                        var d = Programa.Json.Deserialize<Dictionary<string, object>>(txt);
                        if (c == "estavel") GuardarEstavel(Programa.S(d, "versao"));
                        Version v = V(Programa.S(d, "versao"));
                        if (v > melhor)
                        {
                            melhor = v;
                            object n;
                            notas = d != null && d.TryGetValue("notas", out n) && n is System.Collections.IEnumerable && !(n is string)
                                ? string.Join(" · ", ((System.Collections.IEnumerable)n).Cast<object>().Select(x => Convert.ToString(x)))
                                : Programa.S(d, "notas");
                        }
                    }
                    catch (Exception ex) { Programa.Registrar("verificar " + c + ": " + ex.Message); }
                }
                if (melhor.Major == 0 && melhor.Minor == 0) { r["ok"] = false; r["msg"] = "Não consegui consultar o GitHub agora. Confira a internet."; return r; }
                r["ok"] = true;
                r["disponivel"] = melhor.Major + "." + melhor.Minor + "." + Math.Max(0, melhor.Build) + (melhor.Revision > 0 ? "." + melhor.Revision : "");
                r["nova"] = melhor > V(Programa.Versao);
                r["instalada"] = Programa.VersaoExibida;   // já com o estável recém-consultado
                r["notas"] = notas;
            }
            catch (Exception ex) { r["ok"] = false; r["msg"] = ex.Message; }
            return r;
        }

        // aciona a tarefa do Windows que instala (ela espera o aplicativo fechar)
        public static string Acionar()
        {
            try
            {
                var psi = new ProcessStartInfo("schtasks.exe", "/Run /TN \"" + TarefaAgora + "\"");
                psi.CreateNoWindow = true; psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
                using (var p = Process.Start(psi))
                {
                    string err = p.StandardError.ReadToEnd();
                    p.WaitForExit(10000);
                    if (p.ExitCode == 0) return null;
                    return "O Windows não deixou iniciar a atualização (" + err.Trim() + "). Ela acontece sozinha ao ligar o computador.";
                }
            }
            catch (Exception ex) { return ex.Message; }
        }
    }

    // ------------------------------------------------------------------
    //  Acesso do gestor (senha guardada embaralhada em C:\PortalConx\gestor.json)
    // ------------------------------------------------------------------
    static class Gestor
    {
        static int erros;
        static DateTime bloqueadoAte = DateTime.MinValue;

        public static string Verificar(string usuario, string senha)
        {
            if (DateTime.Now < bloqueadoAte)
                return "Muitas tentativas. Aguarde " + (int)Math.Ceiling((bloqueadoAte - DateTime.Now).TotalSeconds) + " segundos.";
            bool ok = false;
            try
            {
                var g = Programa.Json.Deserialize<Dictionary<string, object>>(
                    File.ReadAllText(Path.Combine(Programa.Raiz, "gestor.json"), Encoding.UTF8));
                byte[] sal = Convert.FromBase64String(Programa.S(g, "sal"));
                byte[] esperado = Convert.FromBase64String(Programa.S(g, "hash"));
                int iter = int.Parse(Programa.S(g, "iteracoes"), CultureInfo.InvariantCulture);
                byte[] calc;
                using (var k = new Rfc2898DeriveBytes(senha ?? "", sal, iter)) calc = k.GetBytes(esperado.Length);
                int dif = calc.Length ^ esperado.Length;
                for (int i = 0; i < Math.Min(calc.Length, esperado.Length); i++) dif |= calc[i] ^ esperado[i];
                ok = dif == 0;   // acesso só por senha (o usuário não é mais pedido)
            }
            catch (Exception ex)
            {
                Programa.Registrar("gestor: " + ex.Message);
                return "Acesso do gestor não configurado neste computador. Rode o instalador de novo.";
            }
            if (ok) { erros = 0; return null; }
            erros++;
            Programa.Registrar("gestor: tentativa de acesso recusada");
            if (erros >= 5) { bloqueadoAte = DateTime.Now.AddSeconds(60); erros = 0; return "Senha incorreta. Aguarde 60 segundos para tentar de novo."; }
            return "Senha incorreta.";
        }
    }

    // ------------------------------------------------------------------
    //  Nomes dos corretores (nome na empresa)
    // ------------------------------------------------------------------
    static class Nomes
    {
        static readonly string[] Particulas = { "da", "de", "do", "das", "dos", "e" };

        public static string Limpar(string n)
        {
            if (n == null) return "";
            n = Regex.Replace(n, @"[^\p{L} '\-]", "");
            n = Regex.Replace(n, @"\s+", " ").Trim();
            if (n.Length > 30) n = n.Substring(0, 30).Trim();
            CultureInfo br = new CultureInfo("pt-BR");
            string[] partes = n.ToLower(br).Split(' ');
            for (int i = 0; i < partes.Length; i++)
            {
                string p = partes[i];
                if (p.Length == 0) continue;
                if (i > 0 && Particulas.Contains(p)) continue;
                partes[i] = char.ToUpper(p[0], br) + p.Substring(1);
            }
            return string.Join(" ", partes);
        }

        public static string Apelido(string n)
        {
            string d = (n ?? "").Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();
            foreach (char c in d)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            string s = Regex.Replace(sb.ToString().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
            return s.Length == 0 ? "corretor" : s;
        }
    }

    // ------------------------------------------------------------------
    //  Quem já usou este computador (C:\PortalConx\dados\perfis.json)
    // ------------------------------------------------------------------
    static class Perfis
    {
        static string Arquivo { get { return Path.Combine(Programa.PastaDados, "perfis.json"); } }

        public static List<Dictionary<string, object>> Ler()
        {
            var lista = new List<Dictionary<string, object>>();
            try
            {
                if (!File.Exists(Arquivo)) return lista;
                string txt = File.ReadAllText(Arquivo, Encoding.UTF8).Trim();
                if (txt.StartsWith("["))
                    lista = Programa.Json.Deserialize<List<Dictionary<string, object>>>(txt) ?? lista;
                else if (txt.StartsWith("{"))
                    lista.Add(Programa.Json.Deserialize<Dictionary<string, object>>(txt));
            }
            catch (Exception ex) { Programa.Registrar("perfis: " + ex.Message); }
            return lista.Where(p => p != null && Programa.S(p, "nome").Length > 0).ToList();
        }

        static void Gravar(List<Dictionary<string, object>> lista)
        {
            Directory.CreateDirectory(Programa.PastaDados);
            File.WriteAllText(Arquivo, Programa.Json.Serialize(lista), new UTF8Encoding(false));
        }

        public static string Canonico(string nome)
        {
            string ap = Nomes.Apelido(nome);
            foreach (var p in Ler())
                if (Nomes.Apelido(Programa.S(p, "nome")) == ap) return Programa.S(p, "nome");
            return nome;
        }

        public static void Registrar(string nome)
        {
            try
            {
                string ap = Nomes.Apelido(nome);
                var lista = Ler().Where(p => Nomes.Apelido(Programa.S(p, "nome")) != ap).ToList();
                var novo = new Dictionary<string, object>();
                novo["nome"] = nome;
                novo["ultimo"] = DateTime.Now.ToString("s");
                lista.Insert(0, novo);
                if (lista.Count > 60) lista = lista.Take(60).ToList();
                Gravar(lista);
            }
            catch (Exception ex) { Programa.Registrar("salvar perfis: " + ex.Message); }
        }

        public static void Remover(string nome, bool apagarDados)
        {
            string ap = Nomes.Apelido(nome);
            try { Gravar(Ler().Where(p => Nomes.Apelido(Programa.S(p, "nome")) != ap).ToList()); }
            catch (Exception ex) { Programa.Registrar("remover perfil: " + ex.Message); }
            if (apagarDados)
            {
                try
                {
                    string pasta = Path.Combine(Path.Combine(Programa.PastaLocal, "perfis"), ap);
                    if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
                }
                catch (Exception ex) { Programa.Registrar("apagar dados de " + nome + ": " + ex.Message); }
            }
        }
    }

    // ------------------------------------------------------------------
    //  Tela "Quem está usando?" + Área do gestor
    // ------------------------------------------------------------------
    class FormEntrada : Form
    {
        WebView2 wv;
        bool gestorLiberado;

        public FormEntrada()
        {
            Text = "Navegador Conx Vendas";
            Programa.Icone(this);
            BackColor = Programa.CorFundo;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1280, 800);
            MinimumSize = new Size(900, 600);
            WindowState = FormWindowState.Maximized;
            wv = new WebView2();
            wv.Dock = DockStyle.Fill;
            wv.DefaultBackgroundColor = Programa.CorFundo;
            Controls.Add(wv);
            Shown += Iniciar;
        }

        async void Iniciar(object s, EventArgs e)
        {
            try
            {
                var env = await Programa.Ambiente(Path.Combine(Programa.PastaLocal, "recepcao"));
                await wv.EnsureCoreWebView2Async(env);
                CoreWebView2 c = wv.CoreWebView2;
                await Programa.PrepararInterno(c);
                c.NewWindowRequested += delegate(object a, CoreWebView2NewWindowRequestedEventArgs b) { b.Handled = true; };
                c.NavigationCompleted += delegate(object a, CoreWebView2NavigationCompletedEventArgs b)
                {
                    c.ExecuteScriptAsync("window.receberPerfis && receberPerfis(" + Programa.Json.Serialize(Perfis.Ler()) + ")");
                };
                c.WebMessageReceived += Mensagem;
                c.Navigate(Programa.Origem + "entrar.html");
            }
            catch (Exception ex) { Programa.Erro(ex); }
        }

        void EnviarDadosGestor(object s)
        {
            Programa.Responder(s, new { tipo = "adminDados", config = Config.Ler(), perfis = Perfis.Ler(), icones = Config.Icones, atualizacao = Atualizacao.Status() });
        }

        async void Mensagem(object s, CoreWebView2WebMessageReceivedEventArgs e)
        {
            if (!Programa.Interno(e)) return;
            var d = Programa.Ler(e);
            string acao = Programa.S(d, "acao");
            string erro;

            if (acao == "entrar")
            {
                string nome = Nomes.Limpar(Programa.S(d, "nome"));
                if (nome.Replace(" ", "").Length < 2) return;
                nome = Perfis.Canonico(nome);
                Perfis.Registrar(nome);
                Programa.Registrar("entrar: " + nome);
                Programa.Reiniciar(nome);
                return;
            }
            if (acao == "adminLogin")
            {
                string msg = Gestor.Verificar(Programa.S(d, "usuario"), Programa.S(d, "senha"));
                if (msg != null) { Programa.Responder(s, new { tipo = "adminErro", msg = msg }); return; }
                gestorLiberado = true;
                Programa.Registrar("gestor: entrou");
                wv.CoreWebView2.Navigate(Programa.Origem + "admin.html");
                return;
            }

            // daqui para baixo, só com o gestor liberado
            if (!gestorLiberado || !e.Source.StartsWith(Programa.Origem + "admin.html", StringComparison.OrdinalIgnoreCase)) return;
            switch (acao)
            {
                case "adminDados":
                    EnviarDadosGestor(s);
                    break;
                case "adminSalvar":
                    {
                        var cfg = d != null && d.ContainsKey("config") ? d["config"] as Dictionary<string, object> : null;
                        if (Config.Salvar(cfg, out erro))
                        {
                            Programa.Registrar("gestor: configuração salva");
                            Programa.Responder(s, new { tipo = "adminSalvo" });
                            EnviarDadosGestor(s);
                        }
                        else Programa.Responder(s, new { tipo = "adminErro", msg = "Não salvei: " + erro });
                    }
                    break;
                case "adminRestaurar":
                    Config.Restaurar();
                    Programa.Registrar("gestor: configuração restaurada para o padrão");
                    Programa.Responder(s, new { tipo = "adminSalvo" });
                    EnviarDadosGestor(s);
                    break;
                case "adminRemover":
                    Perfis.Remover(Programa.S(d, "nome"), Programa.B(d, "apagarDados"));
                    Programa.Registrar("gestor: removeu " + Programa.S(d, "nome"));
                    EnviarDadosGestor(s);
                    break;
                case "adminExportar":
                    using (SaveFileDialog dlg = new SaveFileDialog())
                    {
                        dlg.Title = "Salvar a configuração do Navegador Conx Vendas";
                        dlg.Filter = "Configuração do Navegador Conx Vendas (*.json)|*.json";
                        dlg.FileName = "config-escritorio.json";
                        if (dlg.ShowDialog(this) == DialogResult.OK)
                        {
                            File.WriteAllText(dlg.FileName, Config.Texto(), new UTF8Encoding(false));
                            Programa.Responder(s, new { tipo = "adminInfo", msg = "Configuração salva em " + dlg.FileName });
                        }
                    }
                    break;
                case "adminImportar":
                    using (OpenFileDialog dlg = new OpenFileDialog())
                    {
                        dlg.Title = "Abrir uma configuração do Navegador Conx Vendas";
                        dlg.Filter = "Configuração do Navegador Conx Vendas (*.json)|*.json";
                        if (dlg.ShowDialog(this) == DialogResult.OK)
                        {
                            Dictionary<string, object> cfg = null;
                            try { cfg = Programa.Json.Deserialize<Dictionary<string, object>>(File.ReadAllText(dlg.FileName, Encoding.UTF8)); }
                            catch { }
                            if (Config.Salvar(cfg, out erro))
                            {
                                Programa.Responder(s, new { tipo = "adminInfo", msg = "Configuração importada e salva." });
                                EnviarDadosGestor(s);
                            }
                            else Programa.Responder(s, new { tipo = "adminErro", msg = "Arquivo inválido: " + erro });
                        }
                    }
                    break;
                case "adminCanal":
                    if (Atualizacao.DefinirCanal(Programa.S(d, "canal")))
                    {
                        Programa.Registrar("gestor: canal de atualização = " + Atualizacao.Canal());
                        Programa.Responder(s, new { tipo = "adminInfo", msg = "Canal de atualização: " + (Atualizacao.Canal() == "teste" ? "Teste" : "Estável") + "." });
                    }
                    else Programa.Responder(s, new { tipo = "adminErro", msg = "Não consegui salvar o canal." });
                    EnviarDadosGestor(s);
                    break;
                case "adminVerificar":
                    {
                        var r = await Atualizacao.Verificar();
                        Programa.Responder(s, new { tipo = "adminVerificacao", resultado = r });
                    }
                    break;
                case "adminAtualizarAgora":
                    {
                        string msg = Atualizacao.Acionar();
                        if (msg != null) { Programa.Responder(s, new { tipo = "adminErro", msg = msg }); break; }
                        Programa.Registrar("gestor: atualização acionada");
                        Programa.Responder(s, new { tipo = "adminFechando" });
                        await Task.Delay(2500);
                        Application.Exit();
                    }
                    break;
                case "adminSair":
                    gestorLiberado = false;
                    wv.CoreWebView2.Navigate(Programa.Origem + "entrar.html");
                    break;
            }
        }
    }

    // ------------------------------------------------------------------
    //  Portal do corretor
    // ------------------------------------------------------------------
    class Aba
    {
        public string Id;
        public string Tipo;      // interno | sistema | web
        public WebView2 Wv;
        public string Titulo = "Nova aba";
        public string Url = "";
        public bool Carregando;
    }

    class FormPrincipal : Form
    {
        readonly string nome;
        readonly string pastaArquivos;
        readonly Dictionary<string, object> cfg;
        CoreWebView2Environment env;
        WebView2 menu;
        WebView2 barra;
        Panel area;
        readonly Dictionary<string, Aba> abas = new Dictionary<string, Aba>();
        readonly List<string> historico = new List<string>();
        readonly List<string> abasWeb = new List<string>();
        // menu que recolhe fora do Início e reaparece com o mouse na borda esquerda
        Panel puxador;
        System.Windows.Forms.Timer timerMenu;
        bool menuRecolhido;
        // mural de novidades
        System.Windows.Forms.Timer timerMural;
        List<Dictionary<string, object>> mural = new List<Dictionary<string, object>>();
        List<object> avisosMural = new List<object>();
        bool temAvisosMural;
        HashSet<string> vistos = new HashSet<string>();
        readonly HashSet<string> jaAvisados = new HashSet<string>();
        bool muralCarregado;
        int pendentes;
        DateTime? saiuDoMenu;
        string ativo;
        string ultimaWeb;
        int contador;
        bool saindo;
        bool encerrado;
        const int MaxAbasWeb = 15;

        static readonly string[] VerDentro = { ".pdf", ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp", ".txt", ".mp4", ".svg" };

        public FormPrincipal(string nome)
        {
            this.nome = nome;
            cfg = Config.Ler();
            Text = "Navegador Conx Vendas · " + nome;
            Programa.Icone(this);
            BackColor = Programa.CorFundo;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1280, 800);
            MinimumSize = new Size(1000, 640);
            WindowState = FormWindowState.Maximized;

            pastaArquivos = Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                "Arquivos dos Corretores"), nome);
            try { Directory.CreateDirectory(pastaArquivos); } catch { }

            float escala = 1f;
            using (Graphics g = CreateGraphics()) escala = g.DpiX / 96f;

            area = new Panel();
            area.Dock = DockStyle.Fill;
            area.BackColor = Programa.CorFundo;
            Controls.Add(area);

            barra = new WebView2();
            barra.Dock = DockStyle.Top;
            barra.Height = (int)(104 * escala);
            barra.Visible = false;
            barra.DefaultBackgroundColor = Color.FromArgb(251, 248, 244);
            area.Controls.Add(barra);

            puxador = new Panel();
            puxador.Dock = DockStyle.Left;
            puxador.Width = Math.Max(8, (int)(12 * escala));
            puxador.BackColor = Color.FromArgb(251, 248, 244);
            puxador.Cursor = Cursors.Hand;
            puxador.Visible = false;
            puxador.Paint += delegate(object o, PaintEventArgs pe)
            {
                // alça laranja no meio da borda, para mostrar que ali abre o menu
                int w = Math.Max(3, puxador.Width / 3), h = Math.Min(90, puxador.Height / 6);
                int x = (puxador.Width - w) / 2, y = (puxador.Height - h) / 2;
                using (var b = new SolidBrush(Color.FromArgb(255, 102, 0))) pe.Graphics.FillRectangle(b, x, y, w, h);
                if (pendentes > 0)
                {
                    int d = Math.Max(6, puxador.Width - 2);
                    pe.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using (var b2 = new SolidBrush(Color.FromArgb(255, 102, 0))) pe.Graphics.FillEllipse(b2, (puxador.Width - d) / 2, 14, d, d);
                }
                using (var pen = new Pen(Color.FromArgb(231, 224, 214))) pe.Graphics.DrawLine(pen, puxador.Width - 1, 0, puxador.Width - 1, puxador.Height);
            };
            puxador.Click += delegate { MostrarMenuFlutuante(); };
            new ToolTip().SetToolTip(puxador, "Passe o mouse aqui para abrir o menu");
            Controls.Add(puxador);

            menu = new WebView2();
            menu.Dock = DockStyle.Left;
            menu.Width = (int)(272 * escala);
            menu.DefaultBackgroundColor = Color.FromArgb(251, 248, 244);
            Controls.Add(menu);
            area.BringToFront();

            timerMenu = new System.Windows.Forms.Timer();
            timerMenu.Interval = 120;
            timerMenu.Tick += VigiarMouse;
            timerMenu.Start();
            Resize += delegate { if (menuRecolhido && menu.Visible) menu.Bounds = new Rectangle(0, 0, menu.Width, ClientSize.Height); };

            Shown += Iniciar;
            FormClosing += AoFechar;
        }

        async void Iniciar(object s, EventArgs e)
        {
            try
            {
                env = await Programa.Ambiente(Path.Combine(Path.Combine(Programa.PastaLocal, "perfis"), Nomes.Apelido(nome)));

                await menu.EnsureCoreWebView2Async(env);
                await Programa.PrepararInterno(menu.CoreWebView2);
                menu.CoreWebView2.WebMessageReceived += Mensagem;
                menu.CoreWebView2.NewWindowRequested += delegate(object a, CoreWebView2NewWindowRequestedEventArgs b) { b.Handled = true; };
                try { menu.CoreWebView2.Profile.DefaultDownloadFolderPath = pastaArquivos; }
                catch (Exception ex) { Programa.Registrar("pasta de downloads: " + ex.Message); }
                menu.CoreWebView2.Navigate(Programa.Origem + "menu.html?nome=" + Uri.EscapeDataString(nome));

                await barra.EnsureCoreWebView2Async(env);
                await Programa.PrepararInterno(barra.CoreWebView2);
                barra.CoreWebView2.WebMessageReceived += Mensagem;
                barra.CoreWebView2.NavigationCompleted += delegate(object a, CoreWebView2NavigationCompletedEventArgs b) { AvisarAbas(); };
                barra.CoreWebView2.Navigate(Programa.Origem + "barra.html");

                await Abrir("inicio", false);

                // mural de novidades: agora e a cada 5 minutos
                vistos = Mural.LerVistos(nome);
                await AtualizarMural();
                timerMural = new System.Windows.Forms.Timer();
                timerMural.Interval = 5 * 60 * 1000;
                timerMural.Tick += async delegate { await AtualizarMural(); };
                timerMural.Start();

                // sistemas marcados para abrir ao entrar (ex.: Omni de Leads, para as notificações)
                foreach (var sis in Config.Sistemas(cfg))
                {
                    if (!Programa.B(sis, "abrirAoEntrar") || Programa.B(sis, "abrirFora")) continue;
                    string id = Programa.S(sis, "id");
                    if (abas.ContainsKey(id)) continue;
                    Aba a = await NovaAba(id, "sistema");
                    a.Wv.CoreWebView2.Navigate(Programa.S(sis, "link"));
                    Programa.Registrar("aberto em segundo plano: " + id);
                }
            }
            catch (Exception ex) { Programa.Erro(ex); }
        }

        // ---------- fechar com calma ----------
        async void AoFechar(object s, FormClosingEventArgs e)
        {
            if (encerrado) return;
            if (e.CloseReason == CloseReason.WindowsShutDown || e.CloseReason == CloseReason.TaskManagerClosing) return;
            if (!saindo && e.CloseReason == CloseReason.UserClosing)
            {
                var r = MessageBox.Show("Deseja fechar o Navegador Conx Vendas?", "Navegador Conx Vendas", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) { e.Cancel = true; return; }
            }
            e.Cancel = true;
            if (saindo) return;
            saindo = true;
            await EncerrarNavegador();
            encerrado = true;
            Close();
        }

        // fecha tudo e espera o motor terminar de gravar (o WhatsApp Web precisa disso)
        async Task EncerrarNavegador()
        {
            try { timerMenu.Stop(); } catch { }
            try { if (timerMural != null) timerMural.Stop(); } catch { }
            await Task.Delay(80);
            Hide();
            TaskCompletionSource<bool> fim = new TaskCompletionSource<bool>();
            try
            {
                if (env != null)
                    env.BrowserProcessExited += delegate(object s, CoreWebView2BrowserProcessExitedEventArgs e) { fim.TrySetResult(true); };
            }
            catch (Exception ex) { Programa.Registrar("aviso de saída: " + ex.Message); }

            foreach (Aba a in abas.Values.ToList())
            {
                try { area.Controls.Remove(a.Wv); a.Wv.Dispose(); } catch { }
            }
            abas.Clear();
            try { area.Controls.Remove(barra); barra.Dispose(); } catch { }
            try { Controls.Remove(menu); menu.Dispose(); } catch { }

            if (env == null) return;
            Task primeiro = await Task.WhenAny(fim.Task, Task.Delay(12000));
            Programa.Registrar(primeiro == fim.Task ? "navegador encerrado com calma" : "navegador demorou para encerrar (12 s)");
        }

        // ---------- avisos para o menu e a barra ----------
        void Avisar(WebView2 alvo, object msg)
        {
            try { if (alvo != null && !alvo.IsDisposed && alvo.CoreWebView2 != null) alvo.CoreWebView2.PostWebMessageAsJson(Programa.Json.Serialize(msg)); }
            catch { }
        }

        void AvisarMenu(object msg) { Avisar(menu, msg); }

        void AvisarAbas()
        {
            Aba atual = null;
            if (ativo != null) abas.TryGetValue(ativo, out atual);
            bool web = atual != null && atual.Tipo == "web";
            var lista = abasWeb.Where(id => abas.ContainsKey(id)).Select(id => abas[id])
                .Select(a => new { id = a.Id, titulo = a.Titulo, url = a.Url, carregando = a.Carregando }).ToList();
            bool voltar = false, avancar = false;
            try
            {
                if (web && atual.Wv.CoreWebView2 != null) { voltar = atual.Wv.CoreWebView2.CanGoBack; avancar = atual.Wv.CoreWebView2.CanGoForward; }
            }
            catch { }
            Avisar(barra, new { tipo = "abas", lista = lista, ativa = web ? atual.Id : "", url = web ? atual.Url : "", voltar = voltar, avancar = avancar });
            AvisarMenu(new { tipo = "navegador", qtd = lista.Count });
        }

        void AvisarVoltar()
        {
            Aba a;
            bool pode = false;
            if (ativo != null && abas.TryGetValue(ativo, out a) && a.Wv.CoreWebView2 != null) pode = a.Wv.CoreWebView2.CanGoBack;
            AvisarMenu(new { tipo = "voltar", pode = pode });
        }

        // ---------- abas ----------
        async Task<Aba> NovaAba(string id, string tipo)
        {
            WebView2 wv = new WebView2();
            wv.Dock = DockStyle.Fill;
            wv.Visible = false;
            wv.DefaultBackgroundColor = tipo == "interno" ? Programa.CorFundo : Color.White;
            area.Controls.Add(wv);
            wv.BringToFront();
            Aba a = new Aba { Id = id, Tipo = tipo, Wv = wv };
            abas[id] = a;
            await wv.EnsureCoreWebView2Async(env);
            await Configurar(a);
            return a;
        }

        async Task Configurar(Aba a)
        {
            CoreWebView2 c = a.Wv.CoreWebView2;
            if (a.Tipo == "interno")
            {
                await Programa.PrepararInterno(c);
                c.SetVirtualHostNameToFolderMapping(Mural.HostMidia, Mural.PastaMidia, CoreWebView2HostResourceAccessKind.Allow);
                c.WebMessageReceived += Mensagem;
            }
            else
            {
                c.Settings.AreDevToolsEnabled = false;
                if (a.Tipo == "web")   // PDFs do mural (já baixados) abrem nas abas do navegador
                    c.SetVirtualHostNameToFolderMapping(Mural.HostMidia, Mural.PastaMidia, CoreWebView2HostResourceAccessKind.Allow);
            }

            c.NewWindowRequested += NovaJanela;
            c.WindowCloseRequested += delegate(object s, object e)
            {
                BeginInvoke((Action)(() => Fechar(a.Id)));
            };
            c.DocumentTitleChanged += delegate(object s, object e)
            {
                string t = (c.DocumentTitle ?? "").Trim();
                if (t.Length > 0) a.Titulo = t;
                if (a.Tipo == "web") AvisarAbas();
            };
            c.SourceChanged += delegate(object s, CoreWebView2SourceChangedEventArgs e)
            {
                a.Url = c.Source ?? "";
                if (a.Tipo == "web") AvisarAbas();
            };
            c.NavigationStarting += delegate(object s, CoreWebView2NavigationStartingEventArgs e)
            {
                a.Carregando = true;
                AvisarMenu(new { tipo = "carregando", id = a.Tipo == "web" ? "navegador" : a.Id, sim = true });
                if (a.Tipo == "web") AvisarAbas();
            };
            c.NavigationCompleted += delegate(object s, CoreWebView2NavigationCompletedEventArgs e)
            {
                a.Carregando = false;
                AvisarMenu(new { tipo = "carregando", id = a.Tipo == "web" ? "navegador" : a.Id, sim = false });
                if (a.Tipo == "web") AvisarAbas();
                if (a.Id == ativo) AvisarVoltar();
            };
            c.HistoryChanged += delegate(object s, object e)
            {
                if (a.Id == ativo) { AvisarVoltar(); if (a.Tipo == "web") AvisarAbas(); }
            };
            c.PermissionRequested += delegate(object s, CoreWebView2PermissionRequestedEventArgs e)
            {
                if (a.Tipo == "sistema" &&
                    (e.PermissionKind == CoreWebView2PermissionKind.Notifications ||
                     e.PermissionKind == CoreWebView2PermissionKind.ClipboardRead ||
                     e.PermissionKind == CoreWebView2PermissionKind.Microphone))
                    e.State = CoreWebView2PermissionState.Allow;
            };
            c.DownloadStarting += delegate(object s, CoreWebView2DownloadStartingEventArgs e)
            {
                string arq = "";
                try { arq = Path.GetFileName(e.ResultFilePath); } catch { }
                AvisarMenu(new { tipo = "download", arquivo = arq });
                Aba arqs;
                if (abas.TryGetValue("arquivos", out arqs) && arqs.Wv.CoreWebView2 != null)
                {
                    try
                    {
                        e.DownloadOperation.StateChanged += delegate(object x, object y)
                        {
                            try { arqs.Wv.CoreWebView2.PostWebMessageAsJson("{\"tipo\":\"atualizar\"}"); } catch { }
                        };
                    }
                    catch { }
                }
            };
        }

        // ---------- mural de novidades ----------
        bool buscandoMural;
        async Task AtualizarMural()
        {
            if (saindo || buscandoMural) return;
            buscandoMural = true;
            try { await AtualizarMuralAgora(); }
            finally { buscandoMural = false; }
        }

        async Task AtualizarMuralAgora()
        {
            var raw = await Mural.Buscar();
            if (raw == null || saindo) return;   // sem internet: fica o que já estava
            List<object> av; bool temAv;
            var lista = Mural.Validar(raw, Atualizacao.Canal(), cfg, out av, out temAv);
            await Mural.BaixarMidias(lista);
            if (saindo) return;
            mural = lista; avisosMural = av; temAvisosMural = temAv;
            bool primeiraVez = !muralCarregado;
            muralCarregado = true;
            EnviarMural();

            var novos = mural.Select(x => (string)x["id"]).Where(x => !vistos.Contains(x)).ToList();
            bool noInicio = ativo == "inicio" && Form.ActiveForm == this;
            // som só para o que chega com o corretor já trabalhando (ao entrar ele já vê o mural)
            bool tocar = !primeiraVez && novos.Any(x => !jaAvisados.Contains(x));
            foreach (string x in novos) jaAvisados.Add(x);
            if (tocar) Mural.TocarSom();
            if (noInicio) MarcarVistos();
            else { pendentes = novos.Count; AvisarNovidades(); }
        }

        void EnviarMural()
        {
            Aba a;
            if (!abas.TryGetValue("inicio", out a)) return;
            object avisos = temAvisosMural ? (object)avisosMural : cfg.ContainsKey("avisos") ? cfg["avisos"] : new List<object>();
            // o que o corretor ainda não viu vai para o quadro grande
            var naoVistas = mural.Select(x => (string)x["id"]).Where(x => !vistos.Contains(x)).ToList();
            Avisar(a.Wv, new { tipo = "mural", avisos = avisos, novidades = mural, naoVistas = naoVistas, carregado = muralCarregado });
        }

        void MarcarVistos()
        {
            if (!muralCarregado) return;
            bool mudou = false;
            foreach (var x in mural) if (vistos.Add((string)x["id"])) mudou = true;
            if (mudou) Mural.SalvarVistos(nome, vistos);
            pendentes = 0;
            AvisarNovidades();
        }

        void AvisarNovidades()
        {
            AvisarMenu(new { tipo = "novidades", qtd = pendentes });
            try { puxador.Invalidate(); } catch { }
        }

        // ---------- menu recolhível ----------
        void ModoMenu(bool recolher)
        {
            if (recolher == menuRecolhido) { if (recolher) EsconderMenuFlutuante(); return; }
            menuRecolhido = recolher;
            SuspendLayout();
            if (recolher)
            {
                menu.Visible = false;
                menu.Dock = DockStyle.None;
                puxador.Visible = true;
            }
            else
            {
                puxador.Visible = false;
                menu.Dock = DockStyle.Left;
                menu.Visible = true;
                area.BringToFront();
            }
            ResumeLayout(true);
            saiuDoMenu = null;
        }

        void MostrarMenuFlutuante()
        {
            if (!menuRecolhido || menu.Visible || menu.IsDisposed) return;
            menu.Bounds = new Rectangle(0, 0, menu.Width, ClientSize.Height);
            menu.Visible = true;
            menu.BringToFront();
            saiuDoMenu = null;
        }

        void EsconderMenuFlutuante()
        {
            if (!menuRecolhido || menu.IsDisposed) return;
            menu.Visible = false;
            saiuDoMenu = null;
        }

        void VigiarMouse(object s, EventArgs e)
        {
            if (!menuRecolhido || saindo || menu.IsDisposed || WindowState == FormWindowState.Minimized) return;
            if (Form.ActiveForm != this) return;
            Point p = PointToClient(Cursor.Position);
            bool dentro = ClientRectangle.Contains(p);
            if (!menu.Visible)
            {
                if (dentro && p.X >= 0 && p.X <= puxador.Width + 2) MostrarMenuFlutuante();
                return;
            }
            bool sobreMenu = dentro && p.X <= menu.Width + 12;
            if (sobreMenu) { saiuDoMenu = null; return; }
            if (saiuDoMenu == null) saiuDoMenu = DateTime.Now;
            else if ((DateTime.Now - saiuDoMenu.Value).TotalMilliseconds > 450) EsconderMenuFlutuante();
        }

        void Mostrar(string id)
        {
            Aba a;
            if (!abas.TryGetValue(id, out a)) return;
            bool web = a.Tipo == "web";
            barra.Visible = web;
            a.Wv.Visible = true;
            a.Wv.BringToFront();
            foreach (Aba x in abas.Values) if (x != a) x.Wv.Visible = false;
            ativo = id;
            if (web) ultimaWeb = id;
            ModoMenu(id != "inicio");
            if (id == "inicio") MarcarVistos();
            historico.Remove(id);
            historico.Add(id);
            AvisarMenu(new { tipo = "ativo", id = web ? "navegador" : id });
            AvisarVoltar();
            AvisarAbas();
            try { a.Wv.Focus(); } catch { }
        }

        async Task Abrir(string id, bool navegarPara)
        {
            await Abrir(id, null, navegarPara);
        }

        async Task Abrir(string id, string urlEspecial, bool navegarPara)
        {
            Aba a;
            if (abas.TryGetValue(id, out a))
            {
                if (navegarPara && !string.IsNullOrEmpty(urlEspecial) && a.Wv.CoreWebView2 != null) a.Wv.CoreWebView2.Navigate(urlEspecial);
                Mostrar(id);
                return;
            }
            string url, tipo = "sistema";
            if (id == "inicio") { tipo = "interno"; url = Programa.Origem + "inicio.html?nome=" + Uri.EscapeDataString(nome); }
            else if (id == "arquivos") { tipo = "interno"; url = Programa.Origem + "arquivos.html"; }
            else if (id == "simulador") { if (!Programa.Recurso("simulador")) return; tipo = "interno"; url = Programa.Origem + "simulador.html?nome=" + Uri.EscapeDataString(nome); }
            else
            {
                var sis = Config.Sistema(cfg, id);
                if (sis == null) return;
                url = Programa.S(sis, "link");
                if (Programa.B(sis, "abrirFora")) { Process.Start(url); return; }
                if (!string.IsNullOrEmpty(urlEspecial)) url = urlEspecial;
            }
            a = await NovaAba(id, tipo);
            a.Wv.CoreWebView2.Navigate(url);
            Mostrar(id);
        }

        // ---------- navegador com abas ----------
        void LimitarAbasWeb()
        {
            while (abasWeb.Count >= MaxAbasWeb)
            {
                string velha = abasWeb.FirstOrDefault(x => x != ativo);
                if (velha == null) break;
                Fechar(velha);
                AvisarMenu(new { tipo = "aviso", msg = "Você tinha muitas abas abertas. Fechei a mais antiga." });
            }
        }

        async Task<Aba> NovaAbaWeb()
        {
            LimitarAbasWeb();
            string id = "web-" + (++contador);
            abasWeb.Add(id);
            Aba a = await NovaAba(id, "web");
            return a;
        }

        async Task AbrirWeb(string url)
        {
            Aba a = await NovaAbaWeb();
            a.Url = url;
            a.Wv.CoreWebView2.Navigate(url);
            Mostrar(a.Id);
        }

        async Task MostrarNavegador()
        {
            string id = ultimaWeb != null && abas.ContainsKey(ultimaWeb) ? ultimaWeb : abasWeb.LastOrDefault(x => abas.ContainsKey(x));
            if (id != null) Mostrar(id);
            else await AbrirWeb(Programa.PaginaInicialWeb);
        }

        static string Endereco(string texto)
        {
            texto = (texto ?? "").Trim();
            if (texto.Length == 0) return Programa.PaginaInicialWeb;
            if (Regex.IsMatch(texto, "^https?://", RegexOptions.IgnoreCase)) return texto;
            if (!texto.Contains(" ") && Regex.IsMatch(texto, @"^[\w\-]+(\.[\w\-]+)+(:\d+)?([/?#].*)?$")) return "https://" + texto;
            return "https://www.google.com/search?q=" + Uri.EscapeDataString(texto);
        }

        void Fechar(string id)
        {
            Aba a;
            if (!abas.TryGetValue(id, out a) || a.Tipo != "web") return;
            int pos = abasWeb.IndexOf(id);
            abas.Remove(id);
            abasWeb.Remove(id);
            historico.Remove(id);
            area.Controls.Remove(a.Wv);
            try { a.Wv.Dispose(); } catch { }
            if (ultimaWeb == id) ultimaWeb = null;
            if (ativo == id)
            {
                ativo = null;
                if (abasWeb.Count > 0) Mostrar(abasWeb[Math.Max(0, Math.Min(pos, abasWeb.Count) - 1)]);
                else
                {
                    string volta = historico.LastOrDefault(x => abas.ContainsKey(x));
                    Mostrar(volta ?? "inicio");
                }
            }
            AvisarAbas();
        }

        // links que abrem "em nova janela" dentro dos sites viram abas do navegador
        async void NovaJanela(object s, CoreWebView2NewWindowRequestedEventArgs e)
        {
            string uri = e.Uri ?? "";
            string esquema = uri.Contains(":") ? uri.Substring(0, uri.IndexOf(':')).ToLowerInvariant() : "";
            if (esquema != "" && esquema != "http" && esquema != "https" && esquema != "about" && esquema != "blob" && esquema != "data" && esquema != "file")
            {
                e.Handled = true;
                try { Process.Start(uri); } catch { }
                return;
            }
            CoreWebView2Deferral adiar = e.GetDeferral();
            try
            {
                Aba a = await NovaAbaWeb();
                a.Url = uri;
                e.NewWindow = a.Wv.CoreWebView2;
                e.Handled = true;
                Mostrar(a.Id);
            }
            catch (Exception ex) { Programa.Registrar("nova janela: " + ex.Message); }
            finally { adiar.Complete(); }
        }

        // ---------- pedidos das páginas do portal ----------
        async void Mensagem(object s, CoreWebView2WebMessageReceivedEventArgs e)
        {
            if (!Programa.Interno(e) || saindo) return;
            var d = Programa.Ler(e);
            if (d == null) return;
            CoreWebView2 origem = s as CoreWebView2;
            string acao = Programa.S(d, "acao");
            string id = Programa.S(d, "id");
            Aba a;
            Aba web = null;
            if (ativo != null && abas.TryGetValue(ativo, out a) && a.Tipo == "web") web = a;
            try
            {
                switch (acao)
                {
                    case "abrir":
                        if (!Regex.IsMatch(id, "^[a-z0-9-]{1,40}$")) return;
                        await Abrir(id, false);
                        break;
                    case "mural":
                        EnviarMural();
                        break;
                    case "navegador":
                        await MostrarNavegador();
                        break;
                    case "webNova":
                        await AbrirWeb(Endereco(Programa.S(d, "texto")));
                        break;
                    case "webMostrar":
                        if (abas.TryGetValue(id, out a) && a.Tipo == "web") Mostrar(id);
                        break;
                    case "webFechar":
                        Fechar(id);
                        break;
                    case "webIr":
                        if (web != null) web.Wv.CoreWebView2.Navigate(Endereco(Programa.S(d, "texto")));
                        else await AbrirWeb(Endereco(Programa.S(d, "texto")));
                        break;
                    case "webAvancar":
                        if (web != null && web.Wv.CoreWebView2.CanGoForward) web.Wv.CoreWebView2.GoForward();
                        break;
                    case "voltar":
                        if (ativo != null && abas.TryGetValue(ativo, out a) && a.Wv.CoreWebView2 != null && a.Wv.CoreWebView2.CanGoBack)
                            a.Wv.CoreWebView2.GoBack();
                        break;
                    case "recarregar":
                        if (ativo != null && abas.TryGetValue(ativo, out a) && a.Wv.CoreWebView2 != null) a.Wv.CoreWebView2.Reload();
                        // no Início, "Atualizar" também busca o mural no GitHub na hora (sem esperar os 5 minutos)
                        if (ativo == "inicio") { var _ = AtualizarMural(); }
                        break;
                    case "zoom":
                        if (ativo != null && abas.TryGetValue(ativo, out a))
                        {
                            double delta;
                            double.TryParse(Programa.S(d, "delta"), NumberStyles.Float, CultureInfo.InvariantCulture, out delta);
                            double z = delta == 0 ? 1.0 : Math.Max(0.75, Math.Min(2.0, a.Wv.ZoomFactor + delta));
                            a.Wv.ZoomFactor = z;
                            AvisarMenu(new { tipo = "zoom", pct = (int)Math.Round(z * 100) });
                        }
                        break;
                    case "ajuda":
                        {
                            string num = Programa.S(cfg, "whatsappSuporte");
                            if (num.Length >= 10 && Config.Sistema(cfg, "whatsapp") != null)
                                await Abrir("whatsapp", "https://web.whatsapp.com/send?phone=" + num, true);
                            else
                            {
                                await Abrir("inicio", false);
                                if (abas.TryGetValue("inicio", out a)) await a.Wv.CoreWebView2.ExecuteScriptAsync("window.mostrarAjuda && mostrarAjuda()");
                            }
                        }
                        break;
                    case "trocar":
                        if (saindo) return;
                        saindo = true;
                        Programa.Registrar("trocar: " + nome);
                        await EncerrarNavegador();
                        encerrado = true;
                        Programa.Reiniciar(null);
                        break;
                    case "listar":
                        if (origem != null) Listar(origem, Programa.S(d, "pasta"));
                        break;
                    case "abrirArquivo":
                        await AbrirArquivo(Programa.S(d, "caminho"));
                        break;
                    case "abrirPasta":
                        string p = Resolver(Programa.S(d, "pasta")) ?? pastaArquivos;
                        Process.Start("explorer.exe", "\"" + p + "\"");
                        break;
                }
            }
            catch (Exception ex) { Programa.Registrar("mensagem " + acao + ": " + ex.Message); }
        }

        // ---------- Meus arquivos ----------
        string Resolver(string rel)
        {
            rel = (rel ?? "").Replace('/', '\\').TrimStart('\\');
            string baseDir = Path.GetFullPath(pastaArquivos).TrimEnd('\\') + "\\";
            string full = Path.GetFullPath(Path.Combine(pastaArquivos, rel));
            if (!(full.TrimEnd('\\') + "\\").StartsWith(baseDir, StringComparison.OrdinalIgnoreCase)) return null;
            return full;
        }

        void Listar(CoreWebView2 c, string rel)
        {
            Directory.CreateDirectory(pastaArquivos);
            string p = Resolver(rel);
            if (p == null || !Directory.Exists(p)) { p = pastaArquivos; rel = ""; }
            var itens = new List<object>();
            DirectoryInfo di = new DirectoryInfo(p);
            foreach (DirectoryInfo x in di.GetDirectories().OrderBy(y => y.Name))
            {
                if ((x.Attributes & FileAttributes.Hidden) != 0) continue;
                itens.Add(new { nome = x.Name, pasta = true, data = x.LastWriteTime.ToString("dd/MM/yyyy HH:mm"), tamanho = 0L, ext = "" });
            }
            foreach (FileInfo f in di.GetFiles().OrderByDescending(y => y.LastWriteTime))
            {
                if ((f.Attributes & FileAttributes.Hidden) != 0) continue;
                string ext = f.Extension.ToLowerInvariant();
                if (ext == ".crdownload" || ext == ".tmp" || ext == ".partial" || f.Name.StartsWith("~$")) continue;
                itens.Add(new { nome = f.Name, pasta = false, data = f.LastWriteTime.ToString("dd/MM/yyyy HH:mm"), tamanho = f.Length, ext = ext });
            }
            c.PostWebMessageAsJson(Programa.Json.Serialize(new { tipo = "arquivos", pasta = rel.Replace('\\', '/').Trim('/'), dono = nome, itens = itens }));
        }

        async Task AbrirArquivo(string rel)
        {
            string full = Resolver(rel);
            if (full == null || !File.Exists(full)) return;
            string ext = Path.GetExtension(full).ToLowerInvariant();
            if (VerDentro.Contains(ext)) await AbrirWeb(new Uri(full).AbsoluteUri);
            else Process.Start(full);   // Word, Excel etc. abrem no programa deles
        }
    }
}
