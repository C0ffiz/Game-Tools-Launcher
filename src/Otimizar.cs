// "Otimizar o PC para jogos": uma tela para o que deixa o PC mais leve para jogar, em quatro secoes.
//  Programas: o que fazer com cada um ao jogar (nao mexer, segurar, congelar, fechar), por perfil de jogo.
//  Iniciam com o Windows: so ligar ou desligar.  Servicos de programas; servicos, drivers e recursos do Windows:
//  parar ao jogar (por perfil) e como ficam no Windows (vale para o PC todo).
// Predefinicoes escolhem sozinhas pelo tipo de cada item; caixas de selecao permitem agir em varios de uma vez.
// Tudo e gravado na hora: o perfil direto; o que muda o Windows com um pedido de administrador por acao.
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.Linq; using System.Threading; using System.Windows.Forms;

class Otimizar : Form {
  static Otimizar aberta;
  public static void Janela() { if (aberta != null && !aberta.IsDisposed) { aberta.WindowState = FormWindowState.Normal; aberta.Activate(); return; } aberta = new Otimizar(); aberta.Show(); }

  static readonly Color Fundo = Color.FromArgb(22, 24, 29), Painel = Color.FromArgb(28, 31, 38), Cartao = Color.FromArgb(42, 46, 55), LinhaCor = Color.FromArgb(32, 35, 43), LinhaAlt = Color.FromArgb(28, 31, 38),
    Claro = Color.FromArgb(230, 232, 236), Apagado = Color.FromArgb(145, 152, 164), Azul = Color.FromArgb(60, 120, 240), Ambar = Color.FromArgb(251, 191, 36), Verde = Color.FromArgb(74, 222, 128);
  class Prog { public string Grupo, Nome, Tipo; public Fechar.App App; }
  readonly float k; int E(float v) { return (int)Math.Round(v * k); }
  readonly ComboBox cbPerfil, cbPredef; readonly Label lbInfo, lbTitulo, lbDesc, lbSel, lbStatus, lbCarregando; readonly LinkLabel lkPadrao; readonly CheckBox chkTodos;
  readonly DataGridView g; readonly FlowLayoutPanel acoes; readonly Aba[] abas = new Aba[4]; int secao;
  List<Gerenciador.Linha> sistema = new List<Gerenciador.Linha>(); List<Prog> progs = new List<Prog>(); Perfis.Perfil perfil; string perfilId = "todos"; List<string[]> jogos;
  bool enchendo, ocupado;

