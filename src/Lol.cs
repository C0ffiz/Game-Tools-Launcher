// A parte do LoL: abre o LoL (offline pelo proxy de chat embutido) e traz a janela dele para a frente, confere o client leve
// (injecao na interface oficial), vigia os defeitos conhecidos e devolve a memoria da interface parada durante a partida.
// Com o LoL aberto, a bandeja mostra o icone do LoL na cor da fase. Quando o LoL fecha, devolve o que foi fechado para
// jogar e fecha o Riot Client; o Game Tools Launcher continua na bandeja.
using System; using System.Diagnostics; using System.Drawing; using System.IO; using System.Threading; using System.Windows.Forms;

class Lol {
  public readonly ToolStripMenuItem Menu = new ToolStripMenuItem("League of Legends");
  readonly ToolStripMenuItem mAbrir, mLeve, mPagina, mLasso, mReiniciar, mFecharLol;
  readonly System.Windows.Forms.Timer ronda = new System.Windows.Forms.Timer { Interval = 5000 };
  readonly Stopwatch vida = Stopwatch.StartNew();
  string fase = ""; bool logado, viuLol, mediu, examinando, reiniciando, lassoAvisado, pediu; int exames, reinicios, rodadas;
  DateTime entrou, semLol = DateTime.MinValue;
  public bool Ativo { get { return viuLol || pediu; } }
  public string Fase { get { return fase; } }
  // Amarelo abrindo, na fila ou na selecao; verde em partida; azul no menu.
  public Icon IconeAgora() {
    string f = fase; Color c = !logado ? Icones.Amarelo : f == "GameStart" || f == "InProgress" || f == "Reconnect" ? Icones.Verde : f == "Matchmaking" || f == "ReadyCheck" || f == "ChampSelect" ? Icones.Amarelo : Icones.Azul;
    return Icones.Jogo("lol", c);
  }

