// Medidor ao vivo da rede: do PC ate o roteador (o trecho do Wi-Fi, do cabo ou do mesh) e ate a internet (o primeiro
// ponto da operadora). Ajuda a achar a melhor posicao do roteador ou do PC. So envia pings pequenos.
using System; using System.Collections.Generic; using System.Drawing; using System.IO; using System.Linq; using System.Net; using System.Net.NetworkInformation; using System.Net.Sockets; using System.Runtime.InteropServices; using System.Threading; using System.Windows.Forms;

// Para onde medir: o roteador da conexao que leva a internet e o primeiro endereco publico da rota (a operadora).
static class Rede {
  [DllImport("iphlpapi.dll")] static extern int GetBestInterface(uint destino, out uint indice);
  // O roteador (gateway) da placa que o Windows usa para chegar na internet; sem ela, o de qualquer placa ligada.
  public static string Roteador() {
    try {
      uint idx; bool tem = GetBestInterface(BitConverter.ToUInt32(IPAddress.Parse("1.1.1.1").GetAddressBytes(), 0), out idx) == 0;
      var placas = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback).ToList();
      Func<NetworkInterface, string> gw = n => { try { return n.GetIPProperties().GatewayAddresses.Select(g => g.Address).Where(a => a.AddressFamily == AddressFamily.InterNetwork && !a.Equals(IPAddress.Any)).Select(a => a.ToString()).FirstOrDefault(); } catch { return null; } };
      Func<NetworkInterface, int> indice = n => { try { var p = n.GetIPProperties().GetIPv4Properties(); return p == null ? -1 : p.Index; } catch { return -1; } };
      if (tem) foreach (var n in placas) if (indice(n) == idx) { var g = gw(n); if (g != null) return g; }
      foreach (var n in placas.OrderBy(n => n.NetworkInterfaceType == NetworkInterfaceType.Ethernet || n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? 0 : 1)) { var g = gw(n); if (g != null) return g; }
    } catch { }
    return null;
  }
  // Primeiro endereco publico no caminho ate a internet (descoberto em segundo plano; ate la, null).
  static string internet; static DateTime internetEm = DateTime.MinValue; static int buscando;
  public static string Internet() {
    if ((internet == null || (DateTime.Now - internetEm).TotalMinutes > 30) && Interlocked.Exchange(ref buscando, 1) == 0)
      ThreadPool.QueueUserWorkItem(_ => { try { var a = PrimeiroPublico(); if (a != null) { internet = a; internetEm = DateTime.Now; } } finally { buscando = 0; } });
    return internet;
  }
  static string PrimeiroPublico() {
    using (var p = new Ping()) for (int ttl = 1; ttl <= 12; ttl++) try {
      var r = p.Send("1.1.1.1", 1000, new byte[32], new PingOptions(ttl, true));
      if (r.Address != null && (r.Status == IPStatus.TtlExpired || r.Status == IPStatus.Success) && Publico(r.Address)) return r.Address.ToString();
      if (r.Status == IPStatus.Success) return "1.1.1.1";
    } catch { }
    return "1.1.1.1";
  }
  static bool Publico(IPAddress a) {
    if (a.AddressFamily != AddressFamily.InterNetwork) return false; var b = a.GetAddressBytes();
    return !(b[0] == 10 || b[0] == 127 || b[0] == 0 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 100 && b[1] >= 64 && b[1] <= 127) || (b[0] == 169 && b[1] == 254));
  }
}

static class MedidorRede {
  class Medida { public readonly List<double> V = new List<double>(); public int Perdidos; public bool Ocupado; public readonly Ping P = new Ping(); public readonly System.Diagnostics.Stopwatch Sw = new System.Diagnostics.Stopwatch();
    public double Q(double x) { var o = V.OrderBy(z => z).ToList(); return o[Math.Min(o.Count - 1, (int)(o.Count * x))]; }
    public double Acima(double ms) { int t = V.Count + Perdidos; return t == 0 ? 0 : 100.0 * (V.Count(z => z > ms) + Perdidos) / t; } }

