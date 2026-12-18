// Abre e fecha o LoL, e encerra/reabre a interface oficial (LeagueClientUx) pelos comandos da propria API.
using System; using System.Collections.Generic; using System.Diagnostics; using System.Globalization; using System.IO; using System.Linq; using System.Management; using System.Text.RegularExpressions; using System.Threading;

static class Motor {
  public static volatile bool QueroOficial; static volatile bool cortando; static DateTime pediuAbrir = DateTime.MinValue;
  public static bool Abrindo { get { return (DateTime.Now - pediuAbrir).TotalSeconds < 150; } } // pedido recente de abrir ou reiniciar
  public static bool Aberto(string nome) { var p = Process.GetProcessesByName(nome); foreach (var x in p) x.Dispose(); return p.Length > 0; }
  public static volatile bool Offline = true; // aparecer offline no chat (modo embutido, ChatOffline)
  static string produto = "league_of_legends"; // ou "teamfighttactics"
  public static string CaminhoRiot() { try { var rc = J.S(J.Ler(File.ReadAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Riot Games\RiotClientInstalls.json"))), "rc_default").Replace('/', '\\'); return File.Exists(rc) ? rc : null; } catch { return null; } }
  static readonly string aberturas = Path.Combine(Diario.Pasta, "aberturas.txt");

  // Abre o LoL. Com "Offline" ligado, o Riot Client so abre pelo proxy de chat embutido: sem ele voce apareceria online.
  public static string Abrir(string prod = "league_of_legends") {
    if (Aberto("LeagueClient")) return L.T("O LoL já está aberto.", "LoL is already open.");
    if ((DateTime.Now - pediuAbrir).TotalSeconds < 45) return L.T("Já pedi para abrir; aguarde.", "Already asked it to open; please wait.");
    int espera = EsperaVanguard(); if (espera > 0) return L.T("Muitas aberturas seguidas. Espere " + espera + " min: insistir faz o Vanguard bloquear por 30 min (VAN 216).", "Too many launches in a row. Wait " + espera + " min: insisting makes Vanguard block for 30 min (VAN 216).");
    string rc = CaminhoRiot(); if (rc == null) return L.T("Não encontrei o Riot Client.", "Riot Client not found.");
    produto = prod; pediuAbrir = DateTime.Now; QueroOficial = false; bool offline = Offline;
    if (offline && Aberto("RiotClientServices") && !ChatOffline.RiotPassaPorAqui()) {
      if (Aberto("VALORANT-Win64-Shipping")) { pediuAbrir = DateTime.MinValue; return L.T("Feche o VALORANT antes: preciso reiniciar o Riot Client para abrir offline.", "Close VALORANT first: the Riot Client must restart to open offline."); }
      Diario.Nota("Riot Client sem o modo offline; reiniciando"); if (!FecharRiotClient()) { pediuAbrir = DateTime.MinValue; return L.T("O Riot Client não fechou. Feche-o pela bandeja e tente de novo.", "The Riot Client didn't close. Close it from the tray and try again."); }
    }
    if (offline && !Aberto("RiotClientServices")) {
      string e = ChatOffline.Ligar(); if (e != null) { pediuAbrir = DateTime.MinValue; return e; }
      Diario.Nota("abrindo offline (chat pelo proxy embutido)"); Process.Start(new ProcessStartInfo(rc, ChatOffline.Argumento + " --launch-product=" + produto + " --launch-patchline=live --allow-direct-launch") { UseShellExecute = false }); Insistir(rc); return null;
    }
    Diario.Nota("abrindo pelo Riot Client" + (offline ? " que ja passa pelo modo offline" : "")); Pedir(rc); Insistir(rc); return null;
  }
  static void Pedir(string rc) { Process.Start(new ProcessStartInfo(rc, "--launch-product=" + produto + " --launch-patchline=live --allow-direct-launch") { UseShellExecute = false }); }
  // O Riot Client pode parar antes de abrir o LoL: pedindo algo a voce (login, regiao, termos) ou atualizando.
  // Mostra o motivo na janela e pede de novo quando ele estiver livre. So entra na conta de aberturas quando o LoL abre mesmo.
  public static Action<string> Avisar = m => { }; static int vigia;
  static string EsperaVoce(string fase) {
    switch (fase) {
      case "Login": return L.T("O Riot Client está pedindo login. Entre com a sua conta nele.", "The Riot Client is asking for a login. Sign in to your account there.");
      case "LeagueRegionElection": case "LeagueRegion": return L.T("A conta conectada ainda não tem região no LoL. Troque para a conta em que você joga LoL.", "The signed-in account has no LoL region yet. Switch to the account you play LoL on.");
      case "Eula": case "AgeRestriction": case "HomeBaseCountry": case "RiotIdRequired": case "AccountAlias": case "VngAccountRequired": case "Permissions": return L.T("O Riot Client está esperando uma confirmação sua na janela dele.", "The Riot Client is waiting for your confirmation in its window.");
      case "VanguardHealthCheckStatus": case "RestartRequired": return L.T("O Riot Client parou na verificação do Vanguard. Veja a janela dele; pode precisar reiniciar o PC.", "The Riot Client stopped at the Vanguard check. See its window; the PC may need a restart.");
      case "PatchlineLaunchDisabled": case "LaunchRestriction": return L.T("A Riot não está deixando abrir o LoL agora (manutenção ou restrição). Veja a janela do Riot Client.", "Riot isn't letting LoL open right now (maintenance or restriction). See the Riot Client window.");
      default: return null;
    }
  }
  static void Insistir(string rc) {
    int eu = Interlocked.Increment(ref vigia); ThreadPool.QueueUserWorkItem(_ => {
      var total = Stopwatch.StartNew(); DateTime proximo = DateTime.Now.AddSeconds(35); int pedidos = 0, iguais = 0; string antes = null;
      while (total.Elapsed.TotalMinutes < 40 && eu == vigia) {
        Thread.Sleep(2000); if (Aberto("LeagueClient")) { Anotar(); pediuAbrir = DateTime.MinValue; return; } // abriu: daqui em diante, se ele fechar, e fechamento mesmo if (total.ElapsedMilliseconds < 8000) continue;
        if (!Aberto("RiotClientServices")) { if (total.ElapsedMilliseconds < 35000) continue; Avisar(L.T("O Riot Client fechou antes de abrir o LoL. Clique em Abrir o LoL.", "The Riot Client closed before opening LoL. Click Open LoL.")); pediuAbrir = DateTime.MinValue; return; }
        string fase = Lcu.FaseRiot(); iguais = fase == antes ? iguais + 1 : 0; antes = fase; string motivo = EsperaVoce(fase);
        if (motivo != null && iguais >= 4) { if (iguais == 4) { Diario.Nota("Riot Client parado em {0}", fase); Avisar(motivo); } proximo = DateTime.Now.AddSeconds(8); continue; }
        if (DateTime.Now < proximo) continue;
        string e = Lcu.EstadoInstalacao(); if (e != null && e != "up_to_date") { Avisar(L.T("O Riot Client está atualizando o LoL. Abro assim que terminar.", "The Riot Client is updating LoL. I'll open it when it finishes.")); proximo = DateTime.Now.AddSeconds(5); continue; }
        if (++pedidos > 3) { Diario.Nota("o Riot Client nao abriu o LoL (fase {0})", fase); Avisar(L.T("O Riot Client não abriu o LoL. Veja se a janela dele pede alguma coisa.", "The Riot Client didn't open LoL. Check whether its window is asking for something.")); pediuAbrir = DateTime.MinValue; return; }
        if (Offline && !ChatOffline.RiotPassaPorAqui()) { Avisar(L.T("O Riot Client não está no modo offline. Clique em Abrir o LoL.", "The Riot Client isn't in offline mode. Click Open LoL.")); pediuAbrir = DateTime.MinValue; return; }
        Diario.Nota("pedindo de novo ao Riot Client ({0}; fase {1}, instalacao {2})", pedidos, fase, e); Avisar(L.T("Abrindo o LoL...", "Opening LoL...")); Pedir(rc); proximo = DateTime.Now.AddSeconds(35);
      }
    });
  }
  public static bool FecharRiotClient() {
    FecharJanelaRiot(); bool pediu = Lcu.FecharRiotClient(); var s = Stopwatch.StartNew(); while (Aberto("RiotClientServices") && s.ElapsedMilliseconds < (pediu ? 15000 : 2000)) Thread.Sleep(300);
    if (Aberto("RiotClientServices")) { Diario.Nota("o Riot Client nao saiu a pedido; encerrando"); Matar("Riot Client"); Matar("RiotClientServices"); Thread.Sleep(2500); }
    foreach (var n in new[] { "Riot Client", "RiotClientUx", "RiotClientUxRender", "RiotClientCrashHandler" }) Matar(n);
    return !Aberto("RiotClientServices");
  }
  public static void Matar(string nome) { foreach (var p in Process.GetProcessesByName(nome)) using (p) try { p.Kill(); } catch { } }

  // Muitas aberturas em pouco tempo fazem o Vanguard recusar por 30 min (VAN 216). Aqui o limite e 3 em 15 min.
  static List<DateTime> Recentes() { var l = new List<DateTime>(); try { foreach (var x in File.ReadAllLines(aberturas)) { DateTime d; if (DateTime.TryParse(x, CultureInfo.InvariantCulture, DateTimeStyles.None, out d) && (DateTime.Now - d).TotalMinutes < 15) l.Add(d); } } catch { } return l; }
  static int EsperaVanguard() { var l = Recentes(); return l.Count < 3 ? 0 : Math.Max(1, (int)Math.Ceiling(15 - (DateTime.Now - l[0]).TotalMinutes)); }
  static void Anotar() { try { var l = Recentes(); l.Add(DateTime.Now); File.WriteAllLines(aberturas, l.Select(x => x.ToString("s")).ToArray()); } catch { } }

  // Defeito do proprio motor: as vezes o modulo lol-settings para de responder logo apos o login. A interface oficial
  // fica presa no carregamento de "rcp-fe-lol-postgame", que espera por ele sem limite de tempo.
  public static bool MotorMudo() { for (int i = 0; i < 3; i++) { if (Lcu.Chamar("GET", "/lol-settings/v2/ready", null, 5000).Codigo != 0) return false; if (!Aberto("LeagueClient")) return false; Thread.Sleep(1500); } return true; }
  public static string Reiniciar() {
    Diario.Nota("reiniciando o LoL"); Lcu.Chamar("POST", "/process-control/v1/process/quit", null, 5000); var s = Stopwatch.StartNew(); while (Aberto("LeagueClient") && s.ElapsedMilliseconds < 10000) Thread.Sleep(300);
    if (Aberto("LeagueClient")) { Diario.Nota("o motor nao saiu a pedido; encerrando"); Matar("LeagueClientUx"); Matar("LeagueClient"); }
    Thread.Sleep(12000); pediuAbrir = DateTime.MinValue; return Abrir(); // a pausa evita sessao duplicada no Vanguard (VAN 185)
  }
  // Se o Vanguard encerrou a sessao, o motivo fica no registro do motor.
  public static string CodigoVanguard() { foreach (var l in LinhasDoMotor()) { var m = Regex.Match(l, "Disconnecting from Vanguard client: '(\\d+)'"); if (m.Success) return m.Groups[1].Value; } return null; }
  static IEnumerable<string> LinhasDoMotor() {
    var r = new List<string>(); try { var f = new DirectoryInfo(Path.Combine(Lcu.Pasta, @"Logs\LeagueClient Logs")).GetFiles("*LeagueClient.log").OrderByDescending(x => x.CreationTimeUtc).FirstOrDefault(); if (f != null) using (var s = new StreamReader(new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))) { string l; while ((l = s.ReadLine()) != null) if (l.Length < 400) r.Add(l); } } catch { } return r;
  }
  // O Vanguard precisa encontrar a interface oficial aberta na inicializacao e nas partidas (sem ela: VAN 7003).
  // Por isso a economia so a encerra parado no menu ou no lobby, bem depois da inicializacao, e so se voce ligar a opcao.
  static readonly string arqEconomia = Path.Combine(Diario.Pasta, "economia.txt"); static volatile bool economia = File.Exists(arqEconomia);
  public static bool Economia { get { return economia; } set { economia = value; try { if (value) File.WriteAllText(arqEconomia, "ligada"); else File.Delete(arqEconomia); } catch { } } }
  static DateTime vanguardOk = DateTime.MinValue;
  public static void NovaSessao() { vanguardOk = DateTime.MinValue; }
  static bool InicializacaoTerminou() {
    bool nasceu = false, vg = false; foreach (var l in LinhasDoMotor()) { if (l.Contains("Starting UX process")) nasceu = false; else if (l.Contains("UX_PROCESS_LOAD_COMPLETE")) nasceu = true; else if (l.Contains("Successfully logged in to Vanguard client")) vg = true; }
    if (vg && vanguardOk == DateTime.MinValue) vanguardOk = DateTime.Now; return nasceu && vg && (DateTime.Now - vanguardOk).TotalSeconds > 90;
  }
  public static double IdadeInterface() { double v = -1; foreach (var p in Process.GetProcessesByName("LeagueClientUx")) using (p) try { v = Math.Max(v, (DateTime.Now - p.StartTime).TotalSeconds); } catch { v = Math.Max(v, 0); } return v; }
  public static bool CortarSePuder(string fase, bool logado) {
    // Com o client leve a interface parada gasta ~0%: fechar e reabrir custaria uma carga inteira bem na hora da selecao.
    if (Leve.Ativo) return false;
    if (!economia || QueroOficial || cortando || !logado || !Lcu.Ligado || (fase != "None" && fase != "Lobby")) return false;
    cortando = true; try {
      if (IdadeInterface() < 60 || !InicializacaoTerminou() || MotorMudo()) return false;
      string f = (Lcu.Chamar("GET", "/lol-gameflow/v1/gameflow-phase").Dados as string) ?? ""; if (f != "None" && f != "Lobby") return false; // confere de novo na hora
      var sw = Stopwatch.StartNew(); Lcu.Chamar("POST", "/riotclient/kill-ux"); while (Aberto("LeagueClientUx") && sw.ElapsedMilliseconds < 20000) Thread.Sleep(200);
      bool foi = !Aberto("LeagueClientUx"); Diario.Nota(foi ? "economia: interface oficial encerrada em {0:0.0} s" : "a interface nao fechou em {0:0.0} s", sw.Elapsed.TotalSeconds); return foi;
    } finally { cortando = false; }
  }
  // Fila, selecao e partida: a interface oficial tem de estar aberta.
  static DateTime reabriu = DateTime.MinValue;
  public static void GarantirInterface() { lock (arqEconomia) { if ((DateTime.Now - reabriu).TotalSeconds < 20) return; if (Aberto("LeagueClient") && !Aberto("LeagueClientUx")) { reabriu = DateTime.Now; Lcu.Chamar("POST", "/riotclient/launch-ux"); Diario.Nota("interface oficial reaberta para a partida"); } } }
  public static void AbrirOficial() { QueroOficial = true; if (Aberto("LeagueClientUx")) Lcu.Chamar("POST", "/riotclient/ux-show"); else Lcu.Chamar("POST", "/riotclient/launch-ux"); Diario.Nota("interface oficial aberta a pedido"); }
  public static bool OficialAberta { get { return Aberto("LeagueClientUx"); } }
  // Fecha so a janela do Riot Client (o mesmo que clicar no X); o servico continua na bandeja e o LoL segue aberto.
  public static bool FecharJanelaRiot() {
    bool fez = false; foreach (var p in Process.GetProcessesByName("Riot Client")) using (p) try { if (p.MainWindowHandle != IntPtr.Zero) { p.CloseMainWindow(); fez = true; } } catch { }
    if (fez) Diario.Nota("janela do Riot Client fechada (vai para a bandeja)"); return fez;
  }
  public static void EsperarFechar() { // ao fechar o LoL, o Riot Client abre a janela dele sozinho
    var s = Stopwatch.StartNew(); while (Aberto("LeagueClient") && s.ElapsedMilliseconds < 40000) Thread.Sleep(300);
    s.Restart(); while (s.ElapsedMilliseconds < 15000) { if (FecharJanelaRiot()) { Thread.Sleep(2500); FecharJanelaRiot(); return; } Thread.Sleep(500); }
  }
  // Quem usa o Process Lasso: parado, o jogo fica em prioridade Normal e o Vanguard em Alta (causa travadas). Sem ele instalado, nada a avisar.
  const string lasso = "ProcessGovernor";
  public static bool LassoParado() { try { using (var s = new System.ServiceProcess.ServiceController(lasso)) return s.Status == System.ServiceProcess.ServiceControllerStatus.Stopped; } catch { return false; } } // nao instalado: nada a avisar
  public static string LigarLasso() {
    try { using (var s = new System.ServiceProcess.ServiceController(lasso)) { s.Start(); s.WaitForStatus(System.ServiceProcess.ServiceControllerStatus.Running, TimeSpan.FromSeconds(15)); } Diario.Nota("Process Lasso religado"); return null; }
    catch (Exception e) { Diario.Nota("nao consegui ligar o Process Lasso: {0}", e.Message); return L.T("Não consegui ligar o Process Lasso. Abra-o pelo atalho dele.", "Couldn't start Process Lasso. Open it from its shortcut."); }
  }
  public static void Fechar() { Lcu.Chamar("POST", "/process-control/v1/process/quit"); }
}
