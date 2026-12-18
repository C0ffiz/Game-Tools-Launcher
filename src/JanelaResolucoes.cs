// Lista, cria, testa e troca resolucoes. Guarda as aprovadas em resolucoes.txt (largura x altura; conferida quando voce
// confirmou que ve a tela). A nativa e a frequencia vem do monitor principal; criar resolucoes novas so com placa NVIDIA.
using System; using System.Collections.Generic; using System.Drawing; using System.Globalization; using System.IO; using System.Linq; using System.Threading; using System.Windows.Forms;

class Res { public int W, H; public bool Conferida, Criada;
    public double Alarga { get { return (double)Resolucao.NativaW * H / ((double)Resolucao.NativaH * W); } }
    public bool Nativa { get { return W == Resolucao.NativaW && H == Resolucao.NativaH; } }
    public string Nome { get { return W + "x" + H; } }
    public string Proporcao { get { double r = (double)W / H; foreach (var p in new[] { new KeyValuePair<string, double>("16:9", 16 / 9.0), new KeyValuePair<string, double>("16:10", 1.6), new KeyValuePair<string, double>("21:9", 64 / 27.0), new KeyValuePair<string, double>("3:2", 1.5), new KeyValuePair<string, double>("4:3", 4 / 3.0), new KeyValuePair<string, double>("5:4", 1.25), new KeyValuePair<string, double>("10:9", 10 / 9.0), new KeyValuePair<string, double>("1:1", 1) }) if (Math.Abs(r - p.Value) < .012) return p.Key; return r.ToString("0.00", CultureInfo.CurrentCulture) + ":1"; } } }

