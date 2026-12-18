// A janela do Game Tools Launcher: as contas em cima (a em uso fica verde), os jogos embaixo como no Deceive (Riot e Steam),
// o botao Abrir e, no canto, o botao de idioma (文).
// Fluxo: escolher a conta, escolher o jogo (ou so o Riot Client) e Abrir. Enter abre, Esc esconde. Fechar so esconde.
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Text; using System.IO; using System.Linq; using System.Windows.Forms;

// Um botao desenhado: cartao arredondado com titulo e linhas pequenas acima/abaixo.
class Bloco : Control {
  public string Sobre, Titulo, Sub; public Image Capa; public Color Cor, Letra, LetraSub = Color.FromArgb(150, 156, 168), Borda = Color.Empty; public bool Marcado, Tracejado; public Font FonteTitulo, FontePequena;
  bool quente;
  public Bloco() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true); BackColor = Color.Transparent; Cursor = Cursors.Hand; }
  protected override void OnMouseEnter(EventArgs e) { quente = true; Invalidate(); base.OnMouseEnter(e); }
  protected override void OnMouseLeave(EventArgs e) { quente = false; Invalidate(); base.OnMouseLeave(e); }
  protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
  static GraphicsPath Arredondado(RectangleF r, float raio) { var p = new GraphicsPath(); float d = raio * 2; p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
    float k = Height / 60f, b = Marcado ? 3 * Math.Max(1, k * .8f) : 0; var r = new RectangleF(1.5f, 1.5f, Width - 3, Height - 3);
    Color f = !Enabled ? Color.FromArgb(60, 63, 70) : quente ? ControlPaint.Light(Cor, Cor.GetBrightness() > .7f ? -.05f : .12f) : Cor;
    using (var p = Arredondado(r, 8)) {
      if (!Tracejado) using (var br = new SolidBrush(f)) g.FillPath(br, p);
      if (Capa != null) { // capa da Steam: preenche o cartao cortando as sobras, sem texto por cima
        var est = g.Save(); g.SetClip(p); g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        float z = Math.Max(r.Width / Capa.Width, r.Height / Capa.Height), w = Capa.Width * z, h = Capa.Height * z; g.DrawImage(Capa, r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h);
        if (!Enabled || quente) using (var v = new SolidBrush(Color.FromArgb(!Enabled ? 150 : 35, !Enabled ? Color.Black : Color.White))) g.FillPath(v, p);
        g.Restore(est); }
      if (Tracejado) using (var pen = new Pen(quente ? Color.FromArgb(200, 205, 215) : Color.FromArgb(110, 116, 128), 1.6f) { DashStyle = DashStyle.Dash }) g.DrawPath(pen, p);
      if (Marcado || Borda != Color.Empty) using (var pen = new Pen(Marcado ? Color.FromArgb(90, 150, 255) : Borda, Marcado ? b : 1.2f)) using (var p2 = Arredondado(new RectangleF(r.X + b / 2, r.Y + b / 2, r.Width - b, r.Height - b), 7)) g.DrawPath(pen, p2);
    }
    if (Capa != null) return;
    var fl = TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
    Size st = TextRenderer.MeasureText(g, Titulo ?? "", FonteTitulo, Size.Empty, fl), sp = TextRenderer.MeasureText(g, "Xg", FontePequena, Size.Empty, fl);
    int alto = st.Height + (Sobre != null ? sp.Height : 0) + (Sub != null ? sp.Height : 0), y = (Height - alto) / 2;
    Color lt = Enabled ? Letra : Color.FromArgb(140, 140, 140);
    if (Sobre != null) { TextRenderer.DrawText(g, Sobre, FontePequena, new Rectangle(4, y, Width - 8, sp.Height), lt, fl); y += sp.Height - 2; }
    TextRenderer.DrawText(g, Titulo ?? "", FonteTitulo, new Rectangle(4, y, Width - 8, st.Height), lt, fl); y += st.Height - 2;
    if (Sub != null) TextRenderer.DrawText(g, Sub, FontePequena, new Rectangle(4, y, Width - 8, sp.Height), LetraSub, fl);
  }
}

