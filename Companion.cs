using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Reflection;
using System.ComponentModel;

sealed class PetTheme : ProfessionalColorTable
{
    static Color paper=Color.FromArgb(255,251,246);
    static Color line=Color.FromArgb(233,213,201);
    static Color highlight=Color.FromArgb(252,226,220);
    public override Color ToolStripDropDownBackground {get{return paper;}}
    public override Color ImageMarginGradientBegin {get{return paper;}}
    public override Color ImageMarginGradientMiddle {get{return paper;}}
    public override Color ImageMarginGradientEnd {get{return paper;}}
    public override Color MenuItemSelected {get{return highlight;}}
    public override Color MenuItemBorder {get{return highlight;}}
    public override Color MenuBorder {get{return line;}}
    public override Color SeparatorDark {get{return line;}}
    public override Color SeparatorLight {get{return paper;}}
    public override Color CheckBackground {get{return highlight;}}
    public override Color CheckSelectedBackground {get{return highlight;}}
}
sealed class Companion : Form
{
    const string Title="焰 · Pyra HD";
    const int RestoreMessage=0x8000+412;
    readonly Library art=new Library();
    readonly Motion model=new Motion();
    readonly System.Windows.Forms.Timer loop=new System.Windows.Forms.Timer();
    readonly Stopwatch watch=Stopwatch.StartNew();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly string prefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PyraHD","preferences.txt");
    NotifyIcon tray;
    Surface action; int actionHeight; Surface fire; int fireHeight; ToolStripMenuItem autoFire,look,follow,pin,size,hide,normal,stand,original;
    bool pressing,dragging,hidden,paused,testing,hasFrame,dirty;
    long prev,saveAt,pausedUntil;
    Point down,anchor,lastPosition;
    int shown=-1,lastHeight; long lastPress=-10000;
    Point lastClick;
    Rectangle work;
    int workTick;
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {
        get{
            var c=base.CreateParams;
            c.ExStyle|=0x80000|0x80|0x08000000; // layered, tool window, no activation
            return c;
        }
    }
    public Companion(bool test){
        testing=test;
        Text=test?Title+" QA":Title;
        FormBorderStyle=FormBorderStyle.None;
        AutoScaleMode=AutoScaleMode.None;
        StartPosition=FormStartPosition.Manual;
        ShowInTaskbar=false;
        TopMost=true;
        Icon=Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
        Size=new Size(2,2);Location=new Point(-20000,-20000);
        if(test){prefs=Path.Combine(Environment.CurrentDirectory,"qa","settings.txt");return;}
        work=Screen.PrimaryScreen.WorkingArea;
        model.Height=Math.Min(480,(int)(work.Height*.37));
        model.X=work.Right-model.Height*.46-18;model.Y=work.Bottom-18;
        ReadPrefs();
        work=Area();model.Fit(work);
        BuildMenu();
        tray=new NotifyIcon{Icon=Icon,Text=Title+"  |  右键设置 · 双击唤回",Visible=true};
        tray.MouseClick+=delegate(object s,MouseEventArgs e){
            if(e.Button==MouseButtons.Right)OpenMenu();
        };
        tray.MouseDoubleClick+=delegate(object s,MouseEventArgs e){if(e.Button==MouseButtons.Left)Recall();};
        loop.Tick+=Tick;
        loop.Interval=25;
        Cursor=Cursors.Hand;


    }
    void ReadPrefs(){
        try{
            if(!File.Exists(prefs))return;
            string[] p=File.ReadAllText(prefs).Split(',');
            if(p.Length<7)return;
            int[] v=Array.ConvertAll(p,int.Parse);
            if(v[2]<100||v[2]>1370)return;
            var pt=new Point(v[0],v[1]-v[2]/2);
            if(Screen.FromPoint(pt).Bounds.Contains(pt)){model.X=v[0];model.Y=v[1];}
            model.Height=v[2];model.Gaze=v[3]!=0;model.Follow=v[4]!=0;TopMost=v[5]!=0;
            if(v.Length>=8)model.AutoFire=v[7]!=0; if(v[6]==110||v[6]==111)model.Portrait=v[6];
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(FormatException){}catch(OverflowException){}
    }
    void CommitSoon(){dirty=true;saveAt=watch.ElapsedMilliseconds+600;}
    void Save(){
        if(pressing)return;
        dirty=false;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(prefs));
            File.WriteAllText(prefs,string.Join(",",new int[]{model.Foot.X,model.Foot.Y,model.Height,model.Gaze?1:0,model.Follow?1:0,TopMost?1:0,model.Portrait,model.AutoFire?1:0}));
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    Rectangle Area(){
        Point pt=new Point(model.Foot.X,model.Foot.Y-model.Height/2);
        return Screen.FromPoint(pt).WorkingArea;
    }
    ToolStripMenuItem Item(ToolStripItemCollection list,string label,Action callback){
        var item=new ToolStripMenuItem(label);
        item.ForeColor=Color.FromArgb(65,39,46);
        if(callback!=null)item.Click+=delegate{
            callback();CommitSoon();
        };
        list.Add(item);return item;
    }
    void SetPortrait(int frame){
        model.Stop();model.Portrait=frame;model.Playing=-1;model.Pause(watch.ElapsedMilliseconds,Cursor.Position);
        Render(frame==0?0:frame,true);
    }
    void BuildMenu(){
        var items=menu.Items;
        menu.Renderer=new ToolStripProfessionalRenderer(new PetTheme());
        menu.Font=new Font("Microsoft YaHei UI",10);
        menu.ShowImageMargin=false;menu.ShowCheckMargin=true;
        var title=new ToolStripLabel("焰    /    PYRA  HD");
        title.Font=new Font(menu.Font,FontStyle.Bold);
        title.ForeColor=Color.FromArgb(166,43,52);title.Padding=new Padding(3,6,3,6);
        items.Add(title);
        items.Add(new ToolStripSeparator());
        look=Item(items,"转头看鼠标",delegate{
            if(model.Portrait!=0){SetPortrait(0);model.Gaze=true;}
            else model.Gaze=!model.Gaze;
            model.LastMove=watch.ElapsedMilliseconds;
        });
        follow=Item(items,"跟着鼠标走",delegate{
            model.Follow=!model.Follow;
            if(model.Follow && model.Portrait!=0)SetPortrait(0);
            model.Stop();
        });
        Item(items,"指尖弹火",delegate{if(hidden)ShowPet();model.Play(10,watch.ElapsedMilliseconds);});
        autoFire=Item(items,"待机时玩火",delegate{model.AutoFire=!model.AutoFire;model.NextFire=watch.ElapsedMilliseconds+4000;});
        pin=Item(items,"保持置顶",delegate{TopMost=!TopMost;});
        items.Add(new ToolStripSeparator());
        size=Item(items,"大小",null);
        foreach(int val in new[]{200,320,420,520,640,800,1000,1200,1370}){
            int h=val;
            Item(size.DropDownItems,h+" px",delegate{ScaleTo(h);}).Tag=h;
        }
        Item(size.DropDownItems,"适应屏幕",delegate{ScaleTo(1370);});
        var mode=Item(items,"显示模式",null);
        normal=Item(mode.DropDownItems,"动态陪伴",delegate{SetPortrait(0);});
        stand=Item(mode.DropDownItems,"高清站姿 · 静态",delegate{SetPortrait(110);});
        original=Item(mode.DropDownItems,"招手原画 · 静态",delegate{SetPortrait(111);});
        var action=Item(items,"播放动作",null);
        string[] names={"眨眼","向右跑","向左跑","招手","跳跃","失落","等待","敲键盘","审查","环顾四周"};
        for(int i=0;i<names.Length;i++){
            int row=i;
            Item(action.DropDownItems,names[i],delegate{
                if(hidden)ShowPet();
                model.Play(row,watch.ElapsedMilliseconds);
            });
        }
        items.Add(new ToolStripSeparator());
        Item(items,"回到右下角",Recall);
        hide=Item(items,"暂时隐藏",delegate{
            if(hidden)ShowPet();
            else{hidden=true;Hide();loop.Stop();}
        });
        Item(items,"退出",Close);
        menu.Opening+=delegate{
            paused=true;
            autoFire.Checked=model.AutoFire;look.Checked=model.Gaze && model.Portrait==0;
            follow.Checked=model.Follow;pin.Checked=TopMost;
            hide.Text=hidden?"显示焰":"暂时隐藏";
            normal.Checked=model.Portrait==0;stand.Checked=model.Portrait==110;original.Checked=model.Portrait==111;
            size.Text="大小   ·   "+model.Height+" px";
            foreach(ToolStripItem item in size.DropDownItems)
                ((ToolStripMenuItem)item).Checked=item.Tag!=null && (int)item.Tag==model.Height;
        };
        menu.Closed+=delegate{paused=false;model.Pause(watch.ElapsedMilliseconds,Cursor.Position);};
    }
    void OpenMenu(){
        if(menu.Visible)return;
        Win.SetForegroundWindow(Handle);
        menu.Show(Cursor.Position);
    }
    void ShowPet(){hidden=false;Show();hasFrame=false;loop.Start();}
    void Recall(){
        work=Screen.PrimaryScreen.WorkingArea;
        model.Stop();model.Follow=false;model.Gaze=true;
        model.Height=Math.Min(450,(int)(work.Height*.36));
        model.X=work.Right-model.Height*.46-15;model.Y=work.Bottom-18;
        model.Fit(work);model.Play(3,watch.ElapsedMilliseconds);
        TopMost=true;ShowPet();CommitSoon();
    }
    void ScaleTo(int value){
        work=Area(); model.Resize(value,work);
        model.HoldUntil=watch.ElapsedMilliseconds+650;
        Render(shown>=0?shown:0,true);
        CommitSoon();
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==RestoreMessage && !testing){Recall();return;}
        if(m.Msg==0x007E||m.Msg==0x02E0){hasFrame=false;workTick=0;}
        base.WndProc(ref m);
        if(m.Msg==0x02E0){hasFrame=false;workTick=0;}
    }
    protected override void OnShown(EventArgs e){
        base.OnShown(e);if(testing)return;
        model.Pause(watch.ElapsedMilliseconds,Cursor.Position);
        if(model.Portrait==0)model.Play(3,watch.ElapsedMilliseconds);
        Render(model.Portrait==0?30:model.Portrait,true);
        prev=watch.ElapsedMilliseconds;model.NextFire=prev+6200;loop.Start();
    }
    void Render(int id,bool force){
        Surface surf;
        if(id>=10 && id<50){
            if(action==null||actionHeight!=model.Height){
                if(action!=null)action.Dispose();
                action=new Surface(model.Height,true);actionHeight=model.Height;
            }
            action.ComposeAction(art,id/10,model.ActionMs,model.Height,model.Y-model.Height-work.Top);
            surf=action;force=true;
        }else surf=art.Get(id,model.Height);
        if(id>=120){
            if(fire==null || fireHeight!=model.Height){
                if(fire!=null)fire.Dispose();
                fire=new Surface(model.Height);fireHeight=model.Height;
            }
            fire.ComposeFire(surf,model.Height,model.FireMS,model.Y-model.Height-work.Top);
            surf=fire;force=true;
        }
        Point foot=model.Foot;
        Point p=new Point(foot.X-surf.Size.Width/2,foot.Y-surf.Gap-surf.Size.Height+2);
        if(force||!hasFrame||id!=shown||model.Height!=lastHeight){
            surf.Draw(Handle,p,testing);
            lastHeight=model.Height;shown=id;hasFrame=true;
        }else if(p!=lastPosition){
            Win.SetWindowPos(Handle,IntPtr.Zero,p.X,p.Y,0,0,0x15);
        }
        lastPosition=p;
    }
    void Tick(object sender,EventArgs e){
        long now=watch.ElapsedMilliseconds;
        double dt=Math.Min(.05,Math.Max(.001,(now-prev)*.001));prev=now;
        if(dirty && now>saveAt)Save();
        if(pressing||paused||hidden||now<pausedUntil)return;
        Point mouse=Cursor.Position;
        if(workTick--<=0 || (model.Follow&&!work.Contains(mouse))){
            workTick=32;
            var area=model.Follow?Screen.FromPoint(mouse).WorkingArea:Area();
            if(area!=work){
                work=area;model.Fit(work);model.Stop();
            }
        }
        int id=model.Step(mouse,work,now,dt);
        Render(id,false);
        int delay=id>=10 && id<50?16:id>=120?24:model.Follow?16:model.Gaze?32:65;
        if(loop.Interval!=delay)loop.Interval=delay;
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left || menu.Visible)return;
        pressing=true;dragging=false;down=Cursor.Position;anchor=model.Foot;
        Capture=true;model.Stop();
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        if(!pressing)return;
        Point p=Cursor.Position;
        if(Math.Abs(p.X-down.X)+Math.Abs(p.Y-down.Y)>5)dragging=true;
        if(!dragging)return;
        model.Drag(down,p,anchor);
        Render(shown<0?0:shown,false);
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);
        if(e.Button==MouseButtons.Right){OpenMenu();return;}
        if(!pressing || e.Button!=MouseButtons.Left)return;
        pressing=false;Capture=false;
        Point mouse=Cursor.Position;
        long now=watch.ElapsedMilliseconds;
        if(dragging){
            model.Drag(down,mouse,anchor);
            work=Area();model.Fit(work);model.Pause(now,mouse);
            model.HoldUntil=now+1300;
            Render(shown>=120?0:shown<0?0:shown,false);
            lastPress=-10000;CommitSoon();
        }else if(model.Portrait==0){
            bool twice=now-lastPress<SystemInformation.DoubleClickTime && Math.Abs(mouse.X-lastClick.X)+Math.Abs(mouse.Y-lastClick.Y)<18;
            model.Play(twice?4:3,now);lastPress=twice?-10000:now;lastClick=mouse;
        }
        dragging=false;
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);
        if(pressing&&!Capture && (Control.MouseButtons&MouseButtons.Left)!=0){
            pressing=false;dragging=false;model.Fit(Area());model.Stop();
        }
    }
    protected override void OnMouseWheel(MouseEventArgs e){
        if(!pressing&&e.Delta!=0){
            int step=Math.Max(20,Math.Min(75,model.Height/10));
            ScaleTo(model.Height+Math.Sign(e.Delta)*step);
            pausedUntil=watch.ElapsedMilliseconds+180;
        }
        base.OnMouseWheel(e);
    }
    protected override void OnFormClosing(FormClosingEventArgs e){loop.Stop();Save();base.OnFormClosing(e);}
    protected override void Dispose(bool disposing){
        if(disposing){
            if(tray!=null){tray.Visible=false;tray.Dispose();tray=null;}
            loop.Dispose();menu.Dispose();art.Dispose();if(action!=null)action.Dispose();if(fire!=null)fire.Dispose();
        }
        base.Dispose(disposing);
    }
    [STAThread]
    public static int Main(string[] args){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
#if TEST
        return Test();
#else
        using(var mutex=new Mutex(false,@"Local\PyraHD.Standalone.1.0")){
            bool own=false;
            try{
                try{own=mutex.WaitOne(0);}catch(AbandonedMutexException){own=true;}
                if(!own){
                    var h=Win.FindWindow(null,Title);
                    if(h!=IntPtr.Zero)Win.PostMessage(h,RestoreMessage,IntPtr.Zero,IntPtr.Zero);
                    return 0;
                }
                using(var app=new Companion(false)){Application.Run(app);}
                return 0;
            }finally{if(own)mutex.ReleaseMutex();}
        }
#endif
    }
#if TEST
    static int Test(){try{return Checks.Run();}catch(Exception e){for(;e!=null;e=e.InnerException){Console.WriteLine(e.GetType().Name);Console.WriteLine(e.Message);Console.WriteLine(e.StackTrace);}return 1;}}
#endif
}
