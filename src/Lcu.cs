// Conversa com o motor oficial do LoL (LeagueClient.exe) pela API local dele.
// So fala com 127.0.0.1 e nao le a memoria de nada. (A limpeza da interface fica em Leve.cs e na pasta injecao.)
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Net; using System.Net.WebSockets; using System.Text; using System.Text.RegularExpressions; using System.Threading; using System.Web.Script.Serialization;

static class J {
  static readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 200 };
  public static object Ler(string s) { if (string.IsNullOrEmpty(s)) return null; try { return js.DeserializeObject(s); } catch { return null; } }
  public static string Escrever(object o) { return js.Serialize(o); }
  public static object V(object o, string caminho) {
    foreach (var p in caminho.Split('.')) { var d = o as Dictionary<string, object>; if (d == null) return null; if (!d.TryGetValue(p, out o)) return null; }
    return o;
  }
  public static string S(object o, string c) { var v = V(o, c); return v == null ? "" : v.ToString(); }
  public static long I(object o, string c) { var v = V(o, c); if (v == null) return 0; try { return Convert.ToInt64(v); } catch { return 0; } }
  public static bool B(object o, string c) { var v = V(o, c); return v is bool && (bool)v; }
  public static object[] L(object o, string c) { return (c == null ? o : V(o, c)) as object[] ?? new object[0]; }
}

class Resposta { public int Codigo; public string Texto = ""; public bool Ok { get { return Codigo >= 200 && Codigo < 300; } }
  public object Dados { get { return J.Ler(Texto); } }
  public string Erro { get { var m = J.S(Dados, "message"); return m != "" ? m : (Codigo == 0 ? "sem resposta do client" : "erro " + Codigo); } } }

static class Lcu {
  public static readonly string Pasta = AcharPasta();
  static string porta, auth; static volatile bool ligado; public static bool Ligado { get { return ligado; } }
  public static Action<bool> AoLigar; public static Action<string, object> AoEvento;
  static readonly string[] Assuntos = { "lol-gameflow_v1_gameflow-phase", "lol-login_v1_session" }; // so o que a bandeja usa

