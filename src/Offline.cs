// Modo offline embutido, a mesma tecnica do Deceive (github.com/molenzwiebel/Deceive, GPL-3.0), reescrita aqui:
//  1. o Riot Client abre com --client-config-url apontando para um proxy local; ele busca a configuracao verdadeira
//     na Riot e so troca o endereco do chat para este PC;
//  2. o chat passa por aqui (TLS dos dois lados) e so a SUA presenca e reescrita para "offline"; o resto passa intacto.
// Nada do jogo passa por aqui. Nao grava conversas nem tokens no registro.
// Certificado do chat local: "proprio" (gerado neste PC, pede chat.allow_bad_cert) ou "dominio" (o certificado publico
// que o projeto Deceive publica para deceive-localhost.molenzwiebel.xyz, que aponta para 127.0.0.1).
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Net; using System.Net.Security; using System.Net.Sockets;
using System.Security.Authentication; using System.Security.Cryptography; using System.Security.Cryptography.X509Certificates; using System.Text; using System.Threading; using System.Xml; using System.Xml.Linq;

static class ChatOffline {
  const string ConfigUrl = "https://clientconfig.rpg.riotgames.com", GeoPas = "https://riot-geo.pas.si.riotgames.com/pas/v1/service/chat";
  const string Dominio = "deceive-localhost.molenzwiebel.xyz", UrlCert = "https://mln.cx/deceive/localhost.pfx";
  static readonly string pasta = Pastas.Dados;
  static readonly string arqModo = Path.Combine(pasta, "offline_modo.txt"), arqChat = Path.Combine(pasta, "offline_chat.txt");
  public static int PortaConfig, PortaChat; static string chatHost; static int chatPorta; static X509Certificate2 cert; static string modo;
  static volatile bool ligado; static readonly object trava = new object(); static int reescritas;
  public static string Modo { get { try { var m = File.ReadAllText(arqModo).Trim(); if (m == "proprio" || m == "dominio") return m; } catch { } return "dominio"; } }
  static string HostLocal { get { return modo == "proprio" ? "127.0.0.1" : Dominio; } }

