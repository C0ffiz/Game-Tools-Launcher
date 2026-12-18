// Le e grava video H.264 com o Media Foundation do Windows (sem programas extras). Usado para: imagem -> video, cortar/converter videos e gravar quadros gerados.
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.IO; using System.Runtime.InteropServices;

static class MF
{
    [ComImport, Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAttr { void a1(); void a2(); void a3(); void a4(); [PreserveSig] int GetUINT32(ref Guid k, out uint v); [PreserveSig] int GetUINT64(ref Guid k, out ulong v); void a7(); void a8(); void a9(); void a10(); void a11(); void a12(); void a13(); void a14(); void a15(); void a16(); void a17(); void a18(); void SetUINT32(ref Guid k, uint v); void SetUINT64(ref Guid k, ulong v); void a21(); void SetGUID(ref Guid k, ref Guid v); void a23(); void a24(); void SetUnknown(ref Guid k, [MarshalAs(UnmanagedType.IUnknown)] object v); void a26(); void a27(); void a28(); void a29(); void a30(); }
    [ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ITipo { void a1(); void a2(); void a3(); void a4(); [PreserveSig] int GetUINT32(ref Guid k, out uint v); [PreserveSig] int GetUINT64(ref Guid k, out ulong v); void a7(); void a8(); void a9(); void a10(); void a11(); void a12(); void a13(); void a14(); void a15(); void a16(); void a17(); void a18(); void SetUINT32(ref Guid k, uint v); void SetUINT64(ref Guid k, ulong v); void a21(); void SetGUID(ref Guid k, ref Guid v); void a23(); void a24(); void a25(); void a26(); void a27(); void a28(); void a29(); void a30(); void b1(); void b2(); void b3(); void b4(); void b5(); }
    [ComImport, Guid("045fa593-8799-42b8-bc8d-8968c6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IBuf { void Lock(out IntPtr p, out uint max, out uint cur); void Unlock(); void c3(); void SetCurrentLength(uint n); void c5(); }
    [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAmostra { void a1(); void a2(); void a3(); void a4(); void a5(); void a6(); void a7(); void a8(); void a9(); void a10(); void a11(); void a12(); void a13(); void a14(); void a15(); void a16(); void a17(); void a18(); void a19(); void a20(); void a21(); void a22(); void a23(); void a24(); void a25(); void a26(); void a27(); void a28(); void a29(); void a30(); void s1(); void s2(); void s3(); void SetSampleTime(long t); void s5(); void SetSampleDuration(long t); void s7(); void s8(); void ConvertToContiguousBuffer(out IBuf b); void AddBuffer(IBuf b); void s11(); void s12(); void s13(); void s14(); }
    [ComImport, Guid("3137f1cd-fe5e-4805-a5d8-fb477448cb3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IEscritor { void AddStream(ITipo t, out uint i); void SetInputMediaType(uint i, ITipo t, IAttr a); void BeginWriting(); void WriteSample(uint i, IAmostra s); void w5(); void w6(); void w7(); void w8(); void Concluir(); void w10(); void w11(); }
    [ComImport, Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ILeitor { void r1(); void SetStreamSelection(uint i, [MarshalAs(UnmanagedType.Bool)] bool s); void r3(); void GetCurrentMediaType(uint i, out ITipo t); [PreserveSig] int SetCurrentMediaType(uint i, IntPtr r, ITipo t); void SetCurrentPosition(ref Guid f, ref PV v); [PreserveSig] int ReadSample(uint i, uint c, out uint real, out uint fl, out long ts, out IAmostra s); void r8(); void r9(); void r10(); }
    [StructLayout(LayoutKind.Sequential)] public struct PV { public ushort vt, r1, r2, r3; public long v; public long x; }
    [DllImport("mfplat.dll")] public static extern int MFStartup(uint v, uint f); [DllImport("mfplat.dll")] public static extern int MFCreateMediaType(out ITipo t); [DllImport("mfplat.dll")] public static extern int MFCreateAttributes(out IAttr a, uint n);
    [DllImport("mfplat.dll")] public static extern int MFCreateSample(out IAmostra s); [DllImport("mfplat.dll")] public static extern int MFCreateMemoryBuffer(uint n, out IBuf b);
    [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] public static extern int MFCreateSinkWriterFromURL(string u, IntPtr s, IAttr a, out IEscritor w); [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] public static extern int MFCreateSourceReaderFromURL(string u, IAttr a, out ILeitor r);
    public static Guid Maior = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), Sub = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"), Taxa = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e"), Entre = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd"), Tam = new Guid("1652c33d-d6b2-4012-b834-72030849a37d"), Fps = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0"), Par = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6"), Passo = new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6"), Perfil = new Guid("ad76a80b-2d5c-4e0b-b375-64e520137036"),
        Video = new Guid("73646976-0000-0010-8000-00aa00389b71"), H264 = new Guid("34363248-0000-0010-8000-00aa00389b71"), RGB32 = new Guid("00000016-0000-0010-8000-00aa00389b71"), Proc = new Guid("fb394f3d-ccf1-42ee-bbb3-f9b845d5681d"), Hw = new Guid("a634a91c-822b-41b9-a494-4de4643612b0"), SemFreio = new Guid("08b845d8-2b74-4afe-9d53-be16d2d5ae4f");
    // ---- placa de video: o gerenciador D3D11 faz o Windows decodificar, converter as cores e codificar na GPU ----
    [ComImport, Guid("eb533d5d-2db6-40f8-97a9-494692014f07"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IGer { void g1(); void g2(); void g3(); void g4(); [PreserveSig] int ResetDevice([MarshalAs(UnmanagedType.IUnknown)] object d, uint token); void g6(); void g7(); }
    [ComImport, Guid("9b7e4e00-342c-4106-a19f-4f2704f689f0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMulti { [PreserveSig] void Enter(); [PreserveSig] void Leave(); [PreserveSig] int SetMultithreadProtected(int b); }
    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr ad, int tipo, IntPtr sw, uint fl, IntPtr niv, uint n, uint ver, [MarshalAs(UnmanagedType.IUnknown)] out object dev, IntPtr nivel, IntPtr ctx); [DllImport("mfplat.dll")] static extern int MFCreateDXGIDeviceManager(out uint token, out IGer g);
    public static Guid D3D = new Guid("ec822da2-e1e9-4b29-a0d8-563c719f5269"), ProcAv = new Guid("0f81da2c-b537-4672-a8b2-a681b17307a3"); static object ger, disp; static bool tentou; public static bool SemGpu = Environment.GetEnvironmentVariable("MODO_SEM_GPU") == "1";
    public static object Gpu()
    {
        if (SemGpu) return null; lock (typeof(MF)) { if (tentou) return ger; tentou = true; try { object d; Ver(D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 0x820, IntPtr.Zero, 0, 7, out d, IntPtr.Zero, IntPtr.Zero)); ((IMulti)d).SetMultithreadProtected(1); uint k; IGer g; Ver(MFCreateDXGIDeviceManager(out k, out g)); Ver(g.ResetDevice(d, k)); disp = d; ger = g; } catch { ger = null; } return ger; }
    }
    static bool ok; public static void Ligar() { if (!ok) { Ver(MFStartup(0x20070, 0)); ok = true; } } public static void Ver(int r) { if (r < 0) Marshal.ThrowExceptionForHR(r); } public static ulong P(int a, int b) { return ((ulong)(uint)a << 32) | (uint)b; }
}
/// Grava quadros BGRA (int por pixel) em MP4 H.264, sem som
class Gravador : IDisposable
{
    MF.IEscritor w; uint st; int W, H, fps; long n;
    public bool NaGpu;
    public Gravador(string arq, int larg, int alt, int f, int kbps)
    {
        MF.Ligar(); W = larg; H = alt; fps = f; var g = W >= 640 ? MF.Gpu() : null; if (g != null) try { Abrir(arq, kbps, g); NaGpu = true; return; } catch { if (w != null) Marshal.ReleaseComObject(w); w = null; } Abrir(arq, kbps, null);
    }
    void Abrir(string arq, int kbps, object gpu)
    {
        MF.IAttr a; MF.Ver(MF.MFCreateAttributes(out a, 3)); a.SetUINT32(ref MF.Hw, 1); a.SetUINT32(ref MF.SemFreio, 1); if (gpu != null) a.SetUnknown(ref MF.D3D, gpu); MF.Ver(MF.MFCreateSinkWriterFromURL(arq, IntPtr.Zero, a, out w));
        MF.ITipo o = Tipo(ref MF.H264); o.SetUINT32(ref MF.Taxa, (uint)kbps * 1000); o.SetUINT32(ref MF.Perfil, 100); w.AddStream(o, out st); MF.ITipo i = Tipo(ref MF.RGB32); i.SetUINT32(ref MF.Passo, (uint)(W * 4)); w.SetInputMediaType(st, i, null); w.BeginWriting();
    }
    MF.ITipo Tipo(ref Guid sub) { MF.ITipo t; MF.Ver(MF.MFCreateMediaType(out t)); t.SetGUID(ref MF.Maior, ref MF.Video); t.SetGUID(ref MF.Sub, ref sub); t.SetUINT32(ref MF.Entre, 2); t.SetUINT64(ref MF.Tam, MF.P(W, H)); t.SetUINT64(ref MF.Fps, MF.P(fps, 1)); t.SetUINT64(ref MF.Par, MF.P(1, 1)); return t; }
    public void Quadro(int[] px)
    {
        MF.IBuf b; IntPtr p; uint m, c; MF.Ver(MF.MFCreateMemoryBuffer((uint)(W * H * 4), out b)); b.Lock(out p, out m, out c); Marshal.Copy(px, 0, p, W * H); b.Unlock(); b.SetCurrentLength((uint)(W * H * 4)); MF.IAmostra s; MF.Ver(MF.MFCreateSample(out s)); s.AddBuffer(b); s.SetSampleTime(n * 10000000L / fps); s.SetSampleDuration(10000000L / fps); w.WriteSample(st, s); n++; Marshal.ReleaseComObject(s); Marshal.ReleaseComObject(b);
    }
    public void Dispose() { if (w != null) { w.Concluir(); Marshal.ReleaseComObject(w); w = null; } }
}
/// Le quadros BGRA de qualquer video que o Windows saiba abrir
class Leitor : IDisposable
{
    MF.ILeitor r; public int W, H; int passo, linhas; public long Tempo; const uint V = 0xFFFFFFFC;
    public bool NaGpu; public Leitor(string arq) { MF.Ligar(); var g = MF.Gpu(); if (g != null) try { Abrir(arq, g); NaGpu = true; return; } catch { Dispose(); } Abrir(arq, null); }
    void Abrir(string arq, object gpu) { MF.IAttr a; MF.Ver(MF.MFCreateAttributes(out a, 3)); if (gpu != null) { a.SetUnknown(ref MF.D3D, gpu); a.SetUINT32(ref MF.Hw, 1); a.SetUINT32(ref MF.ProcAv, 1); } else a.SetUINT32(ref MF.Proc, 1); MF.Ver(MF.MFCreateSourceReaderFromURL(arq, a, out r)); r.SetStreamSelection(0xFFFFFFFE, false); r.SetStreamSelection(V, true); MF.ITipo t; MF.Ver(MF.MFCreateMediaType(out t)); t.SetGUID(ref MF.Maior, ref MF.Video); t.SetGUID(ref MF.Sub, ref MF.RGB32); MF.Ver(r.SetCurrentMediaType(V, IntPtr.Zero, t)); Medir(); }
    void Medir() { MF.ITipo t; r.GetCurrentMediaType(V, out t); ulong s; MF.Ver(t.GetUINT64(ref MF.Tam, out s)); W = (int)(s >> 32); H = (int)(s & 0xffffffff); uint p; passo = t.GetUINT32(ref MF.Passo, out p) >= 0 ? (int)p : W * 4; linhas = H; if (H == 1088) H = 1080; }      // o decodificador arredonda a altura para multiplo de 16
    public void Ir(double seg) { var z = Guid.Empty; var v = new MF.PV { vt = 20, v = (long)(seg * 1e7) }; r.SetCurrentPosition(ref z, ref v); }
    public bool Ler(ref int[] px)
    {
        while (true)
        {
            uint i, f; MF.IAmostra s; int e = r.ReadSample(V, 0, out i, out f, out Tempo, out s); if (e < 0 || (f & 2) != 0) return false; if ((f & 0x20) != 0) Medir(); if (s == null) continue; if (px.Length < W * H) px = new int[W * H];
            MF.IBuf b; s.ConvertToContiguousBuffer(out b); IntPtr p; uint m, c; b.Lock(out p, out m, out c); int ab = Math.Abs(passo); for (int y = 0; y < H; y++) Marshal.Copy(new IntPtr(p.ToInt64() + (passo < 0 ? (long)(linhas - 1 - y) * ab : (long)y * ab)), px, y * W, W); b.Unlock(); Marshal.ReleaseComObject(b); Marshal.ReleaseComObject(s); return true;
        }
    }
    public void Dispose() { if (r != null) { Marshal.ReleaseComObject(r); r = null; } }
}
static class Conversor
{
    public static int[] Pixels(Bitmap b) { var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); var o = new int[b.Width * b.Height]; Marshal.Copy(d.Scan0, o, 0, o.Length); b.UnlockBits(d); return o; }
    /// Preenche 1920x1080 cortando as sobras, sem deformar
    public static Bitmap Encaixar(Image im) { var b = new Bitmap(1920, 1080, PixelFormat.Format32bppRgb); using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; double e = Math.Max(1920.0 / im.Width, 1080.0 / im.Height); float w = (float)(im.Width * e), h = (float)(im.Height * e); g.DrawImage(im, (1920 - w) / 2, (1080 - h) / 2, w, h); } return b; }
    public static bool EhImagem(string f) { var x = Path.GetExtension(f).ToLowerInvariant(); return x == ".jpg" || x == ".jpeg" || x == ".png" || x == ".bmp" || x == ".gif" || x == ".tif" || x == ".tiff"; }
    /// fotos de celular guardam a rotacao separada
    public static void Girar(Image im) { try { foreach (var p in im.PropertyItems) if (p.Id == 0x112) { int o = p.Value[0]; im.RotateFlip(o == 3 ? RotateFlipType.Rotate180FlipNone : o == 6 ? RotateFlipType.Rotate90FlipNone : o == 8 ? RotateFlipType.Rotate270FlipNone : RotateFlipType.RotateNoneFlipNone); } } catch { } }
    /// aproxima a partir do centro, com interpolacao, usando todos os nucleos
    static void Ampliar(int[] de, int[] para, double z)
    {
        int L = 1920, A = 1080, passo = (int)(65536 / z); long x0 = (long)((L - L / z) / 2 * 65536), y0 = (long)((A - A / z) / 2 * 65536);
        System.Threading.Tasks.Parallel.For(0, A, y =>
        {
            long fy = y0 + (long)y * passo; int iy = (int)(fy >> 16), vy = (int)(fy >> 8) & 255, l0 = iy * L, l1 = Math.Min(iy + 1, A - 1) * L; long fx = x0; int o = y * L;
            for (int x = 0; x < L; x++, fx += passo)
            {
                int ix = (int)(fx >> 16), vx = (int)(fx >> 8) & 255, ix1 = ix + 1 < L ? ix + 1 : ix; uint a = (uint)de[l0 + ix], b = (uint)de[l0 + ix1], c = (uint)de[l1 + ix], d = (uint)de[l1 + ix1]; uint w11 = (uint)(vx * vy) >> 8, w10 = (uint)vx - w11, w01 = (uint)vy - w11, w00 = 256 - w10 - w01 - w11;
                uint rb = ((a & 0xff00ff) * w00 + (b & 0xff00ff) * w10 + (c & 0xff00ff) * w01 + (d & 0xff00ff) * w11) >> 8 & 0xff00ff, g = ((a >> 8 & 0xff) * w00 + (b >> 8 & 0xff) * w10 + (c >> 8 & 0xff) * w01 + (d >> 8 & 0xff) * w11) & 0xff00; para[o + x] = (int)(rb | g);
            }
        });
    }
    /// Imagem parada -> video de 10 s. Com movimento = aproximacao lenta de ida e volta
    public static void DeImagem(string img, string saida, bool movimento)
    {
        using (var im = Image.FromFile(img))
        {
            Girar(im);
            if (!movimento) { int[] px; using (var b = Encaixar(im)) px = Pixels(b); using (var g = new Gravador(saida, 1920, 1080, 30, 6000)) for (int i = 0; i < 300; i++) g.Quadro(px); return; }
            int[] fonte; using (var b = Encaixar(im)) fonte = Pixels(b); int N = 360; var q = new int[1920 * 1080]; using (var g = new Gravador(saida, 1920, 1080, 30, 9000)) for (int i = 0; i < N; i++) { Ampliar(fonte, q, 1 + .035 * (1 - Math.Cos(2 * Math.PI * i / N))); g.Quadro(q); }
        }
    }
    /// Corta um trecho, encaixa em 1080p a 30 fps, sem som, e emenda o fim no comeco (1 s) para o loop nao "pular"
    public static string DeVideo(string ent, string saida, double ini, double dur, int kbps)
    {
        const int F = 30, X = 30; int N = (int)(dur * F); var cab = new List<int[]>(); using (var l = new Leitor(ent))
        {
            if (ini > 0) l.Ir(ini); var bruto = new int[Math.Max(l.W * l.H, 1)]; int lw = l.W, lh = l.H; int[] ult = null; double prox = -1; int k = 0; bool igual = lw == 1920 && lh == 1080;
            using (var g = new Gravador(saida, 1920, 1080, F, kbps)) using (var q = new Bitmap(1920, 1080, PixelFormat.Format32bppRgb)) using (var gr = Graphics.FromImage(q))
            {
                gr.InterpolationMode = InterpolationMode.HighQualityBilinear; double t0 = -1; var cauda = new Queue<int[]>();
                while (k < N + X && l.Ler(ref bruto))
                {
                    lw = l.W; lh = l.H; igual = lw == 1920 && lh == 1080;
                    double t = l.Tempo / 1e7; if (t < ini - .02) continue; if (t0 < 0) { t0 = t; prox = t; } if (t + 1e-4 < prox) continue;
                    int[] px; if (igual) { px = new int[1920 * 1080]; Buffer.BlockCopy(bruto, 0, px, 0, px.Length * 4); } else { var h = GCHandle.Alloc(bruto, GCHandleType.Pinned); using (var b = new Bitmap(lw, lh, lw * 4, PixelFormat.Format32bppRgb, h.AddrOfPinnedObject())) { double e = Math.Max(1920.0 / lw, 1080.0 / lh); float w = (float)(lw * e), hh = (float)(lh * e); gr.DrawImage(b, (1920 - w) / 2, (1080 - hh) / 2, w, hh); } h.Free(); px = Pixels(q); }
                    while (prox <= t + 1e-4 && k < N + X) { if (k < X) cab.Add(px); else if (k < N) g.Quadro(px); else g.Quadro(Misturar(px, cab[k - N], (k - N + 1) / (double)(X + 1))); ult = px; k++; prox = t0 + k / (double)F; }
                }
                if (k < N + X) return k < 90 ? "trecho curto demais" : "curto"; return "";
            }
        }
    }
    static int[] Misturar(int[] a, int[] b, double t) { int f = (int)(t * 256), e = 256 - f; var o = new int[a.Length]; for (int i = 0; i < a.Length; i++) { int p = a[i], q = b[i]; o[i] = (int)(((((p & 0xff00ff) * e + (q & 0xff00ff) * f) >> 8) & 0xff00ff) | ((((p & 0xff00) * e + (q & 0xff00) * f) >> 8) & 0xff00)); } return o; }
}