  public static void Abrir(string pasta) {
    string roteador = Rede.Roteador(); Rede.Internet();
    string titulo = L.T("Medidor de rede", "Network meter");
    if (roteador == null) { MessageBox.Show(L.T("Não encontrei o roteador. Confira se o PC está conectado.", "Couldn't find the router. Check that the PC is connected."), titulo); return; }
    var f = new Form { Text = titulo, ClientSize = new Size(580, 440), FormBorderStyle = FormBorderStyle.FixedSingle, MaximizeBox = false, StartPosition = FormStartPosition.CenterScreen, TopMost = true, Font = new Font("Segoe UI", 10f), BackColor = Color.White, ForeColor = Color.FromArgb(32, 32, 32) };
    Func<string, float, FontStyle, int, int, Label> lb = (tx, tam, est, y, h) => { var l = new Label { Text = tx, Font = new Font("Segoe UI", tam, est), Bounds = new Rectangle(22, y, 536, h) }; f.Controls.Add(l); return l; };
    lb(L.T("Do seu PC até o roteador (", "From your PC to the router (") + roteador + ")", 12f, FontStyle.Bold, 16, 28); var grande = lb(L.T("medindo...", "measuring..."), 30f, FontStyle.Bold, 44, 58); var detalhe = lb("", 10f, FontStyle.Regular, 106, 48); var nota = lb("", 11f, FontStyle.Bold, 156, 26);
    var net = lb(L.T("Até a internet: medindo...", "To the internet: measuring..."), 10f, FontStyle.Regular, 186, 24);
    lb(L.T("Mude o roteador ou o PC de lugar, espere 60 segundos e clique em Salvar posição para comparar.", "Move the router or the PC, wait 60 seconds and click Save position to compare."), 9.5f, FontStyle.Regular, 214, 40);
    var lista = new ListView { View = View.Details, FullRowSelect = true, Bounds = new Rectangle(22, 256, 536, 128), HeaderStyle = ColumnHeaderStyle.Nonclickable };
    var colunas = new[] { L.T("Posição", "Position"), L.T("Típico", "Typical"), L.T("Picos (1%)", "Spikes (1%)"), L.T("Pior", "Worst"), L.T("Acima de 10 ms", "Above 10 ms"), "Internet" }; var larguras = new[] { 130, 72, 90, 70, 104, 66 };
    for (int i = 0; i < colunas.Length; i++) lista.Columns.Add(colunas[i], larguras[i]); f.Controls.Add(lista);
    var salvar = new Button { Text = L.T("Salvar posição", "Save position"), Bounds = new Rectangle(22, 394, 140, 32), Enabled = false }; var zerar = new Button { Text = L.T("Recomeçar", "Restart"), Bounds = new Rectangle(170, 394, 110, 32) }; f.Controls.Add(salvar); f.Controls.Add(zerar);
    string arq = Path.Combine(pasta, "medidas_rede.csv"); try { if (File.Exists(arq)) foreach (var l in File.ReadAllLines(arq).Skip(1).Reverse().Take(4).Reverse()) lista.Items.Add(new ListViewItem(l.Split(';').Skip(1).ToArray())); } catch { }
    var casa = new Medida(); var fora = new Medida(); string alvoFora = null;
    Action mostrar = () => {
      var v = casa.V; if (v.Count + casa.Perdidos < 10) return;
      if (v.Count == 0) { grande.Text = L.T("sem resposta", "no reply"); nota.Text = L.T("O roteador não responde a ping: este medidor não serve com ele.", "The router doesn't answer pings: this meter can't use it."); nota.ForeColor = Color.FromArgb(160, 100, 0); return; }
      double med = casa.Q(.5), p99 = casa.Q(.99), alto = casa.Acima(10); salvar.Enabled = v.Count >= 500;
      grande.Text = med.ToString("0.0") + " ms"; detalhe.Text = string.Format(L.T("Picos (1% piores): {0:0.0} ms     Pior: {1:0.0} ms\nAcima de 10 ms: {2:0.0}%     Perdidos: {3}     Medidas: {4}", "Spikes (worst 1%): {0:0.0} ms     Worst: {1:0.0} ms\nAbove 10 ms: {2:0.0}%     Lost: {3}     Samples: {4}"), p99, v.Max(), alto, casa.Perdidos, v.Count);
      bool bom = p99 < 5 && alto < .3, medio = p99 < 12 && alto < 1.5; nota.Text = v.Count < 500 ? L.T("Medindo, aguarde...", "Measuring, please wait...") : bom ? L.T("Ótimo: estável", "Great: stable") : medio ? L.T("Aceitável: alguns picos", "OK: some spikes") : L.T("Ruim: oscilando", "Poor: unstable"); nota.ForeColor = v.Count < 500 ? Color.Gray : bom ? Color.FromArgb(25, 125, 65) : medio ? Color.FromArgb(160, 100, 0) : Color.FromArgb(185, 35, 45);
      if (fora.V.Count >= 5) net.Text = string.Format(L.T("Até a internet ({0}): típico {1:0} ms, picos {2:0} ms, perdidos {3}", "To the internet ({0}): typical {1:0} ms, spikes {2:0} ms, lost {3}"), alvoFora, fora.Q(.5), fora.Q(.99), fora.Perdidos);
    };
    Action<Medida> ligar = m => m.P.PingCompleted += (o, e) => { double ms = m.Sw.Elapsed.TotalMilliseconds; m.Ocupado = false; if (e.Error == null && !e.Cancelled && e.Reply != null && e.Reply.Status == IPStatus.Success) m.V.Add(ms); else m.Perdidos++; if (m == casa && (m.V.Count + m.Perdidos) % 5 == 0) mostrar(); };
    ligar(casa); ligar(fora); int voltas = 0;
    Action<Medida, string> enviar = (m, alvo) => { if (m.Ocupado || alvo == null) return; m.Ocupado = true; m.Sw.Restart(); try { m.P.SendAsync(alvo, 900, new byte[200], null); } catch { m.Ocupado = false; m.Perdidos++; } };
    var t = new System.Windows.Forms.Timer { Interval = 100 }; t.Tick += delegate { enviar(casa, roteador); if (++voltas % 5 == 0) { if (alvoFora == null) alvoFora = Rede.Internet(); enviar(fora, alvoFora); } }; // internet: 2 por segundo
    zerar.Click += delegate { casa.V.Clear(); casa.Perdidos = 0; fora.V.Clear(); fora.Perdidos = 0; salvar.Enabled = false; grande.Text = L.T("medindo...", "measuring..."); detalhe.Text = nota.Text = ""; };
    salvar.Click += delegate {
      var c = new[] { L.T("Medida ", "Sample ") + (lista.Items.Count + 1) + " (" + DateTime.Now.ToString("HH:mm") + ")", casa.Q(.5).ToString("0.0") + " ms", casa.Q(.99).ToString("0.0") + " ms", casa.V.Max().ToString("0.0") + " ms", casa.Acima(10).ToString("0.0") + "%", fora.V.Count > 0 ? fora.Q(.5).ToString("0") + " ms" : "" };
      lista.Items.Add(new ListViewItem(c));
      try { Directory.CreateDirectory(pasta); if (!File.Exists(arq)) File.WriteAllText(arq, "data;posicao;tipico;picos;pior;acima10;internet\r\n"); File.AppendAllText(arq, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + ";" + string.Join(";", c) + "\r\n"); } catch { }
      zerar.PerformClick();
    };
    f.Shown += delegate { t.Start(); }; f.FormClosing += delegate { t.Stop(); }; Application.Run(f);
  }
}
