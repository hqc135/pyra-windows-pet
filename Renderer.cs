using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: AssemblyTitle("焰 · Pyra HD")]
[assembly: AssemblyProduct("Pyra HD Desktop Companion")]
[assembly: AssemblyDescription("焰 · 高清桌宠  |  离线独立版")]
[assembly: AssemblyVersion("1.4.0.0")]
[assembly: AssemblyFileVersion("1.4.0.0")]

internal static class Win
{
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    internal struct Blend { public byte Op, Flags, Opacity, Alpha; }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Info {
        public int size,width,height;
        public short planes,bits;
        public int compression,bytes,xppm,yppm,colors,important;
    }
    [DllImport("user32.dll", SetLastError=true)] internal static extern bool UpdateLayeredWindow(IntPtr w, IntPtr dc, ref Point p, ref Size size, IntPtr src, ref Point org, int key, ref Blend blend, int flags);
    [DllImport("gdi32.dll")] internal static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] internal static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] internal static extern IntPtr CreateDIBSection(IntPtr dc,ref Info info,int usage,out IntPtr ptr,IntPtr section,int offset);
    [DllImport("gdi32.dll")] internal static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")] internal static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr hwnd,IntPtr z,int x,int y,int cx,int cy,uint flags);
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr hwnd,int message,IntPtr w,IntPtr l);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindow(string cls,string title);
    [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(IntPtr hwnd);
}

internal sealed class Pose : IDisposable
{
    public readonly Bitmap Art;
    public readonly int Span,Gap;
    public readonly Rectangle Crop;
    public Pose(string id,int span,int gap)
    {
        using(Stream stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(id+".png"))
        using(Bitmap input=new Bitmap(stream)) {
            Art=input.Clone(new Rectangle(0,0,input.Width,input.Height),PixelFormat.Format32bppPArgb);
        }
        Span=span; Gap=gap;
        Crop=new Rectangle(0,0,Art.Width,Art.Height);
        if(id=="base") Crop=new Rectangle(260,74,684,1150);
        if(id=="original") Crop=new Rectangle(88,0,924,1371);
    }
    public void Dispose() { Art.Dispose(); }
}

