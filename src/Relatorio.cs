// Le os logs do VALORANT depois que o jogo fecha e guarda as estatisticas de cada partida.
// Somente leitura nos arquivos do jogo. Saida em dados\: rounds.csv, partidas.csv, amostras_*.csv e relatorio.html
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

class Amostra { public DateTime T; public double Total, Jogo, Vanguard; public long Livre; public bool Frente; public double Roteador = -1, Riot = -1; public string Res = ""; }

static class Relatorio
{
    class Round
    {
        public int N; public DateTime Fim; public Dictionary<string, double> M = new Dictionary<string, double>();
        public double V(string k) { double x; return M.TryGetValue(k, out x) ? x : 0; }
        public double Quadros { get { return V("Total Frames"); } }
        public double Ate(params string[] f) { return f.Sum(x => V("Game Thread Frames " + x + " fps")); }
        public double Abaixo30 { get { return Ate("Under 1", "Over 1", "Over 10", "Over 15"); } }
        public double Abaixo60 { get { return Abaixo30 + Ate("Over 30"); } }
        public double Congelados { get { return Ate("Under 1", "Over 1"); } }
        public bool Completo { get { return Quadros > 1000 && M.ContainsKey("System CPU Util(mean)"); } }
        public bool SegundoPlano { get { return Abaixo30 >= 100; } }       // limite de FPS em segundo plano, nao e travada
        public bool Vale { get { return Completo && !SegundoPlano; } }
    }
    class Partida
    {
        public DateTime Sessao, Ini, Fim; public double Carga, PingMax, Perda = -1, Recebe, Envia, PacotesS; public string Mapa = "?", Conta = "?", Falha = "", Tick = ""; public bool Refeita;
        public List<Round> R = new List<Round>(); public List<DateTime> Viradas = new List<DateTime>(); public List<KeyValuePair<DateTime, double>> Travadas = new List<KeyValuePair<DateTime, double>>(); public double MsVirada;
        public int Virada, Meio;
        public void Classificar()
        {
            foreach (var t in Travadas)
                if ((t.Key - Ini).TotalSeconds < 20) continue;                 // entrada na partida
                else if (Viradas.Any(v => (t.Key - v).TotalSeconds >= -2 && (t.Key - v).TotalSeconds < 12)) Virada++;
                else Meio++;
            var m = Viradas.Select(v => Travadas.Where(t => (t.Key - v).TotalSeconds >= -2 && (t.Key - v).TotalSeconds < 12).Select(t => t.Value).DefaultIfEmpty(0).Max()).OrderBy(x => x).ToList();
            MsVirada = m.Count == 0 ? 0 : m[m.Count / 2];
        }
    }
    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static readonly Dictionary<string, string> mapas = new Dictionary<string, string> { { "Duality", "Bind" }, { "Triad", "Haven" }, { "Bonsai", "Split" }, { "Port", "Icebox" }, { "Foxtrot", "Breeze" },
        { "Canyon", "Fracture" }, { "Pitt", "Pearl" }, { "Jam", "Lotus" }, { "Juliett", "Sunset" }, { "Infinity", "Abyss" }, { "Rook", "Corrode" } };
    static readonly Regex rxT = new Regex(@"^\[(\d{4}\.\d\d\.\d\d-\d\d\.\d\d\.\d\d):(\d{3})\]\[\s*(\d+)\]", RegexOptions.Compiled), rxM = new Regex(@"^\s+([A-Z][^:]+): ([\d.]+)\s*$", RegexOptions.Compiled);
    static string Cp(string cab, params object[] v) { return string.Join(";", v.Select(x => x is double ? ((double)x).ToString("0.###", C) : x is DateTime ? ((DateTime)x).ToString("yyyy-MM-dd HH:mm:ss") : Convert.ToString(x, C))); }

