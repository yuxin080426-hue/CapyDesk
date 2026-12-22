using System;
using System.Windows;
using System.Windows.Media;

partial class Art {
    static double Unit(double n){return Math.Min(1,Math.Max(0,n));}
    Point FruitPos(double u){
        if(u<.8)return new Point(170+165*u,43-75*u+455*u*u);
        if(u<1.6){double h=(u-.8)/.8;return new Point(302-29*h,274-210*h*(1-h));}
        if(u<1.97){double k=Smooth((u-1.6)/.37);return new Point(273+12*k,274-103*k);}
        double v=Unit((u-1.97)/1.03);
        return new Point(285-115*v,171-130*v-196*v*(1-v));
    }
    void Backdrop(int room,double t){
        if(room==0)return;
        g.PushClip(new RectangleGeometry(new Rect(6,7,328,286),24,24));

        Sprite(rooms[room-1],170,150,328,328);pop();
    }
    void Stack(Brain b,double t){
        double u=t-b.stackAt;
        int total=b.stack==5&&fx=="stack"?Math.Min(5,(int)(u*3)+1):b.stack;
        double fall=b.stack==5?Unit((u-1.85)/.75):0;
        for(int i=0;i<total;i++){
            double x=170+Math.Sin(t*6+i*.4)*(5+6*i),y=152-i*30;
            x+=(i-2)*57*fall;y+=(252-y)*fall*fall-Math.Sin(Math.PI*fall)*9;
            move(x,y);rot(Math.Sin(t*6+i)*11+(i-2)*fall*83,0,0);
            R(-22,-15,44,34,7,"#956349");R(-22,-17,44,34,7,"key");
            if(b.icons.Count>i&&b.icons[i]!=null)g.DrawImage(b.icons[i],new Rect(-15,-15,30,30));
            else{R(-19,-14,38,28,5,rainbow[i]);Say(new[]{"PDF","ZIP","PNG","TXT","MP4"}[i],0,0,11);}
            pop();pop();
        }
        if(fall==1){
            Stars(170,139,t);
            for(int i=0;i<5;i++){
                double xx=46+i*62;
                R(xx-30,234+Math.Sin(i)*8,58,52,9,new[]{"rose","wood","jade","key","blue"}[i]);if(i<b.icons.Count&&b.icons[i]!=null)g.DrawImage(b.icons[i],new Rect(xx-17,242+Math.Sin(i)*8,34,34));else Say(new[]{"PDF","ZIP","PNG","TXT","MP4"}[i],xx,260+Math.Sin(i)*8,13);
            }
        }
    }
    void Courier(Brain b,double t){
        if(dt<2.55){

            double x=-75+181*(1-Math.Pow(1-Unit(dt/1.05),2))+325*Math.Pow(Unit((dt-1.63)/.92),2);
            E(x,288,85,11,"shadow");
            Sprite(kit[5],x,219+Math.Sin(20*t)*1.3,151,148);
        }else Feed(b,dt-2.55);
    }
    void Feed(Brain b,double elapsed){Meal(b,elapsed);}
    public void Clock(DrawingContext dc,string value){
        g=dc;R(8,8,106,30,12,"#EC234C44");Say(value,61,23,13,white);
    }
    void Cursor(double x,double y,double angle){
        move(x,y);rot(angle,0,0);D("M0 0 L0 38 10 30 17 46 25 42 18 27 31 27Z",white,3);pop();pop();
    }
    public void Draw(DrawingContext dc,Brain b,double t,bool inBath=false){
        g=dc;time=t;skin=b.board;fx=b.Effect(t);dt=t-b.since;
        bath=(inBath||fx=="bath")&&!b.dragging;
        if(bath)fx="bath";
        g.PushClip(new RectangleGeometry(new Rect(0,0,340,300)));
        theme=fx=="midnight"?2:fx=="santa"?1:season;
        if(fx=="chute"){Airborne(b,t);pop();return;}
        if(!b.dragging&&fx!="angry"&&fx!="peek"){
            Backdrop(b.room,t);
            if(!bath)FestiveBack(t);
        }
        double u=fx=="angry"?Unit((dt-1.35)/1.6)-Unit((dt-4.05)/.9):0;
        double landing=t-b.landed;
        move(305*u,landing<.33?-9*Math.Abs(Math.Sin(landing*18))*(1-landing/.33):fx=="fall"?-95*Math.Abs(Math.Sin(dt*8))*Math.Max(0,1-dt):fx=="peek"?139:0);
        if(b.dragging){
            E(170,288,93,8,"#193C2419");
            double gx=b.grabPoint.X,gy=b.grabPoint.Y;
            move(gx,gy);Scale(.87);
            // Rotate about the point that was actually grabbed.
            rot(b.sway,0,0);move(-gx,-gy);
        }
        bool pile=b.stack>0&&!bath&&!b.dragging;
        if(pile){move(56,134);Scale(.65);}
        
        if(bath)Spa(b,t);else Core(dc,b,t);
        if(pile){pop();pop();Stack(b,t);}
        if(b.dragging){pop();pop();pop();pop();}
        if(!bath&&(b.family||WithFriend)&&!pile){
            string s=b.State(t);
            if(b.dragging)Pup(52+17*Math.Sin(t*8),239+7*Math.Abs(Math.Cos(t*9)),t,s);
            else if(s=="sleep")Pup(170,101,t,s);
            else{
                double px=297+2*Math.Sin(t*2);
                move(px,154);Scale(.78);
                E(0,67,44,10,"shadow");
                R(-39,39,78,28,12,"base");R(-41,36,82,12,6,"jade");
                Pup(0,-friendJump,t,WithFriend?(NoFruit?"bath":"gift"):s=="rush"||s=="smoke"?"tap":s);pop();pop();
            }
        }
        if(!bath&&theme==0&&t-b.fruit<3){
            var p=FruitPos(t-b.fruit);move(p.X,p.Y);rot(360*Unit((t-b.fruit)/1.6),0,0);Hat(b.hat,t);pop();pop();
        }
        
        if(fx=="delivery")Courier(b,t);
        if(fx=="feed")Feed(b,dt);
        if(fx=="hug")Cursor(153,184,-15);
        if(fx=="probe")Cursor(275,154,8);
        if(fx=="sulk"&&dt>.2&&dt<1.5){move(255,86);Scale(1+.08*Math.Sin(20*t));D("M-11 -3 Q-4 -3 -4 -11 M4 -11 Q4 -3 11 -3 M11 4 Q4 4 4 11 M-4 11 Q-4 4 -11 4",null,0);g.DrawGeometry(null,P(4,"#E75130"),paths["M-11 -3 Q-4 -3 -4 -11 M4 -11 Q4 -3 11 -3 M11 4 Q4 4 4 11 M-4 11 Q-4 4 -11 4"]);pop();pop();}
        if(fx=="pat"){move(270,93-21*(dt%1.3));D("M0 11 Q-32 -8 -13 -14 Q-6 -17 0 -9 Q7 -18 14 -14 Q31 -4 0 11Z",pink,2);pop();}
        if(fx=="bin"){R(114,183,112,99,12,"#BADCD9",4);R(102,180,136,17,6,"#EFFBFA",3);Say("回收站",170,235,20);}
        if(fx=="angry"){
            if(dt<1.4){rot(-6,170,227);R(104,181,132,98,6,"#BB905D");R(104,178,132,98,6,"key");Say("辞职信",170,207,21);L(122,232,210,232,1.5,fur);L(122,244,185,244,1.5,fur);E(212,254,8,8,"#C25235");pop();}
            else if(dt<3.1){L(62,230,111,189,5);R(19,200,73,75,12,"warm",1);L(55,205,55,272,7,milk);E(30,280,7,7,ink);E(80,280,7,7,ink);}
            else if(dt<4.25)Pup(-6,210,t,"idle");
        }
        pop();
        if(!bath&&!b.dragging&&fx!="angry"&&fx!="peek")FestiveFront(t);
        pop();
    }
}
