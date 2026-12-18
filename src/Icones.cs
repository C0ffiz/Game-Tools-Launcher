// Icones do Game Tools Launcher: o do programa (controle verde, embutido no .exe) e os da bandeja com um jogo aberto
// (circulo na cor do estado com a letra do jogo: V = VALORANT, L = League of Legends, T = TFT; outros, a inicial).
// Todas as janelas usam o icone do programa (barra de tarefas igual a bandeja).
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.IO; using System.Reflection; using System.Runtime.InteropServices; using System.Windows.Forms;

static class Icones {
  public static readonly Color Verde = Color.FromArgb(30, 150, 80), Amarelo = Color.FromArgb(214, 150, 20), Azul = Color.FromArgb(60, 110, 190), Cinza = Color.Gray, Vermelho = Color.FromArgb(200, 40, 55);
  static Icon app, bandeja;
  static readonly Dictionary<string, Icon> jogos = new Dictionary<string, Icon>();

  // O icone completo (16 a 256 px), para as janelas e a barra de tarefas.
  public static Icon App { get { if (app == null) app = Carregar(); return app; } }
  // O mesmo icone no tamanho da bandeja.
  public static Icon Bandeja { get { if (bandeja == null) try { bandeja = new Icon(App, SystemInformation.SmallIconSize); } catch { bandeja = App; } return bandeja; } }
  static Icon Carregar() {
    try { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("gtl.ico")) if (s != null) return new Icon(s); } catch { }
    try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { return SystemIcons.Application; }
  }
  // Toda janela nova nasce com o icone do programa (o WinForms usaria o dele).
  public static void Padrao() { try { var f = typeof(Form).GetField("defaultIcon", BindingFlags.NonPublic | BindingFlags.Static); if (f != null) f.SetValue(null, App); } catch { } }

  // Icone da bandeja com um jogo aberto. Guardado: cada combinacao de jogo e cor e desenhada uma vez so.
  public static Icon Jogo(string jogo, Color cor) {
    string g = Glifo(jogo), k = g + "|" + cor.ToArgb(); Icon i;
    lock (jogos) { if (!jogos.TryGetValue(k, out i)) { i = Desenhar(g, cor); jogos[k] = i; } }
    return i;
  }
  static string Glifo(string jogo) {
    var j = (jogo ?? "").Trim().ToLowerInvariant();
    if (j == "" ) return "?"; if (j.StartsWith("valorant")) return "V"; if (j == "lol" || j.StartsWith("league")) return "L"; if (j == "tft" || j.StartsWith("tftclient") || j.StartsWith("teamfight")) return "T";
    foreach (var c in jogo) if (char.IsLetterOrDigit(c)) return char.ToUpperInvariant(c).ToString(); return "?";
  }
  static Icon Desenhar(string g, Color cor) {
    using (var b = new Bitmap(32, 32)) using (var gr = Graphics.FromImage(b)) using (var f = new SolidBrush(cor)) using (var c = new Pen(Color.White, 4.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) {
      gr.SmoothingMode = SmoothingMode.AntiAlias; gr.FillEllipse(f, 0, 0, 31, 31);
      if (g == "V") gr.DrawLines(c, new[] { new PointF(9, 10), new PointF(15.5f, 22), new PointF(22, 10) });
      else if (g == "L") gr.DrawLines(c, new[] { new PointF(11.5f, 8.5f), new PointF(11.5f, 22.5f), new PointF(21.5f, 22.5f) });
      else if (g == "T") { gr.DrawLine(c, 9.5f, 9.5f, 21.5f, 9.5f); gr.DrawLine(c, 15.5f, 9.5f, 15.5f, 23f); }
      else using (var fo = new Font("Segoe UI Black", 15f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) { gr.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; gr.DrawString(g, fo, Brushes.White, new RectangleF(0, 1, 32, 32), fmt); }
      var h = b.GetHicon(); using (var t = Icon.FromHandle(h)) { var copia = (Icon)t.Clone(); DestroyIcon(h); return copia; }
    }
  }
  [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
}

// Traz a janela de um programa para a frente (o Windows so deixa quem recebeu o ultimo clique fazer isso).
static class Frente {
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
  [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
  [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
  [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool f);
  [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
  [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);

  // A janela principal visivel do processo, ou zero.
  public static IntPtr Janela(string processo) {
    foreach (var p in System.Diagnostics.Process.GetProcessesByName(processo)) using (p) try { var h = p.MainWindowHandle; if (h != IntPtr.Zero && IsWindowVisible(h)) return h; } catch { }
    return IntPtr.Zero;
  }
  public static bool NaFrente(IntPtr h) { return h != IntPtr.Zero && GetForegroundWindow() == h; }
  // Chamar no fio da tela.
  public static bool Trazer(IntPtr h) {
    if (h == IntPtr.Zero) return false; if (NaFrente(h)) return true;
    if (IsIconic(h)) ShowWindow(h, 9);
    int pid; uint eu = GetCurrentThreadId(), dela = GetWindowThreadProcessId(GetForegroundWindow(), out pid);
    bool junto = dela != 0 && dela != eu && AttachThreadInput(eu, dela, true);
    try { BringWindowToTop(h); SetForegroundWindow(h); } finally { if (junto) AttachThreadInput(eu, dela, false); }
    if (!NaFrente(h)) { keybd_event(0x12, 0, 0, UIntPtr.Zero); keybd_event(0x12, 0, 2, UIntPtr.Zero); SetForegroundWindow(h); } // Alt solto: libera a troca de foco
    return NaFrente(h);
  }
}