    /// Processa todo log ainda nao contabilizado. Devolve uma frase sobre a ultima partida nova, ou null se nao houve.
    // A queda em palavras: o codigo do VALORANT diz o que aconteceu, mas nao de quem foi a culpa.
    static string Queda(Partida p) {
        string r = p.Refeita ? L.T(" A partida foi refeita (alguém ficou ausente no começo); quem ficou ausente recebe penalidade da Riot.", " The match was remade (someone was away at the start); whoever was away gets a Riot penalty.") : "";
        if (p.Falha == "SessionRefreshFail") r += L.T(" A Riot encerrou a sessão (VAL 5)" + (p.Refeita ? ", junto com a penalidade." : "."), " Riot ended the session (VAL 5)" + (p.Refeita ? ", along with the penalty." : "."));
        else if (p.Falha == "VanguardFail") r += L.T(" O Vanguard encerrou a sessão.", " Vanguard ended the session.");
        else if (p.Falha != "") r += L.T(" O jogo caiu: ", " The game dropped: ") + p.Falha + ".";
        return r;
    }
    public static string Processar(string pastaDados, IEnumerable<string> pastasLog, List<Amostra> amostras, double aberturaS, DateTime clique, int trocas, bool jogoAberto)
    {
        Directory.CreateDirectory(pastaDados);
        string fs = Path.Combine(pastaDados, "sessoes.txt"), fr = Path.Combine(pastaDados, "rounds.csv"), fp = Path.Combine(pastaDados, "partidas.csv");
        var feitas = new HashSet<string>(File.Exists(fs) ? File.ReadAllLines(fs) : new string[0]);
        const string cabR = "sessao;partida;conta;mapa;round;fps;quadro_ms;gpu_ms;latencia_ms;trabalho_ms;folga_ms;cpu_total;cpu_jogo;ram_pct;ram_jogo_mb;quadros;abaixo30;abaixo60;congelados;segundo_plano;resolucao";
        const string cabP = "sessao;partida;fim;conta;mapa;carga_s;rounds;rounds_validos;fps;pior_fps;latencia_ms;gpu_ms;cpu_total;cpu_jogo;ram_pct;pct_abaixo60;travadas_virada;travadas_meio;virada_ms;perda_pct;recebe_kbs;envia_kbs;pacotes_s;ping_alerta_max;tick;falha;vanguard_cpu;ram_livre_min;abertura_s;trocas_janela;reflex;limites_fps;graficos;ping_mediana;ping_pior;ping_falhas_pct;roteador_pior";
        if (!File.Exists(fr)) File.WriteAllText(fr, cabR + "\r\n"); if (!File.Exists(fp)) File.WriteAllText(fp, cabP + "\r\n");
        var antigo = File.ReadAllLines(fp); var antR = File.ReadAllLines(fr); if (antR[0] != cabR) { antR[0] = cabR; File.WriteAllLines(fr, antR); }
        if (antigo[0] != cabP) { antigo[0] = cabP; File.WriteAllLines(fp, antigo); }      // colunas novas entram no fim
        var logs = pastasLog.Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, "ShooterGame*.log")).OrderBy(File.GetLastWriteTime).ToList();
        Partida ultima = null; bool temAtual = amostras != null && amostras.Count > 0;
        if (temAtual) File.WriteAllLines(Path.Combine(pastaDados, "amostras_" + amostras[0].T.ToString("yyyyMMdd_HHmmss") + ".csv"), new[] { "hora;cpu_total;cpu_jogo;cpu_vanguard;ram_livre_mb;jogo_na_frente;ping_roteador;ping_riot;resolucao" }.Concat(amostras.Select(x => Cp(null, x.T, x.Total, x.Jogo, x.Vanguard, (double)x.Livre, x.Frente ? 1 : 0, x.Roteador, x.Riot, x.Res))));
        var todas = Directory.GetFiles(pastaDados, "amostras_*.csv").SelectMany(a => Csv(a)).Select(d => new Amostra { T = DateTime.ParseExact(d["hora"], "yyyy-MM-dd HH:mm:ss", C), Vanguard = N(d, "cpu_vanguard"), Livre = (long)N(d, "ram_livre_mb"), Roteador = d.ContainsKey("ping_roteador") ? N(d, "ping_roteador") : -1, Riot = d.ContainsKey("ping_riot") ? N(d, "ping_riot") : -1, Res = d.ContainsKey("resolucao") ? d["resolucao"] : "" }).ToList();
        foreach (var f in logs)
        {
            if (jogoAberto && Path.GetFileName(f) == "ShooterGame.log") continue;       // ainda esta sendo escrito
            DateTime sessao; var ps = Ler(f, out sessao); string chave = sessao.ToString("yyyy-MM-dd HH:mm:ss"); if (sessao == DateTime.MinValue || !feitas.Add(chave)) continue;
            foreach (var p in ps)
            {
                p.Classificar(); var v = p.R.Where(r => r.Vale).ToList(); Func<string, double> md = k => v.Count == 0 ? 0 : v.Average(r => r.V(k)); double q = v.Sum(r => r.Quadros);
                var am = todas.Where(x => x.T >= p.Ini && x.T <= p.Fim).ToList(); bool atual = temAtual && am.Count > 0, abriuAgora = clique != DateTime.MinValue && sessao >= clique; var cfg = f == logs[logs.Count - 1] && (DateTime.Now - p.Fim).TotalHours < 2 ? Config(p.Conta) : new[] { "", "", "" };
                var pr = am.Where(x => x.Riot >= 0).Select(x => x.Riot).OrderBy(x => x).ToList(); var ok1 = pr.Where(x => x < 999).ToList(); var pc = am.Where(x => x.Roteador >= 0).Select(x => x.Roteador).ToList();
                File.AppendAllLines(fr, p.R.Where(r => r.Completo).Select(r => Cp(null, p.Sessao, p.Ini, p.Conta, p.Mapa, r.N, 1000 / r.V("Avg.Frametime (ms)"), r.V("Avg.Frametime (ms)"), r.V("GPU Time(mean)"), r.V("Avg. Engine Latency (ms)"), r.V("Avg. Work (ms)"), r.V("Avg. Slack (ms)"),
                    r.V("System CPU Util(mean)"), r.V("Valorant CPU Util(mean)"), r.V("System Memory Util(mean)"), r.V("Valorant Memory MB(mean)"), r.Quadros, r.Abaixo30, r.Abaixo60, r.Congelados, r.SegundoPlano ? 1 : 0, ResDoRound(p, r, am))));
                File.AppendAllText(fp, Cp(null, p.Sessao, p.Ini, p.Fim, p.Conta, p.Mapa, p.Carga, p.R.Count, v.Count, v.Count == 0 ? 0 : 1000 * q / v.Sum(r => r.Quadros * r.V("Avg.Frametime (ms)")), v.Count == 0 ? 0 : v.Min(r => 1000 / r.V("Avg.Frametime (ms)")),
                    md("Avg. Engine Latency (ms)"), md("GPU Time(mean)"), md("System CPU Util(mean)"), md("Valorant CPU Util(mean)"), md("System Memory Util(mean)"), q == 0 ? 0 : 100 * v.Sum(r => r.Abaixo60) / q, p.Virada, p.Meio, p.MsVirada, p.Perda, p.Recebe, p.Envia, p.PacotesS, p.PingMax, p.Tick, p.Falha,
                    am.Count == 0 ? -1.0 : am.Average(x => x.Vanguard), am.Count == 0 ? -1.0 : (double)am.Min(x => x.Livre), abriuAgora ? aberturaS : -1.0, atual ? trocas : -1, cfg[0], cfg[1], cfg[2],
                    ok1.Count == 0 ? -1.0 : ok1[ok1.Count / 2], ok1.Count == 0 ? -1.0 : ok1[ok1.Count - 1], pr.Count == 0 ? -1.0 : 100.0 * (pr.Count - ok1.Count) / pr.Count, pc.Count == 0 ? -1.0 : pc.Max()) + "\r\n");
                ultima = p;
            }
            File.AppendAllText(fs, chave + "\r\n");
        }
        Html(fp, fr, Path.Combine(pastaDados, "relatorio.html"));
        if (ultima == null) return null; var ok = ultima.R.Where(r => r.Vale).ToList();
        return string.Format("{0}: {1}{2} no meio do round.{3}", ultima.Mapa, ok.Count == 0 ? "" : (1000 * ok.Sum(r => r.Quadros) / ok.Sum(r => r.Quadros * r.V("Avg.Frametime (ms)"))).ToString("0") + " FPS, ", ultima.Meio == 0 ? "nenhuma travada" : ultima.Meio == 1 ? "1 travada" : ultima.Meio + " travadas", Queda(ultima));
    }

    static List<Partida> Ler(string f, out DateTime sessao)
    {
        sessao = DateTime.MinValue; var ps = new List<Partida>(); Partida p = null, ult = null; Round r = null; DateTime t = DateTime.MinValue, viagem = t, antes = t; int quadro = -1, qAntes = -1; string conta = "?", mapa = "?", tick = "";
        using (var sr = new StreamReader(new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)))
        {
            string l; while ((l = sr.ReadLine()) != null)
            {
                if (l.Length == 0) continue;
                if (l[0] != '[')
                {
                    Match m;
                    if (sessao == DateTime.MinValue && (m = Regex.Match(l, @"Log file open, (\d\d/\d\d/\d\d \d\d:\d\d:\d\d)")).Success) sessao = DateTime.ParseExact(m.Groups[1].Value, "MM/dd/yy HH:mm:ss", C);
                    else if ((m = Regex.Match(l, @"Round (\d+) Performance:")).Success) { r = new Round { N = int.Parse(m.Groups[1].Value), Fim = t }; if (p != null) p.R.Add(r); }
                    else if (r != null && (m = rxM.Match(l)).Success) { if (!r.M.ContainsKey(m.Groups[1].Value)) r.M[m.Groups[1].Value] = double.Parse(m.Groups[2].Value, C); }
                    else if (ult != null && l.Contains("->"))
                    {
                        if ((m = Regex.Match(l, @"InTotalPacketsLost: \d+ \(([\d.]+)%\)")).Success) ult.Perda = double.Parse(m.Groups[1].Value, C);
                        else if ((m = Regex.Match(l, @"InTotalPackets: (\d+)")).Success) ult.PacotesS = double.Parse(m.Groups[1].Value, C) / Math.Max(1, (ult.Fim - ult.Ini).TotalSeconds);
                        else if ((m = Regex.Match(l, @"(In|Out)TotalBytes: \d+ \(([\d.]+)/sec")).Success) { double k = double.Parse(m.Groups[2].Value, C) / 1024; if (m.Groups[1].Value == "In") ult.Recebe = k; else ult.Envia = k; }
                    }
                    continue;
                }
                var mt = rxT.Match(l); if (!mt.Success) continue;
                t = DateTime.SpecifyKind(DateTime.ParseExact(mt.Groups[1].Value, "yyyy.MM.dd-HH.mm.ss", C), DateTimeKind.Utc).ToLocalTime().AddMilliseconds(int.Parse(mt.Groups[2].Value)); quadro = int.Parse(mt.Groups[3].Value);
                if (p != null && qAntes >= 0) { double ms = (t - antes).TotalMilliseconds; if (ms >= 100 && ms < 5000 && (quadro - qAntes + 1000) % 1000 <= 1) p.Travadas.Add(new KeyValuePair<DateTime, double>(antes, ms)); }    // um unico quadro durou isso tudo
                antes = t; qAntes = quadro;
                if (conta == "?" && l.Contains("/sessions/")) { var m = Regex.Match(l, @"/sessions/([0-9a-f]{8})-"); if (m.Success) conta = m.Groups[1].Value; }
                if (l.Contains("Map Name: ")) { var m = Regex.Match(l, @"Map Name: (\w+) \| Changed: TRUE"); if (m.Success && m.Groups[1].Value != "Init" && m.Groups[1].Value != "MainMenuV2" && m.Groups[1].Value != "CharacterSelectPersistentLevel") { mapa = m.Groups[1].Value; if (mapas.ContainsKey(mapa)) mapa = mapas[mapa]; if (p != null) p.Mapa = mapa; } }
                else if (l.Contains("NetServerMaxTickRate")) { var m = Regex.Match(l, @"NetServerMaxTickRate: '([\d.]+)'"); if (m.Success) { tick = m.Groups[1].Value; if (p != null) p.Tick = tick; } }
                else if (l.Contains("Transitioning from"))
                {
                    if (l.Contains("to TransitionToInGame")) viagem = t;
                    else if (l.Contains("TransitionToInGame to InGame")) { ult = p = new Partida { Sessao = sessao, Ini = t, Fim = t, Carga = viagem == DateTime.MinValue ? 0 : (t - viagem).TotalSeconds, Mapa = mapa, Conta = conta, Tick = tick }; ps.Add(p); r = null; qAntes = -1; }
                    else if (l.Contains("from InGame to") && p != null) { p.Fim = t; p = null; }
                }
                else if (p != null && l.Contains("OnRoundEnded")) p.Viradas.Add(t);
                else if (p != null && l.Contains("Average Ping Threshold")) { var m = Regex.Match(l, @"Current: ([\d.]+)"); if (m.Success) p.PingMax = Math.Max(p.PingMax, double.Parse(m.Groups[1].Value, C)); }
                else if (ult != null && l.Contains("Marking Platform Faulted")) { var m = Regex.Match(l, @"Reason: (\w+)"); if (m.Success) ult.Falha = m.Groups[1].Value; }
                else if (ult != null && l.Contains("Match Ended: Completion State: 'Remake'")) ult.Refeita = true;
                if (p != null) p.Fim = t;
            }
        }
        foreach (var x in ps) if (x.Conta == "?") x.Conta = conta;
        return ps;
    }

    static string ResDoRound(Partida p, Round r, List<Amostra> am) { var ini = p.R.Where(x => x.Fim < r.Fim).Select(x => x.Fim).DefaultIfEmpty(p.Ini).Max(); var g = am.Where(x => x.T >= ini && x.T <= r.Fim && x.Res != "").GroupBy(x => x.Res).OrderByDescending(x => x.Count()).ToList(); return g.Count == 1 ? g[0].Key : ""; }       // round com troca no meio nao conta

    static string[] Config(string conta)
    {
        var s = new[] { "?", "?", "?" };
        try
        {
            var baseCfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"VALORANT\Saved\Config");
            var ini = Directory.GetDirectories(baseCfg, conta + "*").Select(d => Path.Combine(d, @"Windows\RiotUserSettings.ini")).FirstOrDefault(File.Exists); if (ini == null) return s; var tx = File.ReadAllText(ini);
            Func<string, string> g = k => { var m = Regex.Match(tx, "::" + k + @"=([^\r\n]+)"); return m.Success ? m.Groups[1].Value : "padrao"; };
            s[0] = g("NvidiaReflexLowLatencySetting"); s[1] = "menu " + g("MaxFramerateInMenu") + ", fundo " + g("MaxFramerateInBackground") + ", sempre " + g("MaxFramerateAlways");
            s[2] = "material " + g("MaterialQuality") + ", textura " + g("TextureQuality") + ", detalhe " + g("DetailQuality") + ", interface " + g("UIQuality");
        }
        catch { }
        return s;
    }

    // ---- pagina simples, so com tabelas ----
    static List<Dictionary<string, string>> Csv(string f) { var l = File.ReadAllLines(f); var c = l[0].Split(';'); return l.Skip(1).Where(x => x.Length > 0).Select(x => { var v = x.Split(';'); var d = new Dictionary<string, string>(); for (int i = 0; i < c.Length && i < v.Length; i++) d[c[i]] = v[i]; return d; }).ToList(); }
    static double N(Dictionary<string, string> d, string k) { double x; string s; return d.TryGetValue(k, out s) && double.TryParse(s, NumberStyles.Float, C, out x) ? x : 0; }
    static string Data(string s) { return DateTime.ParseExact(s, "yyyy-MM-dd HH:mm:ss", C).ToString("dd/MM 'às' HH:mm", C); }
    static string F(double v, string f) { return v < 0 ? "-" : v.ToString(f, new CultureInfo("pt-BR")); }
    static void Html(string fp, string fr, string saida)
    {
        var P = Csv(fp).OrderByDescending(d => d["partida"]).ToList(); var R = Csv(fr); var b = new StringBuilder(); Func<string, string> e = WebUtility.HtmlEncode;
        b.Append("<!DOCTYPE html><html lang=pt-BR><meta charset=utf-8><meta name=viewport content='width=device-width'><title>Relatório do Valorant</title><style>:root{color-scheme:light dark;--l:#8884}body{font:15px/1.5 'Segoe UI',sans-serif;max-width:1180px;margin:28px auto;padding:0 18px}h1{font-size:24px}h2{font-size:18px;margin-top:32px}.r{overflow-x:auto}table{border-collapse:collapse;width:100%}th,td{padding:6px 10px;border-bottom:1px solid var(--l);text-align:right;white-space:nowrap;font-variant-numeric:tabular-nums}th{font-weight:600}td:first-child{white-space:normal}td:first-child,th:first-child,td:nth-child(2),th:nth-child(2){text-align:left}table:first-of-type td:nth-child(2),table:first-of-type th:nth-child(2){min-width:90px}.n{opacity:.7}</style><h1>Relatório do Valorant</h1>");
        if (P.Count == 0) b.Append("<p>Nenhuma partida registrada ainda."); else
        {
            var u = P[0]; var ur = R.Where(x => x["partida"] == u["partida"]).ToList(); var ant = R.Where(x => string.CompareOrdinal(x["partida"], u["partida"]) < 0 && x["segundo_plano"] == "0").ToList();
            Func<string, double> md = k => { var v = ant.Select(x => N(x, k)).OrderBy(x => x).ToList(); return v.Count == 0 ? -1 : v[v.Count / 2]; };
            b.AppendFormat("<h2>Última partida: {0}, {1}</h2><p>Rounds: {2} ({3} para comparar; os demais tiveram o jogo em segundo plano). {4}<div class=r><table><tr><th>Estatística<th>Na partida<th>Mediana de antes ({5} rounds)", e(u["mapa"]), Data(u["partida"]), u["rounds"], u["rounds_validos"], u["falha"] == "" ? "Sem queda." : "<b>O jogo caiu: " + e(u["falha"]) + ".</b>", ant.Count);
            foreach (var x in new[] { new[] { "FPS médio", "fps", "0", "fps" }, new[] { "Latência do jogo (ms)", "latencia_ms", "0.0", "latencia_ms" }, new[] { "Tempo da GPU (ms)", "gpu_ms", "0.0", "gpu_ms" }, new[] { "Uso total da CPU (%)", "cpu_total", "0", "cpu_total" }, new[] { "RAM em uso (%)", "ram_pct", "0", "ram_pct" } })
                b.AppendFormat("<tr><td>{0}<td>{1}<td>{2}", x[0], N(u, "rounds_validos") == 0 ? "-" : F(N(u, x[1]), x[2]), F(md(x[3]), x[2]));
            foreach (var x in new[] { new[] { "Quadros abaixo de 60 FPS (%)", "pct_abaixo60", "0.00" }, new[] { "Travadas no meio do round (acima de 100 ms)", "travadas_meio", "0" }, new[] { "Congelamento típico na virada do round (ms)", "virada_ms", "0" }, new[] { "Perda de pacotes (%)", "perda_pct", "0.00" }, new[] { "Maior alerta de ping (0 = nenhum)", "ping_alerta_max", "0" }, new[] { "Ping até a rede da Riot, mediana (ms)", "ping_mediana", "0" }, new[] { "Pior ping até a rede da Riot (ms)", "ping_pior", "0" }, new[] { "Pior ping até o seu roteador (ms; 999 = sem resposta)", "roteador_pior", "0" }, new[] { "Uso do Vanguard (% de 1 núcleo)", "vanguard_cpu", "0" }, new[] { "Menor RAM livre (MB)", "ram_livre_min", "0" }, new[] { "Do atalho ao menu (s)", "abertura_s", "0" } })
                b.AppendFormat("<tr><td>{0}<td>{1}<td>", x[0], F(u.ContainsKey(x[1]) ? N(u, x[1]) : -1, x[2]));
            b.Append("</table></div>"); if (u["reflex"] != "") b.AppendFormat("<p class=n>Configuração: Reflex {0}; limites de FPS: {1}; gráficos: {2}.", e(u["reflex"]), e(u["limites_fps"]), e(u["graficos"]));
            b.Append("<h2>Rounds da última partida</h2><div class=r><table><tr><th>Round<th>Observação<th>FPS<th>Latência<th>GPU ms<th>CPU %<th>RAM %<th>Abaixo de 60 %");
            foreach (var x in ur) b.AppendFormat("<tr><td>{0}<td>{1}<td>{2}<td>{3}<td>{4}<td>{5}<td>{6}<td>{7}", N(x, "round") + 1, x["segundo_plano"] == "1" ? "jogo em segundo plano" : "", F(N(x, "fps"), "0"), F(N(x, "latencia_ms"), "0.0"), F(N(x, "gpu_ms"), "0.0"), F(N(x, "cpu_total"), "0"), F(N(x, "ram_pct"), "0"), F(100 * N(x, "abaixo60") / Math.Max(1, N(x, "quadros")), "0.00"));
            b.Append("</table></div><h2>Histórico</h2><div class=r><table><tr><th>Partida<th>Mapa<th>Conta<th>Rounds<th>FPS<th>Latência<th>GPU ms<th>CPU %<th>RAM %<th>Abaixo de 60 %<th>Travadas no meio<th>Virada ms<th>Perda %<th>Queda");
            foreach (var x in P.Take(40)) { bool v = N(x, "rounds_validos") > 0; b.AppendFormat("<tr><td>{0}<td>{1}<td>{2}<td>{3}<td>{4}<td>{5}<td>{6}<td>{7}<td>{8}<td>{9}<td>{10}<td>{11}<td>{12}<td>{13}", Data(x["partida"]), e(x["mapa"]), e(x["conta"].Substring(0, Math.Min(4, x["conta"].Length))), x["rounds"], v ? F(N(x, "fps"), "0") : "-", v ? F(N(x, "latencia_ms"), "0.0") : "-", v ? F(N(x, "gpu_ms"), "0.0") : "-", v ? F(N(x, "cpu_total"), "0") : "-", v ? F(N(x, "ram_pct"), "0") : "-", v ? F(N(x, "pct_abaixo60"), "0.00") : "-", x["travadas_meio"], F(N(x, "virada_ms"), "0"), F(N(x, "perda_pct"), "0.00"), e(x["falha"])); }
            b.Append("</table></div>");
        }
        File.WriteAllText(saida, b.ToString(), new UTF8Encoding(true));
    }
}
