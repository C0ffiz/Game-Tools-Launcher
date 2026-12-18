// O que a tela "Otimizar o PC para jogos" le e muda no Windows: programas que iniciam com o Windows, servicos de outros
// programas, servicos e drivers/recursos do Windows dispensaveis (Catalogo.cs). "Ao jogar" = para quando um jogo abre e
// volta quando ele fecha. "Com o Windows" = o que acontece ao ligar o PC. Mudancas que pedem administrador sao aplicadas
// de uma vez (GameToolsLauncher.exe --admin), com um unico aviso do Windows; parar servicos ao jogar usa duas tarefas
// agendadas (pasta "Game Tools Launcher"), criadas nessa hora, para nao pedir permissao a cada partida.
using System; using System.Collections.Generic; using System.Diagnostics; using System.Drawing; using System.IO; using System.Linq; using System.Management; using System.ServiceProcess; using System.Text; using System.Threading; using System.Windows.Forms; using Microsoft.Win32;

static class Gerenciador {
  public class Linha { public string Grupo, Tipo, Chave, Nome, Origem, Agora, Detalhe, Nivel; public bool PodeJogar, AoJogar, AoJogarIni, Reabrir, ReabrirIni; public string[] Opcoes; public string ComWindows, ComWindowsIni; public Fechar.App App; }
  static readonly string eu = System.Reflection.Assembly.GetExecutingAssembly().Location, pasta = Diario.Pasta, arqJogo = Path.Combine(pasta, "servicos_jogo.txt"), arqParados = Path.Combine(pasta, "servicos_parados.txt"), arqOrig = Path.Combine(pasta, "drivers_originais.txt");
  static readonly string[] Protegidos = { "vgc", "vgk", "ProcessGovernor" }; // Vanguard e Process Lasso ficam fora
  const string Tarefas = "Game Tools Launcher";
  const string AP = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

