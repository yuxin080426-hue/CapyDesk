using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Text;

// No capture of the desktop. Windows composites one transparent surface
// below the pet. The shell and applications underneath keep their input.
sealed class SkyOverlay:Window {
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetStyle(IntPtr w,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW",SetLastError=true)] static extern int SetStyle(IntPtr w,int index,int style);
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr w,IntPtr after,int x,int y,int width,int height,uint flags);
    const int pass=0x20|0x08000000|0x80; // transparent, no activate, tool window
    public IntPtr Handle {get{return new WindowInteropHelper(this).Handle;}}
    public bool PassesInput {get{return (GetStyle(Handle,-20)&(pass|0x80000))==(pass|0x80000);}}
    public readonly SkyShow show;
    readonly Point anchor;
    public readonly FireAim aim;
    readonly double size;
    readonly bool dim;
    double time,opacity;
    public SkyOverlay(Window pet,Rect area,bool isYear,string word,bool eco,bool shade,int shirt,bool love=false,bool vertical=false,bool aimMode=false){
        WindowStyle=WindowStyle.None;AllowsTransparency=true;ShowInTaskbar=false;
        Background=Brushes.Transparent;Topmost=true;ShowActivated=false;
        ResizeMode=ResizeMode.NoResize;Focusable=false;IsHitTestVisible=false;
        Title="CapyDesk · 烟花";Left=area.Left;Top=area.Top;Width=area.Width;Height=area.Height;
        var src=PresentationSource.FromVisual(pet);
        var scale=src.CompositionTarget.TransformToDevice;
        bool sleepCap=shirt==2&&!love&&!aimMode;
        var origin=pet.PointToScreen(new Point(pet.Width*(sleepCap?117:170)/340,pet.Width*(sleepCap?69:shirt==0?40:44)/340));
        Point corner=scale.Transform(area.TopLeft);
        double screenW=area.Width*scale.M11,screenH=area.Height*scale.M22;
        double k=Math.Min(1,Math.Sqrt((eco?820000:1640000)/(screenW*screenH)));
        int w=(int)Math.Max(32,Math.Round(screenW*k)),h=(int)Math.Max(32,Math.Round(screenH*k));
        var location=new Point((origin.X-corner.X)/screenW,(origin.Y-corner.Y)/screenH);
        anchor=new Point(w*location.X,h*location.Y);
        size=pet.Width*81/340*w/Width*(sleepCap?.38:1);dim=shade;
        show=new SkyShow(w,h,isYear,word,eco,location,love,vertical);
        show.companion=new Point(anchor.X+127*size/81,anchor.Y+138*size/81);
        if(aimMode)aim=new FireAim(show.light,anchor,size);
        SourceInitialized+=delegate{
            var hwnd=Handle;
            SetStyle(hwnd,-20,GetStyle(hwnd,-20)|pass);
            HwndSource.FromHwnd(hwnd).AddHook(Hit);
        };
    }
    static IntPtr Hit(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled){
        if(msg==0x84){handled=true;return new IntPtr(-1);}
        if(msg==0x21){handled=true;return new IntPtr(3);}
        return IntPtr.Zero;
    }
    public void OpenUnder(Window pet){
        Show();
        if(!PassesInput){Close();throw new InvalidOperationException("烟花层未能开启鼠标穿透");}
        SetWindowPos(Handle,aim==null?new WindowInteropHelper(pet).Handle:new IntPtr(-1),0,0,0,0,0x13);
    }
    public void ShowFrame(double t,double fade,bool more){
        time=t;opacity=fade;show.Render(t,anchor,more);InvalidateVisual();
    }
    public Point FromDesktop(Point pixel){
        Point p=PointFromScreen(pixel);
        return new Point(p.X*show.light.Width/Width,p.Y*show.light.Height/Height);
    }
    public void DrawTarget(double t,double age,SkySound audio){
        time=age;opacity=1;aim.Render(t,audio);InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc){
        if(show==null||opacity<=0)return;
        dc.PushTransform(new ScaleTransform(ActualWidth/show.light.Width,ActualHeight/show.light.Height));
        if(aim!=null)aim.Draw(dc,dim,time);
        else show.Draw(dc,time,anchor,size,dim,opacity);
        dc.Pop();
    }
}

