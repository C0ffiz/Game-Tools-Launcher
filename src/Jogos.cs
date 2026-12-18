// Os jogos que o Game Tools Launcher abre: os da Riot que estao instalados (no estilo de cartoes do Deceive, so o nome nas cores de
// cada jogo, sem arte da Riot), a Steam sozinha e os jogos da Steam instalados, com a capa que a propria Steam guarda no PC.
using System; using System.Collections.Generic; using System.Drawing; using System.IO; using System.Linq; using System.Text.RegularExpressions; using Microsoft.Win32;

class Jogo {
  public string Id, Nome, Sobre, Titulo, Sub, SubEn, Produto, Processo, Steam, Capa, Pasta; public Color Fundo, Letra; public float Tamanho; public bool SteamCliente;
  public bool DaRiot { get { return Steam == null && !SteamCliente; } }
  public string Legenda { get { return L.En && SubEn != null ? SubEn : Sub; } }
}

static class Jogos {
  static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
  static readonly Jogo[] riot = {
    new Jogo { Id = "lol", Nome = "League of Legends", Sobre = "LEAGUE OF", Titulo = "LEGENDS", Produto = "league_of_legends", Processo = "LeagueClient", Fundo = C(9, 20, 40), Letra = C(200, 170, 110), Tamanho = 21 },
    new Jogo { Id = "valorant", Nome = "VALORANT", Titulo = "VALORANT", Produto = "valorant", Processo = "VALORANT-Win64-Shipping", Fundo = C(236, 232, 225), Letra = C(255, 70, 85), Tamanho = 21 },
    new Jogo { Id = "tft", Nome = "Teamfight Tactics", Sobre = "TEAMFIGHT", Titulo = "TACTICS", Produto = "teamfighttactics", Processo = "TFTClient-Win64-Shipping", Fundo = C(30, 20, 52), Letra = C(240, 178, 50), Tamanho = 19 },
    new Jogo { Id = "lor", Nome = "Legends of Runeterra", Sobre = "LEGENDS OF", Titulo = "RUNETERRA", Produto = "bacon", Processo = "LoR", Fundo = C(16, 32, 48), Letra = C(212, 178, 108), Tamanho = 18 },
    new Jogo { Id = "2xko", Nome = "2XKO", Titulo = "2XKO", Produto = "lion", Fundo = C(12, 12, 12), Letra = C(198, 244, 50), Tamanho = 26 },
    new Jogo { Id = "riot", Nome = "Riot Client", Titulo = "RIOT CLIENT", Sub = "só o client", SubEn = "client only", Produto = null, Fundo = C(209, 54, 57), Letra = Color.White, Tamanho = 17 },
  };
  static List<Jogo> todos; public static string SteamExe;
  public static List<Jogo> Todos { get { return todos ?? (todos = riot.Where(Instalado).Concat(DaSteam()).ToList()); } }
  public static Jogo Achar(string id) { return Todos.FirstOrDefault(j => j.Id == id) ?? riot.FirstOrDefault(j => j.Id == id); }

  // Instalado de verdade: a pasta que o Riot Client anota para o jogo existe (so a pasta de metadados nao basta).
  static bool Instalado(Jogo j) {
    if (j.Produto == null) return true;
    try { var y = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Riot Games\Metadata\" + j.Produto + ".live\\" + j.Produto + ".live.product_settings.yaml");
      var m = Regex.Match(File.ReadAllText(y), "product_install_full_path:\\s*\"?([^\"\\r\\n]+)"); return m.Success && Directory.Exists(m.Groups[1].Value.Trim().Replace('/', '\\')); } catch { return false; }
  }

