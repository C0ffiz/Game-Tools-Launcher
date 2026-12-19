// Galeria de videos para o menu: biblioteca\<Categoria>\<nome>.mp4 (+ .jpg de capa) e "Minhas", com o que o usuario adicionar.
// Imagens viram video; videos de outros formatos ou tamanhos sao ajustados para o que o jogo aceita.
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Text.RegularExpressions; using System.Threading; using System.Windows.Forms;

static class Galeria
{
    const string Minhas = "Minhas"; static string bib; public static Action<string> Log = delegate { };
    static readonly Color azul = Color.FromArgb(0, 103, 192), claro = Color.FromArgb(246, 246, 247);
    public static void Iniciar(string pasta) { bib = Path.Combine(pasta, "biblioteca"); }
    // Videos que vem na galeria por padrao (feitos por codigo para o projeto; ficam em assets/galeria no GitHub).
    // Baixados uma vez, em segundo plano; um video padrao que voce apagar nao volta (padrao.txt guarda os ja trazidos).
    static readonly string[] padrao = { "Anime/Céu de verão", "Armas/Projeto técnico", "Arte 3D/Grade neon", "Cores/Preto e cinza - luzes", "Cores/Preto e cinza - ondas", "Cultura chinesa/Lanternas", "Cultura japonesa/Torii e pétalas" };
    const string Origem = "https://raw.githubusercontent.com/C0ffiz/Game-Tools-Launcher/main/assets/galeria/";
    public static void BaixarPadrao()
    {
        if (bib == null) return; var marca = Path.Combine(bib, "padrao.txt"); var feitos = new HashSet<string>(); try { if (File.Exists(marca)) foreach (var l in File.ReadAllLines(marca)) feitos.Add(l.Trim()); } catch { }
        try { System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; } catch { }
        foreach (var v in padrao)
        {
            if (feitos.Contains(v)) continue; var destino = Path.Combine(bib, v.Replace('/', '\\'));
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destino));
                foreach (var ext in new[] { ".mp4", ".jpg" }) { var f = destino + ext; if (File.Exists(f)) continue; var tmp = f + ".baixando";
                    using (var w = new System.Net.WebClient()) w.DownloadFile(Origem + string.Join("/", v.Split('/').Select(Uri.EscapeDataString).ToArray()) + ext, tmp); File.Move(tmp, f); }
                feitos.Add(v); File.AppendAllText(marca, v + "\r\n"); Log("galeria: video padrao " + v);
            }
            catch (Exception e) { Log("galeria: nao baixou " + v + " (" + e.Message + ")"); try { foreach (var t in Directory.GetFiles(Path.GetDirectoryName(destino), "*.baixando")) File.Delete(t); } catch { } return; }
        }
    }
    public static List<string> Arquivos(string cat) { if (!Directory.Exists(bib)) return new List<string>(); return Directory.GetDirectories(bib).Where(d => cat == null || Path.GetFileName(d) == cat).OrderBy(d => Path.GetFileName(d) == Minhas ? "" : Path.GetFileName(d), StringComparer.CurrentCultureIgnoreCase).SelectMany(d => Directory.GetFiles(d, "*.mp4").OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase)).ToList(); }
    static string Credito(string f)
    {
        try { var c = Path.Combine(bib, "creditos.txt"); if (!File.Exists(c)) return ""; var k = Path.GetFileName(Path.GetDirectoryName(f)) + "/" + Path.GetFileNameWithoutExtension(f) + "|"; var l = File.ReadAllLines(c).FirstOrDefault(x => x.StartsWith(k)); if (l == null) return ""; var p = l.Split('|'); return p.Length < 3 ? "" : "Filmagem: " + p[1] + " (" + p[2] + ")"; } catch { return ""; }
    }
    /// capa 384x216 guardada ao lado do video
    public static Image Capa(string f)
    {
        var j = Path.ChangeExtension(f, ".jpg"); try { if (!File.Exists(j)) Capturar(f, j); using (var s = new MemoryStream(File.ReadAllBytes(j))) using (var i = Image.FromStream(s)) return new Bitmap(i); } catch { return null; }
    }
    public static void Capturar(string f, string j)
    {
        double pos = 0; try { pos = Math.Min(4, VideosMenu.Duracao(f) * .4); } catch { } using (var l = new Leitor(f)) { var px = new int[1]; if (pos > .5) l.Ir(pos); if (!l.Ler(ref px)) return; using (var b = Reduzir(px, l.W, l.H, 384, 216)) { var e = ImageCodecInfo.GetImageEncoders().First(x => x.MimeType == "image/jpeg"); using (var q = new EncoderParameters(1)) { q.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 88L); b.Save(j, e, q); } } }
    }
    /// miniatura em movimento (256x144, 15 fps), para o processador quase nao trabalhar ao passar o mouse
    static string ArqPrevia(string f) { return Path.Combine(Path.GetDirectoryName(f), "previas", Path.GetFileName(f)); }
    static readonly object travaPrevia = new object();
    public static void Previa(string f) { lock (travaPrevia) Previa2(f); }
    static void Previa2(string f)
    {
        var o = ArqPrevia(f); if (File.Exists(o) && File.GetLastWriteTimeUtc(o) >= File.GetLastWriteTimeUtc(f)) return; Directory.CreateDirectory(Path.GetDirectoryName(o)); var tmp = o + ".tmp.mp4"; int n = 0;
        using (var l = new Leitor(f)) using (var g = new Gravador(tmp, 256, 144, 15, 420)) { var px = new int[1]; double prox = 0; while (n < 900 && l.Ler(ref px)) { double s = l.Tempo / 1e7; if (s + .004 < prox) continue; using (var b = Reduzir(px, l.W, l.H, 256, 144)) g.Quadro(Conversor.Pixels(b)); n++; prox = n / 15.0; } }
        if (File.Exists(o)) File.Delete(o); File.Move(tmp, o);
    }
    static Bitmap Reduzir(int[] px, int w, int h, int lw, int lh)
    {
        var o = new Bitmap(lw, lh, PixelFormat.Format32bppRgb); var p = GCHandle.Alloc(px, GCHandleType.Pinned);
        try { using (var b = new Bitmap(w, h, w * 4, PixelFormat.Format32bppRgb, p.AddrOfPinnedObject())) using (var g = Graphics.FromImage(o)) { g.InterpolationMode = lw > 300 ? InterpolationMode.HighQualityBilinear : InterpolationMode.Bilinear; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(b, new Rectangle(0, 0, lw, lh), 0, 0, w, h, GraphicsUnit.Pixel); } } finally { p.Free(); } return o;
    }

    // ---- trazer imagem ou video do computador ----
    public const string Filtro = "Imagens e vídeos|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff;*.mp4;*.m4v;*.mov;*.wmv;*.avi;*.mkv;*.webm;*.mpg;*.mpeg|Todos os arquivos|*.*";
    static Form Caixa(string t, int w, int h) { return new Form { Text = t, ClientSize = new Size(w, h), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, StartPosition = FormStartPosition.CenterParent, Font = new Font("Segoe UI", 10f), BackColor = Color.White }; }
    /// pergunta as opcoes, converte em segundo plano e devolve o video pronto em biblioteca\Minhas (null = cancelado)
    public static string Importar(Form dono, string f)
    {
        var dir = Path.Combine(bib, Minhas); Directory.CreateDirectory(dir); string baseN = Regex.Replace(Path.GetFileNameWithoutExtension(f), @"[^\w \-]", " ").Trim(); if (baseN == "") baseN = "Meu vídeo"; if (baseN.Length > 60) baseN = baseN.Substring(0, 60).Trim(); string alvo = Path.Combine(dir, baseN + ".mp4"); for (int i = 2; File.Exists(alvo); i++) alvo = Path.Combine(dir, baseN + " " + i + ".mp4"); string tmp = Path.Combine(dir, "convertendo.tmp.mp4"); Func<string> fazer;
        if (Conversor.EhImagem(f))
        {
            Bitmap img; try { using (var s = new MemoryStream(File.ReadAllBytes(f))) using (var i = Image.FromStream(s)) { Conversor.Girar(i); img = Conversor.Encaixar(i); } } catch { MessageBox.Show(dono, "Não consegui abrir esta imagem. Ela pode estar corrompida.", "Galeria"); return null; }
            using (img) using (var d = Caixa("Transformar imagem em vídeo", 500, 420))
            {
                var pb = new PictureBox { Bounds = new Rectangle(20, 18, 460, 259), SizeMode = PictureBoxSizeMode.Zoom, Image = img }; var r1 = new RadioButton { Text = "Parada (o arquivo fica menor)", Bounds = new Rectangle(20, 290, 460, 26) }; var r2 = new RadioButton { Text = "Com movimento suave de aproximação", Bounds = new Rectangle(20, 318, 460, 26), Checked = true }; var ok = new Button { Text = "Criar vídeo", DialogResult = DialogResult.OK, Bounds = new Rectangle(254, 370, 118, 34) }; var no = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(382, 370, 98, 34) };
                d.Controls.AddRange(new Control[] { pb, r1, r2, ok, no }); d.AcceptButton = ok; d.CancelButton = no; if (d.ShowDialog(dono) != DialogResult.OK) return null; bool mov = r2.Checked; fazer = () => { Conversor.DeImagem(f, tmp, mov); return ""; }; if (!Esperar(dono, "Criando o vídeo da imagem...", fazer)) return null;
            }
        }
        else
        {
            double dur; try { using (var l = new Leitor(f)) { } dur = VideosMenu.Duracao(f); } catch { MessageBox.Show(dono, "O Windows não consegue ler este formato de vídeo. Tente um arquivo MP4.", "Galeria"); return null; }
            bool serve = VideosMenu.Validar(f) == ""; using (var d = Caixa("Adicionar vídeo", 470, 232))
            {
                var r1 = new RadioButton { Text = serve ? "Usar o vídeo inteiro, como está" : "Usar inteiro (indisponível: precisa ser ajustado)", Bounds = new Rectangle(20, 18, 430, 26), Enabled = serve, Checked = serve }; var r2 = new RadioButton { Text = "Cortar um trecho e repetir sem emenda visível", Bounds = new Rectangle(20, 48, 430, 26), Checked = !serve };
                decimal tot = (decimal)Math.Max(5, dur > 0 ? dur : 600); var n1 = new NumericUpDown { Bounds = new Rectangle(160, 84, 80, 28), Maximum = Math.Max(0, Math.Floor(tot) - 4), DecimalPlaces = 1 }; var n2 = new NumericUpDown { Bounds = new Rectangle(160, 118, 80, 28), Minimum = 3, Maximum = 60, Value = Math.Max(3, Math.Min(15, Math.Floor(tot) - 1)) };
                var ok = new Button { Text = "Adicionar", DialogResult = DialogResult.OK, Bounds = new Rectangle(232, 182, 110, 34) }; var no = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(352, 182, 98, 34) }; Action at = () => { n1.Enabled = n2.Enabled = r2.Checked; }; r2.CheckedChanged += delegate { at(); }; at();
                d.Controls.AddRange(new Control[] { r1, r2, new Label { Text = "Começar em (s)", Bounds = new Rectangle(38, 87, 118, 24) }, n1, new Label { Text = "Duração (s)", Bounds = new Rectangle(38, 121, 118, 24) }, n2, ok, no }); d.AcceptButton = ok; d.CancelButton = no; if (d.ShowDialog(dono) != DialogResult.OK) return null;
                bool inteiro = r1.Checked; double ini = (double)n1.Value, du = (double)n2.Value; if (dur > 0) du = Math.Min(du, dur - ini - 1.1); if (!inteiro && du < 2) { MessageBox.Show(dono, "O trecho ficou curto demais. Comece mais cedo no vídeo.", "Galeria"); return null; }
                fazer = () => { if (inteiro) { File.Copy(f, tmp, true); return ""; } return Conversor.DeVideo(f, tmp, ini, du, 9000); }; if (!Esperar(dono, inteiro ? "Copiando o vídeo..." : "Ajustando o vídeo...", fazer)) return null;
            }
        }
        var e = VideosMenu.Validar(tmp); if (e != "") { File.Delete(tmp); MessageBox.Show(dono, e, "Galeria"); return null; } File.Move(tmp, alvo); var th = new Thread(() => { try { Previa(alvo); } catch (Exception x) { Log("previa: " + x.Message); } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; th.SetApartmentState(ApartmentState.MTA); th.Start(); Log("adicionado a galeria: " + Path.GetFileName(alvo)); return alvo;
    }
    static bool Esperar(Form dono, string texto, Func<string> fazer)
    {
        string erro = null; using (var d = Caixa("Galeria", 400, 92))
        {
            d.ControlBox = false; d.Controls.Add(new Label { Text = texto, Bounds = new Rectangle(20, 16, 360, 24) }); d.Controls.Add(new ProgressBar { Style = ProgressBarStyle.Marquee, Bounds = new Rectangle(20, 48, 360, 20) });
            d.Shown += delegate { var t = new Thread(() => { try { Thread.CurrentThread.Priority = ThreadPriority.BelowNormal; erro = fazer(); } catch (Exception e) { erro = e.Message; Log("conversao: " + e); } d.BeginInvoke((Action)d.Close); }) { IsBackground = true }; t.SetApartmentState(ApartmentState.MTA); t.Start(); }; d.ShowDialog(dono);
        }
        if (erro == "") return true; MessageBox.Show(dono, "Não consegui converter: " + (erro == "curto" ? "o vídeo é curto demais." : erro), "Galeria"); return false;
    }

    // ---- janela ----
    class Duplo : FlowLayoutPanel { public Duplo() { DoubleBuffered = true; } }
    public static string Escolher(Form dono, string para)
    {
        string res = null, sel = null; int versao = 0, toque = 0; Panel marcado = null;
        using (var f = new Form { Text = "Galeria: " + para, ClientSize = new Size(1080, 690), MinimumSize = new Size(760, 480), StartPosition = FormStartPosition.CenterParent, Font = new Font("Segoe UI", 10f), BackColor = Color.White, MinimizeBox = false, ShowInTaskbar = false })
        {
            var cats = new ListBox { Dock = DockStyle.Left, Width = 196, BorderStyle = BorderStyle.None, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 32, BackColor = claro, IntegralHeight = false };
            cats.DrawItem += (s, e) => { if (e.Index < 0) return; bool on = (e.State & DrawItemState.Selected) != 0; using (var b = new SolidBrush(on ? azul : claro)) e.Graphics.FillRectangle(b, e.Bounds); TextRenderer.DrawText(e.Graphics, cats.Items[e.Index].ToString(), cats.Font, new Rectangle(e.Bounds.X + 14, e.Bounds.Y, e.Bounds.Width - 18, e.Bounds.Height), on ? Color.White : Color.Black, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis); };
            var grade = new Duplo { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(10, 8, 0, 10) }; var pe = new Panel { Dock = DockStyle.Bottom, Height = 62, BackColor = Color.White };
            var nome = new Label { Bounds = new Rectangle(14, 8, 400, 24), Font = new Font("Segoe UI Semibold", 10.5f), AutoEllipsis = true, Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right }; var cred = new Label { Bounds = new Rectangle(14, 32, 400, 22), ForeColor = Color.DimGray, Font = new Font("Segoe UI", 9f), AutoEllipsis = true, Anchor = nome.Anchor };
            Func<string, int, int, Button> bt = (t, x, w) => new Button { Text = t, Bounds = new Rectangle(x, 14, w, 34), Anchor = AnchorStyles.Right | AnchorStyles.Top }; pe.Width = 1080; var bAdd = bt("Adicionar imagem ou vídeo...", 424, 218); var bDel = bt("Excluir", 652, 84); var bVer = bt("Assistir", 746, 92); var bUsar = bt("Usar este vídeo", 848, 138); var bNao = bt("Fechar", 996, 74); bNao.DialogResult = DialogResult.Cancel; bUsar.Enabled = bVer.Enabled = false; bDel.Visible = false;
            pe.Controls.AddRange(new Control[] { nome, cred, bAdd, bDel, bVer, bUsar, bNao }); f.Controls.Add(grade); f.Controls.Add(cats); f.Controls.Add(pe); f.AcceptButton = bUsar; f.CancelButton = bNao;
            Action<string, Panel> marcar = (a, p) => { if (marcado != null && !marcado.IsDisposed) marcado.BackColor = Color.White; marcado = p; sel = a; if (p != null) p.BackColor = azul; nome.Text = a == null ? "Escolha um vídeo. Passe o mouse para ver em movimento." : Path.GetFileNameWithoutExtension(a); cred.Text = a == null ? "" : Credito(a); bUsar.Enabled = bVer.Enabled = a != null; bDel.Visible = a != null && Path.GetFileName(Path.GetDirectoryName(a)) == Minhas; };
            Action usar = () => { if (sel == null) return; res = sel; f.DialogResult = DialogResult.OK; };
            Action<PictureBox, string> tocar = (pb, a) =>
            {
                int eu = Interlocked.Increment(ref toque); var t = new Thread(() =>
                {
                    Thread.Sleep(180); if (eu != toque) return;
                    try { var pv = ArqPrevia(a); bool leve = File.Exists(pv); using (var l = new Leitor(leve ? pv : a)) { var px = new int[1]; long ant = -1; var rel = System.Diagnostics.Stopwatch.StartNew(); int n = 0; while (eu == toque) { if (!l.Ler(ref px)) { l.Ir(0); ant = -1; n = 0; if (!l.Ler(ref px)) break; } if (!leve && n++ % 2 == 1) continue; long agora = l.Tempo / 10000; if (ant >= 0) { var esp = agora - ant - rel.ElapsedMilliseconds; if (esp > 0) Thread.Sleep((int)Math.Min(esp, 200)); } ant = agora; rel.Restart(); var q = Reduzir(px, l.W, l.H, 256, 144); if (eu != toque) { q.Dispose(); break; } pb.BeginInvoke((Action)(() => { if (pb.IsDisposed || eu != toque) { q.Dispose(); return; } var v = pb.Image; pb.Image = q; if (v != null && v != pb.Tag) v.Dispose(); })); } } } catch { }
                }) { IsBackground = true }; t.SetApartmentState(ApartmentState.MTA); t.Start();
            };
            Action<PictureBox> parar = pb => { Interlocked.Increment(ref toque); var v = pb.Image; pb.Image = pb.Tag as Image; if (v != null && v != pb.Tag) v.Dispose(); };
            Action<string> encher = cat =>
            {
                int ve = ++versao; Interlocked.Increment(ref toque); marcar(null, null); grade.SuspendLayout(); foreach (Control c in grade.Controls.Cast<Control>().ToList()) { foreach (var x in c.Controls.OfType<PictureBox>()) { var im = x.Image; var tg = x.Tag as Image; x.Image = null; if (im != null) im.Dispose(); if (tg != null && tg != im) tg.Dispose(); } c.Dispose(); } grade.Controls.Clear(); var l = Arquivos(cat); var pbs = new List<PictureBox>(); var ps = new List<Control>();
                foreach (var a0 in l)
                {
                    var a = a0; var p = new Panel { Size = new Size(262, 176), Margin = new Padding(5, 4, 5, 6), BackColor = Color.White }; var pb = new PictureBox { Bounds = new Rectangle(3, 3, 256, 144), BackColor = Color.FromArgb(28, 28, 30), SizeMode = PictureBoxSizeMode.StretchImage, Cursor = Cursors.Hand }; var lb = new Label { Text = Path.GetFileNameWithoutExtension(a), Bounds = new Rectangle(3, 147, 256, 26), BackColor = Color.White, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 9f), AutoEllipsis = true, UseMnemonic = false };
                    pb.MouseEnter += delegate { tocar(pb, a); }; 
#if !TESTE
                    pb.MouseLeave += delegate { parar(pb); };
#endif
                     pb.Click += delegate { marcar(a, p); }; lb.Click += delegate { marcar(a, p); }; pb.DoubleClick += delegate { marcar(a, p); usar(); }; p.Controls.Add(pb); p.Controls.Add(lb); ps.Add(p); pbs.Add(pb);
                }
                if (l.Count == 0) ps.Add(new Label { Text = cat == Minhas ? "Suas imagens e vídeos adicionados aparecem aqui." : "Nada nesta categoria.", AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(8, 10, 0, 0) }); grade.Controls.AddRange(ps.ToArray()); grade.ResumeLayout(); grade.AutoScrollPosition = Point.Empty;
                var th = new Thread(() => { for (int i = 0; i < l.Count && ve == versao; i++) { var im = Capa(l[i]); var pb = pbs[i]; if (im == null) continue; try { f.BeginInvoke((Action)(() => { if (pb.IsDisposed || ve != versao) { im.Dispose(); return; } pb.Tag = im; if (pb.Image == null) pb.Image = im; })); } catch { im.Dispose(); return; } } if (cat == Minhas) foreach (var x in l) { if (ve != versao) return; try { if (!File.Exists(ArqPrevia(x))) Previa(x); } catch { } } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; th.SetApartmentState(ApartmentState.MTA); th.Start();
            };
            Action<string> listar = foco => { cats.Items.Clear(); cats.Items.Add("Todos"); cats.Items.Add(Minhas); if (Directory.Exists(bib)) foreach (var d in Directory.GetDirectories(bib).Select(Path.GetFileName).Where(x => x != Minhas && Arquivos(x).Count > 0).OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase)) cats.Items.Add(d); int k = cats.Items.IndexOf(foco); cats.SelectedIndex = k < 0 ? 0 : k; };
            cats.SelectedIndexChanged += delegate { if (cats.SelectedIndex >= 0) encher(cats.SelectedIndex == 0 ? null : cats.SelectedItem.ToString()); };
            bUsar.Click += delegate { usar(); }; bVer.Click += delegate { if (sel != null) System.Diagnostics.Process.Start(sel); };
            bAdd.Click += delegate { using (var d = new OpenFileDialog { Title = "Imagem ou vídeo para a galeria", Filter = Filtro }) { if (d.ShowDialog(f) != DialogResult.OK) return; var n = Importar(f, d.FileName); if (n == null) return; listar(Minhas); int i = Arquivos(Minhas).IndexOf(n); if (i >= 0 && i < grade.Controls.Count) marcar(n, (Panel)grade.Controls[i]); } };
            bDel.Click += delegate { if (sel == null || MessageBox.Show(f, "Mandar \"" + Path.GetFileNameWithoutExtension(sel) + "\" para a Lixeira?", "Galeria", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return; Interlocked.Increment(ref toque); Thread.Sleep(150); try { foreach (var x in new[] { sel, Path.ChangeExtension(sel, ".jpg"), ArqPrevia(sel) }) if (File.Exists(x)) Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(x, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin); } catch (Exception e) { MessageBox.Show(f, "Não consegui excluir: " + e.Message, "Galeria"); } encher(Minhas); };
            f.Load += delegate { listar("Todos"); }; f.FormClosing += delegate { versao++; Interlocked.Increment(ref toque); }; f.ShowDialog(dono); return res;
        }
    }
}
