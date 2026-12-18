// Desempenho dos jogos: em Desempenho\<jogo>\desempenho.html, um relatorio por jogo com o que vale para qualquer jogo
// (processador, memoria livre, rede, tempo na frente, trocas de janela), medido pelo modo jogo a cada 4 s, e o que o jogo
// conta quando conta: o LoL anota FPS e tempo de quadro no registro da partida (r3dlog e netstats). O VALORANT tem
// tambem o relatorio detalhado de partidas (partidas.html). Logs: em Logs\<jogo>, os registros do programa sobre cada jogo.
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text; using System.Text.RegularExpressions;

static class Logs {
  public static readonly string Pasta = Path.Combine(Pastas.Dados, "Logs");
  public const string Programa = "Game Tools Launcher";
  // Pasta de logs do jogo; nos jogos da Riot, com um atalho para os registros do proprio jogo.
  public static string PastaDo(string jogo) {
    var p = Path.Combine(Pasta, Desempenho.Limpo(jogo));
    if (!Directory.Exists(p)) {
      Directory.CreateDirectory(p); string dele = null;
      if (jogo == "VALORANT") dele = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"VALORANT\Saved\Logs");
      else if (jogo == "League of Legends") dele = Path.Combine(Lcu.Pasta, "Logs");
      if (dele != null && Directory.Exists(dele)) try { File.WriteAllText(Path.Combine(p, L.T("Logs do próprio jogo.url", "Game's own logs.url")), "[InternetShortcut]\r\nURL=file:///" + dele.Replace('\\', '/') + "\r\n"); } catch { }
    }
    return p;
  }
  public static string Arquivo(string jogo, string nome) { return Path.Combine(PastaDo(jogo), nome); }
}