  public Otimizar() {
    using (var gr = Graphics.FromHwnd(IntPtr.Zero)) k = gr.DpiX / 96f;
    Text = L.T("Otimizar o PC para jogos", "Optimize PC for gaming"); ClientSize = new Size(E(1180), E(700)); MinimumSize = new Size(E(900), E(520)); StartPosition = FormStartPosition.CenterScreen;
    BackColor = Fundo; ForeColor = Claro; Font = new Font("Segoe UI", 9.5f); DoubleBuffered = true; KeyPreview = true;
    Icon = Icones.App;
    // ---- centro: titulo, explicacao e a lista ----
    var centro = new Panel { Dock = DockStyle.Fill, Padding = new Padding(E(20), E(14), E(20), E(8)) };
    lbTitulo = new Label { Dock = DockStyle.Top, Height = E(30), Font = new Font("Segoe UI Semibold", 13f), ForeColor = Claro };
    lbDesc = new Label { Dock = DockStyle.Top, Height = E(46), ForeColor = Apagado };
    g = new DataGridView { Dock = DockStyle.Fill, BackgroundColor = Fundo, BorderStyle = BorderStyle.None, RowHeadersVisible = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
      SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, EditMode = DataGridViewEditMode.EditOnEnter, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, GridColor = Color.FromArgb(40, 44, 52),
      EnableHeadersVisualStyles = false, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, ColumnHeadersHeight = E(36), ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None, AutoGenerateColumns = false };
    g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Fundo, ForeColor = Apagado, SelectionBackColor = Fundo, SelectionForeColor = Apagado, Font = new Font("Segoe UI Semibold", 9f), Padding = new Padding(E(4), 0, 0, 0) };
    g.DefaultCellStyle = new DataGridViewCellStyle { BackColor = LinhaCor, ForeColor = Claro, SelectionBackColor = Color.FromArgb(38, 52, 80), SelectionForeColor = Color.White, Padding = new Padding(E(4), 0, E(4), 0), Font = Font };
    g.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = LinhaAlt }; g.RowTemplate.Height = E(40);
    g.CurrentCellDirtyStateChanged += (s, e) => { if (g.IsCurrentCellDirty) g.CommitEdit(DataGridViewDataErrorContexts.Commit); };
    g.CellValueChanged += (s, e) => { if (!enchendo && e.RowIndex >= 0) Mudou(e.RowIndex, e.ColumnIndex); };
    g.DataError += (s, e) => { e.ThrowException = false; };
    // listas de opcao desenhadas no tema: o texto e uma seta discreta (a lista abre ao clicar)
    g.CellPainting += (s, e) => { if (e.RowIndex < 0 || e.ColumnIndex < 0 || !(g.Rows[e.RowIndex].Cells[e.ColumnIndex] is DataGridViewComboBoxCell)) return;
      e.PaintBackground(e.CellBounds, (e.State & DataGridViewElementStates.Selected) != 0); var b = e.CellBounds;
      TextRenderer.DrawText(e.Graphics, Convert.ToString(e.FormattedValue), Font, new Rectangle(b.X + E(6), b.Y, b.Width - E(28), b.Height), Claro, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
      float cx = b.Right - E(16), cy = b.Y + b.Height / 2f; e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
      using (var p = new Pen(Apagado, 1.6f)) e.Graphics.DrawLines(p, new[] { new PointF(cx - E(4), cy - E(2)), new PointF(cx, cy + E(2)), new PointF(cx + E(4), cy - E(2)) }); e.Handled = true; };
    g.EditingControlShowing += (s, e) => { var cb = e.Control as ComboBox; if (cb != null) { cb.BackColor = Cartao; cb.ForeColor = Claro; cb.FlatStyle = FlatStyle.Flat; } };
    lbCarregando = new Label { Text = L.T("Lendo programas, serviços e drivers...", "Reading programs, services and drivers..."), ForeColor = Apagado, AutoSize = true, BackColor = Fundo };
    var areaLista = new Panel { Dock = DockStyle.Fill }; areaLista.Controls.Add(lbCarregando); areaLista.Controls.Add(g); lbCarregando.BringToFront(); lbCarregando.Location = new Point(E(4), E(44));
    centro.Controls.Add(areaLista); centro.Controls.Add(lbDesc); centro.Controls.Add(lbTitulo);
    // ---- esquerda: as quatro secoes ----
    var nav = new Panel { Dock = DockStyle.Left, Width = E(284), BackColor = Painel, Padding = new Padding(E(10), E(14), E(10), 0) };
    string[][] t = { new[] { L.T("Programas", "Programs"), L.T("o que fazer com eles ao jogar", "what to do with them while playing") }, new[] { L.T("Iniciam com o Windows", "Start with Windows"), L.T("o que abre sozinho ao ligar o PC", "what opens by itself at boot") },
      new[] { L.T("Serviços de programas", "Program services"), L.T("instalados por outros programas", "installed by other programs") }, new[] { L.T("Windows: serviços e drivers", "Windows: services and drivers"), L.T("dispensáveis para quase todos", "unneeded by almost everyone") } };
    for (int i = 3; i >= 0; i--) { int n = i; abas[i] = new Aba { Titulo = t[i][0], Sub = t[i][1], Dock = DockStyle.Top, Height = E(64), Margin = new Padding(0, 0, 0, E(6)) }; abas[i].Click += (s, e) => Secao(n); nav.Controls.Add(abas[i]); nav.Controls.Add(new Panel { Dock = DockStyle.Top, Height = E(6) }); }
    // ---- embaixo: selecao e acoes em lote ----
    var barra = new Panel { Dock = DockStyle.Bottom, Height = E(60), BackColor = Painel };
    chkTodos = new CheckBox { Text = L.T("Selecionar tudo", "Select all"), AutoSize = true, ForeColor = Claro, Location = new Point(E(304), E(20)), FlatStyle = FlatStyle.Standard };
    chkTodos.CheckedChanged += (s, e) => { if (enchendo) return; enchendo = true; foreach (DataGridViewRow r in g.Rows) r.Cells[0].Value = chkTodos.Checked; enchendo = false; Contar(); };
    lbSel = new Label { AutoSize = true, ForeColor = Apagado, Location = new Point(E(434), E(21)) };
    acoes = new FlowLayoutPanel { Location = new Point(E(560), E(12)), Size = new Size(E(560), E(38)), WrapContents = false, BackColor = Painel };
    lbStatus = new Label { AutoSize = false, ForeColor = Verde, TextAlign = ContentAlignment.MiddleRight, Size = new Size(E(360), E(44)), AutoEllipsis = true };
    barra.Controls.AddRange(new Control[] { chkTodos, lbSel, acoes }); barra.Resize += (s, e) => acoes.Width = Math.Max(E(200), barra.Width - acoes.Left - E(16));
    // ---- topo: perfil do jogo e predefinicao ----
    var topo = new Panel { Dock = DockStyle.Top, Height = E(78), BackColor = Painel };
    var l1 = new Label { Text = L.T("Perfil do jogo", "Game profile"), ForeColor = Apagado, AutoSize = true, Location = new Point(E(16), E(8)), Font = new Font("Segoe UI Semibold", 8.5f) };
    cbPerfil = Combo(new Point(E(16), E(28)), E(300)); cbPerfil.SelectedIndexChanged += (s, e) => { if (!enchendo) TrocarPerfil(); };
    var l2 = new Label { Text = L.T("Predefinição (escolhe sozinha pelo tipo de cada item)", "Preset (picks automatically by item type)"), ForeColor = Apagado, AutoSize = true, Location = new Point(E(336), E(8)), Font = new Font("Segoe UI Semibold", 8.5f) };
    cbPredef = Combo(new Point(E(336), E(28)), E(270)); foreach (var p in Perfis.Predefinicoes) cbPredef.Items.Add(Perfis.NomePredefinicao(p)); cbPredef.SelectedIndexChanged += (s, e) => { if (!enchendo) AplicarPredefinicao(); };
    lbInfo = new Label { AutoSize = false, ForeColor = Apagado, Location = new Point(E(626), E(14)), Size = new Size(E(300), E(40)) };
    lkPadrao = new LinkLabel { Text = L.T("Voltar ao padrão", "Back to default"), AutoSize = true, LinkColor = Color.FromArgb(122, 167, 255), ActiveLinkColor = Color.White, Visible = false };
    lkPadrao.LinkClicked += (s, e) => { Perfis.Apagar(perfilId); Status(L.T("Este jogo voltou a usar o perfil padrão.", "This game uses the default profile again.")); EncherPerfis(); TrocarPerfil(); };
    topo.Controls.AddRange(new Control[] { l1, cbPerfil, l2, cbPredef, lbInfo, lkPadrao, lbStatus }); topo.Resize += (s, e) => { lbStatus.Location = new Point(topo.Width - lbStatus.Width - E(16), E(12)); lbInfo.Width = Math.Max(E(160), lbStatus.Left - lbInfo.Left - E(10)); };
    Controls.Add(centro); Controls.Add(nav); Controls.Add(barra); Controls.Add(topo);
    Shown += (s, e) => Carregar();
  }
  ComboBox Combo(Point p, int w) { return new ComboBox { Location = p, Width = w, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Cartao, ForeColor = Claro }; }
  protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); try { int um = 1; if (DwmSetWindowAttribute(Handle, 20, ref um, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref um, 4); } catch { } }
  [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
  protected override bool ProcessCmdKey(ref Message m, Keys k2) { if (k2 == Keys.Escape) { Close(); return true; } return base.ProcessCmdKey(ref m, k2); }

  // ---------- dados ----------
  void Carregar() {
    ocupado = true; g.Visible = false; lbCarregando.Visible = true; Secao(0);
    ThreadPool.QueueUserWorkItem(_ => {
      List<Gerenciador.Linha> s = null; List<Fechar.App> a = null; string erro = null;
      try { a = Fechar.Listar(); s = Gerenciador.Ler(); } catch (Exception e) { erro = e.Message; }
      try { BeginInvoke(new Action(() => { ocupado = false; if (erro != null) { lbCarregando.Text = erro; return; } sistema = s; abertos = a; jogos = Jogos.ParaPerfis(); EncherPerfis(); TrocarPerfil(); lbCarregando.Visible = false; g.Visible = true; })); } catch { }
    });
  }
  List<Fechar.App> abertos = new List<Fechar.App>();
  void EncherPerfis() {
    enchendo = true; cbPerfil.Items.Clear(); cbPerfil.Items.Add(L.T("Todos os jogos (padrão)", "All games (default)"));
    foreach (var j in jogos) cbPerfil.Items.Add(j[1] + (Perfis.Proprio(j[0]) ? L.T("  · perfil próprio", "  · own profile") : ""));
    int i = perfilId == "todos" ? 0 : jogos.FindIndex(j => j[0] == perfilId) + 1; cbPerfil.SelectedIndex = Math.Max(0, i); enchendo = false;
  }
  void TrocarPerfil() {
    perfilId = cbPerfil.SelectedIndex <= 0 ? "todos" : jogos[cbPerfil.SelectedIndex - 1][0];
    perfil = Perfis.Proprio(perfilId) || perfilId == "todos" ? Perfis.Ler(perfilId) : Copia(Perfis.Ler("todos"), perfilId);
    Juntar(); enchendo = true; cbPredef.SelectedIndex = Math.Max(0, Array.IndexOf(Perfis.Predefinicoes, perfil.Predefinicao)); enchendo = false;
    bool proprio = perfilId != "todos" && Perfis.Proprio(perfilId);
    lbInfo.Text = perfilId == "todos" ? L.T("Vale para todo jogo que não tem perfil próprio.", "Applies to every game without its own profile.")
      : proprio ? L.T("Este jogo tem perfil próprio.", "This game has its own profile.") : L.T("Este jogo usa o perfil padrão. Mudou algo aqui? Ele ganha um perfil próprio.", "This game uses the default profile. Change something here and it gets its own.");
    lkPadrao.Visible = proprio; lkPadrao.Location = new Point(cbPerfil.Left, cbPerfil.Bottom + E(4)); lkPadrao.BringToFront();
    Secao(secao);
  }
  static Perfis.Perfil Copia(Perfis.Perfil p, string id) { var c = new Perfis.Perfil { Id = id, Predefinicao = p.Predefinicao }; foreach (var x in p.Programas.Values) { var y = new Perfis.Programa { Grupo = x.Grupo, Acao = x.Acao, Reabrir = x.Reabrir, Exe = x.Exe }; y.Processos.UnionWith(x.Processos); c.Programas[y.Grupo] = y; } c.Servicos.UnionWith(p.Servicos); return c; }
  // Programas abertos + os do perfil que nao estao abertos; um programa do perfil que agora roda em outro grupo e juntado a ele.
  void Juntar() {
    progs = abertos.Select(a => new Prog { Grupo = a.Grupo, Nome = a.Nome, App = a, Tipo = Perfis.Tipo(a.Grupo + " " + a.Exe) }).ToList(); bool mudou = false;
    foreach (var x in perfil.Programas.Values.ToList()) {
      var p = progs.FirstOrDefault(y => string.Equals(y.Grupo, x.Grupo, StringComparison.OrdinalIgnoreCase)) ?? progs.FirstOrDefault(y => y.App != null && y.App.Procs.Overlaps(x.Processos));
      if (p == null) progs.Add(new Prog { Grupo = x.Grupo, Nome = x.Grupo.Substring(x.Grupo.LastIndexOf('\\') + 1), Tipo = Perfis.Tipo(x.Grupo + " " + x.Exe) });
      else if (!string.Equals(p.Grupo, x.Grupo, StringComparison.OrdinalIgnoreCase)) { perfil.Programas.Remove(x.Grupo); x.Grupo = p.Grupo; x.Processos.UnionWith(p.App.Procs); if (!perfil.Programas.ContainsKey(p.Grupo)) perfil.Programas[p.Grupo] = x; mudou = true; }
    }
    if (mudou && (perfilId == "todos" || Perfis.Proprio(perfilId))) Perfis.Gravar(perfil);
  }
  Perfis.Programa ProgDo(Prog p, bool criar) {
    Perfis.Programa x; if (perfil.Programas.TryGetValue(p.Grupo, out x) || !criar) return x;
    x = new Perfis.Programa { Grupo = p.Grupo }; if (p.App != null) { x.Processos.UnionWith(p.App.Procs); x.Exe = p.App.Exe; } perfil.Programas[p.Grupo] = x; return x;
  }
  void Gravar(bool manual) {
    if (manual) { perfil.Predefinicao = "personalizada"; enchendo = true; cbPredef.SelectedIndex = 0; enchendo = false; }
    bool novo = perfilId != "todos" && !Perfis.Proprio(perfilId); Perfis.Gravar(perfil);
    if (novo) { EncherPerfis(); lbInfo.Text = L.T("Este jogo agora tem perfil próprio.", "This game now has its own profile."); lkPadrao.Visible = true; lkPadrao.Location = new Point(cbPerfil.Left, cbPerfil.Bottom + E(4)); lkPadrao.BringToFront(); }
    Status(L.T("Salvo no perfil ", "Saved to profile ") + (perfilId == "todos" ? L.T("padrão", "default") : cbPerfil.Text.Split(new[] { "  ·" }, StringSplitOptions.None)[0]) + ".");
  }
  void Status(string t) { lbStatus.Text = t; }

  // ---------- secoes ----------
  static string Op(string pt) { switch (pt) { case "Automático": return L.T(pt, "Automatic"); case "Manual": return "Manual"; case "Desativado": return L.T(pt, "Disabled"); case "Ligado": return L.T(pt, "On"); case "Desligado": return L.T(pt, "Off"); case "Inicia": return L.T(pt, "Starts"); case "Não inicia": return L.T(pt, "Doesn't start"); default: return pt; } }
  static string Txt(string pt) { switch (pt) { case "rodando": return L.T(pt, "running"); case "parado": return L.T(pt, "stopped"); case "carregado": return L.T(pt, "loaded"); case "ligado": return L.T(pt, "on"); case "desligado": return L.T(pt, "off");
    case "programa": return L.T(pt, "program"); case "programa (todos os usuários)": return L.T(pt, "program (all users)"); case "pasta Inicializar": return L.T(pt, "Startup folder"); default: return pt; } }
  static string DeOp(Gerenciador.Linha x, string mostrado) { return x.Opcoes.FirstOrDefault(o => Op(o) == mostrado) ?? mostrado; }
  IEnumerable<Gerenciador.Linha> DaSecao(int s) {
    if (s == 1) return sistema.Where(x => x.Tipo == "inicio");
    if (s == 2) return sistema.Where(x => x.Grupo == "Serviços de outros programas");
    return sistema.Where(x => x.Grupo == "Serviços do Windows dispensáveis" || x.Grupo == "Drivers e recursos do Windows dispensáveis");
  }
  void Secao(int s) {
    secao = s; for (int i = 0; i < 4; i++) { abas[i].Marcada = i == s; abas[i].Invalidate(); }
    string[][] txt = {
      new[] { L.T("Programas: o que fazer ao jogar", "Programs: what to do while playing"), L.T("Segurar: continua funcionando, com menos processador e memória. Congelar: para enquanto o jogo está na frente e volta na hora em que você sai dele. Fechar: fecha ao abrir o jogo (e reabre depois, se marcado). Quem toca som e o Discord nunca congelam.", "Throttle: keeps running with less CPU and memory. Freeze: stops while the game is in front and resumes the moment you leave it. Close: closes when the game opens (and reopens later, if checked). Anything playing sound and Discord are never frozen.") },
      new[] { L.T("Iniciam com o Windows", "Start with Windows"), L.T("Programas que abrem sozinhos ao ligar o PC. Desligar aqui é o mesmo que no Gerenciador de Tarefas e vale para o PC todo, não só para o perfil.", "Programs that open by themselves at boot. Turning one off here is the same as in Task Manager and applies to the whole PC, not just the profile.") },
      new[] { L.T("Serviços de outros programas", "Services of other programs"), L.T("Parar ao jogar (do perfil): param quando o jogo abre e voltam quando ele fecha. Com o Windows (PC todo): Manual só liga quando algo precisa; Desativado não liga nunca.", "Stop while playing (profile): they stop when the game opens and come back when it closes. With Windows (whole PC): Manual only starts when something needs it; Disabled never starts.") },
      new[] { L.T("Windows: serviços, drivers e recursos dispensáveis", "Windows: unneeded services, drivers and features"), L.T("Itens que quase ninguém usa. Em verde, seguros; em amarelo, veja o que você perde. Drivers e recursos valem depois de reiniciar o PC.", "Items almost nobody uses. Green: safe; amber: check what you lose. Drivers and features take effect after restarting the PC.") } };
    lbTitulo.Text = txt[s][0]; lbDesc.Text = txt[s][1];
    if (perfil == null) return;
    for (int i = 0; i < 4; i++) abas[i].Conta = i == 0 ? progs.Count : DaSecao(i).Count();
    enchendo = true; g.Rows.Clear(); g.Columns.Clear();
    g.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "", Width = E(36), Resizable = DataGridViewTriState.False });
    if (s == 0) {
      Col(L.T("Programa", "Program"), 0, true); Col(L.T("Tipo", "Type"), 170, true); Col(L.T("Agora", "Now"), 160, true); Combo(L.T("Ao jogar", "While playing"), 150); g.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = L.T("Reabrir depois", "Reopen later"), Width = E(110) });
      foreach (var p in progs.OrderBy(p => p.App == null).ThenByDescending(p => p.App == null ? 0 : p.App.Mb)) {
        var x = ProgDo(p, false); string acao = x == null ? "nada" : x.Acao; int i = g.Rows.Add(); var r = g.Rows[i]; r.Tag = p;
        r.Cells[0].Value = false; r.Cells[1].Value = p.Nome; r.Cells[2].Value = Perfis.NomeTipo(p.Tipo); r.Cells[3].Value = p.App != null ? p.App.Processos + L.T(" processos · ", " processes · ") + p.App.Mb + " MB" : L.T("fechado agora", "closed now");
        r.Cells[3].Style.ForeColor = p.App != null ? Claro : Apagado;
        var c = (DataGridViewComboBoxCell)r.Cells[4]; foreach (var a in Perfis.Acoes) c.Items.Add(Perfis.NomeAcao(a)); c.Value = Perfis.NomeAcao(acao);
        Reabrir(r, acao, x != null && x.Reabrir);
      }
      Botoes(Perfis.Acoes.Select(a => new KeyValuePair<string, Action<List<DataGridViewRow>>>(Perfis.NomeAcao(a), rs => LoteProgramas(rs, a))).ToArray());
    } else {
      bool comJogo = s >= 2;
      Col(s == 1 ? L.T("Programa", "Program") : L.T("Item", "Item"), s == 1 ? 230 : 290, true); Col(s == 1 ? L.T("Origem", "Source") : L.T("Agora", "Now"), s == 1 ? 170 : 100, true);
      if (comJogo) Combo(L.T("Ao jogar", "While playing"), 130); Combo(L.T("Com o Windows", "With Windows"), 140); Col(s == 1 ? L.T("Comando", "Command") : L.T("O que faz / o que você perde", "What it does / what you lose"), 0, true);
      foreach (var x in DaSecao(s)) {
        int i = g.Rows.Add(); var r = g.Rows[i]; r.Tag = x; r.Cells[0].Value = false; r.Cells[1].Value = x.Nome; r.Cells[2].Value = Txt(s == 1 ? x.Origem : x.Agora); int c = 3; r.Cells[1].ToolTipText = x.Nome;
        if (x.Nivel == "cuidado") r.Cells[1].Style.ForeColor = Ambar; else if (x.Origem == "Windows") r.Cells[1].Style.ForeColor = Verde;
        if (comJogo) { if (x.PodeJogar) { var cj = (DataGridViewComboBoxCell)r.Cells[c]; cj.Items.Add(L.T("Não mexer", "Leave alone")); cj.Items.Add(L.T("Parar", "Stop")); cj.Value = perfil.Servicos.Contains(x.Chave) ? L.T("Parar", "Stop") : L.T("Não mexer", "Leave alone"); } else { r.Cells[c] = new DataGridViewTextBoxCell { Value = "" }; r.Cells[c].ReadOnly = true; } c++; }
        if (x.Opcoes != null) { var cw = (DataGridViewComboBoxCell)r.Cells[c]; foreach (var o in x.Opcoes) cw.Items.Add(Op(o)); cw.Value = Op(x.ComWindows); } else { r.Cells[c] = new DataGridViewTextBoxCell { Value = "" }; r.Cells[c].ReadOnly = true; }
        r.Cells[c + 1].Value = x.Detalhe; r.Cells[c + 1].Style.ForeColor = Apagado;
      }
      if (s == 1) Botoes(new[] { Lote(L.T("Iniciar com o Windows", "Start with Windows"), "Inicia", null), Lote(L.T("Não iniciar", "Don't start"), "Não inicia", null) });
      else if (s == 2) Botoes(new[] { LoteJogo(true), LoteJogo(false), Lote("Manual", "Manual", null), Lote(L.T("Desativado", "Disabled"), "Desativado", null), Lote(L.T("Automático", "Automatic"), "Automático", null) });
      else Botoes(new[] { LoteJogo(true), LoteJogo(false), Lote(L.T("Desativar", "Disable"), "Desativado", "Desligado"), Lote(L.T("Ativar", "Enable"), "Manual", "Ligado") });
    }
    enchendo = false; chkTodos.Checked = false; Contar();
  }
  void Col(string h, int w, bool so) { var c = new DataGridViewTextBoxColumn { HeaderText = h, ReadOnly = so, SortMode = DataGridViewColumnSortMode.NotSortable }; if (w == 0) { c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill; c.MinimumWidth = E(120); } else c.Width = E(w); g.Columns.Add(c); }
  void Combo(string h, int w) { g.Columns.Add(new DataGridViewComboBoxColumn { HeaderText = h, Width = E(w), FlatStyle = FlatStyle.Flat, DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing, SortMode = DataGridViewColumnSortMode.NotSortable }); }
  void Reabrir(DataGridViewRow r, string acao, bool v) {
    if (acao == "fechar") { if (!(r.Cells[5] is DataGridViewCheckBoxCell)) r.Cells[5] = new DataGridViewCheckBoxCell(); r.Cells[5].ReadOnly = false; r.Cells[5].Value = v; }
    else { r.Cells[5] = new DataGridViewTextBoxCell { Value = "" }; r.Cells[5].ReadOnly = true; }
  }

  // ---------- mudancas numa linha ----------
  void Mudou(int linha, int col) {
    var r = g.Rows[linha]; if (col == 0) { Contar(); return; }
    var p = r.Tag as Prog;
    if (p != null) {
      var x = ProgDo(p, true);
      if (col == 4) { string a = Perfis.AcaoDoNome(Convert.ToString(r.Cells[4].Value)); bool era = x.Acao == "fechar"; x.Acao = a; if (a != "fechar") x.Reabrir = false; else if (!era) x.Reabrir = p.App != null; enchendo = true; Reabrir(r, a, x.Reabrir); enchendo = false; }
      else if (col == 5 && r.Cells[5].Value is bool) x.Reabrir = (bool)r.Cells[5].Value;
      Gravar(true); return;
    }
    var l = r.Tag as Gerenciador.Linha; if (l == null) return; bool comJogo = secao >= 2; int cJogo = comJogo ? 3 : -1, cWin = comJogo ? 4 : 3;
    if (col == cJogo) { bool parar = Convert.ToString(r.Cells[col].Value) == L.T("Parar", "Stop"); if (parar) perfil.Servicos.Add(l.Chave); else perfil.Servicos.Remove(l.Chave); Gravar(true); if (parar) Tarefas(); }
    else if (col == cWin) { l.ComWindows = DeOp(l, Convert.ToString(r.Cells[col].Value)); AplicarWindows(new List<Gerenciador.Linha> { l }); }
  }
  // Parar servicos ao jogar usa duas tarefas agendadas (com permissao de administrador), criadas na primeira vez.
  void Tarefas() { ThreadPool.QueueUserWorkItem(_ => { var r = Gerenciador.Aplicar(new Gerenciador.Linha[0], true); if (r != null) BeginInvoke(new Action(() => Status(r))); }); }
  void AplicarWindows(List<Gerenciador.Linha> l) {
    l = l.Where(x => x.ComWindows != x.ComWindowsIni).ToList(); if (l.Count == 0) return;
    Status(L.T("Aplicando no Windows...", "Applying in Windows...")); Cursor = Cursors.WaitCursor;
    ThreadPool.QueueUserWorkItem(_ => {
      string r; try { r = Gerenciador.Aplicar(l, false); } catch (Exception e) { r = e.Message; }
      bool ok = r == null || !r.Contains(L.T("Sem permissão", "No administrator"));
      BeginInvoke(new Action(() => { Cursor = Cursors.Default; foreach (var x in l) { if (ok) x.ComWindowsIni = x.ComWindows; else x.ComWindows = x.ComWindowsIni; } Status(r ?? L.T("Pronto.", "Done.")); if (!ok) Secao(secao); }));
    });
  }

  // ---------- selecao e acoes em lote ----------
  List<DataGridViewRow> Marcadas() { return g.Rows.Cast<DataGridViewRow>().Where(r => r.Cells[0].Value is bool && (bool)r.Cells[0].Value).ToList(); }
  void Contar() { int n = Marcadas().Count; lbSel.Text = n == 0 ? L.T("nada marcado", "nothing checked") : n + L.T(" marcado(s)", " checked"); foreach (Control b in acoes.Controls) b.Enabled = n > 0; }
  void Botoes(KeyValuePair<string, Action<List<DataGridViewRow>>>[] l) {
    foreach (Control c in acoes.Controls) c.Dispose(); acoes.Controls.Clear();
    foreach (var kv in l) { var a = kv.Value; var b = new Button { Text = kv.Key, AutoSize = true, Height = E(34), FlatStyle = FlatStyle.Flat, BackColor = Cartao, ForeColor = Claro, Margin = new Padding(0, 0, E(8), 0), Padding = new Padding(E(8), 0, E(8), 0), Enabled = false, Cursor = Cursors.Hand };
      b.FlatAppearance.BorderColor = Color.FromArgb(62, 68, 80); b.FlatAppearance.MouseOverBackColor = Color.FromArgb(54, 59, 70);
      b.EnabledChanged += (s, e) => b.ForeColor = b.Enabled ? Claro : Color.FromArgb(90, 96, 106); b.Click += (s, e) => { var rs = Marcadas(); if (rs.Count > 0) a(rs); }; b.ForeColor = Color.FromArgb(90, 96, 106); acoes.Controls.Add(b); }
  }
  void LoteProgramas(List<DataGridViewRow> rs, string acao) {
    foreach (var r in rs) { var p = r.Tag as Prog; if (p == null) continue; var x = ProgDo(p, true); bool era = x.Acao == "fechar"; x.Acao = acao; if (acao != "fechar") x.Reabrir = false; else if (!era) x.Reabrir = p.App != null; }
    Gravar(true); Secao(secao);
  }
  KeyValuePair<string, Action<List<DataGridViewRow>>> LoteJogo(bool parar) {
    return new KeyValuePair<string, Action<List<DataGridViewRow>>>(parar ? L.T("Parar ao jogar", "Stop while playing") : L.T("Não parar", "Don't stop"), rs => {
      foreach (var r in rs) { var l = r.Tag as Gerenciador.Linha; if (l == null || !l.PodeJogar) continue; if (parar) perfil.Servicos.Add(l.Chave); else perfil.Servicos.Remove(l.Chave); }
      Gravar(true); if (parar) Tarefas(); Secao(secao); });
  }
  // "Com o Windows" em lote: opcao para servicos (e inicio) e, se houver, a de drivers e recursos.
  KeyValuePair<string, Action<List<DataGridViewRow>>> Lote(string nome, string op, string opRecurso) {
    return new KeyValuePair<string, Action<List<DataGridViewRow>>>(nome, rs => {
      var l = new List<Gerenciador.Linha>();
      foreach (var r in rs) { var x = r.Tag as Gerenciador.Linha; if (x == null || x.Opcoes == null) continue; string o = x.Opcoes.Contains(op) ? op : opRecurso != null && x.Opcoes.Contains(opRecurso) ? opRecurso : x.Tipo == "driver" && op == "Manual" ? "Ligado" : null; if (o == null) continue; x.ComWindows = o; l.Add(x); }
      Secao(secao); AplicarWindows(l); });
  }

  // ---------- predefinicao ----------
  void AplicarPredefinicao() {
    string pd = Perfis.Predefinicoes[Math.Max(0, cbPredef.SelectedIndex)]; if (pd == "personalizada") return;
    foreach (var p in progs) { bool re; string a = Perfis.AcaoSugerida(pd, p.Tipo, out re); var x = ProgDo(p, a != "nada"); if (x == null) continue; x.Acao = a; x.Reabrir = re && p.App != null; }
    perfil.Servicos.Clear();
    foreach (var l in sistema.Where(x => x.PodeJogar)) if (Perfis.PararServico(pd, l.Chave, l.Nivel, l.Origem == "Windows", l.Agora == "rodando")) perfil.Servicos.Add(l.Chave);
    perfil.Predefinicao = pd; Gravar(false); if (perfil.Servicos.Count > 0) Tarefas(); Secao(secao);
    Status(L.T("Predefinição aplicada: ", "Preset applied: ") + Perfis.NomePredefinicao(pd) + ".");
  }
}