partial class Pet {
    SkyOverlay sky;
    SkySound skyAudio;
    readonly SkyEvents alerts=new SkyEvents(),prelude=new SkyEvents();
    double skyZero,skyEnd,skyLast,fireStart;
    int celebratedYear;
    bool skyAuto,partyPage,portraitWanted,isFramed;
    Rect homeBeforeFrame;
    void EnterVertical(Rect crop){
        homeBeforeFrame=new Rect(Left,Top,Width,Height);
        Rect size=VerticalFrame.PetBox(crop,Width,false);
        isFramed=true;ClearInputs();b.key=0;
        Width=size.Width;Height=size.Height;Left=size.Left;Top=size.Top;
        UpdateLayout();InvalidateVisual();
    }
    void LeaveVertical(){
        if(!isFramed)return;
        isFramed=false;ClearInputs();b.key=0;
        Width=homeBeforeFrame.Width;Height=Width*DesignHeight/340;
        Left=homeBeforeFrame.Left;Top=homeBeforeFrame.Top;workSecond=-1;
        if(!shut){ClampToScreen();InvalidateVisual();}
    }
    string skyError="";
    readonly Art launchArt=new Art();
    readonly Brain launchActor=new Brain();
    static readonly double[] skyCues={-.80,0,.43,.71,1.3,2.66,2.99,3.72,4.94,5.8,6.23,7.4,8.46,9.6,10.48,12.25,14.5,15.52,15.92,16.59,17.03};
    static readonly int[] skyKinds={0,1,2,2,2,2,2,0,1,2,2,1,2,1,1,3,0,2,2,1,2};
    static double SkyLength(int mode){return mode==2?double.PositiveInfinity:mode==1?60:20;}
    static string YearWord(DateTime when){
        return (when.Month==1&&when.Day<=3?when.Year:when.Year+1).ToString();
    }
    bool FullScreenOnPet(){
        var active=GetForegroundWindow();Box a;
        if(active==IntPtr.Zero||!GetWindowRect(active,out a))return false;
        var r=Screen.FromHandle(new WindowInteropHelper(this).Handle).Bounds;
        if(a.x>r.Left||a.y>r.Top||a.r<r.Right||a.d<r.Bottom)return false;
        var text=new StringBuilder(80);GetClassName(active,text,80);
        string s=text.ToString();
        return s!="WorkerW"&&s!="Progman"&&s!="Shell_TrayWnd";
    }
    void BeginSky(bool year,bool automatic=false,double? lead=null,string title=null,bool love=false,bool aim=false){
        if(shut||shelved||!IsVisible)return;
        ResetShow();
        Rect area=WorkArea();
        if(area.IsEmpty){ClampToScreen();area=SystemParameters.WorkArea;}
        skyError="";
        try{
            if(!automatic&&portraitWanted){
                area=VerticalFrame.Crop(area);EnterVertical(area);
            }
            var layer=new SkyOverlay(this,area,year,title??(year?YearWord(DateTime.Now):"下班啦"),prefs.savePower,!prefs.clearSky,b.shirt,love,isFramed,aim);
            sky=layer;layer.OpenUnder(this);
            if(prefs.skyAudio&&!testing)skyAudio=new SkySound();
            skyAuto=automatic;
            fireStart=T;skyZero=fireStart+(lead??(year?3.0:1.04));
            skyEnd=aim?double.PositiveInfinity:skyZero+SkyLength(automatic?0:prefs.skyLength);
            skyLast=fireStart-.01;
            if(!automatic&&desk!=null)desk.Close();
            SkyFrame(fireStart);
            PaintFrame(fireStart);
            timer.Interval=TimeSpan.FromMilliseconds(16);
        }catch(Exception ex){
            StopSky();
            if(!(ex is InvalidOperationException||ex is System.ComponentModel.Win32Exception||ex is ArgumentException||ex is COMException||ex is OutOfMemoryException))throw;
            skyError="无法开启透明烟花，请切换节能模式后重试。";
            if(desk!=null&&page==7)Page(7);
        }
    }
    void StopSky(){
        if(sky==null){LeaveVertical();return;}
        if(Aim!=null){
            bool captured=Aim.dragging;CancelAim();
            if(captured&&IsMouseCaptured)ReleaseMouseCapture();
        }
        var old=sky;sky=null;
        LeaveVertical();
        art.WithFriend=false;
        if(old.IsVisible)old.Close();
        if(skyAudio!=null){skyAudio.Dispose();skyAudio=null;}
        skyAuto=false;nextMeal=Math.Max(nextMeal,T+12);
        if(!shut&&!shelved){PaintFrame(T);if(desk!=null&&page==7)Page(7);}
    }
    void SkyFrame(double t){
        if(sky==null)return;
        // Match skyZero = fireStart + 3. Subtracting can round a
        // three-second countdown up to 3.0000000000000004 seconds.
        if(t>=skyEnd||t>skyLast+3.0||shelved||(skyAuto&&prefs.quiet)){StopSky();return;}
        if(Aim!=null){skyLast=t;sky.DrawTarget(t,t-fireStart,skyAudio);return;}
        double now=t-skyZero,prev=skyLast-skyZero;
        if(skyAudio!=null){
            double part=Math.Floor(Math.Max(0,now)/SkyShow.Cycle)*SkyShow.Cycle;
            for(int i=0;i<skyCues.Length;i++){
                if(i==0&&part>0)continue;
                double at=part+skyCues[i];
                if(prev<at&&now>=at&&now-at<.23)skyAudio.Cue(skyKinds[i]);
            }
        }
        skyLast=t;
        if(now>3&&t-b.last>.42&&b.Effect(t)==""&&!b.mouseActive){
            b.start=t;
            b.eyeX+=(Math.Cos(now*1.93)*4-b.eyeX)*.21;
            b.eyeY+=(-1.9-b.eyeY)*.24;
        }
        sky.ShowFrame(now,Math.Min(1,Math.Min((t-fireStart)*5,(skyEnd-t)*2.4)),
            skyEnd-skyZero>(Math.Floor(Math.Max(now,0)/SkyShow.Cycle)+1)*SkyShow.Cycle+.1);
    }
    // Called on every tick even while shelved. Missed events never form a queue.
    void CheckSky(DateTime now){
        bool allow=!shut&&!shelved&&!prefs.quiet;
        int early=prelude.Tick(now.AddSeconds(3),null,false,allow&&prefs.newYearSky);
        int fire=alerts.Tick(now,prefs.shift,allow&&prefs.workSky,allow&&prefs.newYearSky);
        if(early==0&&fire==0)return;
        if(held||flying||b.dragging||demo>=0||focus.phase==2||desk!=null||(!testing&&FullScreenOnPet()))return;
        if(early==2){
            var zero=new DateTime(now.Year+1,1,1);
            if(sky==null&&celebratedYear!=zero.Year){
                celebratedYear=zero.Year;
                BeginSky(true,true,(zero-now).TotalSeconds,zero.Year.ToString());
            }
        }else if(fire==2&&celebratedYear!=now.Year&&sky==null){
            celebratedYear=now.Year;BeginSky(true,true,0,now.Year.ToString());
        }else if(fire==1&&sky==null)BeginSky(false,true);
    }
    // A separate actor for the first three seconds keeps synthetic Enter
    // completely separate from user input and persisted costume settings.
    static void DrawLaunch(Art a,Brain actor,Brain actual,DrawingContext dc,double time,bool love=false,bool vertical=false){
        double q=time+4;
        actor.shirt=actual.shirt;actor.hair=actual.hair;actor.board=actual.board;
        actor.family=actual.family;actor.hat=0;actor.room=actual.room;
        actor.eyeY=time>-.8?-2:0;actor.eyeX=time>-.8?-3:0;
        a.WithFriend=love;a.NoFruit=time>=-.80&&time<3.03;
        actor.hand=-1;actor.last=time<-.90?-100:3.10;actor.start=0;
        bool tap=time>=-.90&&time<-.71;actor.key=tap&&!vertical?13:0;actor.SetKey(13,tap&&!vertical);
        if(time>=.04&&time<1.59)actor.Act("loud",4.04,1.55);
        else{actor.fx="";actor.until=-1;}
        a.Draw(dc,actor,q);
    }
}