static class Desempenho {
  public static readonly string Pasta = Path.Combine(Pastas.Dados, "Desempenho");
  public static string Limpo(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c.ToString(), ""); return s.Trim(); }
  public static string PastaDo(string jogo) { var p = Path.Combine(Pasta, Limpo(jogo)); Directory.CreateDirectory(p); return p; }
  static readonly CultureInfo inv = CultureInfo.InvariantCulture;
  // Resumo de uma sessao de jogo. -1 = nao medido.
  class Sessao { public DateTime Inicio, Fim; public double CpuMed, CpuPico, JogoCpu, RamMin, PingCasa = -1, PingNet = -1, PingNetMax = -1, Perda, Frente, Fps = -1, Lentos = -1, Travadas = -1, QuadroMax = -1, Rtt = -1, RttMax = -1; public int Trocas; public string Res = "", Serie = "";
    static readonly string[] campos = { "Inicio", "Fim", "CpuMed", "CpuPico", "JogoCpu", "RamMin", "PingCasa", "PingNet", "PingNetMax", "Perda", "Frente", "Fps", "Lentos", "Travadas", "QuadroMax", "Rtt", "RttMax", "Trocas", "Res", "Serie" };
    public string Linha() { return string.Join("\t", Inicio.ToString("s"), Fim.ToString("s"), N(CpuMed), N(CpuPico), N(JogoCpu), N(RamMin), N(PingCasa), N(PingNet), N(PingNetMax), N(Perda), N(Frente), N(Fps), N(Lentos), N(Travadas), N(QuadroMax), N(Rtt), N(RttMax), Trocas.ToString(), Res, Serie); }
    static string N(double v) { return v.ToString("0.##", inv); }
    public static Sessao De(string l) { var c = l.Split('\t'); if (c.Length < 20) return null; Func<int, double> d = i => double.Parse(c[i], inv);
      return new Sessao { Inicio = DateTime.Parse(c[0], inv), Fim = DateTime.Parse(c[1], inv), CpuMed = d(2), CpuPico = d(3), JogoCpu = d(4), RamMin = d(5), PingCasa = d(6), PingNet = d(7), PingNetMax = d(8), Perda = d(9), Frente = d(10), Fps = d(11), Lentos = d(12), Travadas = d(13), QuadroMax = d(14), Rtt = d(15), RttMax = d(16), Trocas = int.Parse(c[17]), Res = c[18], Serie = c[19] }; } }

  // Chamado quando o modo jogo desliga. Grava a sessao e refaz o relatorio do jogo e o indice.
  public static string Registrar(string jogo, string processo, List<Amostra> am, DateTime inicio, int trocas) {
    if (am == null || am.Count < 3) return null; // menos de ~12 s de jogo: nada a dizer
    var s = new Sessao { Inicio = inicio, Fim = DateTime.Now, Trocas = trocas };
    var cpu = am.Select(a => a.Total).OrderBy(x => x).ToList(); s.CpuMed = cpu.Average(); s.CpuPico = cpu[(int)Math.Min(cpu.Count - 1, Math.Floor(cpu.Count * .95))];
    s.JogoCpu = am.Average(a => a.Jogo) / Environment.ProcessorCount; s.RamMin = am.Min(a => a.Livre); s.Frente = 100.0 * am.Count(a => a.Frente) / am.Count;
    var pc = am.Where(a => a.Roteador >= 0 && a.Roteador < 999).Select(a => a.Roteador).ToList(); if (pc.Count > 0) s.PingCasa = pc.Average();
    var pn = am.Where(a => a.Riot >= 0).ToList(); var pnOk = pn.Where(a => a.Riot < 999).Select(a => a.Riot).ToList();
    if (pnOk.Count > 0) { s.PingNet = pnOk.Average(); s.PingNetMax = pnOk.Max(); } if (pn.Count > 0) s.Perda = 100.0 * pn.Count(a => a.Riot >= 999) / pn.Count;
    s.Res = am.Select(a => a.Res).Where(r => r != "").GroupBy(r => r).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "";
    var fps = new List<double[]>(); // [segundos desde o inicio, fps, rtt ms]
    if (processo == "League of Legends") try { DoLol(s, inicio, fps); } catch (Exception e) { Registro.Nota("desempenho: registro do LoL: {0}", e.Message); }
    // serie desta sessao, para os graficos
    var dir = PastaDo(jogo); Directory.CreateDirectory(Path.Combine(dir, "dados")); s.Serie = inicio.ToString("yyyyMMdd-HHmmss") + ".csv";
    var sb = new StringBuilder("t,cpu,ram,ping\r\n"); foreach (var a in am) sb.AppendFormat(inv, "{0:0},{1:0.#},{2},{3}\r\n", (a.T - inicio).TotalSeconds, a.Total, a.Livre, a.Riot >= 0 && a.Riot < 999 ? a.Riot.ToString(inv) : "");
    if (fps.Count > 0) { sb.Append("#fps\r\nt,fps,rtt\r\n"); foreach (var f in fps) sb.AppendFormat(inv, "{0:0},{1:0.#},{2:0}\r\n", f[0], f[1], f[2]); }
    File.WriteAllText(Path.Combine(dir, "dados", s.Serie), sb.ToString());
    File.AppendAllText(Path.Combine(dir, "sessoes.tsv"), s.Linha() + "\r\n");
    Gerar(jogo); Indice();
    Registro.Nota("desempenho: sessao de {0} registrada ({1:0} min)", jogo, (s.Fim - s.Inicio).TotalMinutes);
    return Path.Combine(dir, "desempenho.html");
  }

  // LoL: o fim de cada partida traz FPS medio e o histograma dos quadros; a cada 10 s, tempo de quadro e ping com o servidor.
  static void DoLol(Sessao s, DateTime inicio, List<double[]> serie) {
    var raiz = Path.Combine(Lcu.Pasta, @"Logs\GameLogs"); if (!Directory.Exists(raiz)) return;
    var d = new DirectoryInfo(raiz).GetDirectories().Where(x => x.CreationTime >= inicio.AddMinutes(-3)).OrderByDescending(x => x.CreationTime).FirstOrDefault(); if (d == null) return;
    var r3 = d.GetFiles("*_r3dlog.txt").FirstOrDefault(); var ns = d.GetFiles("*_netstats.csv").FirstOrDefault();
    if (r3 != null) { // so as linhas de desempenho (o registro tambem tem dados da sessao, que nao sao lidos)
      double[] hist = null, baldes = null;
      foreach (var l in LerLinhas(r3.FullName)) {
        var m = Regex.Match(l, @"Average FPS:\s*([\d.]+)"); if (m.Success) s.Fps = double.Parse(m.Groups[1].Value, inv);
        m = Regex.Match(l, @"Max Frame Time:\s*([\d.]+)"); if (m.Success) s.QuadroMax = double.Parse(m.Groups[1].Value, inv);
        m = Regex.Match(l, @"Frame Time Histogram:\s*\[([^\]]+)\]"); if (m.Success) hist = m.Groups[1].Value.Split(',').Select(x => double.Parse(x, inv)).ToArray();
        m = Regex.Match(l, @"Histogram Buckets:\s*\[([^\]]+)\]"); if (m.Success) baldes = m.Groups[1].Value.Split(',').Select(x => double.Parse(x, inv)).ToArray();
      }
      if (hist != null && baldes != null && hist.Sum() > 0) { double tot = hist.Sum(), lentos = 0, trav = 0; for (int i = 0; i < hist.Length && i < baldes.Length; i++) { if (baldes[i] >= 35) lentos += hist[i]; if (baldes[i] >= 100) trav += hist[i]; } s.Lentos = 100 * lentos / tot; s.Travadas = trav; }
    }
    if (ns != null) {
      var l = LerLinhas(ns.FullName).ToList(); if (l.Count < 2) return; var cab = l[0].Split(',').ToList();
      int iT = cab.IndexOf("game.time"), iF = cab.IndexOf("game.frametime_average"), iR = cab.IndexOf("network.rtt_average"); var rtts = new List<double>();
      foreach (var x in l.Skip(1)) { var c = x.Split(','); double t, f, r = -1; if (iT < 0 || iF < 0 || c.Length <= Math.Max(iT, iF)) continue; if (!double.TryParse(c[iT], NumberStyles.Float, inv, out t) || !double.TryParse(c[iF], NumberStyles.Float, inv, out f) || f <= 0) continue;
        if (iR >= 0 && iR < c.Length && double.TryParse(c[iR], NumberStyles.Float, inv, out r)) { r *= 1000; if (r > 0) rtts.Add(r); } serie.Add(new[] { t, 1 / f, r }); }
      if (rtts.Count > 0) { s.Rtt = rtts.Average(); s.RttMax = rtts.Max(); }
      if (s.Fps < 0 && serie.Count > 0) s.Fps = serie.Average(x => x[1]);
    }
  }
  static IEnumerable<string> LerLinhas(string f) { using (var r = new StreamReader(new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))) { string l; while ((l = r.ReadLine()) != null) yield return l; } }

  // ---------- HTML ----------
  const string Estilo = "<style>body{background:#16181d;color:#e6e8eb;font:14px 'Segoe UI',sans-serif;margin:0;padding:28px 36px}h1{font-size:22px;margin:0 0 4px}h2{font-size:15px;color:#9aa3ae;margin:28px 0 10px;font-weight:600}"
    + ".sub{color:#8b94a0;margin-bottom:18px}.cards{display:flex;flex-wrap:wrap;gap:12px}.card{background:#22252d;border-radius:10px;padding:12px 16px;min-width:150px}.card b{display:block;font-size:22px;margin-top:2px}.card span{color:#9aa3ae;font-size:12px}"
    + ".bom{color:#4ade80}.medio{color:#fbbf24}.ruim{color:#f87171}table{border-collapse:collapse;width:100%;background:#1c1f26;border-radius:10px;overflow:hidden}th,td{padding:8px 10px;text-align:right;border-bottom:1px solid #2a2e37;white-space:nowrap}th{color:#9aa3ae;font-weight:600;background:#20232b}td:first-child,th:first-child{text-align:left}"
    + "svg{background:#1c1f26;border-radius:10px}.nota{background:#22252d;border-left:3px solid #4c8dff;padding:8px 12px;margin:6px 0;border-radius:6px}a{color:#7aa7ff}</style>";
  static string Cor(double v, double bom, double ruim, bool maiorMelhor) { if (v < 0) return ""; bool b = maiorMelhor ? v >= bom : v <= bom, r = maiorMelhor ? v < ruim : v > ruim; return b ? "bom" : r ? "ruim" : "medio"; }
  static string Card(string titulo, string valor, string cor) { return "<div class='card'><span>" + titulo + "</span><b class='" + cor + "'>" + valor + "</b></div>"; }
  static string V(double v, string fmt, string un) { return v < 0 ? "—" : v.ToString(fmt, CultureInfo.CurrentCulture) + un; }
  static string Esc(string s) { return System.Net.WebUtility.HtmlEncode(s); }

  static void Gerar(string jogo) {
    var dir = PastaDo(jogo); var arq = Path.Combine(dir, "sessoes.tsv"); if (!File.Exists(arq)) return;
    var ss = File.ReadAllLines(arq).Select(Sessao.De).Where(x => x != null).OrderByDescending(x => x.Inicio).ToList(); if (ss.Count == 0) return; var u = ss[0];
    var h = new StringBuilder("<!DOCTYPE html><html><head><meta charset='utf-8'><title>" + Esc(jogo) + " — " + L.T("desempenho", "performance") + "</title>" + Estilo + "</head><body>");
    h.Append("<h1>" + Esc(jogo) + "</h1><div class='sub'>" + L.T("Última sessão: ", "Last session: ") + u.Inicio.ToString("g") + " · " + (u.Fim - u.Inicio).TotalMinutes.ToString("0") + " min · " + ss.Count + L.T(" sessões registradas", " sessions recorded") + "</div>");
    if (File.Exists(Path.Combine(dir, "partidas.html"))) h.Append("<p><a href='partidas.html'>" + L.T("Relatório detalhado das partidas (rounds, FPS e travadas pelo registro do VALORANT)", "Detailed match report (rounds, FPS and stutters from the VALORANT log)") + "</a></p>");
    h.Append("<div class='cards'>");
    if (u.Fps >= 0) h.Append(Card(L.T("FPS médio", "Average FPS"), V(u.Fps, "0", ""), Cor(u.Fps, 100, 60, true)));
    if (u.Lentos >= 0) h.Append(Card(L.T("Quadros lentos (≥35 ms)", "Slow frames (≥35 ms)"), V(u.Lentos, "0.00", "%"), Cor(u.Lentos, .1, 1, false)));
    if (u.Travadas >= 0) h.Append(Card(L.T("Travadas (≥100 ms)", "Hitches (≥100 ms)"), V(u.Travadas, "0", ""), Cor(u.Travadas, 2, 10, false)));
    h.Append(Card(L.T("Processador: média", "CPU: average"), V(u.CpuMed, "0", "%"), Cor(u.CpuMed, 70, 90, false)) + Card(L.T("Processador: pico (95%)", "CPU: peak (95%)"), V(u.CpuPico, "0", "%"), Cor(u.CpuPico, 85, 97, false)));
    h.Append(Card(L.T("Memória livre mínima", "Lowest free memory"), V(u.RamMin, "0", " MB"), Cor(u.RamMin, 1500, 700, true)));
    if (u.Rtt >= 0) h.Append(Card(L.T("Ping com o servidor", "Server ping"), V(u.Rtt, "0", " ms"), Cor(u.Rtt, 60, 120, false)));
    h.Append(Card(L.T("Ping até a internet", "Internet ping"), V(u.PingNet, "0", " ms") + (u.PingNetMax >= 0 ? " <span>(" + L.T("máx ", "max ") + u.PingNetMax.ToString("0") + ")</span>" : ""), Cor(u.PingNet, 40, 100, false)));
    h.Append(Card(L.T("Perda de pacotes", "Packet loss"), V(u.Perda, "0.#", "%"), Cor(u.Perda, .5, 3, false)) + Card(L.T("Jogo na frente", "Game in front"), V(u.Frente, "0", "%"), "") + Card(L.T("Trocas de janela", "Window switches"), u.Trocas.ToString(), ""));
    h.Append("</div><h2>" + L.T("O que pesou nesta sessão", "What weighed on this session") + "</h2>");
    var notas = new List<string>();
    if (u.CpuPico >= 97) notas.Add(L.T("O processador chegou ao limite em vários momentos: o que estava aberto junto disputou com o jogo. Veja \"Otimizar o PC para jogos\" no menu.", "The CPU hit its limit at times: what was open competed with the game. See \"Optimize PC for gaming\" in the menu."));
    if (u.RamMin >= 0 && u.RamMin < 700) notas.Add(L.T("A memória livre ficou abaixo de 700 MB: o Windows pode ter usado o disco no lugar da memória.", "Free memory dropped below 700 MB: Windows may have used the disk instead of memory."));
    if (u.PingNetMax > 150 || u.Perda > 2) notas.Add(L.T("A conexão teve picos de ping ou perda de pacotes. \"Medir a rede ao vivo\" mostra onde.", "The connection had ping spikes or packet loss. \"Live network meter\" shows where."));
    if (u.Lentos > 1) notas.Add(L.T("Mais de 1% dos quadros demorou 35 ms ou mais (abaixo de 30 FPS naquele instante).", "Over 1% of frames took 35 ms or more (below 30 FPS at that moment)."));
    if (u.Frente < 90 && u.Trocas > 3) notas.Add(L.T("O jogo ficou fora da frente parte do tempo (trocas de janela): nesses momentos o modo jogo solta os programas.", "The game was not in front part of the time (window switches): game mode releases programs then."));
    if (notas.Count == 0) notas.Add(L.T("Nada de anormal nas medidas desta sessão.", "Nothing abnormal in this session's measurements."));
    foreach (var n in notas) h.Append("<div class='nota'>" + Esc(n) + "</div>");
    // graficos da ultima sessao
    var ser = Path.Combine(dir, "dados", u.Serie);
    if (File.Exists(ser)) { var l = File.ReadAllLines(ser); var a = new List<double[]>(); var f = new List<double[]>(); bool emFps = false;
      foreach (var x in l.Skip(1)) { if (x.StartsWith("#fps")) { emFps = true; continue; } if (x.StartsWith("t,")) continue; var c = x.Split(','); double[] v = c.Select(y => { double z; return double.TryParse(y, NumberStyles.Float, inv, out z) ? z : -1; }).ToArray(); (emFps ? f : a).Add(v); }
      h.Append("<h2>" + L.T("Ao longo da última sessão", "Over the last session") + "</h2>");
      if (f.Count > 1) h.Append(Grafico(L.T("FPS", "FPS"), f.Select(v => new[] { v[0], v[1] }).ToList(), "#4ade80", 0));
      h.Append(Grafico(L.T("Processador (%)", "CPU (%)"), a.Select(v => new[] { v[0], v[1] }).ToList(), "#7aa7ff", 100));
      var pg = a.Where(v => v.Length > 3 && v[3] >= 0).Select(v => new[] { v[0], v[3] }).ToList(); if (pg.Count > 1) h.Append(Grafico(L.T("Ping até a internet (ms)", "Internet ping (ms)"), pg, "#fbbf24", 0));
      h.Append(Grafico(L.T("Memória livre (MB)", "Free memory (MB)"), a.Select(v => new[] { v[0], v[2] }).ToList(), "#c084fc", 0)); }
    h.Append("<h2>" + L.T("Todas as sessões", "All sessions") + "</h2><table><tr><th>" + L.T("Quando", "When") + "</th><th>" + L.T("Duração", "Duration") + "</th><th>FPS</th><th>" + L.T("Lentos", "Slow") + "</th><th>" + L.T("CPU méd/pico", "CPU avg/peak") + "</th><th>" + L.T("Memória livre mín", "Min free mem") + "</th><th>" + L.T("Ping internet", "Internet ping") + "</th><th>" + L.T("Ping servidor", "Server ping") + "</th><th>" + L.T("Perda", "Loss") + "</th><th>" + L.T("Trocas", "Switches") + "</th></tr>");
    foreach (var s in ss.Take(100)) h.Append("<tr><td>" + s.Inicio.ToString("g") + "</td><td>" + (s.Fim - s.Inicio).TotalMinutes.ToString("0") + " min</td><td class='" + Cor(s.Fps, 100, 60, true) + "'>" + V(s.Fps, "0", "") + "</td><td>" + V(s.Lentos, "0.00", "%") + "</td><td class='" + Cor(s.CpuPico, 85, 97, false) + "'>" + V(s.CpuMed, "0", "") + " / " + V(s.CpuPico, "0", "%") + "</td><td>" + V(s.RamMin, "0", " MB") + "</td><td>" + V(s.PingNet, "0", " ms") + "</td><td>" + V(s.Rtt, "0", " ms") + "</td><td>" + V(s.Perda, "0.#", "%") + "</td><td>" + s.Trocas + "</td></tr>");
    h.Append("</table><p class='sub'>" + L.T("Medido pelo Game Tools Launcher (modo jogo, a cada 4 s). FPS e ping com o servidor só quando o próprio jogo anota.", "Measured by Game Tools Launcher (game mode, every 4 s). FPS and server ping only when the game itself logs them.") + "</p></body></html>");
    File.WriteAllText(Path.Combine(dir, "desempenho.html"), h.ToString(), Encoding.UTF8);
  }
  // Grafico de linha simples em SVG: tempo (min) x valor.
  static string Grafico(string titulo, List<double[]> p, string cor, double maxFixo) {
    p = p.Where(v => v[1] >= 0).ToList(); if (p.Count < 2) return "";
    double t0 = p.Min(v => v[0]), t1 = Math.Max(t0 + 1, p.Max(v => v[0])), mx = maxFixo > 0 ? maxFixo : Math.Max(1, p.Max(v => v[1]) * 1.1); int W = 900, H = 160, m = 34;
    var pts = string.Join(" ", p.Select(v => ((m + (v[0] - t0) / (t1 - t0) * (W - m - 10)).ToString("0.#", inv) + "," + (H - 22 - v[1] / mx * (H - 34)).ToString("0.#", inv))).ToArray());
    return "<div style='margin:8px 0'><div class='sub' style='margin:0 0 4px'>" + Esc(titulo) + "</div><svg width='" + W + "' height='" + H + "'>"
      + "<text x='4' y='14' fill='#8b94a0' font-size='11'>" + mx.ToString("0") + "</text><text x='4' y='" + (H - 22) + "' fill='#8b94a0' font-size='11'>0</text>"
      + "<text x='" + (W - 60) + "' y='" + (H - 6) + "' fill='#8b94a0' font-size='11'>" + ((t1 - t0) / 60).ToString("0") + " min</text>"
      + "<polyline fill='none' stroke='" + cor + "' stroke-width='1.8' points='" + pts + "'/></svg></div>";
  }
  // Desempenho\index.html: os jogos com a ultima sessao de cada um.
  public static void Indice() {
    Directory.CreateDirectory(Pasta); var h = new StringBuilder("<!DOCTYPE html><html><head><meta charset='utf-8'><title>" + L.T("Desempenho dos jogos", "Game performance") + "</title>" + Estilo + "</head><body><h1>" + L.T("Desempenho dos jogos", "Game performance") + "</h1><div class='sub'>" + L.T("Uma pasta por jogo, com o relatório de cada um.", "One folder per game, each with its report.") + "</div><table><tr><th>" + L.T("Jogo", "Game") + "</th><th>" + L.T("Última sessão", "Last session") + "</th><th>" + L.T("Sessões", "Sessions") + "</th><th>FPS</th><th>" + L.T("CPU pico", "CPU peak") + "</th></tr>");
    foreach (var d in Directory.GetDirectories(Pasta).OrderBy(x => x)) { var a = Path.Combine(d, "sessoes.tsv"); if (!File.Exists(a)) continue; var ss = File.ReadAllLines(a).Select(Sessao.De).Where(x => x != null).OrderByDescending(x => x.Inicio).ToList(); if (ss.Count == 0) continue; var n = Path.GetFileName(d);
      h.Append("<tr><td><a href='" + Uri.EscapeDataString(n) + "/desempenho.html'>" + Esc(n) + "</a></td><td>" + ss[0].Inicio.ToString("g") + "</td><td>" + ss.Count + "</td><td>" + V(ss[0].Fps, "0", "") + "</td><td>" + V(ss[0].CpuPico, "0", "%") + "</td></tr>"); }
    h.Append("</table></body></html>"); File.WriteAllText(Path.Combine(Pasta, "index.html"), h.ToString(), Encoding.UTF8);
  }
}
