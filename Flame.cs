using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

internal sealed partial class Surface {
    public Surface(int height,bool action=false) {
        int w=(int)Math.Round(height*(action?1.04:.70))+4,h=(int)Math.Round(height*(action?1.35:1.26))+4;
        Size=new Size(w,h);
        var spec=new Win.Info{size=40,width=w,height=-h,planes=1,bits=32};
        DC=Win.CreateCompatibleDC(IntPtr.Zero);
        DIB=Win.CreateDIBSection(DC,ref spec,0,out Bits,IntPtr.Zero,0);
        if(DIB==IntPtr.Zero||DC==IntPtr.Zero){Dispose();throw new InvalidOperationException();}
        Old=Win.SelectObject(DC,DIB);
    }
    static void Glow(Graphics g,float x,float y,float r,int alpha){
        using(var path=new GraphicsPath()){
            path.AddEllipse(x-r,y-r,r*2,r*2);
            using(var light=new PathGradientBrush(path)){
                light.CenterColor=Color.FromArgb(alpha,255,170,28);
                light.SurroundColors=new Color[]{Color.FromArgb(0,255,95,12)};
                g.FillPath(light,path);
            }
        }
    }
    static void Flame(Graphics g,float q,float t,int seed,Color edge,Color core){
        float flicker=(float)Math.Sin(t*.019+seed)*4.5f;
        var state=g.Save();
        g.ScaleTransform(q,q);
        using(var p=new GraphicsPath()){
            p.StartFigure();
            p.AddBezier(0,2,-28,-2,-24,-21,-15,-35);
            p.AddBezier(-15,-35,-16,-25,-11,-24,-11,-25);
            p.AddBezier(-11,-25,-14,-44,7+flicker,-43,-1+flicker,-65);
            p.AddBezier(-1+flicker,-65,19,-51,6,-35,15,-29);
            p.AddBezier(15,-29,18,-36,20,-33,19,-40);
            p.AddBezier(19,-40,28,-19,25,0,0,2);
            p.CloseFigure();
            using(var b=new LinearGradientBrush(new PointF(0,-65),new PointF(0,3),edge,core))
                g.FillPath(b,p);
            using(var pen=new Pen(Color.FromArgb(230,255,205,60),1.4f))g.DrawPath(pen,p);
        }
        g.Restore(state);
    }
    public void ComposeFire(Surface body,int height,int ms,double available){
        using(var dest=new Bitmap(Size.Width,Size.Height,Size.Width*4,PixelFormat.Format32bppPArgb,Bits))
        using(var src=new Bitmap(body.Size.Width,body.Size.Height,body.Size.Width*4,PixelFormat.Format32bppPArgb,body.Bits))
        using(var g=Graphics.FromImage(dest)){
            g.Clear(Color.Transparent);
            g.DrawImageUnscaled(src,(Size.Width-body.Size.Width)/2,Size.Height-body.Size.Height);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float ratio=height/692f;
            g.TranslateTransform(Size.Width/2,Size.Height-2-height);
            g.ScaleTransform(ratio,ratio);
            if(ms<520||ms>=6000)return;
            float x=-155,y=347,scale=Math.Min(1,(ms-519)/310f);
            int[] starts={1680,2680,3560,4430},ends={2420,3360,4160,5160};
            float[] heights={267,245,222,282};
            if(ms>=1000)y=274;
            if(ms>=1160){x=-134;y=220;}
            if(ms>=1400){x=-140;y=223;}
            for(int i=0;i<4;i++){
                if(ms<starts[i])break;
                int dir=i%2==0?1:-1;
                if(ms>=ends[i]){
                    x=dir*140;y=224;
                    if(i==0&&ms<2560){x=62;y=267;}
                    if(i==3){x=-134;y=220;}
                    continue;
                }
                float t=(ms-starts[i])/(float)(ends[i]-starts[i]);
                float h=Math.Min(heights[i],122+(float)Math.Max(0,available)/ratio);
                for(int j=8;j>=0;j--){
                    float u=t-j*.018f;if(u<0)continue;
                    x=dir*(286*u-143);
                    y=197-4*h*u*(1-u);
                    if(i==0){x-=81*(float)Math.Pow(u,11);y+=70*u*u*u;}
                    if(j>0)Dot(g,x,y-15,5-j*.48f,202-j*22);
                }
                scale=.84f+.14f*(float)Math.Cos(6.28*t);
                break;
            }
            if(ms>=5400){x=-107;y=239;scale=.73f;}
            if(ms>=5600){
                float u=(ms-5600)/400f;
                x-=66*u;y-=97*u;scale*=1-u;
            }

            Glow(g,x,y-19,85*scale,(int)(125*scale));
            Glow(g,x*.56f,212,112,(int)(54*scale));
            for(int k=0;k<10;k++){
                float u=((ms+71*k)%640)/640f;
                Dot(g,x+(float)Math.Sin(k*33+u*5)*(12+22*u),y-12-u*Math.Min(83,156+y),2.8f*(1-u)*scale,(int)(210*(1-u)*scale));
            }
            if(ms>=5600){
                for(int k=0;k<46;k++){
                    float u=(ms-5600-k%6*19)/405f;
                    if(u<=0||u>=1)continue;
                    float sx=-110+u*(float)(Math.Cos(k*2.4)*100+40);
                    float sy=223-u*(70+k*4)+65*u*u;
                    Dot(g,sx,sy,(1-u)*(2+k%5),(int)(255*(1-u)));
                }
            }
            g.TranslateTransform(x,y);
            g.ScaleTransform(scale,scale*(1+.09f*(float)Math.Sin(ms*.027)));
            Flame(g,1,ms,1,Color.FromArgb(255,89,4),Color.FromArgb(251,62,12));
            Flame(g,.76f,ms,4,Color.FromArgb(255,160,0),Color.FromArgb(255,233,68));
            Flame(g,.48f,ms,2,Color.FromArgb(255,245,114),Color.White);
        }
    }
    static void Dot(Graphics g,float x,float y,float r,int a){
        if(r<.2f)return;
        Glow(g,x,y,3*r,a/2);
        using(var b=new SolidBrush(Color.FromArgb(a,255,222,97)))g.FillEllipse(b,x-r,y-r,2*r,2*r);
    }
}
internal sealed partial class Motion {
    public const int FireTime=6640;
    public bool AutoFire=true;
    public long NextFire=7200;
    public int FireMS;
    static readonly int[] cuts={0,320,1000,1160,1400,1680,1880,2200,2420,2560,2680,2880,3160,3360,3560,3800,3960,4160,4430,4640,4950,5160,5400,5760,6280};
    static readonly int[] ids={130,131,134,132,120,121,135,122,136,123,122,135,121,120,121,135,122,123,122,135,121,132,137,133,130};
    public static int Trick(int ms){
        for(int i=cuts.Length-1;i>=0;i--)if(ms>=cuts[i])return ids[i];
        return 130;
    }
}
