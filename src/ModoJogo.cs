// Modo jogo do Game Tools Launcher: enquanto um jogo esta na frente (VALORANT, partida do LoL, TFT, LoR, jogos da Steam
// ou de jogos_extra.txt), congela ou segura os programas do perfil do jogo e libera RAM. Ao trocar de janela, solta tudo
// na hora. Quando o jogo fecha, restaura e desliga (o programa continua na bandeja). Videos do menu, fechamento pelo
// Vanguard e relatorio de partidas sao so do VALORANT.
// Nunca abre handle do jogo, do Riot Client ou do Vanguard: descobre quem esta aberto pela lista geral do Windows.
//   GameToolsLauncher.exe --soltar          emergencia: solta o que tiver ficado congelado
//   GameToolsLauncher.exe --videos          janela dos videos do menu
//   GameToolsLauncher.exe --resolucoes      janela para criar, testar e trocar resolucoes
//   GameToolsLauncher.exe --rede            medidor ao vivo da rede (ate o roteador e ate a internet)
//   GameToolsLauncher.exe --relatorio [pasta]  so atualiza o historico a partir dos logs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
static class ModoJogo
{
    class Proc { public string Nome; public int Id, Pai, Sessao; public long Criado, Cpu; }
    class Preso { public int Id; public long Criado; public string Nome; public bool Congelado; public uint Prio; public int Io, Pag; }
    static string jogo = "VALORANT-Win64-Shipping", guarda = "vgc", nomeJogo = "VALORANT"; static bool daSteam; const string Valorant = "VALORANT-Win64-Shipping"; static string perfilId = "valorant"; static int alvosVersao = -1; static bool reabrir;
    static DateTime limpouEm = DateTime.MinValue; static bool mudouTela;
    static bool guardaVista, fechando, avisouDemora; static DateTime fechandoDesde, pediuEm = DateTime.MinValue; static bool avisouNaoAbriu; static EventWaitHandle pedidoAbrir;
    static readonly string pasta = Pastas.Valorant;
    static string arqLog { get { return Logs.Arquivo(Ativo ? nomeJogo : Logs.Programa, "modo jogo.log"); } } static readonly string arqEstado = Path.Combine(pasta, "presos.txt");
    static readonly Dictionary<string, bool> alvos = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);   // nome -> congelar?
    static readonly Dictionary<int, Preso> presos = new Dictionary<int, Preso>();
    static readonly string[] intocaveis = { "VALORANT", "Riot", "vgc", "vgtray", "vgm", "vgk", "EpicWebHelper", "League", "Discord", "explorer", "dwm", "csrss",
        "winlogon", "audiodg", "svchost", "ctfmon", "sihost", "lghub", "NVDisplay", "nvcontainer", "ProcessLasso", "ProcessGovernor", "Taskmgr", "AudioRelay", "GameOverlayUI", "GameToolsLauncher", "Deceive" };
    static List<Proc> lista = new List<Proc>();
    static HashSet<string> comSom = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    static DateTime inicio = DateTime.Now, sumiu = DateTime.MinValue, listaEm = DateTime.MinValue, somEm = DateTime.MinValue, naFrenteDesde = DateTime.MinValue, vistoEm = DateTime.MinValue;
    static bool jogoVisto, jaFoiFrente, segurando, mudando; static int minhaSessao, trocas;
    static WinEventProc gancho;
    static readonly string arqAlvos = Path.Combine(pasta, "programas.txt");
    static Mutex unico; static EventWaitHandle pedidoSair; static NotifyIcon bandeja; static ToolStripMenuItem itEstado, itPausa;
    static DateTime alvosEm, saindoDesde; static bool pausado, saindo, finalizando; static string estadoAtual = "";
    // ---- modos de linha de comando (janelas e ajudantes); devolve true se tratou ----
    public static bool Auxiliar(string[] a)
    {
        int jv = Array.IndexOf(a, "--jogo"); if (jv >= 0 && jv + 1 < a.Length) jogo = a[jv + 1];
        string[] modos = { "--vigia", "--videos", "--soltar", "--resolucoes", "--rede", "--relatorio" };
        if (a.Length == 0 || Array.IndexOf(modos, a[0]) < 0) return false;
        VideosMenu.Log = Log; VideosMenu.Iniciar(pasta); Resolucoes.Pasta = pasta;
        if (a[0] == "--vigia") Vigia(int.Parse(a[1]));
        else if (a[0] == "--videos") { SetProcessDPIAware(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); VideosMenu.Abrir(); }
        else if (a[0] == "--soltar") SoltarDoArquivo("pedido manual");
        else if (a[0] == "--resolucoes") { SetProcessDPIAware(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Resolucoes.Abrir(pasta); }
        else if (a[0] == "--rede") { Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); MedidorRede.Abrir(Path.Combine(pasta, "dados")); }
        else { lista = Ler(); Relatorio.Processar(Path.Combine(pasta, "dados"), a.Length > 1 ? new[] { a[1], PastaLogs } : new[] { PastaLogs }, null, -1, DateTime.MaxValue, -1, IdDoJogo() != 0); }
        return true;
    }
    // ---- ligar e desligar dentro do programa ----
    public static bool Ativo { get { return unico != null; } }
    static System.Windows.Forms.Timer relogio; static IntPtr g1, g2; static EventWaitHandle fimVigia; static bool preparado;
    // uma vez, logo depois que o programa abre: desfaz o que tiver ficado de uma execucao interrompida
    public static void Preparar()
    {
        if (preparado) return; preparado = true;
        VideosMenu.Log = Log; VideosMenu.Iniciar(pasta); Resolucoes.Pasta = pasta; minhaSessao = Process.GetCurrentProcess().SessionId;
        pedidoSair = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\GameToolsLauncher.Jogo.Sair");
        pedidoAbrir = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\GameToolsLauncher.Jogo.Abrir");
        fimVigia = new EventWaitHandle(false, EventResetMode.ManualReset, "Local\\GameToolsLauncher.Jogo.Fim");
        SoltarDoArquivo("sobra de uma execucao anterior");
        lista = Ler(); if (IdDoJogo() == 0) VideosMenu.Devolver("sobra de uma execucao anterior");
    }
    // Abre o jogo direto (abrir = true) ou so acompanha um jogo ja aberto. O programa ja trocou a conta e preparou o Riot Client.
    public static void Ligar(bool abrir) { Ligar(Valorant, "VALORANT", false, abrir, "valorant"); }
    public static string JogoAtivo { get { return Ativo ? nomeJogo : null; } }
    // Liga o modo jogo para o processo dado (um jogo por vez). abrir = abrir o VALORANT direto.
    public static void Ligar(string processo, string nome, bool steam, bool abrir, string perfil)
    {
        Preparar();
        if (Ativo) { if (abrir) { if (jogo != Valorant || !jogoVisto) cliqueEm = DateTime.Now; AbrirJogo(); } return; } // ja acompanha um jogo: o VALORANT abre e e acompanhado quando o outro fechar
        jogo = processo; nomeJogo = nome; daSteam = steam; perfilId = perfil; guarda = processo == Valorant ? "vgc" : "";
        bool novo; var mx = new Mutex(true, "Local\\GameToolsLauncher.Jogo", out novo);
        if (!novo) { mx.Close(); Balao(L.T("Outro assistente de jogo está ligado.", "Another game assistant is on.")); return; }
        unico = mx; Zerar(); bandeja = Inicio.Icone;
        try { LerAlvos(); } catch (Exception e) { Log("programas.txt: " + e.Message); }
        Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.AboveNormal;
        fimVigia.Reset(); Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--vigia " + Process.GetCurrentProcess().Id + " --jogo " + jogo) { UseShellExecute = false, CreateNoWindow = true });
        Log("inicio; jogo=" + jogo + "; alvos=" + alvos.Count);
        lista = Ler(); listaEm = DateTime.Now; bool jaAberto = IdDoJogo() != 0;
        if (jaAberto) { jaFoiFrente = true; Log("o jogo ja estava aberto: so acompanha"); }    // sem fase de abertura: so segura quando voce entrar no jogo
        else if (abrir) { cliqueEm = DateTime.Now; AbrirJogo(); }
        Balao(jaAberto ? L.T("Modo jogo ligado para o " + nomeJogo + ".", "Game mode on for " + nomeJogo + ".") : abrir ? L.T("Modo jogo ligado. Abrindo o " + nomeJogo + " direto.", "Game mode on. Opening " + nomeJogo + " directly.") : L.T("Modo jogo ligado.", "Game mode on."));
        gancho = delegate { Avaliar(); };
        g1 = SetWinEventHook(3, 3, IntPtr.Zero, gancho, 0, 0, 2);          // troca de janela
        g2 = SetWinEventHook(0x14, 0x14, IntPtr.Zero, gancho, 0, 0, 2);    // inicio do alt-tab
        relogio = new System.Windows.Forms.Timer { Interval = 250 }; relogio.Tick += delegate { Avaliar(); }; relogio.Start();
        Avaliar();
    }
    static void Zerar()
    {
        jogoVisto = jaFoiFrente = segurando = mudando = guardaVista = fechando = avisouDemora = saindo = finalizando = avisouNaoAbriu = mudouTela = false;
        inicio = DateTime.Now; sumiu = listaEm = somEm = naFrenteDesde = vistoEm = pediuEm = cliqueEm = amostraEm = limpouEm = DateTime.MinValue;
        trocas = 0; amostras.Clear(); cpuAntes.Clear(); estadoAtual = ""; presos.Clear(); if (itPausa != null) itPausa.Checked = false; pausado = false;
    }
    static void Desligar()
    {
        if (relogio != null) { relogio.Stop(); relogio.Dispose(); relogio = null; }
        if (g1 != IntPtr.Zero) { UnhookWinEvent(g1); g1 = IntPtr.Zero; } if (g2 != IntPtr.Zero) { UnhookWinEvent(g2); g2 = IntPtr.Zero; }
        if (fimVigia != null) fimVigia.Set();                      // o vigia desta vez pode sair
        if (unico != null) { try { unico.ReleaseMutex(); } catch { } unico.Close(); unico = null; }
        try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Normal; } catch { }
    }
    // o programa esta saindo: solta tudo
    public static void Encerrar() { if (!Ativo) return; Soltar("encerrando"); Desligar(); Log("fim; trocas de janela: " + trocas); }
    // nomes dos processos abertos, pela mesma lista barata (sem abrir nenhum processo)
    public static HashSet<string> Nomes() { var s = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (var p in Ler()) s.Add(p.Nome); return s; }
    static DialogResult Perguntar(bool aberto)
    {
        using (var f = new Form())
        {
            f.Text = Inicio.Nome; f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = f.MinimizeBox = false; f.StartPosition = FormStartPosition.CenterScreen;
            f.TopMost = true; f.Font = new Font("Segoe UI", 10f); f.BackColor = Color.White; f.Icon = Icones.Jogo(nomeJogo, Icones.Vermelho); f.AutoScaleMode = AutoScaleMode.Dpi; f.ClientSize = new Size(430, aberto ? 190 : 150);
            var titulo = new Label { Text = aberto ? L.T("O modo jogo e o VALORANT estão abertos", "Game mode and VALORANT are open") : L.T("O modo jogo está ligado", "Game mode is on"), Font = new Font("Segoe UI Semibold", 12f), AutoSize = false, Bounds = new Rectangle(20, 18, 390, 28) };
            var texto = new Label { Text = aberto ? L.T("Deseja encerrar os dois?\n\nSe você estiver em uma partida, sair agora conta como abandono.", "Close both?\n\nIf you are in a match, leaving now counts as abandoning it.") : L.T("O jogo ainda não abriu. Deseja encerrar o assistente?", "The game hasn't opened yet. Turn off the assistant?"), AutoSize = false, Bounds = new Rectangle(20, 52, 390, aberto ? 80 : 40) };
            var sim = new Button { Text = L.T("Sim", "Yes"), DialogResult = DialogResult.Yes, Bounds = new Rectangle(210, f.ClientSize.Height - 48, 95, 32) };
            var nao = new Button { Text = L.T("Não", "No"), DialogResult = DialogResult.No, Bounds = new Rectangle(315, f.ClientSize.Height - 48, 95, 32) };
            f.Controls.AddRange(new Control[] { titulo, texto, nao, sim }); if (!aberto) f.Controls.Add(new Button { Text = L.T("Abrir o jogo", "Open the game"), DialogResult = DialogResult.Retry, Bounds = new Rectangle(20, f.ClientSize.Height - 48, 130, 32) });
            f.AcceptButton = f.CancelButton = nao; f.ActiveControl = nao;
            f.Shown += delegate { f.Activate(); };
            return f.ShowDialog();
        }
    }
    // ---- itens na bandeja: os do modo jogo valem para qualquer jogo; o submenu VALORANT tem so o que e dele ----
    public static ToolStripItem[] ItensGlobais()
    {
        estadoAtual = ""; // o proximo Estado() reescreve a linha de estado (menu refeito ao trocar o idioma)
        itEstado = new ToolStripMenuItem(L.T("Modo jogo: desligado", "Game mode: off")) { Enabled = false }; itPausa = new ToolStripMenuItem(L.T("Pausar o modo jogo (soltar os programas)", "Pause game mode (release programs)")) { CheckOnClick = true };
        itPausa.CheckedChanged += delegate { pausado = itPausa.Checked; Log(pausado ? "pausado" : "retomado"); if (pausado) Soltar("pausa"); };
        var parar = new ToolStripMenuItem(L.T("Desligar o modo jogo (o jogo continua)", "Turn off game mode (the game keeps running)"), null, delegate { Finalizar(L.T("Modo jogo desligado. Programas liberados.", "Game mode off. Programs released.")); });
        var mr = new ToolStripMenuItem(L.T("Resolução", "Resolution")); mr.DropDownItems.Add("...");
        mr.DropDownOpening += delegate
        {
            Preparar(); mr.DropDownItems.Clear(); string at = Resolucoes.AtualNome(); double ant = -1;
            foreach (var r in Resolucoes.Ler())
            {
                var x = r; double g = Math.Round(r.Alarga, 2); if (ant >= 0 && g != ant) mr.DropDownItems.Add(new ToolStripSeparator()); ant = g;
                mr.DropDownItems.Add(new ToolStripMenuItem(r.Nome + "   " + r.Proporcao + (r.Nativa ? L.T("   nativa", "   native") : g > 1 ? "   " + g.ToString("0.00", new System.Globalization.CultureInfo("pt-BR")) + L.T("x mira e HUD", "x crosshair and HUD") : ""), null, delegate { string e = Resolucoes.Trocar(x); mudouTela = !x.Nativa && e == ""; Log("resolucao " + x.Nome + (e == "" ? " aplicada" : ": " + e)); if (e != "") Balao(e); }) { Checked = r.Nome == at });
            }
            mr.DropDownItems.Add(new ToolStripSeparator()); mr.DropDownItems.Add(L.T("Incluir e comparar...", "Add and compare..."), null, delegate { Process.Start(Application.ExecutablePath, "--resolucoes"); });
        };
        var rede = new ToolStripMenuItem(L.T("Medir a rede ao vivo", "Live network meter"), null, delegate { Process.Start(Application.ExecutablePath, "--rede"); });
        itPausa.Tag = parar;
        return new ToolStripItem[] { itEstado, itPausa, parar, mr, rede };
    }
    // atualiza o que so vale com o modo jogo ligado (chamado quando o menu abre)
    public static void AtualizarMenu() { if (itPausa == null) return; var parar = itPausa.Tag as ToolStripItem; itPausa.Visible = Ativo; if (parar != null) parar.Visible = Ativo; if (!Ativo) itEstado.Text = L.T("Modo jogo: desligado", "Game mode: off"); }
    public static ToolStripMenuItem MenuValorant()
    {
        var m = new ToolStripMenuItem("VALORANT");
        var abrir = new ToolStripMenuItem(L.T("Abrir o Valorant", "Open VALORANT"), null, delegate { Inicio.AbrirJogo(null, "valorant"); }) { Font = new Font(m.Font, FontStyle.Bold) };
        var reiniciar = new ToolStripMenuItem(L.T("Reiniciar o Valorant", "Restart VALORANT"), null, delegate { ReiniciarValorant(); });
        var fechar = new ToolStripMenuItem(L.T("Fechar o Valorant", "Close VALORANT"), null, delegate { lista = Ler(); var r = Perguntar(lista.Exists(x => x.Nome.Equals(Valorant, StringComparison.OrdinalIgnoreCase))); if (r == DialogResult.Yes) EncerrarTudo(); else if (r == DialogResult.Retry) Inicio.AbrirJogo(null, "valorant"); });
        m.DropDownItems.Add(abrir); m.DropDownItems.Add(L.T("Vídeos do menu...", "Menu videos..."), null, delegate { Process.Start(Application.ExecutablePath, "--videos"); }); m.DropDownItems.Add(new ToolStripSeparator()); m.DropDownItems.Add(reiniciar); m.DropDownItems.Add(fechar);
        m.DropDownOpening += delegate { bool aberto = Ler().Exists(x => x.Nome.Equals(Valorant, StringComparison.OrdinalIgnoreCase)); fechar.Enabled = reiniciar.Enabled = aberto; };
        return m;
    }
 // Fecha o VALORANT e abre de novo quando ele terminar de fechar.
    static void ReiniciarValorant()
    {
        lista = Ler(); if (!lista.Exists(x => x.Nome.Equals(Valorant, StringComparison.OrdinalIgnoreCase))) { Inicio.AbrirJogo(null, "valorant"); return; }
        if (MessageBox.Show(L.T("Fechar e abrir o VALORANT de novo?\n\nSe você estiver numa partida, sair agora conta como abandono.", "Close and reopen VALORANT?\n\nIf you are in a match, leaving now counts as abandoning it."), Inicio.Nome, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        if (!Ativo || jogo != Valorant) Ligar(false);
        reabrir = true; Log("reiniciar o VALORANT"); EncerrarTudo();
    }
    static void Estado(string texto, Color cor)
    {
        if (bandeja == null || !Ativo || texto == estadoAtual) return; estadoAtual = texto; itEstado.Text = nomeJogo + ": " + texto;
        string d = L.T("Modo jogo: ", "Game mode: ") + texto; bandeja.Text = d.Length > 63 ? d.Substring(0, 63) : d;
        bandeja.Icon = Icones.Jogo(nomeJogo, cor); // a letra do jogo na cor do estado (V = VALORANT, L = LoL...)
    }
    static void Balao(string t) { Inicio.Balao(nomeJogo, t, null, false); }
    // ---- estatisticas: anota o que o log do jogo nao traz, a cada 4 s, com a lista que ja foi lida ----
    static string PastaLogs { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"VALORANT\Saved\Logs"); } }
    static readonly List<Amostra> amostras = new List<Amostra>(); static readonly Dictionary<int, long> cpuAntes = new Dictionary<int, long>(); static DateTime amostraEm = DateTime.MinValue; static DateTime cliqueEm = DateTime.MinValue;
    static void Anotar(bool naFrente)
    {
        var agora = DateTime.Now; double dt = (agora - amostraEm).TotalSeconds; if (dt < 3.9) return;
        double ocioso = 0, jg = 0, vg = 0; bool tem = cpuAntes.Count > 0;
        foreach (var p in lista)
        {
            bool ej = p.Nome.Equals(jogo, StringComparison.OrdinalIgnoreCase), ev = p.Nome.Equals(guarda, StringComparison.OrdinalIgnoreCase); if (p.Id != 0 && !ej && !ev) continue;
            long antes; if (cpuAntes.TryGetValue(p.Id, out antes)) { double v = (p.Cpu - antes) / 1e5 / dt; if (p.Id == 0) ocioso = v; else if (ej) jg = v; else vg = v; }
            cpuAntes[p.Id] = p.Cpu;
        }
        amostraEm = agora; if (tem) amostras.Add(new Amostra { T = agora, Total = Math.Max(0, 100 - ocioso / Environment.ProcessorCount), Jogo = jg, Vanguard = vg, Livre = LivreMB(), Frente = naFrente, Roteador = pgCasa.Ms, Riot = pgRiot.Ms, Res = naFrente ? ResNaTela() : "" });
        pgCasa.Medir(); pgRiot.Medir();
    }
    // dois pings pequenos por amostra: ate o roteador (sua casa) e ate o primeiro ponto da internet (operadora)
    class Sonda
    {
        readonly Ping p = new Ping(); readonly Func<string> destino; bool ocupado; string alvo; int falhas; public double Ms = -1;   // -1 = sem medida, 999 = sem resposta
        public Sonda(Func<string> d) { destino = d; p.PingCompleted += (o, e) => { ocupado = false; bool ok = e.Error == null && !e.Cancelled && e.Reply != null && e.Reply.Status == IPStatus.Success; Ms = ok ? e.Reply.RoundtripTime : 999; falhas = ok ? 0 : falhas + 1; }; }
        public void Medir() { if (ocupado) return; try { if (alvo == null || falhas > 20) { alvo = destino(); falhas = 0; } if (alvo == null) return; ocupado = true; p.SendAsync(alvo, 950, null); } catch { ocupado = false; Ms = -1; } }
    }
    static readonly Sonda pgCasa = new Sonda(Rede.Roteador), pgRiot = new Sonda(Rede.Internet);
    static string ResNaTela() { try { var s = Resolucao.LerSinal(); return s == null ? "" : s.FonteW + "x" + s.FonteH; } catch { return ""; } }
    static string FecharEstatisticas()
    {
        try
        {
#if !TESTE
            if (jogo != "VALORANT-Win64-Shipping") return null;
#endif
            double ab = -1; var log = Path.Combine(PastaLogs, "ShooterGame.log");
            if (cliqueEm != DateTime.MinValue && File.Exists(log)) using (var sr = new StreamReader(new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)))
            {
                string l; while ((l = sr.ReadLine()) != null) if (l.Contains("TransitionToMainMenu to MainMenu")) { var t = DateTime.SpecifyKind(DateTime.ParseExact(l.Substring(1, 19), "yyyy.MM.dd-HH.mm.ss", System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc).ToLocalTime(); if (t > cliqueEm) ab = (t - cliqueEm).TotalSeconds; break; }
            }
            lista = Ler(); string r = Relatorio.Processar(Path.Combine(pasta, "dados"), new[] { PastaLogs }, amostras, ab, cliqueEm, trocas, IdDoJogo() != 0); Log("estatisticas: " + (r ?? "nenhuma partida nova"));
            try { var h = Path.Combine(pasta, @"dados\relatorio.html"); if (File.Exists(h)) File.Copy(h, Path.Combine(Desempenho.PastaDo("VALORANT"), "partidas.html"), true); } catch { } // o detalhado fica junto do desempenho
            return r;
        }
        catch (Exception e) { Log("estatisticas: " + e.Message); return null; }
    }
    static void VerRelatorio() { var f = Path.Combine(Desempenho.PastaDo("VALORANT"), "desempenho.html"); if (!File.Exists(f)) f = Path.Combine(pasta, @"dados\relatorio.html"); if (File.Exists(f)) Process.Start(f); else Balao(L.T("Ainda não há partidas registradas.", "No matches recorded yet.")); }
    // ---- encerramento ----
    static int IdDoJogo() { var p = lista.Find(x => x.Nome.Equals(jogo, StringComparison.OrdinalIgnoreCase)); return p == null ? 0 : p.Id; }
    static void EncerrarTudo()
    {
        if (saindo || finalizando) return; saindo = true; saindoDesde = DateTime.Now; Soltar("pedido para encerrar");
        int id = IdDoJogo(); Log("encerrando o assistente" + (id != 0 ? " e o jogo" : "")); Estado(L.T("Encerrando", "Closing"), Color.Gray);
        if (id != 0) EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p); if (p == id && IsWindowVisible(h)) PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); return true; }, IntPtr.Zero);   // o mesmo que clicar no X
    }
    static void Finalizar(string aviso)
    {
        if (finalizando || !Ativo) return; finalizando = true; Soltar("encerrando"); lista = Ler(); bool fechou = IdDoJogo() == 0; if (fechou) VideosMenu.Devolver("jogo fechado"); if (mudouTela) { Resolucao.Nativa(); mudouTela = false; Log("tela de volta para a nativa"); } Estado(L.T("Encerrado", "Closed"), Color.Gray); Log(aviso);
        string est = FecharEstatisticas(), rel = null; try { rel = Desempenho.Registrar(nomeJogo, jogo, amostras, vistoEm != DateTime.MinValue ? vistoEm : inicio, trocas); } catch (Exception e) { Log("desempenho: " + e.Message); }
        Desligar(); Log("fim; trocas de janela: " + trocas);
        if (est != null) Inicio.Balao(nomeJogo, est + L.T(" Clique para ver o relatório.", " Click to see the report."), VerRelatorio, false);
        else if (rel != null && fechou) { var r = rel; Inicio.Balao(nomeJogo, aviso + L.T(" Desempenho registrado: clique para ver.", " Performance recorded: click to see."), () => Process.Start(r), false); } else Balao(aviso);
        bool reabrirAgora = reabrir; reabrir = false;
        Inicio.FimDeJogo(fechou && !daSteam && !reabrirAgora);    // devolve o que foi fechado para jogar, volta o icone e fecha o Riot Client se nada mais usar
        if (reabrirAgora) Inicio.ReabrirDepois("valorant");
    }
    // Abre o jogo direto, sem passar pelo botao Play. O programa ja deixou o Riot Client fechado, ou aberto so se ele serve
    // (no modo offline, ou com outro jogo aberto); com ele fechado, abre offline (chat pelo proxy embutido) ou direto.
    static void AbrirJogo()
    {
        string exe = Motor.CaminhoRiot();
        if (exe == null) { Log("Riot Client nao encontrado"); Balao(L.T("Não encontrei o Riot Client. Abra o jogo por ele.", "Riot Client not found. Open the game through it.")); return; }
        lista = Ler(); if (lista.Exists(x => x.Nome.Equals(Valorant, StringComparison.OrdinalIgnoreCase))) return;
        if (lista.Exists(EhRiot)) { Process.Start(new ProcessStartInfo(exe, "--launch-product=valorant --launch-patchline=live") { UseShellExecute = true }); Log("Riot Client ja aberto: pedido o jogo a ele"); }
        else if (Motor.Offline) { var e = ChatOffline.Ligar(); if (e != null) { Balao(e); return; } Process.Start(new ProcessStartInfo(exe, ChatOffline.Argumento + " --launch-product=valorant --launch-patchline=live --allow-direct-launch") { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) }); Log("abrindo offline (chat pelo proxy embutido)"); }
        else { Process.Start(new ProcessStartInfo(exe, "--launch-product=valorant --launch-patchline=live --allow-direct-launch") { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) }); Log("pedido para abrir o jogo direto"); }
        pediuEm = inicio = DateTime.Now; avisouNaoAbriu = false;
    }
    static bool EhRiot(Proc p) { return p.Nome.Equals("RiotClientServices", StringComparison.OrdinalIgnoreCase) || p.Nome.Equals("Riot Client", StringComparison.OrdinalIgnoreCase); }
    static void LerAlvos()
    {
        // o perfil do jogo (ou o padrao): segurar e congelar valem por nome de processo
        alvos.Clear(); alvosVersao = Perfis.Versao;
        foreach (var x in Perfis.DoJogo(perfilId).Programas.Values) if (x.Acao == "congelar" || x.Acao == "segurar") foreach (var n in x.Processos) if (!Intocavel(n)) alvos[n] = x.Acao == "congelar";
    }
    static bool Intocavel(string n) { foreach (var x in intocaveis) if (n.StartsWith(x, StringComparison.OrdinalIgnoreCase)) return true; return false; }
    static void Avaliar()
    {
        if (mudando || finalizando) return; mudando = true;
        try
        {
            if (pedidoSair.WaitOne(0)) EncerrarTudo();
            if (jogoVisto && !saindo) Anotar(naFrenteDesde != DateTime.MinValue);
            if (pedidoAbrir.WaitOne(0) && !jogoVisto) AbrirJogo();
            if (!jogoVisto && !avisouNaoAbriu && pediuEm != DateTime.MinValue && (DateTime.Now - pediuEm).TotalSeconds > 75) { avisouNaoAbriu = true; Log("jogo nao abriu em 75 s"); Balao(L.T("O Valorant ainda não abriu. Veja se o Riot Client pede login ou atualização.", "VALORANT hasn't opened yet. Check whether the Riot Client is asking for a login or an update.")); }
            if (saindo)
            {
                lista = Ler(); bool fechou = IdDoJogo() == 0;
                if (fechou || (DateTime.Now - saindoDesde).TotalSeconds > 25) Finalizar(fechou ? L.T("Encerrado. Programas liberados.", "Closed. Programs released.") : L.T("O Valorant não fechou sozinho: feche pelo menu do jogo.", "VALORANT didn't close by itself: close it from the game menu."));
                return;
            }
            uint pid; GetWindowThreadProcessId(GetForegroundWindow(), out pid);
            if ((DateTime.Now - listaEm).TotalSeconds > 4 || !lista.Exists(x => x.Id == (int)pid)) { lista = Ler(); listaEm = DateTime.Now; if (Perfis.Versao != alvosVersao) { Soltar("perfil alterado"); LerAlvos(); } }
            var fp = lista.Find(x => x.Id == (int)pid); string frente = fp == null ? "" : fp.Nome;
            bool aberto = lista.Exists(x => x.Nome.Equals(jogo, StringComparison.OrdinalIgnoreCase)), naFrente = frente.Equals(jogo, StringComparison.OrdinalIgnoreCase);
            if (aberto) { if (!jogoVisto) { jogoVisto = true; vistoEm = DateTime.Now; if (jogo == Valorant && VideosMenu.Ligado) new Thread(() => VideosMenu.Aplicar()) { IsBackground = true }.Start(); Log("jogo aberto"); } sumiu = DateTime.MinValue; }
            else if (jogoVisto) { if (sumiu == DateTime.MinValue) sumiu = DateTime.Now; if ((DateTime.Now - sumiu).TotalSeconds > 15) { Finalizar(L.T(nomeJogo + " fechado. Programas liberados.", nomeJogo + " closed. Programs released.")); return; } }
            else if ((DateTime.Now - inicio).TotalMinutes > 20) { Finalizar(L.T("O Valorant não abriu em 20 minutos. Assistente encerrado.", "VALORANT didn't open in 20 minutes. Assistant stopped.")); return; }
            // o Vanguard encerra antes do jogo: sinal de que ele esta fechando. Nessa hora nada pode ficar congelado
            if (aberto)
            {
                bool g = lista.Exists(x => x.Nome.Equals(guarda, StringComparison.OrdinalIgnoreCase));
                if (g) { guardaVista = true; if (fechando) { fechando = avisouDemora = false; Log("o jogo continua aberto"); } }
                else if (guardaVista && !fechando) { fechando = true; fechandoDesde = DateTime.Now; Log("o jogo esta fechando"); Soltar("jogo fechando"); }
                if (fechando)
                {
                    Estado(L.T("Valorant fechando, programas liberados", "VALORANT closing, programs released"), Color.Gray);
                    if (!avisouDemora && (DateTime.Now - fechandoDesde).TotalSeconds > 20) { avisouDemora = true; Log("fechamento demorado"); Balao(L.T("O Valorant está demorando para fechar. Se não sair, encerre-o pelo Gerenciador de Tarefas.", "VALORANT is taking long to close. If it doesn't exit, end it in Task Manager.")); }
                    return;
                }
                // nao usar IsHungAppWindow aqui: da falso alarme com o jogo rodando, e soltar tudo no meio do round causa travada
            }
            if (pausado) { Estado(L.T("Pausado", "Paused"), Color.Gray); return; }
            if (naFrente)
            {
                if (!jaFoiFrente) { jaFoiFrente = true; Log("jogo na frente pela 1a vez"); }
                if (naFrenteDesde == DateTime.MinValue) naFrenteDesde = DateTime.Now;
                if (segurando || (DateTime.Now - naFrenteDesde).TotalMilliseconds > 1500) Segurar(null);     // espera 1,5 s: evita congelar em alt-tab rapido
            }
            else
            {
                naFrenteDesde = DateTime.MinValue;
                // abrindo: segura tudo, menos o que voce estiver usando; no maximo 3 min ate o jogo surgir e 2 min depois disso
                bool abrindo = !jaFoiFrente && (aberto ? (DateTime.Now - vistoEm).TotalMinutes < 2 : !jogoVisto && (DateTime.Now - inicio).TotalMinutes < 3);
                if (abrindo) Segurar(frente);
                else if (segurando) { trocas++; Soltar("saiu do jogo para " + frente); }
            }
            var amarelo = Color.FromArgb(214, 150, 20); string n = presos.Count + L.T(" processos segurados", " processes held");
            if (naFrente) Estado(L.T("Jogo na frente, ", "Game in front, ") + n, Color.FromArgb(30, 150, 80));
            else if (!jogoVisto) Estado(L.T("Esperando o Valorant abrir", "Waiting for VALORANT to open"), amarelo);
            else if (segurando) Estado(L.T("Abrindo, ", "Opening, ") + n, amarelo);
            else Estado(L.T("Jogo no fundo, programas liberados", "Game in background, programs released"), Color.FromArgb(60, 110, 190));
        }
        catch (Exception e) { Log("erro em Avaliar: " + e.Message); Soltar("erro"); }
        finally { mudando = false; }
    }
    static bool Alvo(Proc p, out bool congelar)
    {
        congelar = false; if (p.Sessao != minhaSessao || Intocavel(p.Nome)) return false;
        if (daSteam && (p.Nome.Equals("steam", StringComparison.OrdinalIgnoreCase) || p.Nome.StartsWith("steamwebhelper", StringComparison.OrdinalIgnoreCase))) return false; // o jogo usa a Steam
        if (alvos.TryGetValue(p.Nome, out congelar)) return true;
        if (!p.Nome.Equals("msedgewebview2", StringComparison.OrdinalIgnoreCase)) return false;
        var q = p; for (int i = 0; i < 6; i++)      // paginas embutidas seguem o programa dono
        {
            var pai = lista.Find(x => x.Id == q.Pai && x.Criado <= q.Criado); if (pai == null || Intocavel(pai.Nome)) return false;
            if (alvos.TryGetValue(pai.Nome, out congelar)) return true; q = pai;
        }
        return false;
    }
    static void Segurar(string emUso)
    {
        if ((DateTime.Now - somEm).TotalSeconds > 10 || !segurando) { comSom = ProgramasComSom(); somEm = DateTime.Now; }
        int cong = 0, seg = 0; bool mudou = false, limpar = (DateTime.Now - limpouEm).TotalMinutes > 5 || LivreMB() < 1200;
        foreach (var p in lista)
        {
            bool c; if (!Alvo(p, out c)) continue;
            bool livre = p.Nome.Equals(emUso, StringComparison.OrdinalIgnoreCase) || comSom.Contains(p.Nome);
            Preso atual; bool ja = presos.TryGetValue(p.Id, out atual) && atual.Criado == p.Criado;
            if (livre) { if (ja) { SoltarUm(atual); presos.Remove(p.Id); mudou = true; } continue; }
            if (ja) continue;
            var h = OpenProcess(0x0800 | 0x0400 | 0x0200 | 0x0100, false, p.Id); if (h == IntPtr.Zero) continue;
            try
            {
                var n = new Preso { Id = p.Id, Criado = p.Criado, Nome = p.Nome, Congelado = c, Prio = GetPriorityClass(h), Io = 2, Pag = 5 };
                int r; NtQueryInformationProcess(h, 33, ref n.Io, 4, out r); NtQueryInformationProcess(h, 39, ref n.Pag, 4, out r);
                presos[p.Id] = n; GravarEstado();                                   // grava ANTES de congelar, para o vigia poder desfazer
                int io = 0, pag = 1; NtSetInformationProcess(h, 33, ref io, 4); NtSetInformationProcess(h, 39, ref pag, 4);
                if (c) NtSuspendProcess(h); else SetPriorityClass(h, 0x40);
                if (limpar) K32EmptyWorkingSet(h);                                  // devolve a RAM; congelado nao a puxa de volta
                if (c) cong++; else seg++; mudou = true;
            }
            finally { CloseHandle(h); }
        }
        if (limpar && cong + seg > 0) limpouEm = DateTime.Now;
        if (mudou) GravarEstado();
        if (!segurando || cong + seg > 0) Log(string.Format("segurando: +{0} congelados, +{1} em espera; RAM livre {2} MB{3}", cong, seg, LivreMB(), comSom.Count > 0 ? "; com som: " + string.Join(",", comSom) : ""));
        segurando = true;
    }
    static void Soltar(string motivo)
    {
        if (presos.Count == 0) { segurando = false; return; }
        var s = Stopwatch.StartNew(); int n = presos.Count;
        foreach (var p in presos.Values) SoltarUm(p);
        presos.Clear(); segurando = false; GravarEstado();
        Log(string.Format("soltou {0} processos em {1} ms ({2})", n, s.ElapsedMilliseconds, motivo));
    }
    static void SoltarUm(Preso p)
    {
        var h = OpenProcess(0x0800 | 0x0400 | 0x0200, false, p.Id); if (h == IntPtr.Zero) return;
        try
        {
            long c, f, k, u; if (!GetProcessTimes(h, out c, out f, out k, out u) || c != p.Criado) return;    // o PID pode ter sido reaproveitado
            if (p.Congelado) NtResumeProcess(h); else if (GetPriorityClass(h) == 0x40 && p.Prio != 0) SetPriorityClass(h, p.Prio);
            NtSetInformationProcess(h, 33, ref p.Io, 4); NtSetInformationProcess(h, 39, ref p.Pag, 4);
        }
        finally { CloseHandle(h); }
    }
    // ---- seguranca: se este programa for morto a forca, o vigia descongela tudo ----
    static void Vigia(int pid)
    {
        using (var fim = new EventWaitHandle(false, EventResetMode.ManualReset, "Local\\GameToolsLauncher.Jogo.Fim"))
        try { using (var p = Process.GetProcessById(pid)) using (var h = new ManualResetEvent(false) { SafeWaitHandle = new Microsoft.Win32.SafeHandles.SafeWaitHandle(p.Handle, false) }) if (WaitHandle.WaitAny(new WaitHandle[] { h, fim }) == 1) return; } catch { }
        Thread.Sleep(300); SoltarDoArquivo("vigia: o assistente foi encerrado a forca");
        // os videos so podem voltar com o jogo fechado; se outro assistente assumir, ele cuida disso
        for (int i = 0; i < 4320; i++) { lista = Ler(); if (IdDoJogo() == 0) { Thread.Sleep(1500); VideosMenu.Devolver("vigia"); return; } bool livre; using (var m = new Mutex(false, "Local\\GameToolsLauncher.Jogo", out livre)) { } if (!livre) return; Thread.Sleep(5000); }
    }
    static void GravarEstado()
    {
        var l = new List<string>(); foreach (var p in presos.Values) l.Add(string.Join("|", new object[] { p.Id, p.Criado, p.Congelado ? 1 : 0, p.Prio, p.Io, p.Pag, p.Nome }));
        File.WriteAllLines(arqEstado, l.ToArray());
    }
    static void SoltarDoArquivo(string motivo)
    {
        if (!File.Exists(arqEstado)) return; int n = 0;
        foreach (var l in File.ReadAllLines(arqEstado))
        {
            var c = l.Split('|'); if (c.Length < 7) continue;
            SoltarUm(new Preso { Id = int.Parse(c[0]), Criado = long.Parse(c[1]), Congelado = c[2] == "1", Prio = uint.Parse(c[3]), Io = int.Parse(c[4]), Pag = int.Parse(c[5]), Nome = c[6] }); n++;
        }
        File.Delete(arqEstado); if (n > 0) Log("soltou " + n + " processos (" + motivo + ")");
    }
    static void Log(string t) { try { if (File.Exists(arqLog) && new FileInfo(arqLog).Length > 500000) File.Delete(arqLog); File.AppendAllText(arqLog, DateTime.Now.ToString("dd/MM HH:mm:ss.fff ") + t + Environment.NewLine); } catch { } }
    static long LivreMB() { var m = new MEM(); GlobalMemoryStatusEx(m); return (long)(m.avail >> 20); }
    // ---- lista geral de processos (a mesma fonte do Gerenciador de Tarefas) ----
    static int tam = 1 << 20; static IntPtr buf = Marshal.AllocHGlobal(1 << 20);
    static List<Proc> Ler()
    {
        int r; while (NtQuerySystemInformation(5, buf, tam, out r) != 0) { Marshal.FreeHGlobal(buf); tam *= 2; buf = Marshal.AllocHGlobal(tam); }
        var o = new List<Proc>(); var e = buf;
        while (true)
        {
            int prox = Marshal.ReadInt32(e), ln = Marshal.ReadInt16(e, 56); string n = ln > 0 ? Marshal.PtrToStringUni(Marshal.ReadIntPtr(e, 64), ln / 2) : "Idle";
            if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) n = n.Substring(0, n.Length - 4);
            o.Add(new Proc { Nome = n, Id = (int)Marshal.ReadInt64(e, 80), Pai = (int)Marshal.ReadInt64(e, 88), Sessao = Marshal.ReadInt32(e, 100), Criado = Marshal.ReadInt64(e, 32), Cpu = Marshal.ReadInt64(e, 40) + Marshal.ReadInt64(e, 48) });
            if (prox == 0) return o; e = IntPtr.Add(e, prox);
        }
    }
    // ---- quem esta tocando som agora ----
    static HashSet<string> ProgramasComSom()
    {
        var s = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var en = (IMMDeviceEnumerator)new MMDeviceEnumerator(); IMMDeviceCollection col; en.EnumAudioEndpoints(2, 1, out col); uint nd; col.GetCount(out nd);
            for (uint d = 0; d < nd; d++)
            {
                IMMDevice dev; col.Item(d, out dev); object o; var iid = typeof(IAudioSessionManager2).GUID; if (dev.Activate(ref iid, 23, IntPtr.Zero, out o) != 0) continue;
                IAudioSessionEnumerator se; ((IAudioSessionManager2)o).GetSessionEnumerator(out se); int ns; se.GetCount(out ns);
                for (int i = 0; i < ns; i++)
                {
                    IAudioSessionControl2 c; se.GetSession(i, out c); int est; uint pid; c.GetState(out est); c.GetProcessId(out pid); if (est != 1) continue;
                    var p = lista.Find(x => x.Id == (int)pid); if (p != null) s.Add(p.Nome);
                }
            }
        }
        catch (Exception e) { Log("som: " + e.Message); }
        return s;
    }
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator { [PreserveSig] int EnumAudioEndpoints(int fluxo, int estado, out IMMDeviceCollection c); }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceCollection { [PreserveSig] int GetCount(out uint n); [PreserveSig] int Item(uint i, out IMMDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2 { [PreserveSig] int a(IntPtr g, int f, out IntPtr c); [PreserveSig] int b(IntPtr g, int f, out IntPtr v); [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator e); }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetSession(int i, out IAudioSessionControl2 c); }
    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int s); [PreserveSig] int b(out IntPtr x); [PreserveSig] int c(IntPtr x, IntPtr g); [PreserveSig] int d(out IntPtr x); [PreserveSig] int e(IntPtr x, IntPtr g);
        [PreserveSig] int f(out Guid x); [PreserveSig] int g(IntPtr x, IntPtr y); [PreserveSig] int h(IntPtr x); [PreserveSig] int i(IntPtr x); [PreserveSig] int j(out IntPtr x); [PreserveSig] int k(out IntPtr x);
        [PreserveSig] int GetProcessId(out uint pid);
    }
    [StructLayout(LayoutKind.Sequential)] class MEM { public uint len = 64, load; public ulong tot, avail, a, b, c, d, e; }
    delegate void WinEventProc(IntPtr h, uint ev, IntPtr w, int o, int c, uint t, uint tm);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr m, WinEventProc p, uint pid, uint tid, uint f);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern uint GetPriorityClass(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool SetPriorityClass(IntPtr h, uint c);
    [DllImport("kernel32.dll")] static extern bool K32EmptyWorkingSet(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr h, out long c, out long e, out long k, out long u);
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] MEM m);
    [DllImport("ntdll.dll")] static extern int NtSuspendProcess(IntPtr h);
    [DllImport("ntdll.dll")] static extern int NtResumeProcess(IntPtr h);
    [DllImport("ntdll.dll")] static extern int NtQuerySystemInformation(int c, IntPtr b, int l, out int r);
    [DllImport("ntdll.dll")] static extern int NtQueryInformationProcess(IntPtr h, int c, ref int v, int l, out int r);
    [DllImport("ntdll.dll")] static extern int NtSetInformationProcess(IntPtr h, int c, ref int v, int l);
}