  // Liga os dois proxies (uma vez). Portas fixas quando possivel: se o programa reiniciar com o Riot Client aberto, ele reencontra o chat.
  public static string Ligar() {
    lock (trava) {
      if (ligado) return null;
      try { modo = Modo; cert = Certificado(); } catch (Exception e) { Registro.Nota("offline: certificado: {0}", e.Message); return L.T("Não consegui preparar o modo offline (certificado do chat): ", "Couldn't prepare offline mode (chat certificate): ") + e.Message; }
      foreach (var u in new[] { ConfigUrl, GeoPas }) ServicePointManager.FindServicePoint(new Uri(u)).ConnectionLimit = 32; // o Riot Client faz muitos pedidos de uma vez
      var lc = Ouvir(29151); var lh = Ouvir(29152); PortaConfig = ((IPEndPoint)lc.LocalEndpoint).Port; PortaChat = ((IPEndPoint)lh.LocalEndpoint).Port;
      try { var s = File.ReadAllText(arqChat).Split('|'); chatHost = s[0]; chatPorta = int.Parse(s[1]); } catch { }
      new Thread(() => Aceitar(lc, AtenderConfig)) { IsBackground = true, Name = "offline config" }.Start();
      new Thread(() => Aceitar(lh, AtenderChat)) { IsBackground = true, Name = "offline chat" }.Start();
      ligado = true; Registro.Nota("offline ligado (certificado {0}); portas {1}/{2}", modo, PortaConfig, PortaChat); return null;
    }
  }
  static TcpListener Ouvir(int preferida) { try { var l = new TcpListener(IPAddress.Loopback, preferida); l.Start(); return l; } catch { var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); return l; } }
  static void Aceitar(TcpListener l, Action<TcpClient> atender) { while (true) { try { var c = l.AcceptTcpClient(); new Thread(() => atender(c)) { IsBackground = true }.Start(); } catch (Exception e) { Registro.Nota("offline: aceitar: {0}", e.Message); Thread.Sleep(1000); } } }
  public static string Argumento { get { return "--client-config-url=\"http://127.0.0.1:" + PortaConfig + "\""; } }
  // O Riot Client aberto passa por este proxy (e nao por outro, como um Deceive)?
  public static bool RiotPassaPorAqui() {
    if (!ligado) return false;
    try { using (var b = new System.Management.ManagementObjectSearcher("SELECT CommandLine FROM Win32_Process WHERE Name='RiotClientServices.exe'")) foreach (System.Management.ManagementObject o in b.Get()) { var l = o["CommandLine"] as string; if (l != null && l.Contains("127.0.0.1:" + PortaConfig + "\"")) return true; } } catch { }
    return false;
  }

  // ---------- certificado do chat local ----------
  static X509Certificate2 Certificado() {
    Directory.CreateDirectory(pasta);
    if (modo == "proprio") {
      var f = Path.Combine(pasta, "chat_proprio.pfx");
      if (!File.Exists(f)) {
        using (var rsa = new RSACng(2048)) {
          var req = new CertificateRequest("CN=127.0.0.1", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
          var san = new SubjectAlternativeNameBuilder(); san.AddIpAddress(IPAddress.Loopback); san.AddDnsName("localhost"); req.CertificateExtensions.Add(san.Build());
          req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") }, false));
          using (var c = req.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddYears(5))) File.WriteAllBytes(f, c.Export(X509ContentType.Pfx, "chat"));
        }
      }
      return new X509Certificate2(f, "chat", X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet);
    }
    var d = Path.Combine(pasta, "chat_dominio.pfx"); X509Certificate2 x = null;
    try { if (File.Exists(d)) { x = new X509Certificate2(d, "", X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet); if (x.NotAfter < DateTime.Now.AddDays(20)) x = null; } } catch { x = null; }
    if (x == null) { // vale por alguns meses; o arquivo e publico (o mesmo que o Deceive baixa)
      ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
      var q = (HttpWebRequest)WebRequest.Create(UrlCert); q.Proxy = null; q.UserAgent = "GameToolsLauncher"; q.Timeout = 15000;
      using (var r = q.GetResponse()) using (var s = r.GetResponseStream()) using (var m = new MemoryStream()) { s.CopyTo(m); File.WriteAllBytes(d, m.ToArray()); }
      x = new X509Certificate2(d, "", X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet); Registro.Nota("offline: certificado do chat baixado, vale ate {0:dd/MM/yyyy}", x.NotAfter);
    }
    try { if (!Dns.GetHostAddresses(Dominio).Any(a => a.ToString() == "127.0.0.1")) Registro.Nota("offline: AVISO {0} nao aponta para 127.0.0.1 neste DNS", Dominio); } catch (Exception e) { Registro.Nota("offline: DNS de {0}: {1}", Dominio, e.Message); }
    return x;
  }

  // ---------- 1. configuracao: busca na Riot e troca so o endereco do chat ----------
  static void AtenderConfig(TcpClient c) {
    try { using (c) using (var s = c.GetStream()) {
      s.ReadTimeout = 20000; string linha; var cab = LerCabecalho(s, out linha); if (linha == null) return;
      var partes = linha.Split(' '); string caminho = partes.Length > 1 ? partes[1] : "/";
      int codigo; string corpo = Buscar(ConfigUrl + caminho, cab, out codigo);
      if (codigo >= 200 && codigo < 300) corpo = Reescrever(corpo, cab); else Registro.Nota("offline: configuracao {0} -> {1}", caminho.Split('?')[0], codigo);
      var b = Encoding.UTF8.GetBytes(corpo ?? "");
      var r = Encoding.ASCII.GetBytes("HTTP/1.1 " + codigo + " " + (codigo == 200 ? "OK" : "Status") + "\r\nContent-Type: application/json\r\nContent-Length: " + b.Length + "\r\nConnection: close\r\n\r\n");
      s.Write(r, 0, r.Length); s.Write(b, 0, b.Length); s.Flush();
    } } catch (Exception e) { Registro.Nota("offline: config: {0}", e.Message); }
  }
  static Dictionary<string, string> LerCabecalho(Stream s, out string linha) {
    var buf = new List<byte>(); int b; linha = null;
    while ((b = s.ReadByte()) >= 0) { buf.Add((byte)b); int n = buf.Count; if (n >= 4 && buf[n - 4] == 13 && buf[n - 3] == 10 && buf[n - 2] == 13 && buf[n - 1] == 10) break; if (n > 65536) return null; }
    var linhas = Encoding.ASCII.GetString(buf.ToArray()).Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries); if (linhas.Length == 0) return null;
    linha = linhas[0]; var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    foreach (var l in linhas.Skip(1)) { int i = l.IndexOf(':'); if (i > 0) d[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim(); }
    return d;
  }
  static string Buscar(string url, Dictionary<string, string> cab, out int codigo) {
    ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
    for (int tentativa = 1; ; tentativa++) { // a Riot as vezes demora: 60 s e uma segunda tentativa antes de devolver erro ao Riot Client
    var q = (HttpWebRequest)WebRequest.Create(url); q.Proxy = null; q.Timeout = 60000; q.ReadWriteTimeout = 60000; q.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
    string v; if (cab.TryGetValue("User-Agent", out v)) q.UserAgent = v; if (cab.TryGetValue("X-Riot-Entitlements-JWT", out v)) q.Headers["X-Riot-Entitlements-JWT"] = v; if (cab.TryGetValue("Authorization", out v)) q.Headers["Authorization"] = v;
    HttpWebResponse h; try { h = (HttpWebResponse)q.GetResponse(); } catch (WebException e) { h = e.Response as HttpWebResponse; if (h == null) { Registro.Nota("offline: {0} falhou ({1}a tentativa): {2}", new Uri(url).Host, tentativa, e.Message); if (tentativa < 2) continue; codigo = 502; return ""; } }
    using (h) using (var r = new StreamReader(h.GetResponseStream(), Encoding.UTF8)) { codigo = (int)h.StatusCode; return r.ReadToEnd(); }
    }
  }
  static string Reescrever(string corpo, Dictionary<string, string> cab) {
    var o = J.Ler(corpo) as Dictionary<string, object>; if (o == null) return corpo;
    string host = null; int porta = 0; object v;
    if (o.TryGetValue("chat.host", out v)) { host = v as string; o["chat.host"] = HostLocal; }
    if (o.TryGetValue("chat.port", out v)) { porta = Convert.ToInt32(v); o["chat.port"] = PortaChat; }
    var af = o.TryGetValue("chat.affinities", out v) ? v as Dictionary<string, object> : null;
    if (af != null) {
      object en; if (o.TryGetValue("chat.affinity.enabled", out en) && en is bool && (bool)en) try { // o servidor de chat da sua regiao
        string aut; cab.TryGetValue("Authorization", out aut); var hd = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); if (aut != null) hd["Authorization"] = aut;
        int c; var jwt = Buscar(GeoPas, hd, out c).Split('.'); var p = jwt[1].Replace('-', '+').Replace('_', '/'); p += new string('=', (4 - p.Length % 4) % 4);
        var a = J.S(J.Ler(Encoding.UTF8.GetString(Convert.FromBase64String(p))), "affinity"); object h; if (a != "" && af.TryGetValue(a, out h)) host = h as string;
      } catch (Exception e) { Registro.Nota("offline: afinidade do chat: {0}", e.Message); }
      foreach (var k in af.Keys.ToList()) af[k] = HostLocal;
    }
    if (modo == "proprio") o["chat.allow_bad_cert.enabled"] = true;
    if (host != null && porta != 0 && (host != chatHost || porta != chatPorta)) { chatHost = host; chatPorta = porta; try { File.WriteAllText(arqChat, host + "|" + porta); } catch { } Registro.Nota("offline: chat da Riot em {0}:{1}", host, porta); }
    return J.Escrever(o);
  }

  // ---------- 2. chat: TLS dos dois lados; so a sua presenca muda ----------
  static void AtenderChat(TcpClient rc) {
    TcpClient srv = null;
    try {
      string host = chatHost; int porta = chatPorta; if (host == null) { Registro.Nota("offline: chat sem destino ainda"); rc.Close(); return; }
      var entrada = new SslStream(rc.GetStream(), false); try { entrada.AuthenticateAsServer(cert, false, SslProtocols.Tls12, false); } catch (Exception e) { throw new Exception("TLS com o Riot Client (certificado " + modo + ")", e); }
      srv = new TcpClient(host, porta); var saida = new SslStream(srv.GetStream(), false); saida.AuthenticateAsClient(host);
      Registro.Nota("offline: chat conectado pelo proxy"); Interlocked.Exchange(ref reescritas, 0);
      var t = new Thread(() => Bombear(saida, entrada, false)) { IsBackground = true }; t.Start();
      Bombear(entrada, saida, true);
    } catch (Exception e) { Registro.Nota("offline: chat: {0} / {1}", e.Message, e.GetBaseException().Message); }
    finally { try { rc.Close(); } catch { } try { if (srv != null) srv.Close(); } catch { } }
  }
  static void Bombear(Stream de, Stream para, bool doRiot) {
    var buf = new byte[16384]; var pendente = new MemoryStream();
    try {
      int n;
      while ((n = de.Read(buf, 0, buf.Length)) > 0) {
        if (doRiot && (pendente.Length > 0 || Contem(buf, n, "<presence"))) {
          pendente.Write(buf, 0, n); string r = Presenca(Encoding.UTF8.GetString(pendente.GetBuffer(), 0, (int)pendente.Length));
          if (r != null) { var b = Encoding.UTF8.GetBytes(r); para.Write(b, 0, b.Length); pendente.SetLength(0); }
          else if (pendente.Length > 262144) { para.Write(pendente.GetBuffer(), 0, (int)pendente.Length); pendente.SetLength(0); } // nunca prende a conversa
        } else para.Write(buf, 0, n);
        para.Flush();
      }
    } catch { }
    finally { try { de.Close(); } catch { } try { para.Close(); } catch { } }
  }
  static bool Contem(byte[] b, int n, string s) { var a = Encoding.ASCII.GetBytes(s); for (int i = 0; i + a.Length <= n; i++) { int k = 0; while (k < a.Length && b[i + k] == a[k]) k++; if (k == a.Length) return true; } return false; }
  // Devolve o trecho com a sua presenca trocada para offline, ou null se o trecho ainda esta incompleto.
  static string Presenca(string trecho) {
    XDocument x; try { x = XDocument.Parse("<xml>" + trecho + "</xml>", LoadOptions.PreserveWhitespace); } catch { return null; }
    foreach (var p in x.Root.Elements().ToList()) {
      if (p.Name != "presence") continue;
      if (p.Attribute("to") != null) continue; // presenca dirigida a uma sala (lobby, selecao de campeao): fica como esta, para o chat da sala funcionar
      var show = p.Element("show"); if (show != null) show.ReplaceNodes("offline");
      var st = p.Element("status"); if (st != null) st.Remove();
      var g = p.Element("games"); if (g != null) foreach (var j in new[] { "league_of_legends", "bacon", "lion", "keystone", "riot_client", "teamfighttactics", "valorant" }) { var e = g.Element(j); if (e != null) e.Remove(); }
      int n = Interlocked.Increment(ref reescritas); if (n == 1 || n % 50 == 0) Registro.Nota("offline: sua presenca saiu como offline ({0}a vez nesta conexao)", n);
    }
    var sb = new StringBuilder(); using (var w = XmlWriter.Create(sb, new XmlWriterSettings { OmitXmlDeclaration = true, Encoding = Encoding.UTF8, ConformanceLevel = ConformanceLevel.Fragment })) foreach (var n in x.Root.Nodes()) n.WriteTo(w);
    return sb.ToString();
  }
}
