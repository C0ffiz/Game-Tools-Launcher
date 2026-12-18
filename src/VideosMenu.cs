// Videos do menu. O original fica no jogo o tempo todo, menos enquanto o VALORANT esta aberto:
// ao abrir, guarda o original e coloca o escolhido; ao fechar, devolve o original (assim as atualizacoes seguem normais).
// Nada e feito sem o aceite do usuario na janela.
using System; using System.Collections.Generic; using System.Drawing; using System.IO; using System.Linq; using System.Reflection; using System.Runtime.InteropServices; using System.Security.Cryptography; using System.Text.RegularExpressions; using System.Threading; using System.Windows.Forms;

static class VideosMenu
{
    public class Video { public string Arquivo, Chave, Titulo, Nota; }
    static string raiz, cfg, diario, dOrig, dEsc; public static string Filmes; public static Action<string> Log = delegate { };
    public static void Iniciar(string pasta) { raiz = Path.Combine(pasta, "videos"); cfg = Path.Combine(raiz, "config.txt"); diario = Path.Combine(raiz, "aplicados.txt"); dOrig = Path.Combine(raiz, "originais"); dEsc = Path.Combine(raiz, "escolhidos"); if (Filmes == null) Filmes = AcharFilmes(); Galeria.Iniciar(pasta); Galeria.Log = x => Log(x); }
    static string AcharFilmes()
    {
        try { var y = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Riot Games\Metadata\valorant.live\valorant.live.product_settings.yaml"); var m = Regex.Match(File.ReadAllText(y), "product_install_full_path: \"([^\"]+)\""); if (m.Success) { var p = Path.Combine(m.Groups[1].Value.Replace('/', '\\'), @"ShooterGame\Content\Movies"); if (Directory.Exists(p)) return p; } } catch { } return null;
    }
    // o nome muda a cada versao (13_11_Homescreen -> 13_12_Homescreen); a chave ignora o numero
    static string Chave(string f) { return Regex.Replace(Path.GetFileNameWithoutExtension(f), @"^[\d_]+", "").ToLowerInvariant(); }
    public static List<Video> Listar()
    {
        var o = new List<Video>(); if (Filmes == null) return o;
        foreach (var f in Directory.GetFiles(Filmes, "*.mp4", SearchOption.AllDirectories))
        {
            var c = Chave(f); string t = "Outro vídeo", n = "Tela não identificada";
            if (c.Contains("homescreen")) { t = "Menu principal (lobby)"; n = "Sem classificação, Disputa da Spike, Disparada e outros"; } else if (c.Contains("prelude")) { t = "Abertura da temporada"; n = "Vídeo de apresentação do ato"; } else if (c.Contains("npe")) { t = "Introdução do tutorial"; n = "Só para contas novas"; } else if (c.Contains("background")) { t = "Fundo especial (" + c.Split('_')[0] + ")"; n = "Tela ainda não confirmada"; }
            o.Add(new Video { Arquivo = f, Chave = c, Titulo = t, Nota = n });
        }
        return o.OrderBy(v => v.Chave.Contains("homescreen") ? 0 : v.Chave.Contains("prelude") ? 1 : v.Chave.Contains("npe") ? 3 : 2).ToList();
    }

    // ---- configuracao ----
    static Dictionary<string, string> Cfg() { var d = new Dictionary<string, string>(); if (File.Exists(cfg)) foreach (var l in File.ReadAllLines(cfg)) { int i = l.IndexOf('='); if (i > 0) d[l.Substring(0, i)] = l.Substring(i + 1); } return d; }
    static void Gravar(Dictionary<string, string> d) { Directory.CreateDirectory(raiz); File.WriteAllLines(cfg, d.Select(x => x.Key + "=" + x.Value).ToArray()); }
    static string Get(string k) { string v; return Cfg().TryGetValue(k, out v) ? v : ""; } static void Set(string k, string v) { var d = Cfg(); if (v == null) d.Remove(k); else d[k] = v; Gravar(d); }
    public static bool Aceito { get { return Get("aceito") == "1"; } } public static bool Ligado { get { return Aceito && Get("ligado") == "1"; } }
    static string Escolhido(string chave) { var f = Path.Combine(dEsc, chave + ".mp4"); return File.Exists(f) ? f : null; }
    static string Hash(string f) { using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(s)).Replace("-", ""); }
    static void Copiar(string de, string para) { for (int i = 0; ; i++) try { File.Copy(de, para, true); return; } catch (IOException) { if (i >= 25) throw; Thread.Sleep(200); } }

    // ---- aplicar / devolver ----
    static readonly object trava = new object();
    public static int Aplicar()
    {
        lock (trava)
        {
            int n = 0; if (!Ligado || Filmes == null) return 0; Directory.CreateDirectory(dOrig);
            foreach (var v in Listar())
            {
                var esc = Escolhido(v.Chave); if (esc == null) continue;
                try
                {
                    string ha = Hash(v.Arquivo), he = Hash(esc); if (ha == he) continue;                         // ja e o nosso
                    var bk = Path.Combine(dOrig, Path.GetFileName(v.Arquivo)); if (!File.Exists(bk) || Hash(bk) != ha) { Copiar(v.Arquivo, bk); if (Hash(bk) != ha) throw new IOException("a copia do original nao confere"); Log("video original guardado: " + Path.GetFileName(v.Arquivo)); }
                    var l = File.Exists(diario) ? File.ReadAllLines(diario).Where(x => !x.StartsWith(v.Arquivo + "|")).ToList() : new List<string>(); l.Add(v.Arquivo + "|" + ha + "|" + he); File.WriteAllLines(diario, l.ToArray());   // anota antes de trocar
                    Copiar(esc, v.Arquivo); n++;
                }
                catch (Exception e) { Log("video " + v.Chave + ": " + e.Message); }
            }
            if (n > 0) Log("videos do menu trocados: " + n); return n;
        }
    }
    public static int Devolver(string motivo)
    {
        lock (trava)
        {
            if (diario == null || !File.Exists(diario)) return 0; int n = 0; var resta = new List<string>();
            foreach (var l in File.ReadAllLines(diario))
            {
                var p = l.Split('|'); if (p.Length != 3 || !File.Exists(p[0])) continue;
                try
                {
                    var h = Hash(p[0]); if (h == p[1]) continue;                                                // ja esta o original
                    var bk = Path.Combine(dOrig, Path.GetFileName(p[0])); if (h != p[2]) { Log("video atualizado pelo jogo, mantido: " + Path.GetFileName(p[0])); continue; }   // nao e o nosso: nao sobrescreve
                    if (!File.Exists(bk) || Hash(bk) != p[1]) throw new IOException("original guardado nao confere"); Copiar(bk, p[0]); if (Hash(p[0]) != p[1]) throw new IOException("a devolucao nao confere"); n++;
                }
                catch (Exception e) { resta.Add(l); Log("devolver " + Path.GetFileName(p[0]) + ": " + e.Message); }
            }
            if (resta.Count > 0) File.WriteAllLines(diario, resta.ToArray()); else File.Delete(diario); if (n > 0) Log("videos originais devolvidos: " + n + " (" + motivo + ")"); return n;
        }
    }

    // ---- janela ----
    static object Prop(string f, string nome) { try { var t = Type.GetTypeFromProgID("Shell.Application"); var s = Activator.CreateInstance(t); var d = t.InvokeMember("NameSpace", BindingFlags.InvokeMethod, null, s, new object[] { Path.GetDirectoryName(f) }); var i = d.GetType().InvokeMember("ParseName", BindingFlags.InvokeMethod, null, d, new object[] { Path.GetFileName(f) }); return i.GetType().InvokeMember("ExtendedProperty", BindingFlags.InvokeMethod, null, i, new object[] { nome }); } catch { return null; } }
    static double Num(string f, string p) { var v = Prop(f, p); try { return v == null ? 0 : Convert.ToDouble(v); } catch { return 0; } }
    public static double Duracao(string f) { return Num(f, "System.Media.Duration") / 1e7; }
    public static string Formato(string f) { return string.Format("{0:0}x{1:0}, {2:0} fps, {3:0} s, {4:0.0} MB", Num(f, "System.Video.FrameWidth"), Num(f, "System.Video.FrameHeight"), Num(f, "System.Video.FrameRate") / 1000, Num(f, "System.Media.Duration") / 1e7, new FileInfo(f).Length / 1048576.0); }
    /// "" = serve; senao, o motivo
    public static string Validar(string f)
    {
        if (!f.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase)) return "Escolha um arquivo .mp4."; double w = Num(f, "System.Video.FrameWidth"), h = Num(f, "System.Video.FrameHeight"), s = Num(f, "System.Media.Duration") / 1e7, cc = Num(f, "System.Video.FourCC"), mb = new FileInfo(f).Length / 1048576.0;
        if (w == 0 || h == 0) return "Não consegui ler este vídeo. Ele pode estar corrompido ou usar um formato incompatível."; if (cc != 0x34363248 && cc != 0x31637661 && cc != 0x31435641) return "O vídeo precisa ser H.264, igual ao do jogo. Este usa outro formato.";
        if (w > 1920 || h > 1080) return "Use no máximo 1920x1080. Este tem " + w + "x" + h + "."; if (mb > 120) return "O vídeo tem " + mb.ToString("0") + " MB. Use até 120 MB para não pesar ao abrir."; if (s > 120) return "Use um vídeo de até 2 minutos. Este tem " + s.ToString("0") + " s."; return "";
    }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IImg { [PreserveSig] int GetImage(Size s, int f, out IntPtr b); }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string p, IntPtr b, ref Guid g, out IImg i); [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    static Image Mini(string f) { try { var g = typeof(IImg).GUID; IImg i; IntPtr b; if (SHCreateItemFromParsingName(f, IntPtr.Zero, ref g, out i) != 0 || i.GetImage(new Size(208, 117), 0, out b) != 0) return null; var im = Image.FromHbitmap(b); DeleteObject(b); return im; } catch { return null; } }
    static bool Aceitar(Form dono)
    {
        if (Aceito) return true;
        using (var f = new Form { Text = "Antes de trocar os vídeos", ClientSize = new Size(540, 300), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, Font = new Font("Segoe UI", 10f), BackColor = Color.White })
        {
            var t = new Label { Bounds = new Rectangle(22, 18, 496, 216), Text = "Esta função altera arquivos do Valorant. Ela não mexe no Vanguard, mas há risco para a sua conta:\n\n•  Os termos da Riot (seções 3.2 e 7.1) proíbem modificar o jogo e usar mods, e preveem suspensão da conta.\n\n•  Não encontrei autorização da Riot para trocar o vídeo do menu. Os relatos de jogadores sobre banimento são contraditórios.\n\n•  O Riot Client confere os arquivos ao abrir. Por isso a troca acontece depois dessa conferência, e o original volta quando o jogo fecha." };
            var ok = new Button { Text = "Entendo o risco, ativar", DialogResult = DialogResult.Yes, Bounds = new Rectangle(228, 250, 180, 34) }; var no = new Button { Text = "Cancelar", DialogResult = DialogResult.No, Bounds = new Rectangle(418, 250, 100, 34) }; f.Controls.AddRange(new Control[] { t, ok, no }); f.CancelButton = f.AcceptButton = no; f.ActiveControl = no;
            if (f.ShowDialog(dono) != DialogResult.Yes) return false; Set("aceito", "1"); Set("ligado", "1"); Log("troca de videos ativada pelo usuario"); return true;
        }
    }
    public static void Abrir()
    {
        var f = new Form { Text = "Vídeos do menu do Valorant", ClientSize = new Size(800, 640), MinimumSize = new Size(760, 420), StartPosition = FormStartPosition.CenterScreen, Font = new Font("Segoe UI", 10f), BackColor = Color.White, ForeColor = Color.Black };
        var topo = new Panel { Dock = DockStyle.Top, Height = 74 }; var lig = new CheckBox { Text = "Usar meus vídeos quando o jogo abrir", Bounds = new Rectangle(20, 12, 400, 26), Checked = Ligado }; var est = new Label { Bounds = new Rectangle(20, 42, 770, 24), ForeColor = Color.DimGray }; topo.Controls.Add(lig); topo.Controls.Add(est);
        var lista = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(14, 4, 0, 10) }; f.Controls.Add(lista); f.Controls.Add(topo); Action enc = null; bool carregando = false;
        lig.CheckedChanged += delegate { if (carregando) return; if (lig.Checked && !Aceitar(f)) { carregando = true; lig.Checked = false; carregando = false; return; } if (Aceito) Set("ligado", lig.Checked ? "1" : "0"); enc(); };
        enc = () =>
        {
            carregando = true; lig.Checked = Ligado; carregando = false; lista.SuspendLayout(); foreach (Control c in lista.Controls.Cast<Control>().ToList()) c.Dispose(); lista.Controls.Clear(); var vs = Listar(); bool jogo = System.Diagnostics.Process.GetProcessesByName("VALORANT-Win64-Shipping").Length > 0;
            est.Text = Filmes == null ? "Não encontrei a pasta do Valorant." : jogo ? "O jogo está aberto: mudanças valem na próxima vez que ele abrir." : Ligado ? "Entram quando o jogo abre pelo atalho; os originais voltam ao fechar. O fundo do Competitivo não pode ser trocado." : "Desligado: o jogo usa os vídeos originais.";
            foreach (var v0 in vs)
            {
                var v = v0; var esc = Escolhido(v.Chave); var bk = Path.Combine(dOrig, Path.GetFileName(v.Arquivo)); var orig = File.Exists(diario) && File.Exists(bk) ? bk : v.Arquivo; var p = new Panel { Size = new Size(750, 178), Margin = new Padding(6, 6, 6, 8), BackColor = Color.FromArgb(246, 246, 247) };
                p.Controls.Add(new Label { Text = v.Titulo, Font = new Font("Segoe UI Semibold", 11f), Bounds = new Rectangle(12, 8, 420, 24) }); p.Controls.Add(new Label { Text = v.Nota + "  ·  " + Path.GetFileName(v.Arquivo), ForeColor = Color.DimGray, Font = new Font("Segoe UI", 9f), Bounds = new Rectangle(12, 31, 720, 20) });
                Action<string, int, string> quadro = (arq, x, rot) => { var pb = new PictureBox { Bounds = new Rectangle(x, 54, 168, 95), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black, Image = arq == null ? null : Mini(arq), Cursor = arq == null ? Cursors.Default : Cursors.Hand }; if (arq != null) pb.Click += delegate { System.Diagnostics.Process.Start(arq); }; p.Controls.Add(pb); p.Controls.Add(new Label { Text = rot, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(70, 70, 70), Bounds = new Rectangle(x, 152, 206, 18) }); };
                quadro(orig, 12, "Original: " + Formato(orig).Split(new[] { ", " }, StringSplitOptions.None)[2] + ", " + (new FileInfo(orig).Length / 1048576.0).ToString("0") + " MB"); p.Controls.Add(new Label { Text = "→", Font = new Font("Segoe UI", 16f), Bounds = new Rectangle(188, 84, 34, 34) }); quadro(esc, 226, esc == null ? "Sem substituto" : "Seu: " + Formato(esc).Split(new[] { ", " }, StringSplitOptions.None)[2] + ", " + (new FileInfo(esc).Length / 1048576.0).ToString("0") + " MB");
                var b0 = new Button { Text = "Abrir a galeria...", Bounds = new Rectangle(456, 54, 270, 34) }; var b1 = new Button { Text = "Imagem ou vídeo do computador...", Bounds = new Rectangle(456, 92, 270, 34) }; var b2 = new Button { Text = "Restaurar o original", Bounds = new Rectangle(456, 130, 270, 34), Enabled = esc != null }; p.Controls.Add(b0); p.Controls.Add(b1); p.Controls.Add(b2);
                Action<string> por = novo => { if (novo == null) return; Directory.CreateDirectory(dEsc); File.Copy(novo, Path.Combine(dEsc, v.Chave + ".mp4"), true); Log("video escolhido para " + v.Chave + ": " + Path.GetFileName(novo)); enc(); };
                b0.Click += delegate { if (Aceitar(f)) por(Galeria.Escolher(f, v.Titulo)); };
                b1.Click += delegate { if (!Aceitar(f)) return; using (var d = new OpenFileDialog { Title = "Imagem ou vídeo para: " + v.Titulo, Filter = Galeria.Filtro }) if (d.ShowDialog(f) == DialogResult.OK) por(Galeria.Importar(f, d.FileName)); };
                b2.Click += delegate { if (!jogo) Devolver("pedido na janela"); var x = Escolhido(v.Chave); if (x != null) File.Delete(x); Log("video original restaurado: " + v.Chave); enc(); }; lista.Controls.Add(p);
            }
            lista.ResumeLayout();
        };
        f.Shown += delegate { enc(); }; Application.Run(f);
    }
}
