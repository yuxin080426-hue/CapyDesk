using System;
using System.Windows;
using System.Windows.Media;

partial class Art {
    double lean,torsoY,mouseGrip,previousFrame=-1;
    public bool Viewer;
    double BoardX{get{return Viewer?133.25:206.75;}}
    int MouseSide{get{return Viewer?1:-1;}}
    readonly double[] angles={0,0},depths={0,0};
    double EaseFrame(double t){
        double gap=t-previousFrame;previousFrame=t;
        return gap<=0||gap>.15?1:1-Math.Exp(-gap*34);
    }
    internal double KeyX(int key){
        if(key<1)return 170;
        for(int r=0;r<codes.Length;r++){
            int i=Array.IndexOf(codes[r],key);
            if(i<0)continue;
            double x=13;
            for(int j=0;j<i;j++)x+=KeyWidth(r,j);
            return BoardX+MouseSide*(x+KeyWidth(r,i)/2-170)*BoardScale;
        }
        return 170;
    }
    const double BoardScale=.75;
    static double KeyWidth(int r,int i){
        return (r==4?(i==3?6.25:1.25):i==0?first[r]:i==rows[r].Length-1?15-first[r]-i+1:1)*21;
    }
    void UpdatePose(Brain b,double ease,double age,bool grip,bool occupied){
        // Move the whole upper body towards the desk. Sockets remain fixed to it.
        mouseGrip+=( (grip?1:0)-mouseGrip )*(occupied?1:ease*.87+.13);
        double x=KeyX(b.key);
        double weight=occupied?0:1-Smooth((age-.08)/.16);
        int row=0;
        for(int i=0;i<codes.Length;i++)if(Array.IndexOf(codes[i],b.key)>=0)row=i;
        double press=Smooth(age/.048)*weight;
        double shoulder=x<170?98:242;
        double goal=b.key==32?-14*MouseSide:b.key==0||ExtraKey(b.key)!=null?0:Math.Max(-22,Math.Min(17,(x-shoulder)*.51));
        double side=goal*press*(1-mouseGrip)+mouseGrip*(25*MouseSide+b.mouseX*.63);
        double lift=(row*2.65)*press*(1-mouseGrip)+mouseGrip*(16+b.mouseY*.4);
        lean+=(side-lean)*ease;torsoY+=(lift-torsoY)*ease;
        if(occupied){lean=torsoY=0;}
    }
    void Arms(Brain b,double t,double ease,bool bare,bool resting,int hand,double breath){
        double age=t-b.last;
        bool mapped=cap!=null&&ExtraKey(b.key)==null;
        double slap=fx=="sulk"?Math.Exp(-Math.Pow((dt-.47)*13,2)):0;
        double pulse=(.15+.85*Smooth(age/.05))*(1-Smooth((age-.09)/.115));
        for(int side=-1;side<=1;side+=2){
            if(fx=="feed"||fx=="delivery"&&dt>=2.55)continue;
            double sx=170+side*72+lean,sy=185+torsoY;
            int i=side<0?0:1;
            move(sx,sy);
            if(b.dragging){
                double swing=side*6-b.sway*.8+breath*3;
                rot(swing,0,0);Paw(5,side,0,24,0,91);pop();Sleeve(b,side,swing);
            }else if(fx=="loud"){
                double k=Smooth(dt/.28)*Smooth((b.until-t)/.23);
                double turn=-side*172*k;
                rot(turn,0,0);Paw(0,side,0,34,0,108);pop();Sleeve(b,side,turn);
            }else if(fx=="hug"||fx=="angry"&&dt<1.4){
                Paw(3,side,-side*18,11+breath,0,94);Sleeve(b,side,side*58);
            }else if(fx=="probe"&&side==1){
                Paw(2,side,5,-6+4*Math.Sin(dt*9),-92,80);Sleeve(b,side,-120);
            }else{
                bool two=b.key==32;
                bool strike=!bare&&!resting&&(mapped?(two||side==(target<170?-1:1)):side==hand);
                double k=strike?pulse:0;
                double reach=two?BoardX+side*37:target;
                double theta=mapped?Math.Atan2(sx-reach,Math.Max(38,level+3-sy))*180/Math.PI:side*15;
                double neutral=side*(19+breath*1.5);
                double turn=neutral+(theta-neutral)*k;
                double extension= (mapped?Math.Min(25,Math.Max(0,level-sy-43)):12)*k+slap*12;
                if(b.key==13&&strike)extension-=6*Math.Exp(-Math.Pow((age-.018)*50,2));
                if(fx=="fruit"&&side>0)turn-=48*Smooth((dt-1.26)/.32)*(1-Smooth((dt-1.89)/.36));
                if(side==MouseSide&&mouseGrip>.01){
                    double mouseAngle=Math.Atan2(sx-(170+MouseSide*133+b.mouseX),254+b.mouseY-sy)*180/Math.PI;
                    turn+=(mouseAngle-turn)*mouseGrip;
                    extension+=((b.mouseLeft||b.mouseRight?15:10)+b.mouseY*.35-extension)*mouseGrip;
                }
                angles[i]+=(turn-angles[i])*ease;
                depths[i]+=((resting?8:extension)-depths[i])*ease;
                double angle=angles[i],offset=15+depths[i]*.8;
                if(!bare){
                    double radians=angle*Math.PI/180;
                    E(-Math.Sin(radians)*(offset+35),Math.Max(42,Math.Cos(radians)*(offset+34)),25,8,"shadow");
                }
                // One whole limb, fixed size. Only the concealed end slides inside the sleeve.
                rot(angle,0,0);
                if(!resting&&(b.shirt==0||b.shirt==4)){
                    // Keep the root planted while the rounded wrist slides forward.
                    g.PushClip(new EllipseGeometry(new Point(0,-3),21,25));
                    Paw(0,side,0,8,0,92);pop();
                }
                Paw(resting?1:0,side,0,offset,0,resting?78:92);
                pop();
                Sleeve(b,side,angle);
            }
            pop();
        }
    }
}
