using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
internal sealed partial class Surface {
    static readonly int[] Wave={0,1,3,4,4,3,1,2,2,1,3,3,4,3,1,0};
    static readonly int[] Steps={0,0,1,1,2,2,3,3,4,5};
    static readonly int[] Centers={90,104,106,106,103,96};
    static void Star(Graphics g,float x,float y,float r){
        Glow(g,x,y,r*2,105);
        PointF[] pts=new PointF[8];
        for(int j=0;j<8;j++){
            double a=j*Math.PI/4;
            float d=j%2==0?r:r*.31f;
            pts[j]=new PointF(x+(float)Math.Cos(a)*d,y+(float)Math.Sin(a)*d);
        }
        using(var b=new SolidBrush(Color.FromArgb(255,216,99)))g.FillPolygon(b,pts);
        g.FillEllipse(Brushes.Ivory,x-r*.22f,y-r*.22f,r*.44f,r*.44f);
    }
    public void ComposeAction(Library lib,int row,int ms,int height,double room){
        int cycle=row==3?1120:row==4?960:420;
        double t=(ms%cycle)/(double)cycle;
        double dx=0,top=0;
        int id,dir=row==2?-1:1;
        bool floor=true;
        if(row==3){
            int k=Wave[(int)(16*t)];
            id=150+k;
            if(k==2)dx=6/194.0;
        }else if(row==4){
            int k=t<.06?0:t<.16?1:t<.25?2:t<.37?3:t<.64?4:t<.76?3:t<.85?2:t<.94?1:0;
            id=155+k;
            double u=Math.Max(0,Math.Min(1,(t-.16)/.68));
            top=-4*u*(1-u)*Math.Min(.30,Math.Max(0,room/height));
            floor=k<2;
        }else{
            int k=Steps[(int)(10*t)];
            id=(dir==1?160:170)+k;
            dx=dir*(Centers[k]-96)/190.0;
            top=(4.6*Math.Cos(2*Math.PI*(t-.36))-4.6)/190;
            if(k>=1 && k<=4)top=0; top=Math.Max(top,-Math.Max(0,room/height));
            floor=false;
        }
        var body=lib.Get(id,height);
        using(var dest=new Bitmap(Size.Width,Size.Height,Size.Width*4,PixelFormat.Format32bppPArgb,Bits))
        using(var src=new Bitmap(body.Size.Width,body.Size.Height,body.Size.Width*4,PixelFormat.Format32bppPArgb,body.Bits))
        using(var g=Graphics.FromImage(dest)){
            g.Clear(Color.Transparent);
            int x=(Size.Width-body.Size.Width)/2+(int)Math.Round(dx*height);
            int y=Size.Height-(floor?body.Size.Height:height+4)+(int)Math.Round(top*height);
            g.DrawImageUnscaled(src,x,y);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TranslateTransform(Size.Width/2,Size.Height-2);
            float scale=height/194f;
            g.ScaleTransform(dir*scale,scale);
            if(row==3){
                for(int k=0;k<2;k++){
                    float u=(float)((t*2+k*.45)%1),a=(float)Math.Sin(u*Math.PI);
                    if(a>.1f)Star(g,56+17*k+11*a,-109-72*u+14*k,5*a);
                }
            }else if(row<=2){
                for(int k=0;k<5;k++){
                    float u=(float)((t+k*.2)%1);
                    Dot(g,-29-59*u,-6-(12+k*5)*4*u*(1-u),2.2f*(1-u),(int)(230*Math.Sin(Math.PI*u)));
                }
            }else if(t>=.84){
                float u=(float)((t-.84)/.16);
                for(int k=-1;k<=1;k+=2)
                    Dot(g,k*(17+32*u),-4-50*u*(1-u),2*(1-u),(int)(245*Math.Sin(Math.PI*u)));
            }
        }
    }
}