  // ---------- leitura do sistema ----------
  public static List<Linha> Ler() {
    var l = new List<Linha>();
    LerInicio(l);
    var svcs = ServiceController.GetServices().ToDictionary(s => s.ServiceName, StringComparer.OrdinalIgnoreCase);
    var info = new Dictionary<string, ManagementObject>(StringComparer.OrdinalIgnoreCase);
    try { using (var b = new ManagementObjectSearcher("SELECT Name,DisplayName,PathName,StartMode,State FROM Win32_Service")) foreach (ManagementObject o in b.Get()) info[(string)o["Name"]] = o; } catch { }
    var jogo = new HashSet<string>(LerLista(arqJogo), StringComparer.OrdinalIgnoreCase);
    var noCatalogo = new HashSet<string>(Catalogo.Itens.Select(i => i.Nome), StringComparer.OrdinalIgnoreCase);
    foreach (var kv in info.OrderBy(k => (string)k.Value["DisplayName"])) { // servicos fora da pasta do Windows
      string p = ((string)kv.Value["PathName"] ?? "").ToLowerInvariant(); if (p == "" || p.Contains(@"\windows\") || Protegidos.Contains(kv.Key, StringComparer.OrdinalIgnoreCase) || noCatalogo.Contains(kv.Key)) continue;
      l.Add(LinhaServico("Serviços de outros programas", kv.Key, (string)kv.Value["DisplayName"], kv.Value, jogo, L.T("Programa: ", "Program: ") + Path.GetFileName(p.Trim('"').Split('"')[0]), "seguro", "programa"));
    }
    foreach (var i in Catalogo.Itens.Where(i => i.Tipo == "servico")) { ManagementObject o; if (info.TryGetValue(i.Nome, out o)) l.Add(LinhaServico("Serviços do Windows dispensáveis", i.Nome, i.Titulo, o, jogo, "Sem ele: " + i.Perde + ". Sugestão: " + i.Sugestao + ".", i.Nivel, "Windows")); }
    var drv = new Dictionary<string, ManagementObject>(StringComparer.OrdinalIgnoreCase);
    try { using (var b = new ManagementObjectSearcher("SELECT Name,StartMode,State FROM Win32_SystemDriver")) foreach (ManagementObject o in b.Get()) drv[(string)o["Name"]] = o; } catch { }
    foreach (var i in Catalogo.Itens.Where(i => i.Tipo == "driver")) { ManagementObject o; if (!drv.TryGetValue(i.Nome, out o)) continue; string m = (string)o["StartMode"];
      l.Add(new Linha { Grupo = "Drivers e recursos do Windows dispensáveis", Tipo = "driver", Chave = i.Nome, Nome = i.Titulo + " (" + i.Nome + ")", Origem = "Windows", Agora = (string)o["State"] == "Running" ? "carregado" : "parado", Detalhe = "Sem ele: " + i.Perde + ". Vale depois de reiniciar.", Nivel = i.Nivel, Opcoes = new[] { "Ligado", "Desativado" }, ComWindows = m == "Disabled" ? "Desativado" : "Ligado" }); }
    try { using (var b = new ManagementObjectSearcher("SELECT Name,InstallState FROM Win32_OptionalFeature")) foreach (ManagementObject o in b.Get()) {
      var i = Catalogo.Itens.FirstOrDefault(x => x.Tipo == "recurso" && string.Equals(x.Nome, (string)o["Name"], StringComparison.OrdinalIgnoreCase)); if (i == null) continue; bool on = Convert.ToInt32(o["InstallState"]) == 1;
      l.Add(new Linha { Grupo = "Drivers e recursos do Windows dispensáveis", Tipo = "recurso", Chave = i.Nome, Nome = i.Titulo, Origem = "Windows", Agora = on ? "ligado" : "desligado", Detalhe = "Sem ele: " + i.Perde + ". Pede reiniciar.", Nivel = i.Nivel, Opcoes = new[] { "Ligado", "Desligado" }, ComWindows = on ? "Ligado" : "Desligado" }); } } catch { }
    foreach (var x in l) { x.AoJogarIni = x.AoJogar; x.ReabrirIni = x.Reabrir; x.ComWindowsIni = x.ComWindows; }
    return l;
  }
  static Linha LinhaServico(string grupo, string nome, string titulo, ManagementObject o, HashSet<string> jogo, string detalhe, string nivel, string origem) {
    string m = (string)o["StartMode"]; string cw = m == "Auto" ? "Automático" : m == "Disabled" ? "Desativado" : "Manual";
    return new Linha { Grupo = grupo, Tipo = "servico", Chave = nome, Nome = titulo, Origem = origem, Agora = (string)o["State"] == "Running" ? "rodando" : "parado", Detalhe = detalhe, Nivel = nivel, PodeJogar = true, AoJogar = jogo.Contains(nome), Opcoes = new[] { "Automático", "Manual", "Desativado" }, ComWindows = cw };
  }
  // Inicio com o Windows: as chaves Run e a pasta Inicializar, com o mesmo liga/desliga do Gerenciador de Tarefas (StartupApproved).
  static void LerInicio(List<Linha> l) {
    var fontes = new[] { new[] { "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Run", "Run" }, new[] { "HKLM", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "Run" }, new[] { "HKLM", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "Run32" } };
    foreach (var f in fontes) try { using (var k = (f[0] == "HKCU" ? Registry.CurrentUser : Registry.LocalMachine).OpenSubKey(f[1])) if (k != null) foreach (var n in k.GetValueNames()) {
      string cmd = Convert.ToString(k.GetValue(n)); if (Ignorar(n + " " + cmd)) continue;
      l.Add(new Linha { Grupo = "Iniciam com o Windows", Tipo = "inicio", Chave = f[0] + "|" + f[2] + "|" + n, Nome = n, Origem = f[0] == "HKLM" ? "programa (todos os usuários)" : "programa", Agora = "", Detalhe = Encurta(cmd), Nivel = "seguro", Opcoes = new[] { "Inicia", "Não inicia" }, ComWindows = Ligado(f[0], f[2], n) ? "Inicia" : "Não inicia" }); } } catch { }
    foreach (var f in new[] { new[] { "HKCU", Environment.GetFolderPath(Environment.SpecialFolder.Startup) }, new[] { "HKLM", Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup) } })
      try { foreach (var a in Directory.GetFiles(f[1])) { string n = Path.GetFileName(a); if (n.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase) || Ignorar(n)) continue;
        l.Add(new Linha { Grupo = "Iniciam com o Windows", Tipo = "inicio", Chave = f[0] + "|StartupFolder|" + n, Nome = Path.GetFileNameWithoutExtension(n), Origem = "pasta Inicializar", Agora = "", Detalhe = a, Nivel = "seguro", Opcoes = new[] { "Inicia", "Não inicia" }, ComWindows = Ligado(f[0], "StartupFolder", n) ? "Inicia" : "Não inicia" }); } } catch { }
  }
  static bool Ignorar(string s) { s = s.ToLowerInvariant(); return s.Contains("vanguard") || s.Contains("vgtray") || s.Contains("gametoolslauncher") || s.Contains("securityhealth"); }
  static string Encurta(string s) { return s.Length > 110 ? s.Substring(0, 107) + "..." : s; }
  static bool Ligado(string raiz, string tipo, string nome) {
    try { using (var k = (raiz == "HKCU" ? Registry.CurrentUser : Registry.LocalMachine).OpenSubKey(AP + tipo)) { var b = k == null ? null : k.GetValue(nome) as byte[]; return b == null || b.Length == 0 || (b[0] & 1) == 0; } } catch { return true; }
  }
  public static void MudarInicio(string raiz, string tipo, string nome, bool inicia) { // 02 = liga, 03 = desliga (mais a data), como o Gerenciador de Tarefas
    var b = new byte[12]; b[0] = (byte)(inicia ? 2 : 3); if (!inicia) BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(b, 4);
    using (var k = (raiz == "HKCU" ? Registry.CurrentUser : Registry.LocalMachine).CreateSubKey(AP + tipo)) k.SetValue(nome, b, RegistryValueKind.Binary);
  }
  static string[] LerLista(string a) { try { return File.ReadAllLines(a).Where(x => x.Trim() != "").ToArray(); } catch { return new string[0]; } }
  public static bool TemServicosJogo { get { return LerLista(arqJogo).Length > 0; } }

