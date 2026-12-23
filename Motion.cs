using System;
using System.Drawing;

internal sealed partial class Motion {
    // x and y refer to the foot anchor in physical screen coordinates.
    public double X,Y,Vx,Vy;
    public int Height=420;
    public bool Follow=false, Gaze=true;
    public int Portrait=0;
    public long HoldUntil, LastMove;
    Point lastMouse=new Point(-100000,-100000);
    int sector=-1, side=0;
    long lastTurn, epoch;
    public int Playing=-1;
    static readonly int[][] Times={
        new[]{1750,80,95,80,190,1750},
        new[]{105,100,105,110,105,100,105,110},new[]{105,100,105,110,105,100,105,110},
        new[]{160,230,260,180},new[]{135,105,200,115,230},
        new[]{170,150,160,160,350,180,175,245},new[]{200,180,275,270,180,260},
        new[]{190,140,150,140,130,220},new[]{190,230,205,200,200,290},
        new[]{140,140,140,140,140,140,140,140,140,140,140,140,140,140,140,140}
    };
    public static readonly int[] Totals=Array.ConvertAll(Times,delegate(int[] row){int n=0;foreach(int d in row)n+=d;return n;});
    static double Clamp(double x,double lo,double hi){return Math.Max(lo,Math.Min(hi,x));}
    public Point Foot { get{ return new Point((int)Math.Round(X),(int)Math.Round(Y)); }}
    public void Stop(){Vx=Vy=0;side=0;}
    public void Fit(Rectangle area){
        Height=Math.Max(100,Math.Min(Height,Math.Min(1370,(int)Math.Min((area.Height-12)*0.94,area.Width*1.06))));
        double edge=Height*0.414+3;
        X=Clamp(X,area.Left+edge,area.Right-edge);
        Y=Clamp(Y,area.Top+Height+4,area.Bottom-4);
    }
    public void Resize(int h,Rectangle area){
        Height=h;Fit(area);Stop();
    }
    public void Drag(Point before,Point now,Point anchor){
        X=anchor.X+now.X-before.X;Y=anchor.Y+now.Y-before.Y;
        Stop();Playing=-1;
    }
    public static int Direction(double dx,double dy){
        return ((int)Math.Floor(Math.Atan2(dx,-dy)*8.0/Math.PI+0.5)+16)&15;
    }
    public static int Look(int direction){return direction<8?90+direction:100+direction-8;}
    public static int Frame(int action,long elapsed){
        long n=Math.Max(0,elapsed)%Totals[action];int f=0;
        while(n>=Times[action][f])n-=Times[action][f++];
        return action==9?Look(f):action*10+f;
    }
    public int ActionMs; public void Play(int row,long now){ ActionMs=0;
        Portrait=0;Playing=row;epoch=now;Stop();NextFire=now+27000;
    }
    public void Pause(long now,Point mouse){
        Stop();sector=-1;HoldUntil=now+650;lastMouse=mouse;LastMove=now-3000;
    }
    public int Step(Point mouse,Rectangle area,long now,double dt){
        double mx=mouse.X-X,my=mouse.Y-(Y-Height*.55);
        int dx=mouse.X-lastMouse.X,dy=mouse.Y-lastMouse.Y;
        if(Math.Abs(dx)+Math.Abs(dy)>2){lastMouse=mouse;LastMove=now;}
        if(Playing==10){
            if(Follow && now-LastMove<100 && now-epoch>350 && Math.Abs(mx)>Height*.9)Playing=-1;
            else if(now-epoch<FireTime){FireMS=(int)(now-epoch);return Trick(FireMS);}
            else {Playing=-1;HoldUntil=now+250;}
        }
        if(Playing>=0){
            int duration=Totals[Playing];
            if(Playing==1||Playing==2||Playing==7)duration*=2;
            if(Playing>=1 && Playing<=4)duration=Playing<=2?1680:Playing==3?1120:960; if(now-epoch<duration){ ActionMs=(int)(now-epoch); return Frame(Playing,ActionMs); }
            Playing=-1;HoldUntil=now+320;
        }
        if(Follow && now>=HoldUntil){
            double distance=Math.Sqrt(mx*mx+my*my);
            double radius=Math.Max(95,Height*.52);
            if(distance<=radius*.80)Stop();
            else if(distance>radius*1.22 || side!=0){
                if(side==0)side=mx>0?-1:1;
                double edge=Height*.46+4;
                if(mouse.X+side*radius<area.Left+edge)side=1;
                else if(mouse.X+side*radius>area.Right-edge)side=-1;
                double tx=Clamp(mouse.X+side*radius,area.Left+edge,area.Right-edge);
                double ty=Clamp(mouse.Y+Height*.66,area.Top+Height+4,area.Bottom-4);
                double ax=tx-X,ay=ty-Y;
                double error=Math.Sqrt(ax*ax+ay*ay);
                if(error<3){X=tx;Y=ty;Stop();}
                else{
                    double speed=Math.Min(Math.Max(750,Height*2.65),error*6.4);
                    double mix=1-Math.Exp(-dt*18.0);
                    Vx+=(speed*ax/error-Vx)*mix;
                    Vy+=(speed*ay/error-Vy)*mix;
                    X+=Vx*dt;Y+=Vy*dt;
                    Fit(area);
                }
            }
        }else Stop();
        if(Portrait>0)return Portrait;
        if(Vx*Vx+Vy*Vy>95*95){ActionMs=(int)(now%420);return Frame(Math.Abs(Vx)<30?(mx<0?2:1):(Vx<0?2:1),now);}
        double gx=mouse.X-X,gy=mouse.Y-(Y-Height*.755);
        double len=Math.Sqrt(gx*gx+gy*gy);
        if(Gaze && now-LastMove<2250 && len>Height*.09){
            int target=Direction(gx,gy);
            if(sector<0){sector=target;lastTurn=now;}
            else if(now-lastTurn>=45 && target!=sector){
                int shift=(target-sector+16)&15;
                double center=sector*Math.PI/8;
                double projection=(gx*Math.Sin(center)-gy*Math.Cos(center))/len;
                if(projection<Math.Cos(Math.PI/13.5)){
                    sector=(sector+(shift<=8?1:15))&15;
                    lastTurn=now;
                }
            }
            return Look(sector);
        }
        sector=-1;
        if(AutoFire && now>NextFire && now-LastMove>2650 && now>HoldUntil && Vx*Vx+Vy*Vy<1){
            Play(10,now);FireMS=0;return Trick(0);
        }
        int idle=Frame(0,now);
        return Height>620 && (idle==0||idle==5)?110:idle;
    }
}
