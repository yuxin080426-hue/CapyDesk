using System;
using System.Windows;
using System.Windows.Input;

// Count completed horizontal strokes, not mouse events. Track the furthest
// point of a stroke so sub-pixel noise cannot manufacture a direction change.
sealed class Strokes {
    readonly double distance,timeout;
    double extreme,last=-100;
    int sign,count;
    public Strokes(double d,double seconds){distance=d;timeout=seconds;}
    public void Reset(){last=-100;count=sign=0;}
    public int Sample(double x,double t){
        if(t-last>timeout||t<last){
            extreme=x;sign=count=0;last=t;return 0;
        }
        double dx=x-extreme;
        if(sign*dx>0){extreme=x;return 0;}
        if(Math.Abs(dx)<distance)return 0;
        extreme=x;last=t;sign=Math.Sign(dx);
        return ++count;
    }
}
partial class Pet {
    readonly Strokes rocking=new Strokes(40,.53),stroking=new Strokes(26,.68);
    bool shaken;
    double pendingClick=-1;
    Point clickAt;
    void Press(object sender,MouseButtonEventArgs e){
        if(sky!=null){if(Aim!=null&&StartAim(e.GetPosition(this)))return;StopSky();return;}
        stroking.Reset();held=false;StopFlight();
        if(focus.phase==2||b.Effect(T)=="bath"){
            var pool=e.GetPosition(this);
            double px=pool.X*340/Width,py=pool.Y*340/Width;
            if(px>22&&px<318&&py>150&&py<234){b.splashAt=T;b.splashX=px;}
            return;
        }
        if(b.Effect(T)=="feed"||b.Effect(T)=="delivery")return;
        if(MultipleClick(e.ClickCount))return;
        if(demo>=0){ResetShow();return;}
        origin=e.GetPosition(this);b.grabPoint=new Point(origin.X*340/Width,origin.Y*340/Width);anchor=new Point(Left+origin.X,Top+origin.Y);
        prevX=anchor.X;shaken=false;held=CaptureMouse();
    }
    bool MultipleClick(int clicks){
        if(clicks>=2){
            pendingClick=-1;
            if(clicks%2==0)ActionNow("sulk",2.15);
            return true;
        }
        return false;
    }
    void Stroke(Point m,double t){
        if(m.X<70||m.X>270||m.Y<31||m.Y>128){stroking.Reset();return;}
        int n=stroking.Sample(m.X,t);
        if(b.fx=="dizzy"&&b.Effect(t)!="")return;
        if(n<2&&b.Effect(t)!="pat")return;
        if(n<2){b.soothe+=(Math.Max(-1,Math.Min(1,(m.X-170)/65))-b.soothe)*.18;return;}
        b.soothe=Math.Max(-1,Math.Min(1,(m.X-170)/65));
        if(b.Effect(t)!="pat"){
            pendingClick=-1;b.start=t;b.Act("pat",t,1.22);
        }else b.until=t+1.22;
        b.pat=t;b.start=t;
    }
    void Motion(object sender,MouseEventArgs e){
        Point p=e.GetPosition(this);
        if(sky!=null){if(Aim!=null&&Aim.dragging)Aim.Move(AimPoint(p));return;}
        double t=T;
        if(!held){
            if(!flying&&demo<0&&focus.phase!=2&&b.Effect(t)!="bath"&&b.Effect(t)!="feed"&&b.Effect(t)!="delivery"&&t-b.last>.28)Stroke(new Point(p.X*340/Width,p.Y*340/Width),t);
            else stroking.Reset();
            return;
        }
        var cursor=new Point(Left+p.X,Top+p.Y);
        if(!b.dragging&&(cursor-anchor).Length<6)return;
        if(!b.dragging){
            ResetShow();b.dragging=true;follow=false;tracked=IntPtr.Zero;
            b.fruit=-100;pendingClick=-1;rocking.Reset();rocking.Sample(0,t-.001);
        }
        Left=cursor.X-origin.X;Top=cursor.Y-origin.Y;
        double dx=cursor.X-prevX;prevX=cursor.X;
        Shake((cursor.X-anchor.X)*340/Width,t);
        b.sway=Math.Max(-17,Math.Min(17,b.sway*.58+dx*.39));
    }
    void Shake(double x,double t){if(rocking.Sample(x,t)>=4)shaken=true;}
    void DropPet(double t){
        b.dragging=false;b.landed=t;b.start=t;
        if(shaken){b.Act("dizzy",t,2.85);b.fruit=-100;}
        shaken=false;
    }
    void Release(object sender,MouseButtonEventArgs e){
        if(Aim!=null){ReleaseAim(e.GetPosition(this));return;}
        if(!held)return;
        bool drag=b.dragging;held=false;
        if(drag){ClampToScreen();if(!Launch(T,false)){DropPet(T);Remember(true);}}
        else{
            clickAt=new Point(origin.X*340/Width,origin.Y*340/Width);
            pendingClick=T+System.Windows.Forms.SystemInformation.DoubleClickTime*.001;
        }
        ReleaseMouseCapture();
    }
    void SingleClick(double t){
        if(pendingClick<0||t<pendingClick)return;
        pendingClick=-1;
        if(held||shelved||demo>=0)return;
        if(clickAt.X>155&&clickAt.X<220&&clickAt.Y>114&&clickAt.Y<193)b.Act("poke",t,1.2);
        else if(clickAt.Y<66&&Math.Abs(clickAt.X-170)<52)b.Act("fruit",t,3);
        else b.Act("blink",t,.36);
    }
}
