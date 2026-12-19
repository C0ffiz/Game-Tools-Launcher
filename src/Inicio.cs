// Game Tools Launcher (GTL): trocador de contas da Riot, lancador de jogos (Riot e Steam), modo jogo e assistente do LoL
// e do VALORANT, num icone so na bandeja, em portugues e ingles. Abre a janela primeiro e liga o resto depois, para
// aparecer na hora. Fica na bandeja; a janela ja criada so e mostrada.
//   GameToolsLauncher.exe                 mostra a janela de contas e jogos
//   GameToolsLauncher.exe --bandeja       so a bandeja (para iniciar com o Windows)
//   GameToolsLauncher.exe --abrir <jogo> [--conta <usuario>]  abre direto (lol, valorant, tft, riot, steam...), na conta em uso ou na dada
//   GameToolsLauncher.exe --tela          a tela "Otimizar o PC para jogos"
//   e os auxiliares (--admin, --servicos, --videos, --resolucoes, --rede, --soltar, --relatorio)
using System; using System.Diagnostics; using System.Drawing; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Threading; using System.Windows.Forms; using Microsoft.Win32;
[assembly: System.Reflection.AssemblyTitle("Game Tools Launcher")]
[assembly: System.Reflection.AssemblyProduct("Game Tools Launcher")]
[assembly: System.Reflection.AssemblyDescription("Game Tools Launcher (GTL)")]
[assembly: System.Reflection.AssemblyCopyright("GPL-3.0")]
[assembly: System.Reflection.AssemblyVersion("1.0.2.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.2.0")]