  static string AcharPasta() {
    try { var m = Regex.Match(File.ReadAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Riot Games\Metadata\league_of_legends.live\league_of_legends.live.product_settings.yaml")), "product_install_full_path:\\s*\"?([^\"\\r\\n]+)"); if (m.Success) return m.Groups[1].Value.Trim().Replace('/', '\\'); } catch { }
    return @"C:\Riot Games\League of Legends";
  }
  static bool LerTrava() {
    try { string t; using (var f = new FileStream(Path.Combine(Pasta, "lockfile"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var r = new StreamReader(f)) t = r.ReadToEnd();
      var p = t.Split(':'); if (p.Length < 5) return false;
      using (Process.GetProcessById(int.Parse(p[1]))) { }
      porta = p[2]; auth = "Basic " + Convert.ToBase64String(Encoding.ASCII.GetBytes("riot:" + p[3])); return true;
    } catch { return false; }
  }
  public static void Iniciar() {
    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12; ServicePointManager.Expect100Continue = false; ServicePointManager.DefaultConnectionLimit = 6; ServicePointManager.UseNagleAlgorithm = false;
    // O motor usa um certificado proprio da Riot; so e aceito para o proprio computador.
    ServicePointManager.ServerCertificateValidationCallback = (o, c, h, e) => { var r = o as HttpWebRequest; return e == System.Net.Security.SslPolicyErrors.None || (r != null && r.RequestUri.Host == "127.0.0.1"); }; // certificados validos passam normalmente
    var t = new Thread(Laco) { IsBackground = true, Name = "eventos" }; t.Start();
  }
  static void Laco() {
    var buf = new byte[32768];
    while (true) {
      if (LerTrava()) {
        try {
          using (var ws = new ClientWebSocket()) {
            ws.Options.AddSubProtocol("wamp"); ws.Options.SetRequestHeader("Authorization", auth); ws.Options.Proxy = null; ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(30);
            ws.ConnectAsync(new Uri("wss://127.0.0.1:" + porta + "/"), CancellationToken.None).Wait(8000);
            if (ws.State == WebSocketState.Open) {
              foreach (var a in Assuntos) ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes("[5,\"OnJsonApiEvent_" + a + "\"]")), WebSocketMessageType.Text, true, CancellationToken.None).Wait();
              ligado = true; if (AoLigar != null) AoLigar(true);
              var ms = new MemoryStream();
              while (ws.State == WebSocketState.Open) {
                ms.SetLength(0); WebSocketReceiveResult r;
                do { r = ws.ReceiveAsync(new ArraySegment<byte>(buf), CancellationToken.None).Result; ms.Write(buf, 0, r.Count); } while (!r.EndOfMessage);
                if (r.MessageType == WebSocketMessageType.Close) break; if (ms.Length < 5) continue;
                var v = J.Ler(Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length)) as object[]; if (v == null || v.Length < 3) continue;
                var ev = AoEvento; if (ev != null) ev(J.S(v[2], "uri"), J.S(v[2], "eventType") == "Delete" ? null : J.V(v[2], "data"));
              }
            }
          }
        } catch { }
        if (ligado) { ligado = false; if (AoLigar != null) AoLigar(false); }
      }
      Thread.Sleep(1000);
    }
  }
  static HttpWebRequest Pedido(string met, string url, int ms) { var q = (HttpWebRequest)WebRequest.Create("https://127.0.0.1:" + porta + url); q.Method = met; q.Proxy = null; q.Timeout = ms; q.ReadWriteTimeout = ms; q.Headers["Authorization"] = auth; q.Accept = "application/json"; return q; }
  public static Resposta Chamar(string met, string url, object corpo = null, int ms = 15000) {
    var r = new Resposta(); if (porta == null && !LerTrava()) return r; var sw = Stopwatch.StartNew();
    try {
      var q = Pedido(met, url, ms);
      if (met != "GET") { var b = corpo == null ? new byte[0] : Encoding.UTF8.GetBytes(J.Escrever(corpo)); if (b.Length > 0) q.ContentType = "application/json"; q.ContentLength = b.Length; using (var s = q.GetRequestStream()) s.Write(b, 0, b.Length); }
      HttpWebResponse h; try { h = (HttpWebResponse)q.GetResponse(); } catch (WebException e) { h = e.Response as HttpWebResponse; if (h == null) throw; }
      using (h) using (var l = new StreamReader(h.GetResponseStream(), Encoding.UTF8)) { r.Codigo = (int)h.StatusCode; r.Texto = l.ReadToEnd(); }
    } catch { }
    if (met != "GET" || sw.ElapsedMilliseconds > 400) Diario.Nota("{0} {1} -> {2} em {3} ms{4}", met, Regex.Replace(url, "[0-9a-f-]{30,}", "<id>"), r.Codigo, sw.ElapsedMilliseconds, r.Ok ? "" : " (" + r.Erro + ")");
    return r;
  }
  // Conversa com a API local do Riot Client (outra porta e outra senha, no lockfile dele).
  static string Riot(string met, string url, int limite) {
    string t; using (var f = new FileStream(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Riot Games\Riot Client\Config\lockfile"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var r = new StreamReader(f)) t = r.ReadToEnd();
    var p = t.Split(':'); var q = (HttpWebRequest)WebRequest.Create("https://127.0.0.1:" + p[2] + url); q.Method = met; q.Proxy = null; q.Timeout = limite; if (met != "GET") q.ContentLength = 0; q.Headers["Authorization"] = "Basic " + Convert.ToBase64String(Encoding.ASCII.GetBytes("riot:" + p[3]));
    using (var h = (HttpWebResponse)q.GetResponse()) using (var r = new StreamReader(h.GetResponseStream(), Encoding.UTF8)) return r.ReadToEnd();
  }
  public static string RiotGet(string url) { try { return Riot("GET", url, 4000); } catch { return null; } }
  // Pede ao Riot Client que se encerre.
  public static bool FecharRiotClient() { try { Riot("POST", "/process-control/v1/process/quit", 8000); return true; } catch (Exception e) { Diario.Nota("nao consegui fechar o Riot Client: {0}", e.Message); return false; } }
  // Estado da instalacao do LoL no Riot Client: "up_to_date" quando pode abrir; null se ele nao respondeu.
  public static string EstadoInstalacao() { try { var m = Regex.Match(Riot("GET", "/patch/v1/installs/league_of_legends.live/status", 4000), "\"state\":\"(\\w+)\""); return m.Success ? m.Groups[1].Value : null; } catch { return null; } }
  // Em que etapa o Riot Client esta antes de abrir o jogo ("Login", "LeagueRegionElection", "PatchStatus"...).
  public static string FaseRiot() { try { return Riot("GET", "/riot-client-lifecycle/v1/product-context-phase", 4000).Trim().Trim('"'); } catch { return null; } }
  public static byte[] Baixar(string url) { try { using (var h = Pedido("GET", url, 10000).GetResponse()) using (var s = h.GetResponseStream()) using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); } } catch { return null; } }
}

static class Diario {
  static readonly object trava = new object(); public static readonly string Pasta = Pastas.Lol;
  public static void Nota(string f, params object[] a) { try { lock (trava) { var p = Logs.Arquivo("League of Legends", "cliente.log"); var i = new FileInfo(p); if (i.Exists && i.Length > 1000000) i.Delete(); File.AppendAllText(p, DateTime.Now.ToString("dd/MM HH:mm:ss.fff ") + string.Format(f, a) + "\r\n"); } } catch { } }
}