// Botao de idioma: o 文 desenhado em tracos (no estilo do Google Tradutor), num cartao escuro como os das contas.
class BotaoIdioma : Control {
  bool quente, apertado;
  public BotaoIdioma() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true); BackColor = Color.Transparent; Cursor = Cursors.Hand; }
  protected override void OnMouseEnter(EventArgs e) { quente = true; Invalidate(); base.OnMouseEnter(e); }
  protected override void OnMouseLeave(EventArgs e) { quente = apertado = false; Invalidate(); base.OnMouseLeave(e); }
  protected override void OnMouseDown(MouseEventArgs e) { apertado = true; Invalidate(); base.OnMouseDown(e); }
  protected override void OnMouseUp(MouseEventArgs e) { apertado = false; Invalidate(); base.OnMouseUp(e); }
  static GraphicsPath Arredondado(RectangleF r, float raio) { var p = new GraphicsPath(); float d = raio * 2; p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; float n = Math.Min(Width, Height);
    using (var p = Arredondado(new RectangleF(.5f, .5f, Width - 1, Height - 1), n * .28f)) { // o mesmo cartao escuro das contas
      using (var f = new SolidBrush(apertado ? Color.FromArgb(34, 37, 45) : quente ? Color.FromArgb(54, 59, 70) : Color.FromArgb(42, 46, 55))) g.FillPath(f, p);
      using (var b = new Pen(Color.FromArgb(quente ? 80 : 58, 65, 76))) g.DrawPath(b, p); }
    float s = n * .52f, cx = Width / 2f, cy = Height / 2f; Func<float, float, PointF> P = (x, y) => new PointF(cx + (x - .5f) * s, cy + (y - .5f) * s); // o meio do 文 no meio do botao
    using (var pen = new Pen(quente ? Color.White : Color.FromArgb(200, 208, 216), Math.Max(1.6f, s * .13f))) {
      g.DrawLine(pen, P(.5f, 0f), P(.5f, .17f)); g.DrawLine(pen, P(.03f, .22f), P(.97f, .22f));                          // traco de cima e barra
      using (var a = new GraphicsPath()) { a.AddLine(P(.20f, .42f), P(.32f, .42f)); a.AddBezier(P(.32f, .42f), P(.40f, .54f), P(.62f, .82f), P(.90f, 1f)); g.DrawPath(pen, a); } // perna da esquerda
      using (var c = new GraphicsPath()) { c.AddBezier(P(.74f, .28f), P(.66f, .44f), P(.40f, .74f), P(.10f, 1f)); g.DrawPath(pen, c); }                                   // perna da direita
    }
  }
}

class Janela : Form {
  static readonly Color Fundo = Color.FromArgb(22, 24, 29), Cartao = Color.FromArgb(42, 46, 55), Claro = Color.FromArgb(232, 234, 238), Apagado = Color.FromArgb(140, 146, 158),
    Verde = Color.FromArgb(28, 120, 72), Azul = Color.FromArgb(60, 120, 240), Vermelho = Color.FromArgb(240, 110, 100);
  readonly float k; readonly int pad, gap, largura;
  readonly Label rotContas, rotJogos, rotSteam, estado; readonly BotaoIdioma idioma; readonly CheckBox offline; readonly Bloco abrir; readonly ToolTip dica = new ToolTip();
  readonly List<Bloco> contas = new List<Bloco>(), jogos = new List<Bloco>();
  readonly Font fPequena, fConta, fRot; readonly ContextMenuStrip menuConta = new ContextMenuStrip(), menuIdioma = new ContextMenuStrip(); readonly ToolStripMenuItem itEsquecer;
  readonly string arqEscolha = Path.Combine(Pastas.Dados, "escolha.txt");
  string selConta, selJogo = "lol"; bool ocupado;
  int E(float v) { return (int)Math.Round(v * k); }

