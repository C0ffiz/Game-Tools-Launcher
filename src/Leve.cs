// Deixa o client oficial leve:
// 1) Injecao: o Windows abre a interface (LeagueClientUx) pelo nucleo.dll, que corta o giro a toa da conexao interna e
//    aplica limpeza.js (modulos, animacoes, videos e consultas que nao servem para jogar). Desfazer = desligar aqui.
// 2) O motor (LeagueClient) nao e mexido: ver abaixo.
// 3) Durante a partida, a memoria da interface parada volta para o Windows.
using System; using System.Diagnostics; using System.IO; using System.Runtime.InteropServices; using Microsoft.Win32;

static class Leve {
  public static readonly string Pasta = Path.Combine(Pastas.Lol, "injecao");
  static readonly string[] arquivos = { "nucleo.dll", "limpeza.js", "pagina.js", "bloquear.txt" };
  const string Chave = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\LeagueClientUx.exe";
  static string Nucleo { get { return Path.Combine(Pasta, "nucleo.dll"); } }

  // ---------- 1) injecao ----------
  public static bool Ativo { get { try { using (var k = Registry.LocalMachine.OpenSubKey(Chave)) { var v = k == null ? null : k.GetValue("Debugger") as string; return v != null && v.IndexOf(Nucleo, StringComparison.OrdinalIgnoreCase) >= 0; } } catch { return false; } } }
  // injecao\pagina.txt com "completo": a interface abre a pagina da Riot (com a limpeza) em vez da pagina minima.
  public static bool PaginaCompleta {
    get { try { return File.ReadAllText(Path.Combine(Pasta, "pagina.txt")).Contains("completo"); } catch { return false; } }
    set { try { var p = Path.Combine(Pasta, "pagina.txt"); if (value) File.WriteAllText(p, "completo"); else File.Delete(p); Diario.Nota("pagina {0}", value ? "completa" : "minima"); } catch { } }
  }
  public static bool Instalado { get { return File.Exists(Nucleo) && File.Exists(Path.Combine(Pasta, "limpeza.js")); } }
  // Os arquivos da injecao vem dentro do .exe; so sao escritos quando faltam ou mudaram (o nucleo em uso fica como esta).
  public static void Extrair() {
    try { Directory.CreateDirectory(Pasta); var a = System.Reflection.Assembly.GetExecutingAssembly();
      foreach (var n in arquivos) using (var s = a.GetManifestResourceStream("lol." + n)) { if (s == null) continue; var b = new byte[s.Length]; s.Read(b, 0, b.Length); var p = Path.Combine(Pasta, n);
        try { if (!File.Exists(p) || !Igual(File.ReadAllBytes(p), b)) { File.WriteAllBytes(p, b); Diario.Nota("client leve: {0} atualizado", n); } } catch (Exception e) { Diario.Nota("client leve: {0} em uso ({1})", n, e.Message); } }
    } catch (Exception e) { Diario.Nota("client leve: {0}", e.Message); }
  }
  static bool Igual(byte[] x, byte[] y) { if (x.Length != y.Length) return false; for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) return false; return true; }
  // Mudar a chave pede permissao de administrador (o Windows mostra o aviso).
  public static string Mudar(bool ligar) {
    if (ligar && !Instalado) Extrair();
    if (ligar && !Instalado) return L.T("Esta versão foi compilada sem o client leve.", "This build has no light client.");
    string a = ligar ? "add \"HKLM\\" + Chave + "\" /v Debugger /t REG_SZ /d \"rundll32 \\\"" + Nucleo + "\\\", #1 \" /f" : "delete \"HKLM\\" + Chave + "\" /v Debugger /f";
    try { using (var p = Process.Start(new ProcessStartInfo("reg.exe", a) { Verb = "runas", UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden })) p.WaitForExit(15000); }
    catch { return L.T("Sem permissão de administrador; nada mudou.", "No administrator permission; nothing changed."); }
    if (Ativo != ligar) return L.T("O Windows não aplicou a mudança.", "Windows didn't apply the change.");
    Diario.Nota("client leve {0}", ligar ? "ligado" : "desligado"); return null;
  }
  // A interface so muda quando reabre; so reabre parada no menu ou no lobby.
  public static void ReabrirInterface() {
    if (!Motor.Aberto("LeagueClientUx")) return; Lcu.Chamar("POST", "/riotclient/kill-ux");
    var s = Stopwatch.StartNew(); while (Motor.Aberto("LeagueClientUx") && s.ElapsedMilliseconds < 15000) System.Threading.Thread.Sleep(200);
    System.Threading.Thread.Sleep(800); Lcu.Chamar("POST", "/riotclient/launch-ux"); Diario.Nota("interface reaberta para aplicar o client leve");
  }

  // ---------- 2) motor ----------
  // O motor (LeagueClient) gira consultando a rede ~400 mil vezes por segundo sem ter o que ler (50 a 90% de um nucleo).
  // Testado: um teto fixo de processador deixa as outras tarefas dele sem vez; ele parou de falar com os
  // servidores e o Vanguard encerrou a sessao (VAN 7013). Por isso o motor fica como esta: so a Riot pode corrigir esse laco.
  [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool h, int id);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
  [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr min, IntPtr max);

  // ---------- 3) memoria da interface parada durante a partida ----------
  public static void AliviarInterface() {
    long antes = 0; foreach (var nome in new[] { "LeagueClientUx", "LeagueClientUxRender" }) foreach (var p in Process.GetProcessesByName(nome)) using (p) {
      try { antes += p.WorkingSet64; IntPtr h = OpenProcess(0x0500, false, p.Id); if (h != IntPtr.Zero) { SetProcessWorkingSetSize(h, (IntPtr)(-1), (IntPtr)(-1)); CloseHandle(h); } } catch { } }
    if (antes > 0) Diario.Nota("memoria da interface devolvida ao Windows durante a partida ({0} MB)", antes / 1048576);
  }
}