// Botao de secao na coluna da esquerda: titulo, explicacao curta e quantos itens tem.
class Aba : Control {
  public string Titulo, Sub; public int Conta = -1; public bool Marcada; bool quente;
  public Aba() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); Cursor = Cursors.Hand; }
  protected override void OnMouseEnter(EventArgs e) { quente = true; Invalidate(); base.OnMouseEnter(e); }
  protected override void OnMouseLeave(EventArgs e) { quente = false; Invalidate(); base.OnMouseLeave(e); }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Color.FromArgb(28, 31, 38));
    var r = new RectangleF(.5f, .5f, Width - 1, Height - 1); float d = 16;
    using (var p = new GraphicsPath()) { p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure();
      if (Marcada || quente) using (var f = new SolidBrush(Marcada ? Color.FromArgb(44, 56, 84) : Color.FromArgb(38, 42, 51))) g.FillPath(f, p); }
    if (Marcada) using (var f = new SolidBrush(Color.FromArgb(90, 150, 255))) g.FillRectangle(f, 0, Height * .25f, 3, Height * .5f);
    var fl = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine; int x = 14;
    using (var f1 = new Font("Segoe UI Semibold", 10.5f)) TextRenderer.DrawText(g, Titulo, f1, new Rectangle(x, Height / 2 - 22, Width - x - 44, 24), Color.FromArgb(230, 232, 236), fl);
    TextRenderer.DrawText(g, Sub, Font, new Rectangle(x, Height / 2 + 2, Width - x - 10, 20), Color.FromArgb(145, 152, 164), fl);
    if (Conta >= 0) using (var f2 = new Font("Segoe UI Semibold", 9f)) TextRenderer.DrawText(g, Conta.ToString(), f2, new Rectangle(Width - 44, Height / 2 - 22, 34, 24), Color.FromArgb(145, 152, 164), TextFormatFlags.Right);
  }
}