  public Janela() {
    using (var g = Graphics.FromHwnd(IntPtr.Zero)) k = g.DpiX / 96f;
    pad = E(16); gap = E(8); largura = E(636);
    Text = Inicio.Nome; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; BackColor = Fundo; ForeColor = Claro;
    Font = new Font("Segoe UI", 9.5f); KeyPreview = true; AutoScaleMode = AutoScaleMode.None; DoubleBuffered = true;
    fPequena = new Font("Segoe UI Semibold", 8.5f); fConta = new Font("Segoe UI Semibold", 11f); fRot = new Font("Segoe UI Semibold", 8.5f);
    rotContas = new Label { Font = fRot, ForeColor = Apagado, AutoSize = true, Location = new Point(pad, E(14)) };
    rotJogos = new Label { Font = fRot, ForeColor = Apagado, AutoSize = true };
    rotSteam = new Label { Text = "STEAM", Font = fRot, ForeColor = Apagado, AutoSize = true };
    estado = new Label { AutoSize = false, ForeColor = Apagado, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    offline = new CheckBox { ForeColor = Claro, AutoSize = true, Cursor = Cursors.Hand, FlatStyle = FlatStyle.Standard, BackColor = Fundo };
    abrir = new Bloco { Cor = Azul, Letra = Color.White, FonteTitulo = new Font("Segoe UI Semibold", 12.5f), FontePequena = fPequena };
    abrir.Click += (s, e) => Abrir();
    // idioma: um 文 branco e pequeno no canto; abre a lista dos dois idiomas
    idioma = new BotaoIdioma { Size = new Size(E(28), E(28)) };
    var itPt = new ToolStripMenuItem("Português", null, (s, e) => L.Mudar(false)); var itEn = new ToolStripMenuItem("English", null, (s, e) => L.Mudar(true));
    menuIdioma.Items.AddRange(new ToolStripItem[] { itPt, itEn }); menuIdioma.Opening += (s, e) => { itPt.Checked = !L.En; itEn.Checked = L.En; };
    idioma.Click += (s, e) => menuIdioma.Show(idioma, new Point(idioma.Width, idioma.Height), ToolStripDropDownDirection.BelowLeft);
    L.Mudou += () => { Textos(); Estado(""); Recarregar(); };
    Controls.AddRange(new Control[] { rotContas, rotJogos, rotSteam, estado, offline, abrir, idioma });
    foreach (var j in Jogos.Todos) {
      var jj = j; var b = new Bloco { Tag = j.Id, Sobre = j.Sobre, Titulo = j.Titulo, Cor = j.Fundo, Letra = j.Letra, LetraSub = j.Letra, FonteTitulo = new Font("Segoe UI Black", j.Tamanho), FontePequena = fPequena };
      b.Click += (s, e) => { selJogo = jj.Id; Marcar(); }; b.DoubleClick += (s, e) => { selJogo = jj.Id; Marcar(); Abrir(); };
      jogos.Add(b); Controls.Add(b);
    }
    itEsquecer = new ToolStripMenuItem("", null, (s, e) => Esquecer(menuConta.Tag as string)); menuConta.Items.Add(itEsquecer);
    try { foreach (var l in File.ReadAllLines(arqEscolha)) { var p = l.Split('='); if (p.Length != 2) continue; if (p[0] == "jogo" && Jogos.Achar(p[1]) != null) selJogo = p[1]; if (p[0] == "offline") offline.Checked = p[1] == "1"; } } catch { offline.Checked = true; }
    Motor.Offline = offline.Checked; offline.CheckedChanged += (s, e) => { Motor.Offline = offline.Checked; Lembrar(); };
    if (!jogos.Any(b => (string)b.Tag == selJogo) && jogos.Count > 0) selJogo = (string)jogos[0].Tag;
    Textos(); Recarregar();
  }
  void Textos() {
    rotContas.Text = L.T("CONTA", "ACCOUNT"); rotJogos.Text = L.T("JOGO", "GAME"); itEsquecer.Text = L.T("Esquecer esta conta", "Forget this account");
    offline.Text = "Offline";
    dica.SetToolTip(offline, L.T("Você aparece offline no chat da Riot (seus amigos não veem você nem o jogo).", "You appear offline in Riot chat (friends don't see you or your game)."));
    dica.SetToolTip(idioma, L.T("Idioma / Language", "Language / Idioma"));
    foreach (var b in jogos) { var j = Jogos.Achar((string)b.Tag); b.Sub = j.Legenda; dica.SetToolTip(b, j.Nome + (j.DaRiot || j.SteamCliente ? "" : " (Steam)")); b.Invalidate(); }
  }

  [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int atributo, ref int valor, int tamanho);
  protected override void OnHandleCreated(EventArgs e) {
    base.OnHandleCreated(e);
    try { int um = 1; if (DwmSetWindowAttribute(Handle, 20, ref um, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref um, 4); } catch { } // barra de titulo escura, como a janela
    var capas = jogos.Select(b => new { b, f = Jogos.Achar((string)b.Tag).Capa }).Where(x => x.f != null).ToList(); if (capas.Count == 0) return;
    System.Threading.ThreadPool.QueueUserWorkItem(_ => { foreach (var x in capas) try { var img = Image.FromStream(new MemoryStream(File.ReadAllBytes(x.f))); var b = x.b; BeginInvoke(new Action(() => { b.Capa = img; b.Invalidate(); })); } catch { } });
  }

  // ---------- contas ----------
  public void Recarregar() {
    SuspendLayout();
    foreach (var b in contas) { Controls.Remove(b); b.Dispose(); } contas.Clear();
    var lista = Contas.Todas; string uso = Contas.EmUso;
    if (selConta == null || lista.All(c => c.Id != selConta)) selConta = uso != null && lista.Any(c => c.Id == uso) ? uso : lista.Select(c => c.Id).FirstOrDefault();
    foreach (var c in lista) {
      var cc = c; bool emUso = c.Id == uso;
      var b = new Bloco { Tag = c.Id, Titulo = c.Nome, Sub = emUso ? L.T("em uso", "in use") : (c.RiotId != "" ? c.RiotId : " "), Cor = emUso ? Verde : Cartao, Letra = Claro, LetraSub = emUso ? Color.FromArgb(190, 240, 210) : Apagado, FonteTitulo = fConta, FontePequena = fPequena };
      b.Click += (s, e) => { selConta = cc.Id; Marcar(); }; b.DoubleClick += (s, e) => { selConta = cc.Id; Marcar(); Abrir(); };
      b.MouseUp += (s, e) => { if (e.Button == MouseButtons.Right) { menuConta.Tag = cc.Id; menuConta.Show(b, e.Location); } };
      dica.SetToolTip(b, c.Nome + (c.RiotId != "" ? "  (" + c.RiotId + ")" : "") + (c.Uso > DateTime.MinValue ? "\n" + L.T("Usada em ", "Used on ") + c.Uso.ToString("dd/MM HH:mm") : "") + "\n" + L.T("Botão direito: esquecer", "Right-click: forget"));
      contas.Add(b);
    }
    var nova = new Bloco { Titulo = L.T("+ Nova conta", "+ New account"), Sub = L.T("entrar e guardar", "sign in and save"), Tracejado = true, Letra = Claro, FonteTitulo = fConta, FontePequena = fPequena, Cor = Fundo };
    nova.Click += (s, e) => { if (!ocupado) Inicio.NovaConta(); };
    dica.SetToolTip(nova, L.T("Guarda a conta em uso e abre o Riot Client sem conta.\nEntre com \"Manter conectado\" marcado: a conta aparece aqui sozinha.", "Saves the account in use and opens the Riot Client signed out.\nSign in with \"Stay signed in\" checked: the account shows up here by itself."));
    contas.Add(nova); Controls.AddRange(contas.ToArray());
    Dispor(); Marcar(); ResumeLayout();
    if (lista.Count == 0 && string.IsNullOrEmpty(estado.Text)) Estado(L.T("Nenhuma conta guardada ainda: clique em + Nova conta, ou entre no Riot Client com \"Manter conectado\".", "No saved accounts yet: click + New account, or sign in to the Riot Client with \"Stay signed in\"."));
  }
  void Esquecer(string id) {
    var c = Contas.Achar(id); if (c == null) return;
    if (MessageBox.Show(this, L.T("Esquecer a conta " + c.Nome + "?\n\nA cópia da sessão dela é apagada daqui. Para usar de novo, entre nela com \"Manter conectado\".", "Forget the account " + c.Nome + "?\n\nIts saved session is deleted from here. To use it again, sign in to it with \"Stay signed in\"."), Inicio.Nome, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
    Contas.Esquecer(id); Registro.Nota("conta esquecida: {0}", c.Nome); if (selConta == id) selConta = null; Recarregar();
  }

  // ---------- posicoes ----------
  void Dispor() {
    idioma.Location = new Point(pad + largura - idioma.Width, E(5));
    int y = rotContas.Bottom + E(6), col = 4, w = (largura - gap * (col - 1)) / col, h = E(54);
    for (int i = 0; i < contas.Count; i++) contas[i].Bounds = new Rectangle(pad + (i % col) * (w + gap), y + (i / col) * (h + gap), w, h);
    y += ((contas.Count + col - 1) / col) * (h + gap) + E(8);
    rotJogos.Location = new Point(pad, y); y = rotJogos.Bottom + E(6);
    col = 3; w = (largura - gap * (col - 1)) / col; h = E(84);
    var daRiot = jogos.Where(x => Jogos.Achar((string)x.Tag).DaRiot).ToList(); var steam = jogos.Except(daRiot).ToList();
    for (int i = 0; i < daRiot.Count; i++) daRiot[i].Bounds = new Rectangle(pad + (i % col) * (w + gap), y + (i / col) * (h + gap), w, h);
    y += ((daRiot.Count + col - 1) / col) * (h + gap) + E(8);
    rotSteam.Visible = steam.Count > 0;
    if (steam.Count > 0) { rotSteam.Location = new Point(pad, y); y = rotSteam.Bottom + E(6);
      for (int i = 0; i < steam.Count; i++) steam[i].Bounds = new Rectangle(pad + (i % col) * (w + gap), y + (i / col) * (h + gap), w, h);
      y += ((steam.Count + col - 1) / col) * (h + gap) + E(8); }
    int ha = E(42); abrir.Bounds = new Rectangle(pad + largura - E(150), y, E(150), ha);
    offline.Location = new Point(pad, y + (ha - offline.Height) / 2);
    estado.Bounds = new Rectangle(offline.Right + E(12), y, abrir.Left - offline.Right - E(24), ha);
    ClientSize = new Size(largura + pad * 2, y + ha + pad);
  }
  void Marcar() {
    var j = Jogos.Achar(selJogo); var c = Contas.Achar(selConta); bool riot = j == null || j.DaRiot;
    foreach (var b in contas) { b.Marcado = riot && (string)b.Tag == selConta && b.Tag != null; b.Enabled = !ocupado && riot; b.Invalidate(); }
    foreach (var b in jogos) { b.Marcado = (string)b.Tag == selJogo; b.Invalidate(); }
    abrir.Titulo = j != null && (j.Produto == null && j.DaRiot || j.SteamCliente) ? L.T("Abrir o client", "Open client") : L.T("Abrir", "Open"); abrir.Enabled = !ocupado && j != null; abrir.Invalidate();
    if (ocupado || j == null) return;
    if (j.SteamCliente) dica.SetToolTip(abrir, L.T("Abre a Steam", "Opens Steam"));
    else if (!j.DaRiot) dica.SetToolTip(abrir, L.T("Abre " + j.Nome + " pela Steam", "Opens " + j.Nome + " through Steam"));
    else dica.SetToolTip(abrir, (c != null && c.Id != Contas.EmUso ? L.T("Troca para " + c.Nome + " e abre ", "Switches to " + c.Nome + " and opens ") : L.T("Abre ", "Opens ")) + j.Nome + (offline.Checked ? " offline" : ""));
  }

  // ---------- acoes ----------
  void Abrir() { if (ocupado || selJogo == null) return; Lembrar(); Estado(""); Inicio.AbrirJogo(selConta, selJogo); }
  void Lembrar() { try { File.WriteAllLines(arqEscolha, new[] { "jogo=" + selJogo, "offline=" + (offline.Checked ? "1" : "0") }); } catch { } }
  public void Ocupado(bool sim) { ocupado = sim; Cursor = sim ? Cursors.AppStarting : Cursors.Default; foreach (var b in jogos) b.Enabled = !sim; offline.Enabled = !sim; Marcar(); }
  public void Estado(string t, bool erro = false) { estado.Text = t ?? ""; estado.ForeColor = erro ? Vermelho : Apagado; dica.SetToolTip(estado, t ?? ""); }

  public void Mostrar() {
    if (!ocupado) { selConta = null; Recarregar(); }
    if (!Visible) Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
    Activate(); BringToFront();
  }
  public void Esconder() { Hide(); Inicio.Escondeu(); }
  public void Alternar() { if (Visible && WindowState != FormWindowState.Minimized && Form.ActiveForm == this) Esconder(); else Mostrar(); }
  protected override bool ProcessCmdKey(ref Message m, Keys tecla) {
    if (tecla == Keys.Enter) { Abrir(); return true; }
    if (tecla == Keys.Escape) { Esconder(); return true; }
    return base.ProcessCmdKey(ref m, tecla);
  }
  // fechar so esconde (o X, Alt+F4 ou um pedido de fora); so fecha de verdade quando o Windows desliga
  protected override void OnFormClosing(FormClosingEventArgs e) { if (e.CloseReason != CloseReason.WindowsShutDown) { e.Cancel = true; Esconder(); } base.OnFormClosing(e); }
}
