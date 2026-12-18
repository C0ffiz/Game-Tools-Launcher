# Gera o icone do Game Tools Launcher (assets/gtl.ico): um controle chapado verde-menta com o direcional e uma engrenagem (jogos + ferramenta).
# Uso: icone.ps1 <saida.ico>
param($Ico)
$Var='I'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing @'
using System; using System.Drawing; using System.Drawing.Drawing2D;
public static class IcE {
  static GraphicsPath RR(float x,float y,float w,float h,float r){var p=new GraphicsPath();float d=r*2;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;}
  static GraphicsPath Controle(float ox,float oy,float n){
    Func<float,float,PointF> P=(x,y)=>new PointF(ox+x*n,oy+y*n); var p=new GraphicsPath(); p.StartFigure();
    p.AddBezier(P(.30f,.20f),P(.40f,.18f),P(.60f,.18f),P(.70f,.20f)); p.AddBezier(P(.70f,.20f),P(.87f,.22f),P(.96f,.33f),P(.98f,.52f));
    p.AddBezier(P(.98f,.52f),P(1f,.72f),P(.95f,.84f),P(.85f,.85f)); p.AddBezier(P(.85f,.85f),P(.77f,.86f),P(.72f,.77f),P(.67f,.69f));
    p.AddBezier(P(.67f,.69f),P(.63f,.63f),P(.59f,.62f),P(.50f,.62f)); p.AddBezier(P(.50f,.62f),P(.41f,.62f),P(.37f,.63f),P(.33f,.69f));
    p.AddBezier(P(.33f,.69f),P(.28f,.77f),P(.23f,.86f),P(.15f,.85f)); p.AddBezier(P(.15f,.85f),P(.05f,.84f),P(0f,.72f),P(.02f,.52f));
    p.AddBezier(P(.02f,.52f),P(.04f,.33f),P(.13f,.22f),P(.30f,.20f)); p.CloseFigure(); return p; }
  static GraphicsPath Engrenagem(float cx,float cy,float R){ // 8 dentes
    var p=new GraphicsPath(); var pts=new System.Collections.Generic.List<PointF>(); int n=8; float r=R*.72f;
    for(int i=0;i<n;i++){ double a0=2*Math.PI*i/n, d=Math.PI/n;
      foreach(var t in new[]{-.55,-.38,.38,.55}){ double a=a0+t*d; float rr=(Math.Abs(t)>.5)?r:R; pts.Add(new PointF(cx+(float)(rr*Math.Cos(a)),cy+(float)(rr*Math.Sin(a)))); } }
    p.AddPolygon(pts.ToArray()); return p; }
  static GraphicsPath Cruz(float cx,float cy,float t,float w){ var p=new GraphicsPath(); p.FillMode=FillMode.Winding; p.AddRectangle(new RectangleF(cx-t/2,cy-w/2,t,w)); p.AddRectangle(new RectangleF(cx-w/2,cy-t/2,w,t)); return p; }
  public static Bitmap Gerar(int n,string v){
    var b=new Bitmap(n,n); using(var g=Graphics.FromImage(b)){ g.SmoothingMode=SmoothingMode.AntiAlias; g.PixelOffsetMode=PixelOffsetMode.HighQuality; g.Clear(Color.Transparent);
      Color fundo=Color.FromArgb(28,31,38), branco=Color.FromArgb(236,239,243), menta=Color.FromArgb(45,212,167), azul=Color.FromArgb(76,141,255);
      bool tile=v!="I"; float e=tile?n*.80f:n, o=tile?n*.10f:0;
      if(tile) using(var t=RR(0,0,n-1,n-1,n*.24f)) using(var f=new SolidBrush(fundo)) g.FillPath(f,t);
      Color corpo = v=="I" ? menta : branco, recorte = v=="I" ? Color.White : fundo, eng = v=="H" ? menta : v=="J" ? azul : Color.White;
      using(var c=Controle(o,o+.02f*n,e)) using(var f=new SolidBrush(corpo)) g.FillPath(f,c);
      float dpx=o+.28f*e, dpy=o+.02f*n+.43f*e;
      using(var d=Cruz(dpx,dpy,e*.075f,e*.22f)) using(var f=new SolidBrush(recorte)) g.FillPath(f,d);
      float gx=o+.715f*e, gy=dpy;
      using(var gp=Engrenagem(gx,gy,e*.13f)) using(var f=new SolidBrush(v=="I"?Color.White:eng)) g.FillPath(f,gp);
      using(var f=new SolidBrush(v=="I"?menta:corpo)) g.FillEllipse(f,gx-e*.042f,gy-e*.042f,e*.084f,e*.084f); }
    return b; }
}
'@
if($Ico){ $ms=New-Object IO.MemoryStream; $w=New-Object IO.BinaryWriter $ms; $t=16,24,32,48,64,256; $im=@(); foreach($n in $t){ $s=New-Object IO.MemoryStream; ([IcE]::Gerar($n,$Var)).Save($s,[Drawing.Imaging.ImageFormat]::Png); $im+=,$s.ToArray() }
  $w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]$t.Count); $off=6+16*$t.Count
  for($i=0;$i -lt $t.Count;$i++){ $d=$t[$i]%256; $w.Write([byte]$d);$w.Write([byte]$d);$w.Write([byte]0);$w.Write([byte]0);$w.Write([uint16]1);$w.Write([uint16]32);$w.Write([uint32]$im[$i].Length);$w.Write([uint32]$off);$off+=$im[$i].Length }
  $im | % { $w.Write([byte[]]$_) }; [IO.File]::WriteAllBytes($Ico,$ms.ToArray()); "ico gerado"; return }