// Each frame is rendered straight from its original PNG at the requested physical size.
// Cached, premultiplied 32-bit surfaces make transparent pixels pass through to the desktop.
internal sealed partial class Surface : IDisposable
{
    public IntPtr DC, DIB, Old, Bits;
    public Size Size;
    public int Gap;
    public int Bytes {get {return Size.Width*Size.Height*4;}}
    public long Access;
    public Surface(Pose p,int height)
    {
        double ratio=(double)height/p.Span;
        int w=(int)Math.Round(p.Crop.Width*ratio), h=(int)Math.Round(p.Crop.Height*ratio);
        Gap=(int)Math.Round(p.Gap*ratio);
        Size=new Size(w+4,h+4);
        var spec=new Win.Info{size=40,width=w+4,height=-h-4,planes=1,bits=32};
        DC=Win.CreateCompatibleDC(IntPtr.Zero);
        DIB=Win.CreateDIBSection(DC,ref spec,0,out Bits,IntPtr.Zero,0);
        if(DIB==IntPtr.Zero || DC==IntPtr.Zero) { Dispose(); throw new InvalidOperationException("无法初始化透明图层"); }
        Old=Win.SelectObject(DC,DIB);
        using(Bitmap view=new Bitmap(w+4,h+4,(w+4)*4,PixelFormat.Format32bppPArgb,Bits))
        using(Graphics g=Graphics.FromImage(view))
        using(var attrs=new ImageAttributes()) {
            g.Clear(Color.Transparent);
            g.CompositingMode=CompositingMode.SourceCopy;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            attrs.SetWrapMode(WrapMode.TileFlipXY);
            g.DrawImage(p.Art,new Rectangle(2,2,w,h),p.Crop.X,p.Crop.Y,p.Crop.Width,p.Crop.Height,GraphicsUnit.Pixel,attrs);
            g.Flush(FlushIntention.Sync);
        }
        if(ratio>0.7) EnhanceEdges(Math.Min(0.45,0.2*ratio));
    }
    // Edge-limited detail enhancement, skipping translucent boundary pixels.
    unsafe void EnhanceEdges(double strength)
    {
        int stride=Size.Width*4;
        byte* data=(byte*)Bits;
        byte[] scratch=new byte[stride*3];
        int amount=(int)(strength*256);
        for(int y=0;y<Size.Height;y++){
            int i=(y%3)*stride;
            Marshal.Copy((IntPtr)(data+y*stride),scratch,i,stride);
            if(y<2)continue;
            int m=((y-1)%3)*stride, a=((y-2)%3)*stride;
            byte* dest=data+(y-1)*stride;
            for(int x=4;x<stride-4;x+=4) {
                if(scratch[m+x+3]<254||scratch[a+x+3]<251||scratch[i+x+3]<251||scratch[m+x-1]<251||scratch[m+x+7]<251)continue;
                for(int c=x;c<x+3;c++){
                    int px=scratch[m+c];
                    int diff=px*4-scratch[m+c-4]-scratch[m+c+4]-scratch[a+c]-scratch[i+c];
                    int delta=Math.Max(-11,Math.Min(11,diff*amount/1024));
                    dest[c]=(byte)Math.Max(0,Math.Min(scratch[m+x+3],px+delta));
                }
            }
        }
    }
    public void Draw(IntPtr window,Point pos,bool invisible)
    {
        Point zero=Point.Empty;
        var b=new Win.Blend{Opacity=(byte)(invisible?0:255),Alpha=1};
        if(!Win.UpdateLayeredWindow(window,IntPtr.Zero,ref pos,ref Size,DC,ref zero,0,ref b,2))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
    }
    public void Dispose(){
        if(Old!=IntPtr.Zero)Win.SelectObject(DC,Old);
        if(DIB!=IntPtr.Zero)Win.DeleteObject(DIB);
        if(DC!=IntPtr.Zero)Win.DeleteDC(DC);
        Old=DIB=Bits=DC=IntPtr.Zero;
    }
}
internal sealed class Library : IDisposable
{
    readonly Dictionary<int,Pose> poses=new Dictionary<int,Pose>();
    readonly Dictionary<int,Surface> cache=new Dictionary<int,Surface>();
    int currentHeight,used;
    long tick;
    public int Count {get{return poses.Count;}}
    public Library(){
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("frames.txt"))){
            string line;
            while((line=reader.ReadLine())!=null){
                var a=line.Split(' ');
                int id=Int32.Parse(a[0].Replace("-",""));
                poses[id]=new Pose(a[0],Int32.Parse(a[1]),Int32.Parse(a[2]));
            }
        }
        for(int i=0;i<4;i++)poses[120+i]=new Pose("fire"+i,692,0); poses[110]=new Pose("base",1150,0);
        for(int i=0;i<8;i++)poses[130+i]=new Pose("hand"+i,746,0); for(int i=0;i<5;i++){
            poses[150+i]=new Pose("m0"+i,680,0);
            poses[155+i]=new Pose("m1"+i,675,0);
        }
        for(int i=0;i<6;i++){
            poses[160+i]=new Pose("m2"+i,436,0);
            poses[170+i]=new Pose("m2"+i,436,0);
            poses[170+i].Art.RotateFlip(RotateFlipType.RotateNoneFlipX);
        }
        poses[111]=new Pose("original",1371,0);
    }
    public Surface Get(int id,int height){
        if(currentHeight!=height){Clear();currentHeight=height;}
        Surface f;
        if(!cache.TryGetValue(id,out f)){
            f=new Surface(poses[id],height);
            while(used+f.Bytes>54*1024*1024 && cache.Count>0){
                int oldest=-1;long t=long.MaxValue;
                foreach(var p in cache)if(p.Value.Access<t){t=p.Value.Access;oldest=p.Key;}
                used-=cache[oldest].Bytes;
                cache[oldest].Dispose();cache.Remove(oldest);
            }
            cache.Add(id,f);used+=f.Bytes;
        }
        f.Access=++tick;return f;
    }
    void Clear(){foreach(var f in cache.Values)f.Dispose();cache.Clear();used=0;}
    public void Dispose(){Clear();foreach(var f in poses.Values)f.Dispose();}
}