// O .exe pode ficar em qualquer pasta; tudo o que o programa guarda fica em %LOCALAPPDATA%\GameToolsLauncher.
static class Pastas {
  public static readonly string Dados = Criar(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GameToolsLauncher"));
  public static readonly string Lol = Criar(Path.Combine(Dados, "lol"));
  public static readonly string Valorant = Criar(Path.Combine(Dados, "valorant"));
  static string Criar(string p) { try { Directory.CreateDirectory(p); } catch { } return p; }
}

// Idioma da interface: portugues ou ingles (idioma.txt; na primeira vez, o do Windows).
static class L {
  static readonly string arq = Path.Combine(Pastas.Dados, "idioma.txt");
  public static bool En = Ler();
  static bool Ler() { try { return File.ReadAllText(arq).Trim() == "en"; } catch { return System.Globalization.CultureInfo.InstalledUICulture.TwoLetterISOLanguageName != "pt"; } }
  public static string T(string pt, string en) { return En ? en : pt; }
  public static event Action Mudou;
  public static void Mudar(bool en) { if (en == En) return; En = en; try { File.WriteAllText(arq, en ? "en" : "pt"); } catch { } var m = Mudou; if (m != null) m(); }
}

static class Registro {
  static readonly object trava = new object(); static string arq { get { return Logs.Arquivo(Logs.Programa, "launcher.log"); } }
  public static void Nota(string f, params object[] a) { try { lock (trava) { var i = new FileInfo(arq); if (i.Exists && i.Length > 500000) i.Delete(); File.AppendAllText(arq, DateTime.Now.ToString("dd/MM HH:mm:ss.fff ") + (a.Length == 0 ? f : string.Format(f, a)) + "\r\n"); } } catch { } }
}

static class Inicio {
  public const string Nome = "Game Tools Launcher";
  [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
  [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr min, IntPtr max);
  public static NotifyIcon Icone; static Janela janela; static Control ponte; static readonly Stopwatch relogioInicio = Stopwatch.StartNew(); static Lol lol; static Action aoClicarBalao;
  static Mutex unico; static EventWaitHandle mostrar;
  static System.Windows.Forms.Timer relogio; static int voltas; static volatile bool ocupado; static volatile bool fechouParaJogar, paraRetomar;
  static DateTime escondeuEm = DateTime.Now, perguntouNome = DateTime.MinValue, preparouEm = DateTime.MinValue; static bool aparado;
  static readonly string arqPedido = Path.Combine(Pastas.Dados, "pedido.txt");

  [STAThread] static void Main(string[] a) {
    Icones.Padrao(); // todas as janelas com o icone do programa (tambem na barra de tarefas)
    // modos auxiliares (outro processo)
    if (a.Length >= 2 && a[0] == "--admin") { Gerenciador.Admin(a[1]); return; }
    if (a.Length >= 2 && a[0] == "--servicos") { Gerenciador.Servicos(a[1]); return; }
    if (a.Length >= 1 && a[0] == "--tela") { try { SetProcessDPIAware(); } catch { } Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new Otimizar()); return; }
    if (ModoJogo.Auxiliar(a)) return;
    int ia = Array.IndexOf(a, "--abrir"), ic = Array.IndexOf(a, "--conta"); string pedido = ia >= 0 && ia + 1 < a.Length ? a[ia + 1].ToLowerInvariant() + (ic >= 0 && ic + 1 < a.Length ? "|" + a[ic + 1] : "") : null; bool soBandeja = a.Contains("--bandeja");
    bool novo; unico = new Mutex(true, "Local\\GameToolsLauncher", out novo);
    mostrar = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\GameToolsLauncher.Mostrar");
    if (!novo) { if (soBandeja) return; try { if (pedido != null) File.WriteAllText(arqPedido, pedido); } catch { } AllowSetForegroundWindow(-1); mostrar.Set(); return; } // ja esta na bandeja: ela mostra a janela
    try { SetProcessDPIAware(); } catch { }
    System.Globalization.CultureInfo.DefaultThreadCurrentCulture = Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("pt-BR");
    Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
    Application.ThreadException += (s, e) => Registro.Nota("ERRO {0}", e.Exception);
    ponte = new Control(); ponte.CreateControl(); var h = ponte.Handle; // leva os pedidos de volta ao fio da tela
    long t0 = relogioInicio.ElapsedMilliseconds; Contas.Carregar(); long t1 = relogioInicio.ElapsedMilliseconds;
    janela = new Janela(); long t2 = relogioInicio.ElapsedMilliseconds;
    janela.Shown += (s, e) => Registro.Nota("janela na tela em {0:0} ms (.NET {1:0}, contas {2}, montar {3}, mostrar {4})", (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds, (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds - relogioInicio.ElapsedMilliseconds, t1 - t0, t2 - t1, relogioInicio.ElapsedMilliseconds - t2);
    if (!soBandeja && pedido == null) janela.Mostrar();
    ponte.BeginInvoke(new Action(() => Iniciar(pedido)));
    Application.Run();
  }

  // ---------- o resto, depois que a janela ja apareceu ----------
  static void Iniciar(string pedido) {
    Icone = new NotifyIcon { Icon = Icones.Bandeja, Text = Nome };
    lol = new Lol(); ModoJogo.Preparar();
    MontarMenu(); L.Mudou += MontarMenu; ThreadPool.QueueUserWorkItem(_ => { Jogos.PrepararExes(); Leve.Extrair(); if (VideosMenu.Filmes != null) Galeria.BaixarPadrao(); }); // a galeria so serve com o VALORANT instalado
    Icone.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) janela.Alternar(); };
    Icone.BalloonTipClicked += (s, e) => { var x = aoClicarBalao; aoClicarBalao = null; if (x != null) x(); };
    Icone.Visible = true;
    new Thread(() => {
      while (true) { mostrar.WaitOne();
        string p = null; try { if (File.Exists(arqPedido)) { p = File.ReadAllText(arqPedido).Trim(); File.Delete(arqPedido); } } catch { }
        Ui(() => { if (p != null) Pedir(p); else janela.Mostrar(); }); }
    }) { IsBackground = true, Name = "pedidos" }.Start();
    relogio = new System.Windows.Forms.Timer { Interval = 3000 }; relogio.Tick += (s, e) => Vigiar(); relogio.Start();
    Registro.Nota("{0} na bandeja; {1} contas", Nome, Contas.Todas.Count);
    if (!File.Exists(Path.Combine(Contas.Pasta, "tcno.txt"))) ThreadPool.QueueUserWorkItem(_ => { // na primeira vez, guarda a conta em uso e traz as do TcNo
      try { Contas.Guardar(Contas.Dados, true); int n = Contas.ImportarTcNo(); File.WriteAllText(Path.Combine(Contas.Pasta, "tcno.txt"), n + " contas trazidas em " + DateTime.Now.ToString("s"));
        Ui(() => { janela.Recarregar(); if (n > 0) janela.Estado(L.T(n + " contas trazidas do TcNo.", n + " accounts imported from TcNo.")); }); } catch (Exception e) { Registro.Nota("importar: {0}", e.Message); } });
    LigarModoJogo(ModoJogo.Nomes());
    if (pedido != null) Pedir(pedido);
  }
  // "jogo" ou "jogo|usuario" (da linha de comando ou de um atalho)
  static void Pedir(string p) {
    var x = p.Split('|'); string conta = null;
    if (x.Length > 1) { var c = Contas.Todas.FirstOrDefault(k => string.Equals(k.Nome, x[1], StringComparison.OrdinalIgnoreCase)); if (c == null) { janela.Mostrar(); janela.Estado(L.T("Não conheço a conta ", "Unknown account ") + x[1] + ".", true); return; } conta = c.Id; }
    AbrirJogo(conta, x[0]);
  }
  // Menu da bandeja: o modo jogo e as ferramentas valem para qualquer jogo; LoL e VALORANT tem so o que e deles. Refeito ao trocar o idioma.
  static ContextMenuStrip menu;
  static void MontarMenu() {
    var velho = menu; if (velho != null) velho.Items.Remove(lol.Menu);
    var m = new ContextMenuStrip();
    var mContas = new ToolStripMenuItem(L.T("Contas e jogos...", "Accounts and games..."), null, (s, e) => janela.Mostrar()) { Font = new Font(m.Font, FontStyle.Bold) };
    var mOtim = new ToolStripMenuItem(L.T("Otimizar o PC para jogos...", "Optimize PC for gaming..."), null, (s, e) => Otimizar.Janela());
    var mDesemp = new ToolStripMenuItem(L.T("Desempenho dos jogos", "Game performance"), null, (s, e) => { try { Desempenho.Indice(); Process.Start("explorer.exe", "\"" + Desempenho.Pasta + "\""); } catch { } });
    var mLogs = new ToolStripMenuItem("Logs", null, (s, e) => { try { Logs.PastaDo(Logs.Programa); Process.Start("explorer.exe", "\"" + Logs.Pasta + "\""); } catch { } });
    var mInicio = new ToolStripMenuItem(L.T("Iniciar com o Windows", "Start with Windows"), null, (s, e) => MudarInicio());
    m.Items.Add(mContas); m.Items.Add(new ToolStripSeparator()); m.Items.AddRange(ModoJogo.ItensGlobais()); m.Items.Add(mDesemp); m.Items.Add(mOtim);
    m.Items.AddRange(new ToolStripItem[] { new ToolStripSeparator(), lol.Menu, ModoJogo.MenuValorant(), new ToolStripSeparator(), mInicio, mLogs, new ToolStripMenuItem(L.T("Sair", "Exit"), null, (s, e) => Sair()) });
    m.Opening += (s, e) => { mInicio.Checked = IniciaComWindows(); ModoJogo.AtualizarMenu(); };
    menu = m; if (Icone != null) Icone.ContextMenuStrip = m; if (velho != null) velho.Dispose();
  }
  public static void Ui(Action a) { try { ponte.BeginInvoke(a); } catch (Exception e) { Registro.Nota("Ui: {0}", e.Message); } }
  public static void Balao(string titulo, string texto, Action clique, bool alerta) { if (Icone == null) return; aoClicarBalao = clique; Icone.ShowBalloonTip(8000, titulo == null ? Nome : Nome + " · " + titulo, texto, alerta ? ToolTipIcon.Warning : ToolTipIcon.Info); }
  public static void Dica(string t) { if (Icone == null) return; t = t == null ? Nome : Nome + " · " + t; Icone.Text = t.Length > 63 ? t.Substring(0, 60) + "..." : t; }
  public static void Escondeu() { escondeuEm = DateTime.Now; aparado = false; }
  // Liga o modo jogo quando um jogo conhecido estiver aberto (por aqui ou por fora).
  static void LigarModoJogo(System.Collections.Generic.HashSet<string> nomes) { if (ModoJogo.Ativo) return; var a = Jogos.Rodando(nomes); if (a == null) return; if (!fechouParaJogar) PrepararJogo(t => { }, a.Id); ModoJogo.Ligar(a.Processo, a.Nome, a.Steam, false, a.Id); } // aberto por fora tambem conta: o perfil do jogo vale
  // Depois de um "Reiniciar": espera o jogo terminar de fechar e abre de novo.
  public static void ReabrirDepois(string jogo) { ThreadPool.QueueUserWorkItem(_ => { Thread.Sleep(6000); Ui(() => AbrirJogo(null, jogo)); }); }
  static void Sair() { ModoJogo.Encerrar(); if (Icone != null) { Icone.Visible = false; Icone.Dispose(); } Registro.Nota("{0} encerrado", Nome); Environment.Exit(0); }

