// Contas da Riot, no jeito do TcNo: o "manter conectado" do Riot Client fica em poucos arquivos; para trocar de conta,
// guarda os da conta em uso e poe os da escolhida, com o Riot Client fechado. Nenhuma senha passa por aqui.
// Cada conta e identificada pelo puuid (do id_token ou do cookie ssid) e nomeada pelo usuario de login, nao pelo nome no jogo:
// o nome vem do Riot Client quando a conta entra (fonte "api"); antes disso, do nome dado no TcNo ou do token. As copias ficam cifradas com a chave do seu usuario do Windows (DPAPI).
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Security.Cryptography; using System.Text; using System.Text.RegularExpressions; using System.Threading;

static class Contas {
  public class Conta { public string Id, Nome, RiotId, Hash = "", Fonte = "token"; public DateTime Uso; }
  static readonly string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
  public static readonly string Dados = Path.Combine(local, @"Riot Games\Riot Client\Data");
  public static readonly string Pasta = Path.Combine(Pastas.Dados, "contas");
  static readonly string indice = Path.Combine(Pasta, "contas.txt");
  static readonly string[] Yaml = { "RiotGamesPrivateSettings.yaml", "RiotClientPrivateSettings.yaml" }, Subpastas = { "Sessions", "Cookies" };
  static readonly byte[] sal = Encoding.ASCII.GetBytes("RiotLeve.contas.v1"); // nome da primeira versao; mudar tornaria as copias ja guardadas ilegiveis
  static readonly object trava = new object();
  static List<Conta> lista = new List<Conta>();
  public static volatile string EmUso; // puuid da sessao que esta no Riot Client agora (null = nenhuma)

  public static List<Conta> Todas { get { lock (trava) return lista.OrderBy(c => c.Nome, StringComparer.OrdinalIgnoreCase).ToList(); } }
  public static Conta Achar(string id) { lock (trava) return lista.FirstOrDefault(c => c.Id == id); }
  static string Arq(string id) { return Path.Combine(Pasta, id + ".bin"); }

  public static void Carregar() {
    var l = new List<Conta>();
    try { foreach (var x in File.ReadAllLines(indice)) { var c = x.Split('|'); if (c.Length >= 5 && File.Exists(Arq(c[0]))) l.Add(new Conta { Id = c[0], Nome = c[1], RiotId = c[2], Uso = new DateTime(long.Parse(c[3])), Hash = c[4], Fonte = c.Length > 5 ? c[5] : "token" }); } } catch { }
    lock (trava) lista = l;
    var d = NoDisco(); EmUso = d == null ? null : d.Id;
  }
  static void GravarIndice() { Directory.CreateDirectory(Pasta); File.WriteAllLines(indice, lista.Select(c => string.Join("|", c.Id, c.Nome, c.RiotId, c.Uso.Ticks, c.Hash, c.Fonte)).ToArray()); }