static class Resolucoes
{
    static string arq; public static string Pasta { set { arq = Path.Combine(value, "resolucoes.txt"); } }
    static string Titulo { get { return L.T("Resoluções", "Resolutions"); } }
    public static List<Res> Ler()
    {
        var o = new List<Res>(); try { if (File.Exists(arq)) foreach (var l in File.ReadAllLines(arq)) { var p = l.Split(';'); var d = p[0].Split('x'); int w, h; if (d.Length == 2 && int.TryParse(d[0], out w) && int.TryParse(d[1], out h) && w <= Resolucao.NativaW && h <= Resolucao.NativaH) o.Add(new Res { W = w, H = h, Conferida = p.Contains("conferida"), Criada = p.Contains("criada") }); } } catch { }
        if (!o.Any(x => x.Nativa)) o.Insert(0, new Res { W = Resolucao.NativaW, H = Resolucao.NativaH, Conferida = true }); return o.OrderByDescending(x => x.Nativa).ThenBy(x => Math.Round(x.Alarga, 2)).ThenByDescending(x => x.W * x.H).ToList();
    }
    public static void Gravar(List<Res> l) { File.WriteAllLines(arq, l.Select(x => x.Nome + (x.Conferida ? ";conferida" : "") + (x.Criada ? ";criada" : "")).ToArray()); }
    // Resolucoes que o Windows ja oferece na frequencia nativa (menores que a nativa), para incluir sem criar nada.
    public static List<Res> Disponiveis() { int hz = Resolucao.Hz; var ja = new HashSet<string>(Ler().Select(x => x.Nome)); return Resolucao.Modos().Where(m => m.hz == hz && m.w <= Resolucao.NativaW && m.h <= Resolucao.NativaH && m.w >= 800 && m.h >= 600).Select(m => new Res { W = (int)m.w, H = (int)m.h }).Where(r => !r.Nativa && !ja.Contains(r.Nome)).GroupBy(r => r.Nome).Select(g => g.First()).OrderByDescending(r => r.W * r.H).ToList(); }
    static bool Certo(int w, int h) { var s = Resolucao.LerSinal(); return s != null && s.FonteW == w && s.FonteH == h && Math.Abs(s.Hz - Resolucao.Hz) < 1; }
    /// Troca e confere. Na primeira vez pede confirmacao; sem resposta em 12 s, volta sozinho. Devolve "" se deu certo.
    public static string Trocar(Res r)
    {
        if (r.Nativa) { Resolucao.Nativa(); return ""; }
        // com o jogo aberto, trocar por fora faz o VALORANT mostrar so um pedaco da imagem (a mira sai do centro)
        if (System.Diagnostics.Process.GetProcessesByName("VALORANT-Win64-Shipping").Length > 0) return L.T("Com o VALORANT aberto, troque pelo menu do jogo: Configurações > Vídeo > Geral > Resolução. A " + r.Nome + " já aparece lá.", "With VALORANT open, change it in the game menu: Settings > Video > General > Resolution. " + r.Nome + " is already listed there.");
        int hz = Resolucao.Hz; if (!Resolucao.Existe(r.W, r.H, hz)) return L.T(r.Nome + " não está disponível a " + hz + " Hz.", r.Nome + " isn't available at " + hz + " Hz.");
        int e = Resolucao.Aplicar(r.W, r.H, hz); for (int i = 0; i < 12 && !Certo(r.W, r.H); i++) Thread.Sleep(200);
        if (e != 0 || !Certo(r.W, r.H)) { Resolucao.Nativa(); return L.T(r.Nome + " não funcionou a " + hz + " Hz. Voltei para a nativa.", r.Nome + " didn't work at " + hz + " Hz. Back to native."); }
        if (!r.Conferida) { if (!Confirmar(r.Nome)) { Resolucao.Nativa(); return L.T(r.Nome + " não foi confirmada. Voltei para a nativa.", r.Nome + " wasn't confirmed. Back to native."); } r.Conferida = true; var l = Ler(); foreach (var x in l) if (x.Nome == r.Nome) x.Conferida = true; Gravar(l); }
        return "";
    }
    static bool Confirmar(string nome)
    {
        using (var f = new Form { Text = Titulo + " · " + nome, ClientSize = new Size(440, 150), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen, TopMost = true, Font = new Font("Segoe UI", 10f), BackColor = Color.White, ForeColor = Color.Black })
        {
            int s = 12; string nat = Resolucao.NativaW + "x" + Resolucao.NativaH; var t = new Label { Bounds = new Rectangle(20, 18, 400, 66) }; Action tx = () => t.Text = L.T("A tela está cheia, sem bordas pretas?\n\nSem resposta, volto para " + nat + " em " + s + " s.", "Is the screen full, with no black bars?\n\nWith no answer, I'll go back to " + nat + " in " + s + " s."); tx();
            var sim = new Button { Text = L.T("Sim, manter", "Yes, keep"), DialogResult = DialogResult.Yes, Bounds = new Rectangle(210, 102, 110, 32) }; var nao = new Button { Text = L.T("Não", "No"), DialogResult = DialogResult.No, Bounds = new Rectangle(330, 102, 90, 32) }; f.Controls.AddRange(new Control[] { t, sim, nao }); f.CancelButton = nao; f.ActiveControl = nao;
            var r = new System.Windows.Forms.Timer { Interval = 1000 }; r.Tick += delegate { s--; tx(); if (s <= 0) { f.DialogResult = DialogResult.No; } }; r.Start(); var d = f.ShowDialog(); r.Stop(); return d == DialogResult.Yes;
        }
    }
    /// Inclui uma resolucao: se o Windows ja a oferece, so testa; senao, cria na placa (NVIDIA), confere o sinal e salva; se algo nao bater, desfaz. Devolve "" se deu certo.
    public static string Criar(int w, int h)
    {
        int NW = Resolucao.NativaW, NH = Resolucao.NativaH, hz = Resolucao.Hz;
        bool existe = Resolucao.Existe(w, h, hz);
        if (w < 800 || w > NW || h < 600 || h > NH || (!existe && (w % 8 != 0 || h % 2 != 0))) return L.T("Use largura de 800 a " + NW + " (múltipla de 8) e altura de 600 a " + NH + " (par).", "Use a width from 800 to " + NW + " (multiple of 8) and a height from 600 to " + NH + " (even).");
        var l = Ler(); if (l.Any(x => x.W == w && x.H == h)) return L.T(w + "x" + h + " já está na lista.", w + "x" + h + " is already listed."); bool criada = false;
        if (!existe)
        {
            if (!Resolucao.PodeCriar) return L.T("Criar resoluções novas só funciona com placa de vídeo NVIDIA. Escolha uma das que o Windows já oferece.", "Creating new resolutions only works with an NVIDIA graphics card. Pick one Windows already offers.");
            if (System.Diagnostics.Process.GetProcessesByName("VALORANT-Win64-Shipping").Length > 0) return L.T("Feche o VALORANT para criar uma resolução nova. Ele só enxerga as novas ao abrir.", "Close VALORANT to create a new resolution. It only sees new ones when it opens.");
            Resolucao.Nativa(); Thread.Sleep(600); var n = Resolucao.TimingAtual(); if (n.HV != NW || n.VV != NH) return L.T("A tela precisa estar em " + NW + "x" + NH + " para criar uma resolução.", "The screen must be at " + NW + "x" + NH + " to create a resolution.");
            int r = Resolucao.Testar(w, h, n); Thread.Sleep(1500); bool ok = r == 0 && Certo(w, h); int g = ok ? Resolucao.Salvar() : -1; Resolucao.Reverter(); Thread.Sleep(900); Resolucao.Nativa(); Thread.Sleep(700);
            if (!ok || g != 0 || !Resolucao.Existe(w, h, hz)) { Apagar(w, h); return L.T("O driver não aceitou " + w + "x" + h + " a " + hz + " Hz.", "The driver didn't accept " + w + "x" + h + " at " + hz + " Hz."); } criada = true;
        }
        l.Add(new Res { W = w, H = h, Criada = criada }); Gravar(l); string e = Trocar(Ler().First(x => x.W == w && x.H == h)); if (e != "") { Remover(new Res { W = w, H = h, Criada = criada }); return e; }
        return "";
    }
    static void Apagar(int w, int h) { try { foreach (var c in Resolucao.Personalizadas().Where(c => c.w == w && c.h == h)) Resolucao.Apagar(c); } catch { } }
    public static void Remover(Res r) { if (r.Criada) Apagar(r.W, r.H); Gravar(Ler().Where(x => x.Nome != r.Nome).ToList()); }
    public static string AtualNome() { var a = Resolucao.Atual(); return a.w + "x" + a.h; }

