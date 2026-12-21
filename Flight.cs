using System;
using System.Windows;
using System.Windows.Media;

partial class Pet {
    bool flying;
    double skyTop,skyFloor,skyStart,skyDuration;
    static bool HighEnough(Rect area,double top,double height){
        double drop=area.Bottom-height-top;
        return top<=area.Top+area.Height*.39&&drop>=Math.Max(135,height*.53);
    }
    bool Launch(double t,bool autoFollow){
        if(prefs.noChute||shaken||focus.phase==2)return false;
        var area=WorkArea();
        if(area.IsEmpty||!HighEnough(area,Top,Height))return false;
        ClearInputs();pendingClick=-1;b.stack=0;b.icons.Clear();b.fruit=-100;
        skyTop=Top;skyFloor=area.Bottom-Height;skyStart=t;
        skyDuration=Math.Min(4.8,1.55+(skyFloor-skyTop)/295);
        flying=true;b.dragging=false;b.start=t;b.landed=-100;
        b.Act("chute",t,skyDuration);
        if(!autoFollow){fixedPlace=new Point(Left,skyFloor);prefs.placed=true;Remember();}
        return true;
    }
    void FlyTick(double t){
        if(!flying)return;
        double u=Math.Max(0,Math.Min(1,(t-skyStart)/skyDuration));
        // Free fall for the first tenth, a brief opening brake, then steady descent.
        double dist=DropDistance(u);
        Top=skyTop+(skyFloor-skyTop)*dist;
        if(u>=1){
            flying=false;ClampToScreen();b.landed=b.start=t;b.fx="";b.until=-1;
            if(!follow)Remember(true);
        }
    }
    static double DropDistance(double u){
        return u<.10?14*u*u:u<.18?.14+2.8*(u-.10)-12.5*(u-.10)*(u-.10):.284+.716*(u-.18)/.82;
    }
    void StopFlight(){
        if(!flying)return;
        flying=false;b.fx="";b.until=-1;b.start=T;
        if(!follow)Remember(true);
    }
}
partial class Art {
    readonly Brain pilot=new Brain{dragging=true};
    void Airborne(Brain b,double t){
        double duration=b.until-b.since;
        double progress=Unit(dt/duration);
        double open=Smooth((progress-.045)/.12);
        double deploy=open*(1+.055*Math.Sin((progress-.16)*43)*Math.Exp(-Math.Max(0,progress-.16)*13));
        double sway=7*Math.Sin(dt*4.5)*open*(1-Smooth((progress-.78)/.22));
        double lift=Smooth((1-progress)/.12);
        double scale=.86-.28*open*lift;
        double cy=148+57*open*lift;
        double top=66-86*(1-lift);
        double cx=170+sway*1.6;
        double y=cy+5*scale;
        if(theme==1)Snow(t);
        if(progress>.78)E(170,293,92*(1-lift),6,"shadow");
        double width=260*deploy;
        if(open>.05&&lift>.01){
            g.PushOpacity(Smooth((open-.05)/.46)*Smooth(lift/.62));
            for(int sign=-1;sign<=1;sign+=2){
                double hand=cx+sign*99*scale;
                for(int k=0;k<3;k++){
                    double edge=170+sign*width*(.15+.15*k);
                    double rim=top+deploy*(39-k*4)+sign*sway*k/2;
                    L(edge,rim,hand,y+sign*(-sway)*scale*1.7,2.6,"#AC532711");
                    L(edge,rim,hand,y+sign*(-sway)*scale*1.7,1.22,"#FFF3D0");
                }
            }
            move(170,top);rot(sway*.42,0,0);
            Sprite(winter[0],0,0,width,Math.Max(1,219*deploy));pop();pop();pop();
        }
        pilot.shirt=b.shirt;pilot.hair=b.hair;pilot.sway=sway;
        move(cx,cy);Scale(scale);rot(-sway,0,0);move(-170,-150);
        Body(pilot,t,true);Collar(pilot);
        for(int sign=-1;sign<=1;sign+=2){
            L(170+sign*83,166,170+sign*28,245,13,"#633420");
            L(170+sign*83,166,170+sign*28,245,8,"#C55035");
        }
        R(135,230,70,14,5,"#633420");R(156,227,28,19,4,"#F5B248");R(162,232,16,9,2,"#834133");
        if(theme==1)Sprite(winter[2],178,213,155,93);
        Face(progress<.26?2:3,t,pilot,false);
        if(theme!=0)Sprite(winter[theme==1?1:5],174,53,111,92);
        else {move(170,36);Scale(.78);Hat(b.hat,t);pop();pop();}
        for(int sign=-1;sign<=1;sign+=2){
            move(170+sign*75,193);
            double turn=-sign*146;
            rot(turn,0,0);Paw(0,sign,0,16,0,91);pop();
            Sleeve(pilot,sign,turn);pop();
        }
        pop();pop();pop();pop();
    }
}