  // ---------- quem esta num arquivo de sessao ----------
  static string YamlDe(string dir) { return Yaml.Select(n => Path.Combine(dir, n)).Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault(); }
  public static Conta NoDisco() { var y = YamlDe(Dados); return y == null ? null : Identidade(y); }
  // Sem "manter conectado" o arquivo existe, mas sem o cookie ssid nem o id_token: nao ha o que guardar.
  public static Conta Identidade(string yaml) {
    string t; try { t = Encoding.UTF8.GetString(LerBytes(yaml)); } catch { return null; }
    var tk = Corpo(Regex.Match(t, @"id_token:\s*""?[A-Za-z0-9_\-]+\.([A-Za-z0-9_\-]+)\."));
    var ss = Corpo(Regex.Match(t, @"name:\s*""?ssid""?\s*\r?\n(?:[^\n]*\n){0,8}?\s*value:\s*""?[A-Za-z0-9_\-]+\.([A-Za-z0-9_\-]+)\."));
    string id = Campo(tk, "sub"); if (id == "") id = Campo(ss, "sub"); if (id == "") return null;
    string u = Campo(tk, "uname"), g = Campo(tk, "game_name"), tl = Campo(tk, "tag_line");
    return new Conta { Id = id, Nome = u != "" ? u : g, RiotId = g != "" ? g + "#" + tl : "" };
  }
  static string Corpo(Match m) { if (!m.Success) return ""; try { var b = m.Groups[1].Value.Replace('-', '+').Replace('_', '/'); return Encoding.UTF8.GetString(Convert.FromBase64String(b + new string('=', (4 - b.Length % 4) % 4))); } catch { return ""; } }
  static string Campo(string json, string n) { var x = Regex.Match(json, "\"" + n + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\""); try { return x.Success ? Regex.Unescape(x.Groups[1].Value) : ""; } catch { return x.Groups[1].Value; } }
  // O Riot Client diz o usuario de login da conta conectada (/rso-auth/v1/authorization/userinfo).
  public static bool ConfirmarNome(string id, string usuario) {
    if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(usuario)) return false;
    lock (trava) { var c = lista.FirstOrDefault(x => x.Id == id); if (c == null || (c.Nome == usuario && c.Fonte == "api")) return false;
      Registro.Nota("nome de login confirmado pelo Riot Client: {0}{1}", usuario, c.Nome != usuario ? " (era " + c.Nome + ")" : ""); c.Nome = usuario; c.Fonte = "api"; GravarIndice(); return true; }
  }
  public static bool PrecisaNome(string id) { var c = Achar(id); return c != null && c.Fonte != "api"; }

  // ---------- guardar e por de volta ----------
  static List<string> Arquivos(string dir) {
    var l = Yaml.Where(n => File.Exists(Path.Combine(dir, n))).ToList();
    foreach (var s in Subpastas) { var d = Path.Combine(dir, s); if (Directory.Exists(d)) l.AddRange(Directory.GetFiles(d, "*", SearchOption.AllDirectories).Select(f => f.Substring(dir.Length).TrimStart('\\'))); }
    return l;
  }
  static byte[] LerBytes(string f) { using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { var b = new byte[s.Length]; int n = 0, r; while (n < b.Length && (r = s.Read(b, n, b.Length - n)) > 0) n += r; return b; } }
  static byte[] Empacotar(string dir) {
    using (var ms = new MemoryStream()) using (var w = new BinaryWriter(ms, Encoding.UTF8)) {
      var l = Arquivos(dir); w.Write("RLV1"); w.Write(l.Count); foreach (var r in l) { var b = LerBytes(Path.Combine(dir, r)); w.Write(r); w.Write(b.Length); w.Write(b); }
      w.Flush(); return ms.ToArray();
    }
  }
  static Dictionary<string, byte[]> Desempacotar(byte[] p) {
    var d = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
    using (var r = new BinaryReader(new MemoryStream(p), Encoding.UTF8)) {
      if (r.ReadString() != "RLV1") throw new InvalidDataException("cópia desconhecida");
      int n = r.ReadInt32(); for (int i = 0; i < n; i++) { string k = r.ReadString(); var b = r.ReadBytes(r.ReadInt32());
        if (Path.IsPathRooted(k) || k.Contains("..") || !(Yaml.Contains(k, StringComparer.OrdinalIgnoreCase) || Subpastas.Any(s => k.StartsWith(s + "\\", StringComparison.OrdinalIgnoreCase)))) throw new InvalidDataException("caminho inválido na cópia");
        d[k] = b; }
    }
    return d;
  }
  static string Resumo(byte[] b) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(b), 0, 12).Replace("-", ""); }

  // Guarda a sessao que esta em 'dir' (o do Riot Client ou uma copia do TcNo). Devolve a conta, ou null se nao houver login guardado.
  public static Conta Guardar(string dir, bool emUso, string nome = null) {
    var y = YamlDe(dir); var id = y == null ? null : Identidade(y); if (id == null) return null;
    byte[] p; try { p = Empacotar(dir); } catch (Exception e) { Registro.Nota("nao consegui ler a sessao de {0}: {1}", id.Nome, e.Message); return null; }
    string h = Resumo(p);
    lock (trava) {
      var c = lista.FirstOrDefault(x => x.Id == id.Id);
      if (c == null || c.Hash != h || !File.Exists(Arq(id.Id))) {
        Directory.CreateDirectory(Pasta); string tmp = Arq(id.Id) + ".novo";
        File.WriteAllBytes(tmp, ProtectedData.Protect(p, sal, DataProtectionScope.CurrentUser));
        if (File.Exists(Arq(id.Id))) File.Replace(tmp, Arq(id.Id), null); else File.Move(tmp, Arq(id.Id));
        if (c == null) { c = id; if (nome != null) { c.Nome = nome; c.Fonte = "tcno"; } if (c.Nome == "") c.Nome = "conta " + c.Id.Substring(0, 6); lista.Add(c); Registro.Nota("conta nova guardada: {0}", c.Nome); }
        c.Hash = h;
      }
      if (c.Fonte == "token" && id.Nome != "") c.Nome = id.Nome; if (id.RiotId != "") c.RiotId = id.RiotId; if (emUso) c.Uso = DateTime.Now; GravarIndice();
      return c;
    }
  }
  static void Limpar() {
    foreach (var n in Yaml) { var f = Path.Combine(Dados, n); if (File.Exists(f)) File.Delete(f); }
    foreach (var s in Subpastas) { var d = Path.Combine(Dados, s); if (Directory.Exists(d)) foreach (var f in Directory.GetFiles(d, "*", SearchOption.AllDirectories)) File.Delete(f); }
  }
  static void Restaurar(string id) {
    var d = Desempacotar(ProtectedData.Unprotect(File.ReadAllBytes(Arq(id)), sal, DataProtectionScope.CurrentUser)); // le tudo antes de apagar qualquer coisa
    Limpar(); foreach (var kv in d) { var f = Path.Combine(Dados, kv.Key); Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllBytes(f, kv.Value); }
  }
  public static void Esquecer(string id) { lock (trava) { lista.RemoveAll(c => c.Id == id); try { File.Delete(Arq(id)); } catch { } GravarIndice(); } }

  // ---------- trocar ----------
  // Fecha o que usa a conta (Riot Client e o client do LoL parado no menu). Recusa com jogo aberto, fila ou selecao.
  public static string Liberar(Action<string> passo) {
    if (Motor.Aberto("VALORANT-Win64-Shipping")) return L.T("Feche o VALORANT antes de trocar de conta.", "Close VALORANT before switching accounts.");
    if (Motor.Aberto("League of Legends")) return L.T("Há uma partida de LoL aberta. Troque de conta depois dela.", "A LoL match is open. Switch accounts after it.");
    if (Motor.Aberto("LoR")) return L.T("Feche o Legends of Runeterra antes de trocar de conta.", "Close Legends of Runeterra before switching accounts.");
    if (Motor.Aberto("TFTClient-Win64-Shipping")) return L.T("Feche o Teamfight Tactics antes de trocar de conta.", "Close Teamfight Tactics before switching accounts.");
    if (Motor.Aberto("LeagueClient")) {
      string f = (Lcu.Chamar("GET", "/lol-gameflow/v1/gameflow-phase", null, 4000).Dados as string) ?? "";
      if (f != "" && f != "None" && f != "Lobby") return L.T("O LoL está em \"" + Lol.Descreve(f) + "\". Troque de conta depois.", "LoL is in \"" + Lol.Descreve(f) + "\". Switch accounts afterwards.");
      passo(L.T("Fechando o LoL...", "Closing LoL...")); Motor.Fechar(); var s = Stopwatch.StartNew(); while (Motor.Aberto("LeagueClient") && s.ElapsedMilliseconds < 10000) Thread.Sleep(300);
      foreach (var n in new[] { "LeagueClientUx", "LeagueClientUxRender", "LeagueClient" }) Motor.Matar(n);
    }
    if (Motor.Aberto("RiotClientServices") || Motor.Aberto("Riot Client")) { passo(L.T("Fechando o Riot Client...", "Closing the Riot Client...")); if (!Motor.FecharRiotClient()) return L.T("O Riot Client não fechou. Tente de novo.", "The Riot Client didn't close. Try again."); }
    return null;
  }
  public static string Trocar(string id, Action<string> passo) {
    var alvo = Achar(id); if (alvo == null) return L.T("Essa conta não está mais guardada.", "That account is no longer saved.");
    string e = Liberar(passo); if (e != null) return e;
    var atual = Guardar(Dados, false); // com o que o Riot Client gravou ao sair
    if (atual == null && NoDisco() != null) return L.T("Não consegui guardar a conta em uso; nada foi trocado.", "Couldn't save the account in use; nothing was switched.");
    passo(L.T("Entrando em ", "Signing in to ") + alvo.Nome + "...");
    try { Restaurar(id); } catch (Exception x) { Registro.Nota("troca falhou: {0}", x.Message); if (atual != null) try { Restaurar(atual.Id); } catch { } return L.T("Não consegui trocar de conta: ", "Couldn't switch accounts: ") + x.Message; }
    lock (trava) { alvo.Uso = DateTime.Now; GravarIndice(); }
    EmUso = id; Registro.Nota("conta trocada: {0} -> {1}", atual == null ? "(nenhuma)" : atual.Nome, alvo.Nome); return null;
  }
  // Para entrar numa conta nova: guarda a atual e deixa o Riot Client sem conta. O login novo e guardado sozinho por Vigiar.
  public static string Nova(Action<string> passo) {
    string e = Liberar(passo); if (e != null) return e;
    var atual = Guardar(Dados, false); if (atual == null && NoDisco() != null) return L.T("Não consegui guardar a conta em uso; nada foi feito.", "Couldn't save the account in use; nothing was done.");
    try { Limpar(); } catch (Exception x) { return L.T("Não consegui limpar a sessão: ", "Couldn't clear the session: ") + x.Message; }
    EmUso = null; Registro.Nota("sessao limpa para entrar numa conta nova"); return null;
  }

  // ---------- vigia: login novo ou sessao renovada pelo Riot Client ----------
  static DateTime visto = DateTime.MinValue;
  public static bool Vigiar() {
    var y = YamlDe(Dados); var t = y == null ? DateTime.MinValue : File.GetLastWriteTimeUtc(y);
    if (t == visto || (DateTime.UtcNow - t).TotalSeconds < 2) return false; // espera o arquivo assentar
    visto = t; string antes = EmUso; int n; lock (trava) n = lista.Count;
    Conta c = null; try { c = Guardar(Dados, true); } catch (Exception e) { Registro.Nota("vigia de contas: {0}", e.Message); }
    EmUso = c == null ? null : c.Id; int m; lock (trava) m = lista.Count;
    return EmUso != antes || m != n;
  }

  // ---------- trazer as contas do TcNo (uma vez) ----------
  public static int ImportarTcNo() {
    string raiz = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"TcNo Account Switcher\LoginCache\Riot Games"); int n = 0;
    if (!Directory.Exists(raiz)) return 0;
    foreach (var d in Directory.GetDirectories(raiz))
      foreach (var dir in new[] { Path.Combine(d, "RiotClientPrivateSettings.yaml"), Path.Combine(d, "Data"), d }) { // formato antigo e novo do TcNo
        var y = Directory.Exists(dir) ? YamlDe(dir) : null; if (y == null) continue;
        var id = Identidade(y); if (id == null || Achar(id.Id) != null) break;
        try { if (Guardar(dir, false, Path.GetFileName(d)) != null) n++; } catch (Exception e) { Registro.Nota("TcNo {0}: {1}", Path.GetFileName(d), e.Message); }
        break;
      }
    Registro.Nota("contas trazidas do TcNo: {0}", n); return n;
  }
}