  public Lol() {
    mAbrir = new ToolStripMenuItem("Abrir o LoL", null, (s, e) => AbrirOuMostrar()) { Font = new Font(Menu.Font, FontStyle.Bold) };
    mLeve = new ToolStripMenuItem("Client leve", null, (s, e) => MudarLeve());
    mPagina = new ToolStripMenuItem("Página mínima", null, (s, e) => MudarPagina());
    mLasso = new ToolStripMenuItem("Ligar o Process Lasso", null, (s, e) => LigarLasso()) { Visible = false };
    mReiniciar = new ToolStripMenuItem("Reiniciar o LoL", null, (s, e) => { if (MessageBox.Show(L.T("Fechar e abrir o LoL de novo?", "Close and reopen LoL?"), Inicio.Nome, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) ReiniciarLol(L.T("Reiniciando o LoL...", "Restarting LoL...")); });
    mFecharLol = new ToolStripMenuItem("Fechar o LoL", null, (s, e) => FecharLol());
    Menu.DropDownItems.AddRange(new ToolStripItem[] { mAbrir, mLeve, mPagina, mLasso, new ToolStripSeparator(), mReiniciar, mFecharLol }); // os logs ficam em Logs\League of Legends
    Menu.DropDownOpening += (s, e) => Atualizar();
    Lcu.AoLigar = on => Inicio.Ui(() => Ligou(on)); Lcu.AoEvento = (u, d) => Inicio.Ui(() => Evento(u, d)); Motor.Avisar = t => Inicio.Ui(() => Balao(t, null, false));
    ronda.Tick += (s, e) => Ronda(); Lcu.Iniciar(); ronda.Start();
    if (Motor.Aberto("LeagueClient")) { viuLol = true; mediu = true; }
  }
  void Balao(string t, Action clique, bool alerta) { Inicio.Balao("LoL", t, clique, alerta); Diario.Nota("aviso: {0}", t); }
  void Dica(string t) { Inicio.Dica("LoL: " + t); }
  void Atualizar() {
    bool aberto = Motor.Aberto("LeagueClient"); mAbrir.Text = aberto ? L.T("Mostrar o LoL", "Show LoL") : L.T("Abrir o LoL", "Open LoL");
    mPagina.Text = L.T("Página mínima", "Minimal page"); mFecharLol.Text = L.T("Fechar o LoL", "Close LoL"); mFecharLol.Enabled = aberto; mLasso.Text = L.T("Ligar o Process Lasso", "Start Process Lasso"); mReiniciar.Text = L.T("Reiniciar o LoL", "Restart LoL"); mReiniciar.Enabled = aberto && (fase == "" || fase == "None" || fase == "Lobby");
    mLeve.Text = L.T("Client leve: ", "Light client: ") + (Leve.Ativo ? L.T("ligado", "on") : L.T("desligado", "off")); mLeve.Checked = Leve.Ativo; mPagina.Checked = !Leve.PaginaCompleta; mPagina.Enabled = Leve.Ativo; mLasso.Visible = Motor.LassoParado();
  }

  // ---------- abrir, mostrar, reiniciar ----------
  // Chamado fora do fio da tela, com a conta ja trocada e os programas ja fechados.
  public string Abrir(string produto) {
    Inicio.Ui(() => { vida.Restart(); mediu = false; pediu = true; semLol = DateTime.MinValue; Dica(L.T("abrindo...", "opening...")); Inicio.AtualizarIcone(); });
    TrazerQuandoAbrir();
    if (!Leve.Instalado) Inicio.Ui(() => Balao(L.T("Faltam os arquivos do client leve (pasta injecao). O LoL abre sem a limpeza.", "The light client files are missing (injecao folder). LoL opens without the cleanup."), null, true));
    return Motor.Abrir(produto);
  }
  public void AbrirOuMostrar() {
    if (!Motor.Aberto("LeagueClient")) { Inicio.AbrirJogo(null, "lol"); return; }
    ThreadPool.QueueUserWorkItem(_ => { bool ux = Motor.Aberto("LeagueClientUx"); Lcu.Chamar("POST", ux ? "/riotclient/ux-show" : "/riotclient/launch-ux"); if (ux) { Thread.Sleep(300); Inicio.Ui(() => Frente.Trazer(Frente.Janela("LeagueClientUx"))); } else TrazerQuandoAbrir(); });
  }
  // A interface do LoL nasce escondida (com a pagina minima, nada pede para ela aparecer) e, quando aparece, fica atras das
  // outras janelas (quem a abre e o Riot Client, sem o clique do usuario). Depois que a conta entra, pede para ela aparecer
  // e a traz para a frente; confere de novo logo depois, porque o Riot Client ainda pode passar na frente.
  static int esperaFrente;
  void TrazerQuandoAbrir() {
    int eu = Interlocked.Increment(ref esperaFrente);
    ThreadPool.QueueUserWorkItem(_ => {
      var s = Stopwatch.StartNew(); IntPtr h = IntPtr.Zero; DateTime pediuEm = DateTime.MinValue; int pedidos = 0;
      while (s.Elapsed.TotalMinutes < 5 && eu == esperaFrente) {
        h = Frente.Janela("LeagueClientUx"); if (h != IntPtr.Zero) break;
        if (logado && pedidos < 3 && (DateTime.Now - pediuEm).TotalSeconds > 8 && Motor.Aberto("LeagueClientUx")) { pedidos++; pediuEm = DateTime.Now; var r = Lcu.Chamar("POST", "/riotclient/ux-show"); Diario.Nota("interface do LoL escondida: pedi para mostrar ({0})", r.Codigo); }
        Thread.Sleep(400);
      }
      for (int i = 0; i < 3 && h != IntPtr.Zero && eu == esperaFrente; i++) {
        if (!Frente.NaFrente(h)) { var x = h; bool ok = false; var feito = new ManualResetEvent(false); Inicio.Ui(() => { try { ok = Frente.Trazer(x); } finally { feito.Set(); } }); feito.WaitOne(3000); Diario.Nota(ok ? "interface do LoL trazida para a frente" : "a interface do LoL nao veio para a frente"); }
        Thread.Sleep(2500); h = Frente.Janela("LeagueClientUx");
      }
    });
  }
  void ReiniciarLol(string t) { reiniciando = true; Balao(t, null, false); ThreadPool.QueueUserWorkItem(_ => { string m = Motor.Reiniciar(); if (m == null) TrazerQuandoAbrir(); Inicio.Ui(() => { reiniciando = false; semLol = DateTime.MinValue; if (m != null) Balao(m, null, true); }); }); }

  // Fecha o client (e a partida, se houver), avisando o que isso significa na fase em que voce esta.
  void FecharLol() {
    string f = fase; bool partida = f == "InProgress" || f == "GameStart" || f == "Reconnect", fila = f == "Matchmaking" || f == "ReadyCheck" || f == "ChampSelect";
    string m = partida ? L.T("Você está numa partida. Fechar o LoL agora conta como abandono. Fechar mesmo assim?", "You are in a match. Closing LoL now counts as leaving. Close anyway?")
      : fila ? L.T("Você está na fila ou na seleção de campeão: fechar agora sai dela (na seleção, conta como esquiva). Fechar?", "You are in queue or champ select: closing now leaves it (in champ select it counts as a dodge). Close?") : L.T("Fechar o LoL?", "Close LoL?");
    if (MessageBox.Show(m, Inicio.Nome, MessageBoxButtons.YesNo, partida || fila ? MessageBoxIcon.Warning : MessageBoxIcon.Question) != DialogResult.Yes) return;
    Diario.Nota("fechar o LoL a pedido (fase {0})", f);
    ThreadPool.QueueUserWorkItem(_ => { if (partida) foreach (var p in Process.GetProcessesByName("League of Legends")) using (p) try { p.CloseMainWindow(); } catch { } Motor.Fechar(); });
  }

  // ---------- client leve (injecao) ----------
  void MudarPagina() {
    bool completa = !Leve.PaginaCompleta; Leve.PaginaCompleta = completa; string f = fase;
    ThreadPool.QueueUserWorkItem(_ => { bool reabre = (f == "" || f == "None" || f == "Lobby") && Motor.Aberto("LeagueClientUx"); if (reabre) Leve.ReabrirInterface();
      Inicio.Ui(() => Balao((completa ? L.T("Página da Riot (completa, com a limpeza).", "Riot's page (full, with the cleanup).") : L.T("Página mínima.", "Minimal page.")) + (reabre ? "" : L.T(" Vale na próxima vez que a interface abrir.", " Takes effect the next time the interface opens.")), null, false)); });
  }
  void MudarLeve() {
    bool ligar = !Leve.Ativo;
    if (MessageBox.Show(ligar ? L.T("Ligar o client leve? O client oficial fica sem loja, TFT, eventos e animações, e abre direto em Jogar. O Windows vai pedir permissão de administrador.", "Turn on the light client? The official client loses the store, TFT, events and animations, and opens straight on Play. Windows will ask for administrator permission.") : L.T("Desligar o client leve? O client oficial volta completo. O Windows vai pedir permissão de administrador.", "Turn off the light client? The official client goes back to full. Windows will ask for administrator permission."), Inicio.Nome, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
    string f = fase; ThreadPool.QueueUserWorkItem(_ => {
      string m = Leve.Mudar(ligar); bool reabre = m == null && (f == "" || f == "None" || f == "Lobby") && Motor.Aberto("LeagueClientUx"); if (reabre) Leve.ReabrirInterface();
      Inicio.Ui(() => Balao(m ?? ((ligar ? L.T("Client leve ligado.", "Light client on.") : L.T("Client leve desligado.", "Light client off.")) + (!reabre && Motor.Aberto("LeagueClient") ? L.T(" Vale na próxima vez que a interface abrir.", " Takes effect the next time the interface opens.") : "")), null, m != null));
    });
  }

  // ---------- motor ----------
  void Ligou(bool on) {
    if (on) { viuLol = true; semLol = DateTime.MinValue; Dica(L.T("aberto, entrando na conta...", "open, signing in...")); Inicio.AtualizarIcone(); ThreadPool.QueueUserWorkItem(_ => { var r = Lcu.Chamar("GET", "/lol-login/v1/session"); if (r.Ok) Inicio.Ui(() => Evento("/lol-login/v1/session", r.Dados)); r = Lcu.Chamar("GET", "/lol-gameflow/v1/gameflow-phase"); if (r.Ok) Inicio.Ui(() => Evento("/lol-gameflow/v1/gameflow-phase", r.Dados)); }); return; }
    logado = false; fase = ""; Dica(L.T("fechou", "closed")); Inicio.AtualizarIcone();
    ThreadPool.QueueUserWorkItem(_ => { string c = Motor.CodigoVanguard(); if (c == null) return; Diario.Nota("o Vanguard encerrou a sessao: {0}", c);
      Inicio.Ui(() => Balao(c == "216" ? L.T("Vanguard (VAN 216): aberturas demais em pouco tempo. Espere 30 min sem abrir o LoL.", "Vanguard (VAN 216): too many launches in a short time. Wait 30 min without opening LoL.") : L.T("O Vanguard encerrou a sessão (VAN ", "Vanguard ended the session (VAN ") + c + L.T("). Espere um minuto e abra de novo.", "). Wait a minute and open it again."), null, true)); });
  }
  void Evento(string u, object d) {
    if (u == "/lol-login/v1/session") {
      string s = J.S(d, "state");
      if (s == "SUCCEEDED" && !logado) { logado = true; entrou = DateTime.Now; exames = 0; Motor.NovaSessao(); Dica(L.T("pronto", "ready")); Inicio.AtualizarIcone(); if (!mediu) { mediu = true; Diario.Nota("conta conectada {0:0.0} s depois do pedido", vida.Elapsed.TotalSeconds); } ThreadPool.QueueUserWorkItem(_ => { Thread.Sleep(3000); Motor.FecharJanelaRiot(); }); }
      else if (s == "ERROR") Balao(L.T("O login falhou (", "Login failed (") + J.S(d, "error.messageId") + L.T("). Feche o LoL e abra de novo.", "). Close LoL and open it again."), null, true);
    } else if (u == "/lol-gameflow/v1/gameflow-phase") {
      string f = d as string ?? "None"; if (f == fase) return; Diario.Nota("fase {0} -> {1}", fase, f); fase = f; Dica(Descreve(f)); Inicio.AtualizarIcone();
      if (f == "Matchmaking" || f == "ReadyCheck" || f == "ChampSelect" || f == "GameStart" || f == "InProgress") ThreadPool.QueueUserWorkItem(_ => Motor.GarantirInterface());
      if (f == "InProgress") ThreadPool.QueueUserWorkItem(_ => { Thread.Sleep(40000); if (fase == "InProgress") Leve.AliviarInterface(); });
    }
  }
  public static string Descreve(string f) {
    switch (f) { case "None": return L.T("no menu", "in the menu"); case "Lobby": return L.T("no lobby", "in the lobby"); case "Matchmaking": return L.T("na fila", "in queue"); case "ReadyCheck": return L.T("partida encontrada", "match found"); case "ChampSelect": return L.T("seleção de campeão", "champ select");
      case "GameStart": case "InProgress": return L.T("em partida", "in game"); case "Reconnect": return L.T("reconectar à partida", "reconnect"); case "WaitingForStats": case "PreEndOfGame": case "EndOfGame": return L.T("fim de partida", "end of game"); default: return f; }
  }
  void Ronda() {
    if (!viuLol && !pediu) return; // nada do LoL agora: so o Lcu espera ele abrir
    Examinar();
    if (++rodadas % 12 == 1) VerLasso(); // a cada minuto
    bool aberto = Motor.Aberto("LeagueClient");
    if (aberto || reiniciando || Motor.Abrindo) { semLol = DateTime.MinValue; return; }
    if (semLol == DateTime.MinValue) { semLol = DateTime.Now; return; }
    double s = (DateTime.Now - semLol).TotalSeconds;
    if (viuLol && s > 25) { Diario.Nota("o LoL fechou"); Terminar(true); }
    else if (!viuLol && s > 90 && !Motor.Aberto("RiotClientServices")) { Diario.Nota("o LoL nao abriu e o Riot Client fechou"); Terminar(false); }
  }
  void Terminar(bool fecharRiot) {
    viuLol = pediu = logado = false; fase = ""; reinicios = 0; lassoAvisado = false; Inicio.Dica(null);
    Inicio.FimDeJogo(fecharRiot);
  }
  // Confere 2 vezes, no primeiro minuto, se o motor nao emudeceu (trava em "rcp-fe-lol-postgame"); se emudeceu, reinicia uma unica vez.
  void Examinar() {
    if (!logado || examinando || exames >= 2 || (DateTime.Now - entrou).TotalSeconds < (exames == 0 ? 8 : 35) || (fase != "None" && fase != "Lobby")) return;
    examinando = true; exames++; ThreadPool.QueueUserWorkItem(_ => {
      bool mudo = Motor.MotorMudo(); Inicio.Ui(() => { examinando = false; if (!mudo) return; Diario.Nota("MOTOR MUDO: lol-settings nao responde");
        if (reinicios++ == 0) ReiniciarLol(L.T("O LoL travou ao abrir (defeito do client). Reiniciando sozinho...", "LoL froze while opening (client bug). Restarting it by itself...")); else Balao(L.T("O LoL travou de novo ao abrir. Espere uns minutos e use Reiniciar o LoL.", "LoL froze again while opening. Wait a few minutes and use Restart LoL."), null, true); });
    });
  }
  void VerLasso() {
    ThreadPool.QueueUserWorkItem(_ => { bool parado = Motor.LassoParado(); Inicio.Ui(() => {
      if (parado && !lassoAvisado) { lassoAvisado = true; Balao(L.T("O Process Lasso está parado: sem ele, o Vanguard passa na frente do jogo e causa travadas. Clique aqui para ligar.", "Process Lasso is stopped: without it, Vanguard gets ahead of the game and causes stutters. Click here to start it."), LigarLasso, true); }
      else if (!parado) lassoAvisado = false; }); });
  }
  void LigarLasso() { ThreadPool.QueueUserWorkItem(_ => { string m = Motor.LigarLasso(); Inicio.Ui(() => Balao(m ?? L.T("Process Lasso ligado.", "Process Lasso started."), null, m != null)); }); }
}
