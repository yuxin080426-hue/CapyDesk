using System;
using System.Windows;
using System.Windows.Media;
using System.Globalization;
using System.Windows.Input;
using System.Collections.Generic;

// The overlay itself is click-through. Only the pet's existing HWND can
// start a drag, and only from its visible orange. Coordinates are transient.
sealed class FireAim {
    readonly SkyLight pixels;
    readonly Point home;
    public readonly double size;
    readonly double unit,threshold;
    readonly Rect bounds;
    readonly List<Flash> active=new List<Flash>(4);
    double nextSpark;
    public double lastShot=-100;
    sealed class Flash {
        public AimBurst effect;
        public bool chain;
        public double start;
        public double previous;
    }
    readonly Point[] trace=new Point[24];
    int count,index;
    public Point target {get;private set;}
    public bool dragging {get;private set;}
    public bool chain {get{return (target-home).Length>=threshold;}}
    public bool Busy {get{return dragging||active.Count>0;}}
    public int Live {get{return active.Count;}}
    public int Shots {get;private set;}
    public bool LastChain {get;private set;}
    public FireAim(SkyLight surface,Point origin,double fruit){
        pixels=surface;home=target=origin;size=fruit;
        unit=Math.Max(.60,surface.unit);
        threshold=Math.Max(size*1.58,Math.Min(surface.Width*.265,surface.Height*.22));
        bounds=new Rect(2,2,surface.Width-4,surface.Height-4);
    }
    public void Press(){
        nextSpark=0;dragging=true;count=index=0;target=home;Move(home);
    }
    public void Cancel(){dragging=false;count=index=0;target=home;}
    public void Move(Point p){
        if(!dragging)return;
        target=VerticalFrame.Clamp(p,bounds);
        if(count>0&&(target-trace[(index+trace.Length-1)%trace.Length]).Length<3*unit)return;
        trace[index]=target;index=(index+1)%trace.Length;count=Math.Min(trace.Length,count+1);
    }
    public void Release(Point p,double t,SkySound audio){
        if(!dragging)return;
        Move(p);
        if((target-home).Length>Math.Max(8*unit,.22*size)){
            if(active.Count>=3)active.RemoveAt(0);
            LastChain=chain;
            active.Add(new Flash{start=t,chain=LastChain,effect=new AimBurst(pixels,target,LastChain,++Shots*47)});
            lastShot=t;
            if(audio!=null){active[active.Count-1].effect.Conduct(audio.mix,-.01,0);audio.Play();}
        }
        Cancel();
    }
    public void Render(double time,SkySound audio){
        pixels.Clear();
        for(int j=active.Count-1;j>=0;j--){
            Flash f=active[j];double age=time-f.start;
            if(age>=f.effect.Duration){active.RemoveAt(j);continue;}
            if(age<0)continue;
            if(audio!=null&&f.chain){
                int beforeShots=audio.mix.Fired;
                f.effect.Conduct(audio.mix,f.previous,age);
                if(beforeShots!=audio.mix.Fired)audio.Play();
            }
            f.previous=age;
            f.effect.Draw(age);
        }
        if(dragging){
            if(audio!=null&&time>=nextSpark&&(target-home).Length>size*.22){
                audio.Cue(Report.Fuse,target.X/pixels.Width,chain?.92:.62);nextSpark=time+.145;
            }
            Point a=target;
            for(int i=0;i<count;i++){
                Point p=trace[(index+trace.Length-1-i)%trace.Length];
                double k=1-i/(double)count;
                pixels.Line(p.X,p.Y,a.X,a.Y,chain?5:0,k);
                pixels.Star(p.X,p.Y,chain?5:1,k,.89);
                a=p;
            }
        }
        Point center=dragging?target:home;
        double radius=(dragging?Math.Max(21*unit,size*.36):size*.55)+3*unit*Math.Sin(time*5);
        int n=dragging&&chain?32:19;
        for(int j=0;j<n;j++){
            double phi=j*2*Math.PI/n+time*.84;
            pixels.Star(center.X+radius*Math.Cos(phi),center.Y+radius*Math.Sin(phi),dragging&&chain?5:0,.90,1.45);
        }
        pixels.Present();
    }
    static readonly Brush Shade=new SolidColorBrush(Color.FromArgb(75,6,10,22));
    static readonly Brush LabelBg=new SolidColorBrush(Color.FromArgb(226,45,29,30));
    public void Draw(DrawingContext dc,bool dim,double seconds){
        if(dim&&Busy)dc.DrawRectangle(Shade,null,new Rect(0,0,pixels.Width,pixels.Height));
        dc.DrawImage(pixels.bitmap,new Rect(0,0,pixels.Width,pixels.Height));
        if(dragging){
            double f=Math.Max(28*unit,size*.66);
            dc.DrawImage(Art.parts[1],new Rect(target.X-f/2,target.Y-f*.47,f,f*.94));
        }
        if(!dragging&&(seconds>5||Shots>0))return;
        string hint=dragging?(chain?"连放":"单朵"):"拖动橘子点火";
        double fs=Math.Max(13,19*unit);
        var text=new FormattedText(hint,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),
            fs,Brushes.PeachPuff,1);
        double width=text.Width+fs*1.3,height=text.Height+fs*.66;
        Point at=dragging?target:home;
        double x=Math.Min(pixels.Width-width-5,Math.Max(5,at.X-width/2));
        double y=at.Y-height-Math.Max(36*unit,size*.64);
        if(y<3)y=at.Y+Math.Max(36*unit,size*.64);
        dc.DrawRoundedRectangle(LabelBg,null,new Rect(x,y,width,height),height/2,height/2);
        dc.DrawText(text,new Point(x+fs*.65,y+fs*.33));
    }
}
partial class Pet {
    FireAim Aim {get{return sky==null?null:sky.aim;}}
    bool StartAim(Point local){
        var a=Aim;
        if(a==null)return false;
        var d=new Point(local.X*340/Width,local.Y*340/Width);
        if((d-new Point(170,40)).Length>44)return false;
        if(!CaptureMouse())return false;
        a.Press();Cursor=Cursors.Cross;return true;
    }
    Point AimPoint(Point local){
        return sky.FromDesktop(PointToScreen(local));
    }
    void CancelAim(){
        if(Aim!=null)Aim.Cancel();
        Cursor=null;
    }
    void ReleaseAim(Point local){
        if(Aim==null||!Aim.dragging)return;
        Aim.Release(AimPoint(local),T,skyAudio);
        Cursor=null;
        if(IsMouseCaptured)ReleaseMouseCapture();
    }
    void DrawAim(DrawingContext dc,double t){
        launchActor.family=b.family;launchActor.board=b.board;launchActor.room=b.room;
        launchActor.shirt=b.shirt;launchActor.hair=b.hair;launchActor.hat=0;
        launchActor.eyeX=Aim.dragging?Math.Max(-5,Math.Min(5,(Aim.target.X/sky.show.light.Width-.5)*13)):0;
        launchActor.eyeY=Aim.dragging?-2:0;
        launchActor.fx="";launchActor.until=0;launchActor.start=t;launchActor.last=-100;
        launchActor.ReleaseKeys();launchActor.key=0;
        launchArt.WithFriend=false;launchArt.DragFruit=true;
        launchArt.SkyGesture(t-Aim.lastShot,false,false,!Aim.dragging&&t-Aim.lastShot<3);
        if(!Aim.dragging&&t-Aim.lastShot<.65)launchActor.Act("loud",Aim.lastShot,.65);
        launchArt.Viewer=art.Viewer;launchArt.NoFruit=Aim.dragging;
        launchArt.Draw(dc,launchActor,t);
        launchArt.DragFruit=false;
    }
}
