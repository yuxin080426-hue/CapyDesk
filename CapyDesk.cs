using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Runtime.InteropServices;

partial class Pet{
    Focus focus=new Focus();
    bool outfitDemo,featureDemo;
    int ShowLength{get{return featureDemo?22:outfitDemo?Brain.OutfitDuration:Brain.Duration;}}
    bool exact,testing,held,inside,unlocked;
    double nextMeal=600,prevX;
    Point origin,anchor;
    Random dice=new Random();
    string prior="";
    public Pet(string config=null){
        prefsPath=config??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CapyDesk","settings.json");
        testing=config!=null;prefs=new Preferences();
        Title="CapyDesk · 阿困";WindowStyle=WindowStyle.None;AllowsTransparency=true;
        Background=null;Topmost=true;ShowActivated=false;ResizeMode=ResizeMode.NoResize;
        Width=374;Height=330;Home();
        MouseWheel+=(o,e)=>{
            if(IsMouseOver&&Keyboard.Modifiers==ModifierKeys.Control){
                ZoomPet(e.Delta,e.GetPosition(this));e.Handled=true;
            }
        };
        MouseRightButtonUp+=delegate{OpenDesk();};
        MouseLeftButtonDown+=Press;MouseMove+=Motion;MouseLeftButtonUp+=Release;
        LostMouseCapture+=delegate{if(Aim!=null&&Aim.dragging)CancelAim();held=b.dragging=false;stroking.Reset();};
        MouseLeave+=delegate{stroking.Reset();};
        AllowDrop=true;
        DragOver+=(o,e)=>{e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
        Drop+=(o,e)=>{
            var files=e.Data.GetData(DataFormats.FileDrop) as string[];
            e.Effects=DragDropEffects.None;e.Handled=true;
            if(files!=null&&files.Length>0)AddFiles(files,T);
        };
        Loaded+=delegate{Startup();};
        Closed+=delegate{Finish();};
        timer.Interval=TimeSpan.FromMilliseconds(40);timer.Tick+=delegate{Advance(T);};
    }
    void Home(){var a=SystemParameters.WorkArea;Left=a.Right-Width-16;Top=a.Bottom-Height;}
    void ResetShow(){StopSky();StopFlight();ClearInputs();pendingClick=-1;stroking.Reset();demo=-20;b.fx="";b.until=-1;b.key=0;b.start=T;b.scare=b.shock=-1;b.count=0;b.last=-100;}
    void ActionNow(string name,double duration){
        ResetShow();double t=T;
        b.stack=0;b.icons.Clear();b.fruit=-100;
        if(name=="demo"||name=="outfits"||name=="features"){cueIndex=0;featureDemo=name=="features";outfitDemo=name=="outfits";demo=t;return;}
        if(name=="feed"||name=="delivery"){b.stress=0;}
        b.Act(name,t,duration);
        if(name=="midnight"){miniLast=-.01;UpdateSkyAudio();SoundTick(t);}
        if((name=="feed"||name=="delivery")&&b.portion==5)b.reward=(b.hat+1+dice.Next(4))%5;
    }
    Point at;
    double still;
    void Advance(double t){
        if(dirty&&t>=saveAfter)SaveChanges();
        int before=focus.phase;
        if(demo>=0&&t-demo>=ShowLength)ResetShow();
        FlyTick(t);SingleClick(t);focus.Tick(t);b.Tick(t);
        if(demo>=0&&featureDemo&&!shelved)FeatureSounds(t-demo);
        CheckSky(DateTime.Now);SoundTick(t);
        if(shelved)return;
        if(b.giftReady){b.giftReady=false;b.hat=b.reward;b.board=(b.board+1+dice.Next(3))%4;Remember();}
        UpdateMouse(t);
        if(before!=focus.phase){
            if(demo<0){ResetShow();b.stack=0;b.icons.Clear();b.fruit=-100;}
            if(desk!=null&&page==4)Page(4);
        }
        if(activeAct>=0&&b.Effect(t)==""){
            activeAct=-1;if(desk!=null&&page==0)Page(0);
        }
        if(!unlocked&&!prefs.quiet&&t>=1800){unlocked=b.family=true;}
        if(sky==null&&demo<0&&!held&&!b.dragging&&desk==null){
            if(t-b.last>.38&&b.Effect(t)=="")DesktopTick(t);
            if(!prefs.quiet&&!b.mouseActive&&t>=nextMeal&&focus.phase==0&&b.Effect(t)==""&&b.stack==0&&t-b.last>2){
                nextMeal=t+600;b.food=dice.Next(5);ActionNow("delivery",5.75);
                
            }
            System.Drawing.Point mouse;
            if(GetCursorPos(out mouse)){
                var m=PointFromScreen(new Point(mouse.X,mouse.Y));
                double x=m.X*340/Width,y=m.Y*340/Width;
                b.eyeX+=(Math.Max(-6,Math.Min(6,(x-170)/21))-b.eyeX)*.25;
                b.eyeY+=(Math.Max(-2,Math.Min(2,(y-111)/60))-b.eyeY)*.25;
                if((m-at).Length>3){still=t;at=m;if(b.fx=="probe"||b.fx=="hug")b.until=t;}
                                inside=x>50&&x<290&&y>45&&y<268;
                // Interest is only a brief response when the pointer approaches,
                // not a continuous stimulus or an input history.
                bool near=x>27&&x<313&&y>20&&y<270;
                if(near&&!b.noticeNear&&!prefs.quiet&&focus.phase!=2&&t-b.last>.38&&b.Effect(t)==""&&t-b.noticeAt>2.1)b.noticeAt=t;
                b.noticeNear=near;
                if(focus.phase!=2&&!prefs.quiet&&t-b.last>.5&&inside&&b.Effect(t)==""&&t-still>2.2&&t-still<2.6)b.Act("probe",t,1.6);
                if(focus.phase!=2&&!prefs.quiet&&t-b.last>.5&&inside&&t-still>5&&t-still<6&&b.Effect(t)=="")b.Act("hug",t,3);
            }
        }
        string state=b.State(t);
        if(demo<0&&focus.phase==0&&state=="play"&&prior!=state)b.slacks++;
        prior=state;
        b.sway*=.88;
        if(sky!=null)SkyFrame(t);
        PaintFrame(t);
        if(desk!=null)RefreshDesk(t);
        bool fast=art.NeedsFaceFrames(t)||(t>=b.noticeAt&&t-b.noticeAt<1.23)||b.mouseActive||t-mouseAt<.65||demo>=0||b.dragging||t-b.last<.55||t-b.fruit<3||b.stack>0||b.Effect(t)!=""||state=="play"||focus.phase==2;

        int ms=fast?(prefs.savePower?42:22):(prefs.savePower?145:62);
        if(sky!=null)ms=Aim!=null&&!Aim.Busy?65:prefs.savePower?45:17;
        if(timer.Interval.TotalMilliseconds!=ms)timer.Interval=TimeSpan.FromMilliseconds(ms);
    }
    // The desktop window and the control panel share the same retained scene.
    readonly DrawingGroup frame=new DrawingGroup();
    DrawingImage PreviewImage(){
        var scene=new DrawingGroup();
        scene.Children.Add(new GeometryDrawing(Brushes.Transparent,null,new RectangleGeometry(new Rect(0,0,340,300))));
        scene.Children.Add(frame);
        return new DrawingImage(scene);
    }
    void PaintFrame(double t){
        if(shelved||shut)return;
        DateTime now=DateTime.Now;WorkTick(now);
        art.SetSeason(demo>=0||sky!=null?3:prefs.holiday,now);
        double d=t-demo;
        using(var g=frame.Open()){
            art.WithFriend=sky!=null&&sky.show.love;
            art.SkyGesture(t-skyZero,sky!=null&&sky.show.year,art.WithFriend,sky!=null&&Aim==null);
            if(Aim!=null)DrawAim(g,t);
            else if(sky!=null&&t-skyZero<3.08){
                launchArt.Viewer=art.Viewer;DrawLaunch(launchArt,launchActor,b,g,t-skyZero,sky.show.love,isFramed,sky.show.year);
            }else if(demo>=0&&d<ShowLength)art.Draw(g,featureDemo?Brain.Features(d):outfitDemo?Brain.OutfitDemo(d):Brain.Demo(d),d);
            else{
                art.Draw(g,b,t,focus.phase==2&&b.Effect(t)=="");
                if(focus.phase!=0&&b.Effect(t)==""&&!b.dragging)art.Clock(g,focus.Label(t));
            }
        }
    }
    protected override void OnRender(DrawingContext g){
        g.PushTransform(new ScaleTransform(Width/340,Width/340));
        g.DrawDrawing(frame);if(ShowStrip)g.DrawDrawing(workStrip);g.Pop();
    }
    [STAThread]public static int Main(string[] args){
        if(args.Length==2)return Verify(args);
        return StartSingle();
    }
}