    /// FPS e tempo de GPU medidos em partidas do VALORANT, por resolucao
    static Dictionary<string, string[]> Medidas(string pasta)
    {
        var o = new Dictionary<string, string[]>(); try { var f = Path.Combine(pasta, @"dados\rounds.csv"); if (!File.Exists(f)) return o; var l = File.ReadAllLines(f); var c = l[0].Split(';').ToList(); int ir = c.IndexOf("resolucao"), iF = c.IndexOf("fps"), iG = c.IndexOf("gpu_ms"), iS = c.IndexOf("segundo_plano"); if (ir < 0) return o;
        foreach (var g in l.Skip(1).Select(x => x.Split(';')).Where(x => x.Length > ir && x[ir] != "" && x[iS] == "0").GroupBy(x => x[ir])) { Func<int, double> md = i => { var v = g.Select(x => double.Parse(x[i], CultureInfo.InvariantCulture)).OrderBy(x => x).ToList(); return v[v.Count / 2]; }; o[g.Key] = new[] { md(iF).ToString("0") + " (" + g.Count() + " rounds)", md(iG).ToString("0.0", CultureInfo.CurrentCulture) + " ms" }; } } catch { }
        return o;
    }
    public static void Abrir(string pasta)
    {
        int hz = Resolucao.Hz; string nat = Resolucao.NativaW + "x" + Resolucao.NativaH; double px = (double)Resolucao.NativaW * Resolucao.NativaH;
        var f = new Form { Text = L.T("Resoluções a ", "Resolutions at ") + hz + " Hz", ClientSize = new Size(780, 520), MinimumSize = new Size(720, 420), StartPosition = FormStartPosition.CenterScreen, Font = new Font("Segoe UI", 10f), BackColor = Color.White, ForeColor = Color.Black, Padding = new Padding(16) };
        var lv = new ListView { View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, Dock = DockStyle.Fill };
        foreach (var c in new[] { L.T("Resolução", "Resolution") + ":150", L.T("Proporção", "Aspect") + ":85", L.T("Mira e HUD", "Crosshair and HUD") + ":125", "Pixels:80", L.T("FPS em partida", "In-game FPS") + ":145", L.T("Tempo da GPU", "GPU time") + ":105" }) { var p = c.Split(':'); lv.Columns.Add(p[0], int.Parse(p[1])); }
        var topo = new Label { Dock = DockStyle.Top, Height = 46 }; var barra = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(0, 10, 0, 0) }; Func<string, int, Button> bt = (t, w) => { var b = new Button { Text = t, Width = w, Height = 32 }; barra.Controls.Add(b); return b; };
        var usar = bt(L.T("Usar agora", "Use now"), 110); var nativa = bt(L.T("Voltar para ", "Back to ") + nat, 190); var nova = bt(L.T("Incluir outra...", "Add another..."), 130); var rem = bt(L.T("Remover", "Remove"), 100); f.Controls.Add(lv); f.Controls.Add(topo); f.Controls.Add(barra);
        Action enc = () => { var m = Medidas(pasta); string at = AtualNome(); topo.Text = L.T("Em uso agora: " + at + ". O monitor continua em " + nat + " a " + hz + " Hz em todas (a placa estica a imagem).\nNo VALORANT, só a mira e o HUD alargam; os bonecos ficam do mesmo tamanho.", "In use now: " + at + ". The monitor stays at " + nat + " " + hz + " Hz in all of them (the GPU stretches the image).\nIn VALORANT, only the crosshair and HUD get wider; characters keep the same size."); lv.Items.Clear(); foreach (var r in Ler()) { string[] d; bool tem = m.TryGetValue(r.Nome, out d); var it = new ListViewItem(new[] { r.Nome + (r.Nativa ? L.T(" (nativa)", " (native)") : ""), r.Proporcao, r.Alarga < 1.005 ? "normal" : r.Alarga.ToString("0.00", CultureInfo.CurrentCulture) + "x", (100.0 * r.W * r.H / px).ToString("0") + "%", tem ? d[0] : L.T("ainda não medido", "not measured yet"), tem ? d[1] : "" }) { Tag = r }; if (r.Nome == at) it.Font = new Font(lv.Font, FontStyle.Bold); lv.Items.Add(it); } };
        Func<Res> sel = () => lv.SelectedItems.Count == 0 ? null : (Res)lv.SelectedItems[0].Tag; Action<string> av = t => { if (t != "") MessageBox.Show(f, t, Titulo); enc(); };
        Action trocar = () => { var r = sel(); if (r != null) av(Trocar(r)); }; usar.Click += delegate { trocar(); }; lv.DoubleClick += delegate { trocar(); }; nativa.Click += delegate { Resolucao.Nativa(); Thread.Sleep(500); enc(); };
        rem.Click += delegate { var r = sel(); if (r == null || r.Nativa) return; if (MessageBox.Show(f, L.T("Remover " + r.Nome + " da lista?", "Remove " + r.Nome + " from the list?") + (r.Criada ? L.T("\nEla também será apagada do driver da NVIDIA.", "\nIt will also be deleted from the NVIDIA driver.") : L.T("\nEla já existia no Windows e continua disponível lá.", "\nIt already existed in Windows and stays available there.")), Titulo, MessageBoxButtons.YesNo) != DialogResult.Yes) return; if (AtualNome() == r.Nome) { Resolucao.Nativa(); Thread.Sleep(500); } Remover(r); enc(); };
        nova.Click += delegate { int w, h; if (Pedir(f, out w, out h)) { f.Enabled = false; string e; try { e = Criar(w, h); } catch (Exception x) { Resolucao.Nativa(); e = L.T("Não foi possível incluir: ", "Couldn't add it: ") + x.Message; } f.Enabled = true; av(e); } };
        f.Shown += delegate { enc(); }; Application.Run(f);
    }
    // Pede a resolucao: uma das que o Windows ja oferece ou, com placa NVIDIA, uma nova.
    static bool Pedir(Form dono, out int w, out int h)
    {
        w = h = 0; bool cria = Resolucao.PodeCriar; int NW = Resolucao.NativaW, NH = Resolucao.NativaH; var prontas = Disponiveis();
        using (var f = new Form { Text = L.T("Incluir resolução", "Add resolution"), ClientSize = new Size(400, 214), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, Font = new Font("Segoe UI", 10f), BackColor = Color.White })
        {
            var lista = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Bounds = new Rectangle(150, 16, 230, 26) }; lista.Items.Add(cria ? L.T("Nova (digitar abaixo)", "New (type below)") : L.T("Escolha...", "Choose...")); foreach (var r in prontas) lista.Items.Add(r.Nome + "   " + r.Proporcao); lista.SelectedIndex = 0;
            int pw = Math.Max(800, Math.Min(NW, NW * 3 / 4 / 8 * 8)); var nw = new NumericUpDown { Minimum = 800, Maximum = Math.Max(800, NW), Increment = 8, Value = pw, Bounds = new Rectangle(150, 54, 90, 26), Enabled = cria }; var nh = new NumericUpDown { Minimum = 600, Maximum = Math.Max(600, NH), Increment = 2, Value = Math.Max(600, NH), Bounds = new Rectangle(150, 88, 90, 26), Enabled = cria };
            var info = new Label { Bounds = new Rectangle(20, 120, 370, 40), Font = new Font("Segoe UI", 9f) };
            EventHandler at = delegate { if (lista.SelectedIndex > 0) { var r = prontas[lista.SelectedIndex - 1]; nw.Enabled = nh.Enabled = false; nw.Value = Math.Max(nw.Minimum, Math.Min(nw.Maximum, r.W)); nh.Value = Math.Max(nh.Minimum, Math.Min(nh.Maximum, r.H)); } else nw.Enabled = nh.Enabled = cria;
                info.Text = !cria && lista.SelectedIndex == 0 ? L.T("Criar resoluções novas só com placa NVIDIA; escolha uma da lista.", "Creating new resolutions needs an NVIDIA card; pick one from the list.") : L.T("Imagem ", "Image ") + new Res { W = (int)nw.Value, H = (int)nh.Value }.Alarga.ToString("0.00", CultureInfo.CurrentCulture) + L.T("x mais larga (no VALORANT, só mira e HUD)", "x wider (in VALORANT, only crosshair and HUD)"); };
            nw.ValueChanged += at; nh.ValueChanged += at; lista.SelectedIndexChanged += at; at(null, null);
            var ok = new Button { Text = L.T("Testar e salvar", "Test and save"), DialogResult = DialogResult.OK, Bounds = new Rectangle(150, 168, 140, 32) }; var no = new Button { Text = L.T("Cancelar", "Cancel"), DialogResult = DialogResult.Cancel, Bounds = new Rectangle(298, 168, 86, 32) };
            f.Controls.AddRange(new Control[] { new Label { Text = L.T("Do Windows", "From Windows"), Bounds = new Rectangle(20, 19, 125, 24) }, lista, new Label { Text = L.T("Largura", "Width"), Bounds = new Rectangle(20, 56, 125, 24) }, nw, new Label { Text = L.T("Altura", "Height"), Bounds = new Rectangle(20, 90, 125, 24) }, nh, info, ok, no }); f.AcceptButton = ok; f.CancelButton = no;
            if (f.ShowDialog(dono) != DialogResult.OK || (!cria && lista.SelectedIndex == 0)) return false; w = (int)nw.Value; h = (int)nh.Value; return true;
        }
    }
}