  // Steam: as bibliotecas de libraryfolders.vdf e, em cada uma, os appmanifest de jogos instalados por inteiro.
  static readonly Regex ferramenta = new Regex("redistributable|steamworks|proton|steam linux runtime|steamvr|dedicated server|\\bsdk\\b|soundtrack|benchmark", RegexOptions.IgnoreCase);
  static IEnumerable<Jogo> DaSteam() {
    var l = new List<Jogo>(); string st = null;
    try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")) if (k != null) st = k.GetValue("SteamPath") as string; } catch { }
    if (string.IsNullOrEmpty(st)) return l; st = st.Replace('/', '\\');
    var exe = Path.Combine(st, "steam.exe"); if (File.Exists(exe)) { SteamExe = exe; l.Add(new Jogo { Id = "steam", Nome = "Steam", Titulo = "STEAM", Sub = "só o client", SubEn = "client only", SteamCliente = true, Fundo = C(23, 29, 40), Letra = C(199, 213, 224), Tamanho = 20 }); }
    var libs = new List<string> { st };
    try { foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(st, @"steamapps\libraryfolders.vdf")), "\"path\"\\s*\"([^\"]+)\"")) libs.Add(m.Groups[1].Value.Replace("\\\\", "\\")); } catch { }
    var vistos = new HashSet<string>();
    foreach (var lib in libs.Distinct(StringComparer.OrdinalIgnoreCase)) {
      var sa = Path.Combine(lib, "steamapps"); if (!Directory.Exists(sa)) continue;
      foreach (var f in Directory.GetFiles(sa, "appmanifest_*.acf")) try {
        string t = File.ReadAllText(f), id = V(t, "appid"), nome = V(t, "name"); int est; int.TryParse(V(t, "StateFlags"), out est);
        if (id == "" || (est & 4) == 0 || ferramenta.IsMatch(nome) || !vistos.Add(id)) continue;
        l.Add(new Jogo { Id = "steam:" + id, Steam = id, Nome = nome, Titulo = nome, Sub = "Steam", Fundo = C(27, 40, 56), Letra = C(225, 232, 240), Tamanho = 12, Capa = Capa(st, id), Pasta = Path.Combine(sa, "common", V(t, "installdir")) });
      } catch { }
    }
    return l.OrderBy(j => j.SteamCliente ? "" : j.Nome, StringComparer.CurrentCultureIgnoreCase);
  }
  // ---------- que jogo esta aberto agora (para o modo jogo) ----------
  public class Aberto { public string Processo, Nome, Id; public bool Steam; }
  static readonly string[][] riotEmJogo = { new[] { "VALORANT-Win64-Shipping", "VALORANT", "valorant" }, new[] { "League of Legends", "League of Legends", "lol" }, new[] { "TFTClient-Win64-Shipping", "Teamfight Tactics", "tft" }, new[] { "LoR", "Legends of Runeterra", "lor" } };
  static volatile Dictionary<string, Jogo> exesSteam; // processo -> jogo
  static readonly Regex naoJogo = new Regex("crash|unins|setup|redist|dxsetup|dotnet|prereq|easyanticheat|battleye|beservice|dedicated|server|report|helper|updater|install|cefprocess|subprocess", RegexOptions.IgnoreCase);
  static readonly Regex pastaNao = new Regex("redist|directx|support|dotnet|easyanticheat|battleye|vcredist", RegexOptions.IgnoreCase);
  // Os executaveis de cada jogo da Steam (ate 3 pastas abaixo da pasta do jogo). Em segundo plano, uma vez.
  public static void PrepararExes() {
    var d = new Dictionary<string, Jogo>(StringComparer.OrdinalIgnoreCase);
    foreach (var j in Todos.Where(x => x.Steam != null && x.Pasta != null && Directory.Exists(x.Pasta))) try { Varrer(j.Pasta, 0, j, d); } catch { }
    exesSteam = d; Registro.Nota("modo jogo reconhece {0} executaveis de jogos da Steam", d.Count);
  }
  static void Varrer(string pasta, int nivel, Jogo j, Dictionary<string, Jogo> d) {
    foreach (var f in Directory.GetFiles(pasta, "*.exe")) { var n = Path.GetFileNameWithoutExtension(f); if (!naoJogo.IsMatch(n)) d[n] = j; }
    if (nivel < 3) foreach (var s in Directory.GetDirectories(pasta)) if (!pastaNao.IsMatch(Path.GetFileName(s))) Varrer(s, nivel + 1, j, d);
  }
  // jogos_extra.txt: um jogo por linha, "processo=Nome" (o processo sem .exe); # comenta.
  static readonly string arqExtra = Path.Combine(Pastas.Dados, "jogos_extra.txt"); static DateTime extraEm; static List<string[]> extra = new List<string[]>();
  static List<string[]> Extras() {
    try { var t = File.Exists(arqExtra) ? File.GetLastWriteTimeUtc(arqExtra) : DateTime.MinValue; if (t != extraEm) { extraEm = t; extra = t == DateTime.MinValue ? new List<string[]>() : File.ReadAllLines(arqExtra).Select(x => x.Trim()).Where(x => x != "" && !x.StartsWith("#")).Select(x => { var p = x.Split('='); var pr = p[0].Trim(); if (pr.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) pr = pr.Substring(0, pr.Length - 4); return new[] { pr, p.Length > 1 ? p[1].Trim() : pr }; }).ToList(); } } catch { }
    return extra;
  }
  // Jogos para os perfis "ao jogar": os jogaveis da Riot, os da Steam e os de jogos_extra.txt.
  public static List<string[]> ParaPerfis() { var l = Todos.Where(j => j.Produto != null || j.Steam != null).Select(j => new[] { j.Id, j.Nome }).ToList(); foreach (var x in Extras()) l.Add(new[] { "extra:" + x[0], x[1] }); return l; }
  public static Aberto Rodando(HashSet<string> nomes) {
    foreach (var r in riotEmJogo) if (nomes.Contains(r[0])) return new Aberto { Processo = r[0], Nome = r[1], Id = r[2] };
    var d = exesSteam; if (d != null) foreach (var kv in d) if (nomes.Contains(kv.Key)) return new Aberto { Processo = kv.Key, Nome = kv.Value.Nome, Id = kv.Value.Id, Steam = true };
    foreach (var x in Extras()) if (nomes.Contains(x[0])) return new Aberto { Processo = x[0], Nome = x[1], Id = "extra:" + x[0] };
    return null;
  }
  static string V(string t, string k) { var m = Regex.Match(t, "\"" + k + "\"\\s*\"([^\"]*)\""); return m.Success ? m.Groups[1].Value : ""; }
  static string Capa(string st, string id) {
    var c = Path.Combine(st, @"appcache\librarycache"); var f = Path.Combine(c, id + "_header.jpg"); if (File.Exists(f)) return f;
    var d = Path.Combine(c, id); if (!Directory.Exists(d)) return null;
    foreach (var n in new[] { "library_header.jpg", "header.jpg" }) { var x = Directory.GetFiles(d, n, SearchOption.AllDirectories).FirstOrDefault(); if (x != null) return x; }
    return null;
  }
}