  // ---------- aplicar ----------
  // Servicos para parar ao jogar (lidos pela tarefa agendada "Parar servicos"). Devolve se ha algum.
  public static bool ServicosAoJogar(IEnumerable<string> s) { var l = s.ToArray(); try { File.WriteAllLines(arqJogo, l); } catch { } return l.Length > 0; }
  // Aplica mudancas no Windows (inicio com o Windows, servicos, drivers, recursos). O que e do seu usuario vai direto;
  // o resto de uma vez, com um unico pedido de administrador. criarTarefas: garante as tarefas de parar/religar servicos ao jogar.
  public static string Aplicar(IEnumerable<Linha> mudadas, bool criarTarefas) {
    var adm = new List<string>(); int feitos = 0;
    foreach (var x in mudadas) {
      if (x.Tipo == "inicio") { var c = x.Chave.Split(new[] { '|' }, 3); if (c[0] == "HKCU") { try { MudarInicio(c[0], c[1], c[2], x.ComWindows == "Inicia"); feitos++; Registro.Nota("inicio com o Windows: {0} -> {1}", c[2], x.ComWindows); } catch { } } else adm.Add("inicio|" + x.Chave + "|" + (x.ComWindows == "Inicia" ? "1" : "0")); }
      else adm.Add(x.Tipo + "|" + x.Chave + "|" + x.ComWindows);
    }
    if (criarTarefas && !TarefasExistem()) adm.Add("tarefas|criar");
    string r = feitos > 0 ? L.T(feitos + " mudança(s) aplicada(s). ", feitos + " change(s) applied. ") : "";
    if (adm.Count > 0) {
      string p = Path.Combine(pasta, "pendente.txt"), lg = Path.Combine(pasta, "pendente.log"); File.WriteAllLines(p, adm); try { File.Delete(lg); } catch { }
      try { using (var pr = Process.Start(new ProcessStartInfo(eu, "--admin \"" + p + "\"") { Verb = "runas", UseShellExecute = true })) pr.WaitForExit(600000); }
      catch { return r + L.T("Sem permissão de administrador: nada mudou no Windows.", "No administrator permission: nothing changed in Windows."); }
      var res = LerLista(lg); int ok = res.Count(x => x.StartsWith("ok")); r += L.T(ok + " de " + adm.Count + " mudança(s) aplicada(s) no Windows.", ok + " of " + adm.Count + " change(s) applied in Windows.");
      var erros = res.Where(x => !x.StartsWith("ok")).ToArray(); if (erros.Length > 0) r += L.T(" Não deu: ", " Failed: ") + string.Join("; ", erros.Take(3).ToArray());
      if (adm.Any(a => a.StartsWith("recurso|") || a.StartsWith("driver|"))) r += L.T(" Drivers e recursos valem depois de reiniciar o PC.", " Drivers and features take effect after restarting the PC.");
    }
    return r == "" ? null : r;
  }
  // As tarefas existem e apontam para este .exe (se ele mudou de pasta, sao criadas de novo).
  static bool TarefasExistem() { try { var p = Process.Start(new ProcessStartInfo("schtasks", "/query /tn \"" + Tarefas + "\\Parar servicos\" /xml") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true }); string o = p.StandardOutput.ReadToEnd(); p.WaitForExit(10000); return p.ExitCode == 0 && o.IndexOf(eu, StringComparison.OrdinalIgnoreCase) >= 0; } catch { return false; } }

  // GameToolsLauncher.exe --admin pendente.txt (ja com permissao de administrador)
  public static void Admin(string arq) {
    var log = new List<string>();
    foreach (var l in LerLista(arq)) {
      var c = l.Split('|'); string res;
      try {
        if (c[0] == "inicio") { MudarInicio(c[1], c[2], c[3], c[4] == "1"); res = "ok"; }
        else if (c[0] == "servico") { res = Sc("config \"" + c[1] + "\" start= " + (c[2] == "Automático" ? "auto" : c[2] == "Desativado" ? "disabled" : "demand")); if (c[2] == "Desativado") Sc("stop \"" + c[1] + "\""); }
        else if (c[0] == "driver") {
          if (c[2] == "Desativado") { string orig = Modo(c[1]); var o = LerLista(arqOrig).Where(x => !x.StartsWith(c[1] + "|")).ToList(); o.Add(c[1] + "|" + orig); File.WriteAllLines(arqOrig, o); res = Sc("config \"" + c[1] + "\" start= disabled"); }
          else { string orig = LerLista(arqOrig).Where(x => x.StartsWith(c[1] + "|")).Select(x => x.Split('|')[1]).FirstOrDefault() ?? "demand"; res = Sc("config \"" + c[1] + "\" start= " + orig); }
        }
        else if (c[0] == "recurso") res = Rodar("dism.exe", "/online /" + (c[2] == "Ligado" ? "enable" : "disable") + "-feature /featurename:" + c[1] + (c[2] == "Ligado" ? " /all" : "") + " /norestart /quiet", new[] { 0, 3010 });
        else if (c[0] == "tarefas") {
          string exe = eu; res = "ok";
          foreach (var t in new[] { new[] { "Parar servicos", "parar" }, new[] { "Retomar servicos", "retomar" } }) { string r2 = Rodar("schtasks", "/create /f /tn \"" + Tarefas + "\\" + t[0] + "\" /tr \"\\\"" + exe + "\\\" --servicos " + t[1] + "\" /sc once /st 00:00 /sd 01/01/2000 /rl highest", new[] { 0 }); if (r2 != "ok") res = r2; }
        }
        else res = "desconhecido";
      } catch (Exception e) { res = e.Message; }
      log.Add((res == "ok" ? "ok " : "erro ") + l + (res == "ok" ? "" : ": " + res)); Registro.Nota("admin: {0} -> {1}", l, res);
    }
    File.WriteAllLines(Path.ChangeExtension(arq, ".log"), log);
  }
  static string Modo(string nome) { try { using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + nome)) { int v = Convert.ToInt32(k.GetValue("Start")); return v == 0 ? "boot" : v == 1 ? "system" : v == 2 ? "auto" : v == 4 ? "disabled" : "demand"; } } catch { return "demand"; } }
  static string Sc(string a) { return Rodar("sc.exe", a, new[] { 0, 1062 }); } // 1062 = o servico ja estava parado
  static string Rodar(string exe, string a, int[] ok) {
    var p = Process.Start(new ProcessStartInfo(exe, a) { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.Default });
    string o = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd(); p.WaitForExit(300000); return ok.Contains(p.ExitCode) ? "ok" : "codigo " + p.ExitCode + " " + o.Trim().Replace("\r", " ").Replace("\n", " ");
  }

  // GameToolsLauncher.exe --servicos parar|retomar (pela tarefa agendada, com permissao de administrador)
  public static void Servicos(string acao) {
    if (acao == "parar") {
      var parados = new List<string>();
      foreach (var n in LerLista(arqJogo)) try { using (var s = new ServiceController(n)) if (s.Status == ServiceControllerStatus.Running && s.CanStop) { s.Stop(); s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20)); parados.Add(n); } } catch (Exception e) { Registro.Nota("nao parou {0}: {1}", n, e.Message); }
      File.AppendAllLines(arqParados, parados); Registro.Nota("ao jogar, servicos parados: {0}", string.Join(", ", parados.ToArray()));
    } else {
      var l = LerLista(arqParados).Distinct().ToArray(); foreach (var n in l) try { using (var s = new ServiceController(n)) if (s.Status == ServiceControllerStatus.Stopped) s.Start(); } catch (Exception e) { Registro.Nota("nao religou {0}: {1}", n, e.Message); }
      try { File.Delete(arqParados); } catch { } Registro.Nota("servicos religados: {0}", string.Join(", ", l));
    }
  }
  public static void Disparar(string tarefa) { try { Process.Start(new ProcessStartInfo("schtasks", "/run /tn \"" + Tarefas + "\\" + tarefa + "\"") { CreateNoWindow = true, UseShellExecute = false }); } catch { } }

}