  // A cada 3 s: guarda login novo ou sessao renovada, liga o assistente se o VALORANT abrir por fora e devolve a memoria parada.
  static void Vigiar() {
    voltas++;
    if (!ocupado) try { if (Contas.Vigiar() && janela.Visible) janela.Recarregar(); } catch (Exception e) { Registro.Nota("vigiar contas: {0}", e.Message); }
    string uso = Contas.EmUso; // o nome de login vem do Riot Client, quando ele estiver aberto nessa conta
    if (!ocupado && uso != null && Contas.PrecisaNome(uso) && (DateTime.Now - perguntouNome).TotalSeconds > 30 && Motor.Aberto("RiotClientServices")) { perguntouNome = DateTime.Now;
      ThreadPool.QueueUserWorkItem(_ => { var r = J.Ler(J.S(J.Ler(Lcu.RiotGet("/rso-auth/v1/authorization/userinfo")), "userInfo")); if (J.S(r, "sub") == uso && Contas.ConfirmarNome(uso, J.S(r, "username"))) Ui(() => { if (janela.Visible) janela.Recarregar(); }); }); }
    if (voltas % 2 == 0) { var nomes = ModoJogo.Nomes(); LigarModoJogo(nomes);
      // rede de seguranca: fechou programas para um jogo que nao foi reconhecido (nenhum assistente vai avisar o fim)
      if (fechouParaJogar && !ModoJogo.Ativo && !lol.Ativo && (DateTime.Now - preparouEm).TotalMinutes > 3 && Jogos.Rodando(nomes) == null && !nomes.Contains("LeagueClient")) { Registro.Nota("nenhum jogo reconhecido aberto: devolvendo o que foi fechado para jogar"); FimDeJogo(false); } }
    if (!aparado && !janela.Visible && !ocupado && !ModoJogo.Ativo && (DateTime.Now - escondeuEm).TotalSeconds > 20) {
      aparado = true; GC.Collect(); GC.WaitForPendingFinalizers(); SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1)); }
  }

  // ---------- abrir: trocar a conta, fechar o que atrapalha, preparar o Riot Client e abrir ----------
  public static void AbrirJogo(string conta, string jogo) {
    var j = Jogos.Achar(jogo); if (j == null) return;
    if (ocupado) { janela.Estado(L.T("Aguarde: ainda estou cuidando do pedido anterior.", "Please wait: still handling the previous request.")); return; }
    if (!j.DaRiot) { // Steam: a conta da Riot nao importa; a propria Steam abre o jogo (ou so ela)
      try { if (j.Steam != null) { PrepararJogo(t => { }, j.Id); Process.Start(new ProcessStartInfo("steam://rungameid/" + j.Steam) { UseShellExecute = true }); } else Process.Start(new ProcessStartInfo(Jogos.SteamExe ?? "steam://open/main") { UseShellExecute = true });
        Registro.Nota("abrir {0} pela Steam", j.Nome); janela.Estado(""); janela.Esconder(); }
      catch (Exception e) { janela.Estado(L.T("A Steam não abriu: ", "Steam didn't open: ") + e.Message, true); } return; }
    ocupado = true; janela.Ocupado(true); Registro.Nota("abrir {0}{1}{2}", j.Nome, conta != null && conta != Contas.EmUso ? " na conta " + NomeDe(conta) : "", Motor.Offline ? " (offline)" : "");
    ThreadPool.QueueUserWorkItem(_ => {
      string erro = null; Action<string> passo = t => Ui(() => janela.Estado(t));
      try {
        if (conta != null && conta != Contas.EmUso) erro = Contas.Trocar(conta, passo);
        if (erro == null) {
          var abertos = ModoJogo.Nomes();
          bool jaAberto = j.Processo != null && abertos.Contains(j.Processo);
          if (j.Produto != null && !jaAberto) PrepararJogo(passo, j.Id); // o LoL e o modo jogo avisam quando o jogo fecha, para devolver tudo
          string aviso = jaAberto ? null : PrepararRiot(Motor.Offline, abertos, passo);
          if (aviso != null && aviso.StartsWith("!")) erro = aviso.Substring(1);
          else {
            if (aviso != null) Ui(() => Balao(j.Nome, aviso, null, true));
            passo((jaAberto ? L.T("Mostrando ", "Showing ") : L.T("Abrindo ", "Opening ")) + j.Nome + "...");
            if (j.Id == "lol") { if (jaAberto) lol.AbrirOuMostrar(); else erro = lol.Abrir(j.Produto); }
            else if (j.Id == "valorant") Ui(() => ModoJogo.Ligar(true));
            else erro = AbrirOutro(j);
          }
        }
      } catch (Exception e) { erro = L.T("Algo deu errado: ", "Something went wrong: ") + e.Message; Registro.Nota("ERRO ao abrir: {0}", e); }
      Ui(() => { ocupado = false; janela.Ocupado(false); janela.Recarregar();
        if (erro != null) { Registro.Nota("nao abriu: {0}", erro); janela.Estado(erro, true); if (!janela.Visible) Balao(j.Nome, erro, () => janela.Mostrar(), true); }
        else { janela.Estado(""); janela.Esconder(); } });
    });
  }
  static string NomeDe(string id) { var c = Contas.Achar(id); return c == null ? "?" : c.Nome; }
  public static void NovaConta() {
    if (ocupado) return; ocupado = true; janela.Ocupado(true);
    ThreadPool.QueueUserWorkItem(_ => {
      string erro = null; Action<string> passo = t => Ui(() => janela.Estado(t));
      try { erro = Contas.Nova(passo); if (erro == null) erro = AbrirOutro(Jogos.Achar("riot")); } catch (Exception e) { erro = e.Message; }
      Ui(() => { ocupado = false; janela.Ocupado(false); janela.Recarregar();
        janela.Estado(erro ?? L.T("Entre na conta nova no Riot Client com \"Manter conectado\" marcado. Ela aparece aqui sozinha.", "Sign in to the new account in the Riot Client with \"Stay signed in\" checked. It shows up here by itself."), erro != null); });
    });
  }
  // "Fechar ao jogar": fecha os programas marcados e para os servicos escolhidos (uma vez, mesmo com dois jogos)
  // O perfil do jogo (ou o padrao) diz o que fechar e quais servicos parar.
  static void PrepararJogo(Action<string> passo, string perfil) {
    if (fechouParaJogar) return; fechouParaJogar = true; preparouEm = DateTime.Now; var p = Perfis.DoJogo(perfil);
    if (Gerenciador.ServicosAoJogar(p.Servicos)) { Gerenciador.Disparar("Parar servicos"); paraRetomar = true; }
    // em paralelo: um programa sem janela leva ate 6 s para sair, e o jogo nao precisa esperar por isso
    ThreadPool.QueueUserWorkItem(_ => { string fz = Fechar.FecharDoPerfil(p); if (fz != null) Ui(() => Balao(L.T("Ao jogar", "While playing"), fz, null, false)); });
  }
  // Icone da bandeja: o modo jogo desenha o dele (a letra do jogo na cor do estado); com o LoL aberto, o do LoL; senao, o do programa.
  public static void AtualizarIcone() {
    try { if (Icone == null || ModoJogo.Ativo) return; var i = lol != null && lol.Ativo ? lol.IconeAgora() : Icones.Bandeja; if (Icone.Icon != i) Icone.Icon = i; } catch (Exception e) { Registro.Nota("icone: {0}", e.Message); }
  }
  // Chamado quando o LoL ou o VALORANT fecha: sem nenhum jogo aberto, devolve o que fechou e fecha o Riot Client.
  public static void FimDeJogo(bool fecharRiot) {
    AtualizarIcone(); try { if (lol == null || !lol.Ativo) Dica(null); } catch { }
    ThreadPool.QueueUserWorkItem(_ => {
      Thread.Sleep(1500); var ab = ModoJogo.Nomes();
      if (ab.Contains("LeagueClient") || ab.Contains("League of Legends") || ab.Contains("VALORANT-Win64-Shipping") || ab.Contains("TFTClient-Win64-Shipping") || ab.Contains("LoR")) return;
      if (fechouParaJogar) { fechouParaJogar = false; Fechar.Reabrir(); if (paraRetomar) { paraRetomar = false; Gerenciador.Disparar("Retomar servicos"); } }
      if (fecharRiot && ab.Contains("RiotClientServices")) { Registro.Nota("nenhum jogo aberto: fechando o Riot Client"); Motor.FecharRiotClient(); } // pede; se ele nao atender, encerra (como o TcNo)
    });
  }
  // Deixa o Riot Client pronto: com outro jogo aberto, o jogo e pedido a ele; senao ele e fechado, para abrir de novo
  // do zero (direto no jogo e com a escolha de offline). "!" = erro.
  static string PrepararRiot(bool offline, System.Collections.Generic.HashSet<string> ab, Action<string> passo) {
    if (!ab.Contains("RiotClientServices")) return null;
    bool jogo = ab.Contains("LeagueClient") || ab.Contains("VALORANT-Win64-Shipping") || ab.Contains("TFTClient-Win64-Shipping") || ab.Contains("LoR");
    // com outro jogo aberto ele fica (o jogo e pedido a ele); sem jogo, reinicia: so do zero ele abre o jogo direto, sem esperar o clique em Jogar
    if (jogo) return offline && !ChatOffline.RiotPassaPorAqui() ? L.T("O Riot Client está aberto sem o modo offline (com outro jogo): este jogo vai abrir online.", "The Riot Client is open without offline mode (with another game): this game will open online.") : null;
    passo(L.T("Reiniciando o Riot Client...", "Restarting the Riot Client...")); return Motor.FecharRiotClient() ? null : L.T("!O Riot Client não fechou. Feche-o e tente de novo.", "!The Riot Client didn't close. Close it and try again.");
  }
  static string AbrirOutro(Jogo j) {
    string rc = Motor.CaminhoRiot(); if (rc == null) return L.T("Não encontrei o Riot Client.", "Riot Client not found.");
    string args = j.Produto == null ? "" : "--launch-product=" + j.Produto + " --launch-patchline=live";
    if (Motor.Aberto("RiotClientServices")) Process.Start(new ProcessStartInfo(rc, args) { UseShellExecute = false });
    else if (Motor.Offline) { var e = ChatOffline.Ligar(); if (e != null) return e; Process.Start(new ProcessStartInfo(rc, (ChatOffline.Argumento + " " + args + (j.Produto != null ? " --allow-direct-launch" : "")).Trim()) { UseShellExecute = false }); }
    else Process.Start(new ProcessStartInfo(rc, args + (j.Produto != null ? " --allow-direct-launch" : "")) { UseShellExecute = false });
    return null;
  }

  // ---------- iniciar com o Windows ----------
  const string run = @"Software\Microsoft\Windows\CurrentVersion\Run";
  static bool IniciaComWindows() { using (var k = Registry.CurrentUser.OpenSubKey(run)) return k != null && k.GetValue(Nome) != null; }
  static void MudarInicio() { using (var k = Registry.CurrentUser.CreateSubKey(run)) { if (IniciaComWindows()) k.DeleteValue(Nome, false); else k.SetValue(Nome, "\"" + Application.ExecutablePath + "\" --bandeja"); } }
}
