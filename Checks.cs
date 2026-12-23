using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

static class Checks {
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rectangle rect);static Rectangle TrueBounds(Form w){Rectangle q;GetWindowRect(w.Handle,out q);return Rectangle.FromLTRB(q.X,q.Y,q.Width,q.Height);} static void Check(bool cond,string name){
        if(!cond)throw new InvalidOperationException(name);
    }
    static Bitmap Snapshot(Surface f){
        using(var source=new Bitmap(f.Size.Width,f.Size.Height,4*f.Size.Width,PixelFormat.Format32bppPArgb,f.Bits)){
            Bitmap snap=new Bitmap(source.Width,source.Height,PixelFormat.Format32bppArgb);
            using(var g=Graphics.FromImage(snap))g.DrawImageUnscaled(source,0,0);
            return snap;
        }
    }
    public static int Run(){
        var t=Stopwatch.StartNew();
        var m=new Motion();
        var area=new Rectangle(0,0,2560,1540);
        m.X=1250;m.Y=1000;m.Height=500;
        for(int d=0;d<16;d++){
            double theta=d*Math.PI/8;
            Point pt=new Point((int)(m.X+Math.Sin(theta)*200),(int)(m.Y-377.5-Math.Cos(theta)*200));
            int result=m.Step(pt,area,800+d*150,.02);
            Check(result==Motion.Look(d),"gaze "+d+" seen="+result);
        }
        m.Drag(new Point(149,212),new Point(400,301),m.Foot);
        Check(m.Foot==new Point(1501,1089),"drag offset");
        m.Pause(5000,new Point(1800,200));
        m.Follow=true;
        for(int i=0;i<300;i++){
            m.Step(new Point(480,400),area,5010+i*16,.016);
            if(i<37)Check(m.Foot.X==1501,"drag hold");
        }
        Console.WriteLine("Follow: "+m.Foot);
        Check(Math.Abs(m.X-740)<6 && Math.Abs(m.Y-730)<6,"arrival");
        Point after=m.Foot;
        for(int i=0;i<120;i++)m.Step(new Point(480,400),area,10000+i*16,.016);
        Check(after==m.Foot,"unnecessary movement");
        m.Drag(Point.Empty,new Point(-9000,-12000),after);m.Resize(1370,new Rectangle(-1920,-130,1920,1050));
        Check(m.Foot.X<0&&m.Foot.X>-1920&&m.Height<1050&&m.Foot.Y-m.Height>=-130,"multi screen clamp");
        m.Resize(1,area);Check(m.Height==100,"shrink");
        m.Resize(1800,area);Check(m.Height==1370,"large");
        Console.WriteLine("Motion, timers, 16 sectors, negative monitor coordinates, size bounds passed.");
        using(var lib=new Library()){
            foreach(int h in new[]{200,520,840}){
                using(var layer=new Surface(h,true)){
                    for(int r=1;r<=4;r++){
                        int duration=r<=2?420:r==3?1120:960;
                        for(int ms=0;ms<duration;ms+=40){
                            layer.ComposeAction(lib,r,ms,h,500);
                            using(var frame=Snapshot(layer)){
                                for(int y=0;y<frame.Height;y++)
                                    Check(frame.GetPixel(0,y).A==0 && frame.GetPixel(frame.Width-1,y).A==0,"side clip");
                                for(int x=0;x<frame.Width;x++)
                                    Check(frame.GetPixel(x,0).A==0 && frame.GetPixel(x,frame.Height-1).A==0,"vertical clip");
                            }
                            layer.ComposeAction(lib,r,ms,h,0);
                            using(var frame=Snapshot(layer)){
                                for(int x=0;x<frame.Width;x++)
                                    Check(frame.GetPixel(x,frame.Height-h-4).A==0,"screen edge");
                            }
                        }
                    }
                }
                Console.WriteLine("Motion bounds OK "+h);
            }
            Check(lib.Count==109,"inventory");
            var ids=new HashSet<int>();
            for(int row=0;row<=9;row++)
                for(int ts=0;ts<Motion.Totals[row];ts+=20)ids.Add(Motion.Frame(row,ts));
            Check(ids.Count==73,"animation clip coverage");ids.Add(110);ids.Add(111);
            for(int i=120;i<124;i++) ids.Add(i); for(int i=130;i<138;i++) ids.Add(i);
            Directory.CreateDirectory("trick");
            Motion game=new Motion{Height=520,X=1000,Y=1100};
            Point cursor=new Point(500,500);
            game.Step(cursor,area,0,.02);
            Check(game.Step(cursor,area,7300,.02)==130,"auto trick");
            using(var layer=new Surface(520)){
                for(int ms=0;ms<Motion.FireTime;ms+=40){
                    int id=game.Step(cursor,area,7300+ms,.04);
                    Check(id==Motion.Trick(ms),"fire phase");
                    layer.ComposeFire(lib.Get(id,520),520,ms,500);
                    using(var frame=Snapshot(layer)){
                        frame.Save("trick/"+(ms/40).ToString("D3")+".png",ImageFormat.Png);
                    }
                }
                Check(game.Step(cursor,area,14000,.03)<120,"leave trick");
            }
            Console.WriteLine("Auto fire and 166-frame motion sequence passed");
            foreach(int size in new[]{200,520,840}){
                long start=t.ElapsedMilliseconds;
                foreach(int id in ids){
                    var f=lib.Get(id,size);
                    Check(f.Gap+f.Size.Height<=size+5,"bounds "+id);
                    using(Bitmap frame=Snapshot(f)){
                        Check(frame.GetPixel(0,0).A==0,"alpha");
                        Check(frame.GetPixel(f.Size.Width/2,f.Size.Height/3).A>200,"visible "+id);
                        if((size==840&&(id==0||id==110||id==111||id==94)) || (size==520&&(id==0||id==93||id==104||id==32||id==42)))
                            frame.Save("check-"+size+"-"+id+".png",ImageFormat.Png);
                    }
                }
                Console.WriteLine("All frames: {0}px {1}ms",size,t.ElapsedMilliseconds-start);
            }
        }
        using(var w=new Companion(true)){
            w.Show();
            Action<string,object[]> call=delegate(string name,object[] args){
                typeof(Companion).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(w,args);
            };
            call("BuildMenu",new object[]{});
            var state=(Motion)typeof(Companion).GetField("model",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(w);
            state.X=800;state.Y=950;state.Height=520;
            call("Render",new object[]{0,true});
            Rectangle orig=TrueBounds(w);
            state.Drag(Point.Empty,new Point(-105,33),state.Foot);
            call("Render",new object[]{0,false});
            Console.WriteLine("Bounds test {0} -> {1}",orig,TrueBounds(w)); Check(orig.X-TrueBounds(w).Left==105 && TrueBounds(w).Top-orig.Y==33,"layered window movement");
            call("ScaleTo",new object[]{660});
            Check(TrueBounds(w).Height==664,"window height "+w.Height);
            call("Render",new object[]{94,true});
            call("Render",new object[]{111,true});
            call("Render",new object[]{120,true});
            Check(TrueBounds(w).Height>800,"extra space for flame");
            state.AutoFire=false;state.Follow=true;
            call("Save",new object[]{});
            state.Height=200;state.AutoFire=true;state.Follow=false;
            call("ReadPrefs",new object[]{});
            Check(state.Height==660 && !state.AutoFire && state.Follow,"restore preferences");
            Console.WriteLine("Saved preferences and restored size and follow mode");
            w.Close();
        }
        Console.WriteLine("Passed transparent window redraw, move, resize.");
        return 0;
    }
}
