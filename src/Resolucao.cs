// Resolucoes esticadas na frequencia do monitor. A placa amplia a imagem; o monitor continua recebendo o sinal nativo
// (mesma ideia do painel da NVIDIA com escala na GPU). Trocar vale para qualquer placa (as resolucoes que o Windows ja
// oferece); criar uma nova usa a NVAPI oficial (so placas NVIDIA): testar -> conferir -> salvar, ou reverter.
using System; using System.Collections.Generic; using System.Linq; using System.Runtime.InteropServices; using System.Text; using System.Threading;

static class Resolucao
{
    // ---- Windows ----
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DEVMODE { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string nome; public ushort v, dv, tam, extra; public uint campos; public int px, py; public uint orient, saida; public short c1, c2, c3, c4, c5; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string form; public ushort lp; public uint bpp, w, h, flags, hz, a1, a2, a3, a4, a5, a6, a7, a8; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettingsExW(string d, int i, ref DEVMODE m, uint f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsExW(string d, ref DEVMODE m, IntPtr h, uint f, IntPtr p);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "ChangeDisplaySettingsExW")] static extern int VoltarPadrao(string d, IntPtr m, IntPtr h, uint f, IntPtr p);
    [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint f, out uint np, out uint nm);
    [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint f, ref uint np, byte[] p, ref uint nm, byte[] m, IntPtr t);
    static DEVMODE Novo() { var m = new DEVMODE(); m.tam = (ushort)Marshal.SizeOf(typeof(DEVMODE)); return m; }
    public static DEVMODE Atual() { var m = Novo(); EnumDisplaySettingsExW(null, -1, ref m, 0); return m; }
    public static DEVMODE Padrao() { var m = Novo(); EnumDisplaySettingsExW(null, -2, ref m, 0); return m; }
    public static List<DEVMODE> Modos() { var o = new List<DEVMODE>(); for (int i = 0; ; i++) { var m = Novo(); if (!EnumDisplaySettingsExW(null, i, ref m, 0)) return o; if (m.bpp == 32) o.Add(m); } }
    public static bool Existe(int w, int h, int hz) { return Modos().Any(m => m.w == w && m.h == h && m.hz == hz); }
    /// Troca temporaria (nao grava como padrao do Windows): 0 = ok
    public static int Aplicar(int w, int h, int hz)
    {
        int r = -99; foreach (uint esc in new uint[] { 1, 0 })       // 1 = esticar; 0 = padrao do driver (alguns modos so existem assim)
        { if (!Modos().Any(m => m.w == w && m.h == h && m.hz == hz && m.saida == esc)) continue; var d = Novo(); d.campos = 0x80000 | 0x100000 | 0x400000 | 0x40000 | 0x20000000; d.w = (uint)w; d.h = (uint)h; d.hz = (uint)hz; d.bpp = 32; d.saida = esc; r = ChangeDisplaySettingsExW(null, ref d, IntPtr.Zero, 0, IntPtr.Zero); if (r == 0) break; }
        return r;
    }
    public static void Nativa() { VoltarPadrao(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero); }
    // A resolucao nativa do monitor principal (a preferida pelo proprio monitor; senao, a maior que ele aceita) e a
    // frequencia em uso (a do Windows, se estiver na nativa; senao, a maior na nativa).
    static int natW, natH, natHz;
    static void LerNativa() {
        if (natW > 0) return; var l = Modos(); int[] pr = null; try { pr = Preferida(); } catch { }
        if (pr != null) { natW = pr[0]; natH = pr[1]; } else if (l.Count > 0) { var g = l.OrderByDescending(m => (long)m.w * m.h).First(); natW = (int)g.w; natH = (int)g.h; } else { natW = 1920; natH = 1080; }
        var p = Padrao(); var nas = l.Where(m => m.w == natW && m.h == natH).ToList(); natHz = p.w == natW && p.h == natH && p.hz > 1 ? (int)p.hz : nas.Count > 0 ? (int)nas.Max(m => m.hz) : 60;
    }
    [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(byte[] pacote);
    // Pergunta ao Windows a resolucao preferida (EDID) do monitor principal (o que tem a imagem na posicao 0,0).
    static int[] Preferida() {
        uint np, nm; if (GetDisplayConfigBufferSizes(2, out np, out nm) != 0 || np == 0) return null; var p = new byte[np * 72]; var m = new byte[nm * 64]; if (QueryDisplayConfig(2, ref np, p, ref nm, m, IntPtr.Zero) != 0) return null;
        for (int i = 0; i < np; i++) {
            int o = i * 72, fi = BitConverter.ToInt32(p, o + 12); bool principal = fi >= 0 && fi < nm && BitConverter.ToInt32(m, fi * 64 + 28) == 0 && BitConverter.ToInt32(m, fi * 64 + 32) == 0; if (!principal && i < np - 1) continue;
            var b = new byte[80]; BitConverter.GetBytes(3).CopyTo(b, 0); BitConverter.GetBytes(80).CopyTo(b, 4); Array.Copy(p, o + 20, b, 8, 12); // DISPLAYCONFIG_TARGET_PREFERRED_MODE do alvo deste caminho
            if (DisplayConfigGetDeviceInfo(b) != 0) return null; int w = BitConverter.ToInt32(b, 20), h = BitConverter.ToInt32(b, 24); return w >= 640 && h >= 480 ? new[] { w, h } : null;
        }
        return null;
    }
    public static int NativaW { get { LerNativa(); return natW; } }
    public static int NativaH { get { LerNativa(); return natH; } }
    public static int Hz { get { LerNativa(); return natHz; } }
    // Criar resolucoes novas: so com placa NVIDIA (a NVAPI vem com o driver dela).
    public static bool PodeCriar { get { try { if (!System.IO.File.Exists(System.IO.Path.Combine(Environment.SystemDirectory, "nvapi64.dll"))) return false; Iniciar(); return true; } catch { return false; } } }

    public class Sinal { public int FonteW, FonteH, SaidaW, SaidaH, Escala; public double Hz; public override string ToString() { return string.Format("imagem {0}x{1} -> monitor {2}x{3} @{4:0.00} Hz, escala {5}", FonteW, FonteH, SaidaW, SaidaH, Hz, Escala == 1 ? "1:1" : Escala == 2 ? "centralizada" : Escala == 3 ? "ESTICADA" : Escala == 4 ? "mantem proporcao" : "codigo " + Escala); } }
    /// O que sai de verdade pelo cabo, segundo o Windows
    public static Sinal LerSinal()
    {
        uint np, nm; GetDisplayConfigBufferSizes(2, out np, out nm); var p = new byte[np * 72]; var m = new byte[nm * 64]; if (QueryDisplayConfig(2, ref np, p, ref nm, m, IntPtr.Zero) != 0 || np == 0) return null;
        var s = new Sinal(); int fi = BitConverter.ToInt32(p, 12), ti = BitConverter.ToInt32(p, 32); s.Escala = BitConverter.ToInt32(p, 44);
        s.FonteW = BitConverter.ToInt32(m, fi * 64 + 16); s.FonteH = BitConverter.ToInt32(m, fi * 64 + 20); s.Hz = BitConverter.ToUInt32(m, ti * 64 + 32) / (double)Math.Max(1, BitConverter.ToUInt32(m, ti * 64 + 36)); s.SaidaW = BitConverter.ToInt32(m, ti * 64 + 40); s.SaidaH = BitConverter.ToInt32(m, ti * 64 + 44); return s;
    }

    // ---- NVAPI (nvapi.h oficial, pack 8) ----
    [StructLayout(LayoutKind.Sequential, Pack = 8)] public struct EXT { public uint flag; public ushort rr; public uint rrx1k, aspect; public ushort rep; public uint status; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 40)] public byte[] nome; }
    [StructLayout(LayoutKind.Sequential, Pack = 8)] public struct TIMING { public ushort HV, HB, HFP, HSW, HT; public byte HP; public ushort VV, VB, VFP, VSW, VT; public byte VP; public ushort inter; public uint pclk; public EXT etc; }
    [StructLayout(LayoutKind.Sequential, Pack = 8)] struct TIMING_IN { public uint ver, w, h; public float rr; public uint f1, f2, f3; public int tipo; }
    [StructLayout(LayoutKind.Sequential, Pack = 8)] public struct CUSTOM { public uint ver, w, h, depth; public int cor; public float sx, sy, sw, sh, xr, yr; public TIMING t; public uint hw; }
    [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr Q(uint id);
    const CallingConvention CC = CallingConvention.Cdecl;
    [UnmanagedFunctionPointer(CC)] delegate int D0(); [UnmanagedFunctionPointer(CC, CharSet = CharSet.Ansi)] delegate int DId(string n, out uint id); [UnmanagedFunctionPointer(CC)] delegate int DTim(uint id, ref TIMING_IN i, ref TIMING t);
    [UnmanagedFunctionPointer(CC)] delegate int DEnum(uint id, uint i, ref CUSTOM c); [UnmanagedFunctionPointer(CC)] delegate int DTry(ref uint id, uint n, ref CUSTOM c); [UnmanagedFunctionPointer(CC)] delegate int DSave(ref uint id, uint n, uint a, uint b); [UnmanagedFunctionPointer(CC)] delegate int DRev(ref uint id, uint n); [UnmanagedFunctionPointer(CC)] delegate int DMsg(int s, byte[] m);
    static T F<T>(uint id) where T : class { var p = Q(id); if (p == IntPtr.Zero) throw new Exception("NVAPI sem a funcao " + id.ToString("x")); return Marshal.GetDelegateForFunctionPointer(p, typeof(T)) as T; }
    static uint disp; static bool pronto;
    public static string Msg(int s) { var b = new byte[64]; F<DMsg>(0x6c2d048c)(s, b); return s + " " + Encoding.ASCII.GetString(b).TrimEnd('\0'); }
    public static void Iniciar() { if (pronto) return; int r = F<D0>(0x0150e828)(); if (r != 0) throw new Exception("NVAPI: " + r); r = F<DId>(0xae457190)(System.Windows.Forms.Screen.PrimaryScreen.DeviceName, out disp); if (r != 0) throw new Exception("monitor: " + Msg(r)); pronto = true; }
    static uint Ver(Type t) { return (uint)Marshal.SizeOf(t) | (1u << 16); }
    public static string Tamanhos() { return "EXT " + Marshal.SizeOf(typeof(EXT)) + ", TIMING " + Marshal.SizeOf(typeof(TIMING)) + ", TIMING_IN " + Marshal.SizeOf(typeof(TIMING_IN)) + ", CUSTOM " + Marshal.SizeOf(typeof(CUSTOM)); }
    public static TIMING TimingAtual() { Iniciar(); var i = new TIMING_IN { ver = Ver(typeof(TIMING_IN)), tipo = 0 }; var t = new TIMING { etc = new EXT { nome = new byte[40] } }; int r = F<DTim>(0x175167e9)(disp, ref i, ref t); if (r != 0) throw new Exception("GetTiming: " + Msg(r)); return t; }
    public static List<CUSTOM> Personalizadas() { Iniciar(); var o = new List<CUSTOM>(); for (uint i = 0; i < 200; i++) { var c = Vazia(); int r = F<DEnum>(0xa2072d59)(disp, i, ref c); if (r != 0) { if (r != -7) Console.WriteLine("enum: " + Msg(r)); break; } o.Add(c); } return o; }
    static CUSTOM Vazia() { return new CUSTOM { ver = Ver(typeof(CUSTOM)), t = new TIMING { etc = new EXT { nome = new byte[40] } } }; }
    static CUSTOM Montar(int w, int h, TIMING nativo) { var c = Vazia(); c.w = (uint)w; c.h = (uint)h; c.depth = 32; c.cor = 21; c.sw = c.sh = c.xr = c.yr = 1; c.t = nativo; return c; }
    public static int Testar(int w, int h, TIMING nativo) { Iniciar(); var c = Montar(w, h, nativo); return F<DTry>(0x1f7db630)(ref disp, 1, ref c); }
    public static int Salvar() { return F<DSave>(0x49882876)(ref disp, 1, 1, 1); }
    public static int Reverter() { return F<DRev>(0xcbbd40f0)(ref disp, 1); }
    public static int Apagar(CUSTOM c) { Iniciar(); return F<DSave2>(0x552e5b9b)(ref disp, 1, ref c); }
    [UnmanagedFunctionPointer(CC)] delegate int DSave2(ref uint id, uint n, ref CUSTOM c);
}
