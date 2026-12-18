// Programas abertos agrupados por aplicativo (a pasta onde estao instalados), para agir sobre o navegador ou o Discord
// inteiros, com todos os processos; e o "fechar ao abrir o jogo" do perfil (com reabrir depois, se marcado).
// Nunca lista o Windows, a Riot, o Vanguard, o Deceive, o Process Lasso, o proprio Game Tools Launcher nem o WebView2.
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Text; using System.Threading;

static class Fechar {
  public class App { public string Grupo, Nome, Exe; public int Processos; public long Mb, MaiorMb = -1; public bool ExeComJanela; public HashSet<string> Procs = new HashSet<string>(StringComparer.OrdinalIgnoreCase); }
  static readonly string[] Nunca = { "riot", "league", "vanguard", "deceive", "process lasso", "gametoolslauncher", "edgewebview" }; // EdgeWebView: usado pelo Windows e por varios apps
  [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(IntPtr h, int f, StringBuilder s, ref int n);
  [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool h, int id);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
  static string Caminho(int pid) { IntPtr h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return null; try { var s = new StringBuilder(1024); int n = s.Capacity; return QueryFullProcessImageNameW(h, 0, s, ref n) ? s.ToString() : null; } finally { CloseHandle(h); } }
  // Pasta do aplicativo: Program Files\X, Program Files (x86)\X, AppData\Local\X, AppData\Roaming\X; senao o nome do executavel.
  static string GrupoDe(string exe) {
    var p = exe.Split('\\'); for (int i = 0; i < p.Length - 1; i++) {
      string a = p[i].ToLowerInvariant();
      if ((a == "program files" || a == "program files (x86)") && i + 1 < p.Length - 1) { string g = p[i + 1]; if ((g == "Google" || g == "Microsoft" || g == "Common Files") && i + 2 < p.Length - 1) g += "\\" + p[i + 2]; return g; }
      if ((a == "local" || a == "roaming") && i > 0 && p[i - 1].ToLowerInvariant() == "appdata" && i + 1 < p.Length - 1) { string g = p[i + 1]; if (g == "Programs" && i + 2 < p.Length - 1) g = p[i + 2]; return g; }
    }
    return Path.GetFileNameWithoutExtension(exe);
  }

  // Programas do seu usuario em execucao, agrupados, do que mais usa memoria para o que menos usa.
  public static List<App> Listar() {
    int sessao = Process.GetCurrentProcess().SessionId; string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows).ToLowerInvariant();
    var g = new Dictionary<string, App>(StringComparer.OrdinalIgnoreCase);
    foreach (var p in Process.GetProcesses()) using (p) {
      try {
        if (p.SessionId != sessao || p.Id == Process.GetCurrentProcess().Id) continue;
        string exe = Caminho(p.Id); if (exe == null || exe.ToLowerInvariant().StartsWith(win)) continue;
        string grp = GrupoDe(exe), baixo = (grp + " " + exe).ToLowerInvariant(); if (Nunca.Any(n => baixo.Contains(n))) continue;
        App a; if (!g.TryGetValue(grp, out a)) g[grp] = a = new App { Grupo = grp, Nome = grp.Substring(grp.LastIndexOf('\\') + 1), Exe = exe };
        long mb = p.WorkingSet64 / 1048576; a.Processos++; a.Mb += mb; a.Procs.Add(p.ProcessName);
        // para reabrir: o executavel com janela; sem janela (programa na bandeja), o processo que mais usa memoria
        if (p.MainWindowHandle != IntPtr.Zero && !a.ExeComJanela) { a.Exe = exe; a.ExeComJanela = true; } else if (!a.ExeComJanela && mb > a.MaiorMb && !exe.ToLowerInvariant().Contains("crash")) { a.Exe = exe; a.MaiorMb = mb; }
      } catch { }
    }
    return g.Values.OrderByDescending(a => a.Mb).ToList();
  }

  static readonly List<string> paraReabrir = new List<string>();
  // Fecha os programas que o perfil manda fechar: pede para fechar as janelas; quem nao fechar em 6 s e encerrado.
  public static string FecharDoPerfil(Perfis.Perfil perfil) {
    var fechar = perfil.Programas.Values.Where(x => x.Acao == "fechar").ToList(); if (fechar.Count == 0) return null;
    int sessao = Process.GetCurrentProcess().SessionId; var alvo = new List<Process>(); var nomes = new HashSet<string>();
    foreach (var p in Process.GetProcesses()) {
      bool fica = true;
      try { if (p.SessionId == sessao) { string exe = Caminho(p.Id); if (exe != null) { string grp = GrupoDe(exe);
        var x = fechar.FirstOrDefault(f => string.Equals(f.Grupo, grp, StringComparison.OrdinalIgnoreCase) || f.Processos.Contains(p.ProcessName));
        if (x != null) { alvo.Add(p); fica = false; nomes.Add(x.Grupo.Substring(x.Grupo.LastIndexOf('\\') + 1)); string e = string.IsNullOrEmpty(x.Exe) ? exe : x.Exe; if (x.Reabrir && !paraReabrir.Contains(e) && File.Exists(e)) paraReabrir.Add(e); } } } } catch { }
      if (fica) p.Dispose();
    }
    if (alvo.Count == 0) return null;
    long mb = 0; foreach (var p in alvo) try { mb += p.WorkingSet64 / 1048576; if (p.MainWindowHandle != IntPtr.Zero) p.CloseMainWindow(); } catch { }
    var t = Stopwatch.StartNew(); while (t.ElapsedMilliseconds < 6000 && alvo.Any(p => { try { return !p.HasExited; } catch { return false; } })) Thread.Sleep(300);
    int forca = 0; foreach (var p in alvo) using (p) try { if (!p.HasExited) { p.Kill(); forca++; } } catch { }
    string r = L.T("Fechados para jogar: ", "Closed for playing: ") + string.Join(", ", nomes.ToArray()) + " (~" + mb + " MB)"; Registro.Nota("{0}; encerrados a forca: {1} processos", r, forca); return r + ".";
  }
  public static void Reabrir() {
    foreach (var e in paraReabrir) try { Process.Start(new ProcessStartInfo(e) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(e) }); Registro.Nota("reaberto: {0}", Path.GetFileName(e)); } catch { }
    paraReabrir.Clear();
  }
}
