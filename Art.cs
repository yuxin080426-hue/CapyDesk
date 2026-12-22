using System;
using System.Windows;
using System.Windows.Media;
using System.Collections.Generic;

partial class Art {
    public bool NoFruit,WithFriend,DragFruit; internal int LastFace {get;private set;}
    DrawingContext g;
    const string ink="#41251D", fur="#A06640", honey="#D89C61", milk="#F2D7AF", white="#FFF8DE", mint="#E75929", pink="#FF7462";
    static Dictionary<string,Brush> colors=new Dictionary<string,Brush>();
    static Dictionary<string,Geometry> paths=new Dictionary<string,Geometry>();
    Brush B(string s){
        if(s==null)return null;
        if(!colors.ContainsKey(s)){var b=(Brush)new BrushConverter().ConvertFromString(s); b.Freeze(); colors[s]=b;}
        return colors[s];
    }
    Pen P(double w,string c=ink){
        if(w==0)return null;
        var p=new Pen(B(c),w); p.LineJoin=PenLineJoin.Round;p.StartLineCap=p.EndLineCap=PenLineCap.Round;return p;
    }
    void E(double x,double y,double a,double b,string c,double w=0){g.DrawEllipse(B(c),P(w),new Point(x,y),a,b);}
    void R(double x,double y,double a,double b,double r,string c,double w=0){g.DrawRoundedRectangle(B(c),P(w),new Rect(x,y,a,b),r,r);}
    void L(double x,double y,double a,double b,double w=4,string c=ink){g.DrawLine(P(w,c),new Point(x,y),new Point(a,b));}
    void D(string d,string c=null,double w=4){
        if(!paths.ContainsKey(d)){var h=Geometry.Parse(d);h.Freeze();paths[d]=h;}
        g.DrawGeometry(B(c),P(w),paths[d]);
    }
    void move(double x,double y){g.PushTransform(new TranslateTransform(x,y));}
    void rot(double a,double x,double y){g.PushTransform(new RotateTransform(a,x,y));}
    void pop(){g.Pop();}

    static readonly string[][] rows={
        "Esc 1 2 3 4 5 6 7 8 9 0 - = Back".Split(' '),
        "Tab Q W E R T Y U I O P [ ] \\".Split(' '),
        "Caps A S D F G H J K L ; ' Enter".Split(' '),
        "Shift Z X C V B N M , . / Shift".Split(' '),
        "Ctrl Win Alt SPACE Alt Win Fn Ctrl".Split(' ')};
    static readonly int[][] codes={
        new[]{27,49,50,51,52,53,54,55,56,57,48,189,187,8},
        new[]{9,81,87,69,82,84,89,85,73,79,80,219,221,220},
        new[]{20,65,83,68,70,71,72,74,75,76,186,222,13},
        new[]{160,90,88,67,86,66,78,77,188,190,191,161},
        new[]{162,91,164,32,165,92,-1,163}};
    static readonly double[] first={1,1.5,1.75,2.25,1.25};
    static readonly Dictionary<string,FormattedText> labels=new Dictionary<string,FormattedText>();
    void Text(string s,double x,double y,bool big){
        var id=(big?"#":"")+s;
        if(!labels.ContainsKey(id))labels[id]=new FormattedText(s,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),big?16:s.Length>1?6.6:9.5,B(ink),1.0);
        var f=labels[id];g.DrawText(f,new Point(x-f.Width/2,y-f.Height/2));
    }
    static string ExtraKey(int k){
        if(k>=112&&k<=135)return "F"+(k-111);
        switch(k){
            case 192:return "~";case 46:return "Del";case 45:return "Ins";
            case 37:return "←";case 38:return "↑";case 39:return "→";case 40:return "↓";
            case 33:return "PgUp";case 34:return "PgDn";case 35:return "End";case 36:return "Home";
            case 106:return "×";case 107:return "+";case 109:return "-";case 110:return ".";case 111:return "/";
            case 144:return "Num";case 145:return "ScrL";case 44:return "PrtSc";case 19:return "Pause";
            default:return null;
        }
    }
    public static bool Known(int k){if(ExtraKey(k)!=null)return true;foreach(var row in codes)if(k>0&&Array.IndexOf(row,k)>=0)return true;return false;}
    double target=170,level;
    Point mouth;
    Brain heldKeys;
    string cap;
    readonly DrawingGroup[] boards=new DrawingGroup[8];
    void keyboard(Brain b,int key,double press){
        heldKeys=b;
        move(BoardX,296);g.PushTransform(new ScaleTransform(BoardScale,.74));move(-170,-296);
        Keys(key,press);pop();pop();pop();
        if(cap!=null){target=BoardX+(target-170)*BoardScale;level=296+(level-296)*.74;}
        else if(press>0&&key>0){cap=ExtraKey(key);target=Viewer?287:53;level=230;}
        heldKeys=null;DeskMouse(b);
    }
    void Keys(int key,double press){
        int slot=skin+(Viewer?4:0);
        if(skin==2||key>0&&press>0||heldKeys!=null&&heldKeys.AnyDown){DrawKeys(key,press);return;}
        cap=null;
        if(boards[slot]==null){
            var original=g;var cache=new DrawingGroup();
            using(var cg=cache.Open()){g=cg;DrawKeys(0,0);}
            g=original;cache.Freeze();boards[slot]=cache;
        }
        g.DrawDrawing(boards[slot]);
    }
    void DrawKeys(int key,double press){
        cap=null;

        R(3,205,334,92,14,skin==0?"base":skin==1?"#7399CA":skin==2?"#272742":"#D58596");
        R(3,199,334,90,14,skin==0?"wood":skin==1?"blue":skin==2?"#444260":"rose");
        R(9,203,322,81,9,skin==2?"#151128":"#826953");
        L(20,201,320,201,1.2,"#B4FFFFFF");
        for(int j=0;j<3;j++)E(294+j*8,292,2,1.3,j==0?"#FFCD66":"#FFF4C9");
        for(int r=0;r<5;r++){
            double edgeX=13;
            for(int i=0;i<rows[r].Length;i++){
                string name=rows[r][i];
                double w=KeyWidth(r,i),x=Viewer?edgeX:340-edgeX-w;
                edgeX+=w;
                bool tapped=key==codes[r][i]&&press>0;
                bool down=tapped||heldKeys!=null&&heldKeys.IsDown(codes[r][i]);
                double y=204+15.65*(Viewer?r:4-r)+(down?2.8:0);
                if(tapped){target=x+w/2;cap=name;level=y+6;}

                bool orange=name=="Esc"||name=="Enter";
                bool green=name.Length>1&&name!="SPACE";
                string top=down?"#FFD052":orange?"warm":green?"jade":"key";
                if(!down){
                    if(skin==1)top=green?"#7DC7E0":"blue";
                    if(skin==2)top=rainbow[((int)(time*5)+i+r)%rainbow.Length];
                    if(skin==3)top=green?"#FC91BB":"rose";
                }
                R(x,y,w-1.1,14.9,4,down?"#EF8D25":skin==1?"#7496B5":skin==2?"#585979":skin==3?"#D2859B":orange?"#B35B2F":green?"#71988C":"#C0A48A");
                R(x+.45,y,w-2.0,11.8,3.9,top);
                L(x+3.8,y+1.1,x+w-5,y+1.1,.85,"#99FFFFFF");
                if(!Viewer)rot(180,x+w/2-.6,y+5.9);
                if(name=="SPACE"&&!down){
                    move(x+w/2,y+6);if(skin==3){E(0,1,4,3,"#BB4760");for(int k=-1;k<2;k++)E(k*4,-3,1.3,1.3,"#BB4760");pop();if(!Viewer)pop();continue;}E(0,1,5,4.2,"#FF8733");L(0,-3,3,-5,2,"#42724C");
                    L(-19,1,-10,1,1,"#BD9866");L(10,1,19,1,1,"#BD9866");pop();
                }else Text(name,x+w/2-.6,y+5.9,false);
                if(!Viewer)pop();
            }
        }
    }

    void Core(DrawingContext dc,Brain b,double t){
        g=dc;
        string s=b.State(t);
        if(fx=="sulk"||fx=="blink"||bath||b.dragging||fx=="delivery"||fx=="feed"||fx=="angry"||fx=="hug"||fx=="stack"||fx=="fruit"||fx=="dizzy"||fx=="pat"||fx=="poke"||fx=="loud"||fx=="bin"||fx=="peek"||fx=="fall"||fx=="probe"||b.stack>0)s="idle";
        if(fx=="nap")s="sleep";
        if(fx=="santa"||fx=="midnight"||theme==2&&Math.Abs(secondsToMidnight)<10&&s=="sleep")s="idle";
        if(fx=="phone"&&t>=b.scare)s="play";
        bool bed=s=="sleep"&&!bath;
        bool bare=bed||bath||b.dragging||fx=="angry"||fx=="peek"||fx=="bin";
        cap=null;
        double idlePhone=Math.Max(0,t-b.start-8);
        double phoneTime=fx=="phone"?dt:idlePhone<.35?idlePhone:idlePhone<13?.35+(idlePhone-.35)*2/12.65:2.35+idlePhone-13;
        double slide=1-Smooth(phoneTime/.32);
        double raise=Smooth((phoneTime-2.35)/.5);
        double fall=Smooth((phoneTime-2.85)/.24);
        double bounce=Math.Max(0,phoneTime-3.09);
        double phoneY=203+slide*42-39*raise+39*fall-12*Math.Sin(bounce*15)*Math.Exp(-bounce*6);
        double phoneTilt=2.6*Math.Sin(t*2.5)-8*raise+8*fall+5*Math.Sin(bounce*16)*Math.Exp(-bounce*6);
        bool hit=s=="play"&&phoneTime>3.04&&phoneTime<3.58;
        move(0,0);
        bool panic=s=="rush"||s=="smoke",smoke=s=="smoke", flop=s=="flop", stare=s=="stare", play=s=="play", caught=s=="caught",sleep=s=="sleep";
        double breath=.78*Math.Sin(t*2.35)+.22*Math.Sin(t*3.73+.8), beat=Math.Sin(t*25), age=t-b.last;
        UpdateLook(t,b,(!b.dragging&&(s=="idle"||s=="tap"||play)),play);
        double drop=flop?Smooth((age-.32)*4.7):sleep?1:stare?1-Smooth(age*4):0;
        double press=1-Smooth((age-.115)/.11);
        int hand=b.hand;
        double ease=EaseFrame(t);
        bool gripMouse=!bare&&!play&&!flop&&b.mouseEnabled&&b.mouseActive&&(fx==""||fx=="blink");
        UpdatePose(b,ease,age,gripMouse,bare||play||flop||fx=="feed"||fx=="delivery"||fx=="loud");
        double cuddle=fx=="pat"?Smooth(dt/.22)*Smooth((b.until-t)/.35):0;
        double temper=fx=="sulk"?Smooth((dt-.12)/.16)*Smooth((b.until-t)/.25):0;
        double snub=temper*Smooth((dt-.7)/.45);
        double dizzy=fx=="dizzy"?Math.Sin(dt*10)*Math.Exp(-dt*.67):0;
        double bow=fx=="loud"?Smooth(dt/.25)*Smooth((b.until-t)/.28):0;
        double lift=(bare||flop?0:-11)+breath*1.85+drop*39+(panic?beat*2:0)-(caught?6:0)-(stare?6:0)+press*4;
        if(!b.dragging)E(170,286,154,14,"shadow");
        if(!bare)g.PushClip(new RectangleGeometry(new Rect(0,0,340,227)));
        move(lean,torsoY);
        Body(b,t,bare);
        if(!bed&&!bath)Collar(b);
        pop();
        if(!bare)pop();
        if(bed){R(28,97,284,182,46,"wood");R(33,102,274,159,40,"key");}
        
        double liftChin=(!bed&&b.shirt!=0&&!play&&!flop&&fx!="loud"&&fx!="feed"&&fx!="delivery"&&fx!="hug"?8:0);
        double headX=lean+9*cuddle*b.soothe-11*snub+5*dizzy,headY=torsoY*.64+lift-liftChin+bow*29+(bath?-3:0)+(hit?6*Math.Exp(-6*Math.Max(0,phoneTime-3.1)):0)+cuddle*(2+2*Math.Cos(t*9))+temper*3;
                double notice=t-b.noticeAt;
        double interest=skyPose<0&&fx==""&&s=="idle"&&!b.dragging?Smooth(notice/.18)*Smooth((1.23-notice)/.38):0;
        headY+=nod+5*Math.Abs(flinch)-4.8*interest;headX+=4.2*flinch;
        bool dining=fx=="feed"||fx=="delivery"&&dt>=2.55;
        if(dining&&b.portion!=5){
            double u=fx=="feed"?dt:dt-2.55;
            double window=Bell(u,.54,1.2,.13)+Bell(u,1.62,2.65,.15);
            headY+=window*(b.portion==2||b.portion==0?1.5:3.3)*Math.Sin(u*21)+4*Math.Exp(-Math.Pow((u-2.69)*9,2));
            headX+=window*1.8*Math.Cos(u*11);
        }

        // Let the silhouette of the moving cheek hide each shoulder.
        // Raised hands and handheld objects still pass in front of the muzzle.
        bool underCheeks=!bed&&!bath&&!play&&!dining&&fx!="loud"&&fx!="hug"&&fx!="probe"&&fx!="angry";
        if(caught&&age<.11){
            double retreat=Smooth(age/.11);
            g.PushClip(new RectangleGeometry(new Rect(0,0,340,232)));
            Sprite(kit[4],173,205+64*retreat,177,164);
            pop();
        }
        if(theme==1&&!bath&&!bed&&!play&&!flop){
            move(181+lean,202+headY*.61);
            const string line="M-89 -22 Q-18 -1 88 -21 L88 58 -89 58Z";
            D(line,null,0);g.PushClip(paths[line]);
            Sprite(winter[2],0,0,178,103);pop();pop();
        }
        if(underCheeks){
            if(!bare)keyboard(b,b.key,press);
            Arms(b,t,ease,bare,flop,hand,breath);
        }
        if(play)PhoneShoulders(b);
        if(dining)MealShoulders(b);
        move(headX,headY);
        if(theme!=0&&!bath)move(0,6);
        double turnHead=lean*.128+dizzy*13-7*snub-cuddle*b.soothe*8+skyTilt+headFollowX*.38-headFollowY*.18+(stare?-9:play?breath*2:flop?4*drop:breath*.85);
        rot(turnHead,170,126);


        // Normal blinks are layered over each eye; they no longer swap the mouth.
        bool rest=s=="idle"||s=="tap";
        int pose=(fx=="midnight"&&dt>=3||fx=="santa"||theme==2&&secondsToMidnight<0&&secondsToMidnight>-10)?3:fx=="sulk"?(dt<.18?2:dt<1.76?4:0):fx=="blink"||fx=="loud"?1:hit||fx=="dizzy"||panic&&!smoke?5:stare||caught||smoke||fx=="poke"||fx=="fall"?2:
            bath||fx=="pat"||fx=="feed"||fx=="delivery"&&dt>=2.55||play&&phoneTime>1.45&&phoneTime<2.45?3:
            flop||sleep?1:fx=="angry"?4:play&&phoneTime>4&&Math.Sin(t*.83)>.75?3:0;
        var lip=new RotateTransform(turnHead,170,126).Transform(new Point(172+(rest||play?FaceLookX:0),(b.shirt==3?174:169)+(rest||play?FaceLookY:0)));
        mouth=new Point(lip.X+headX,lip.Y+headY+(theme!=0&&!bath?6:0));
        if(WithFriend&&rest&&fx!="loud")pose=3;
                if(rest&&fx==""&&interest>.35)pose=CuriousPose;
        if(fx=="sulk"&&dt>=.45&&dt<1.76)pose=SkepticalPose;
        if(play&&!caught&&!hit&&phoneTime>.62&&phoneTime<2.20)pose=SneakPose;
        double giftTime=fx=="delivery"?dt-2.55:dt;
                if(dining&&b.portion==5&&giftTime>.10&&giftTime<=.35)pose=CuriousPose;
        if(dining&&b.portion==5&&giftTime>.35&&giftTime<1.72)pose=SparklePose;
        if(skyPose>=0&&rest&&(fx==""||fx=="loud"||fx=="blink"))pose=skyPose;
        LastFace=pose;
        Face(pose,t,b,rest||play,pose==3?skyBlush:0);
        if(fx=="dizzy")Stars(170,72,t);
        if(bath)Towel();
        else if(bed&&b.family){}
        else if(theme!=0){
            double tilt=3*Math.Sin(t*2.6);
            rot(tilt,170,47);
            Sprite(winter[theme==1?1:5],theme==1?181:170,55+liftChin*.55,theme==1?134:110,theme==1?102:92);
            pop();
            if(theme==2&&(fx!="midnight"?secondsToMidnight>0||secondsToMidnight< -10:dt<3))Sprite(winter[4],170,64+liftChin*.55,63,56);
        }
        else if(!NoFruit&&b.stack==0&&t-b.fruit>=3){
        if(!DragFruit&&!WithFriend&&b.shirt==2&&b.hat==0){move(117,73);Scale(.38);Orange();pop();pop();}
        else{
        E(170,57,32,7,"shadow");
        // The mandarin lifts off, then rolls towards the lower ear.
        move(170-lean*.5+11*dizzy+5*cuddle*b.soothe+(panic?beat*4:stare?-20:flop?23*drop:breath*2),38+liftChin*.56+(bare||flop?0:6)-(panic?Math.Abs(beat)*3:press*2)+(stare||flop?3:0));
        rot(22*dizzy-lean*.53+(panic?10*beat:stare?-28:flop?25:breath*4),0,0);
        Hat(b.hat,t);pop();pop();}}

        // Anchor the bubble to the nostril, including during head tilts.
        move(184+(rest||play?FaceLookX:0),143+(rest||play?FaceLookY:0));
        double elapsed=t-b.popped;
        if(pose!=2&&pose!=SparklePose&&pose!=CuriousPose&&!(skyPose>=0&&(pose==3||pose==5))&&(fx!="loud"||Math.Abs(flinch)>.001||DragFruit||NoFruit)&&!panic&&!caught&&!stare&&!bath&&!hit&&!(fx=="delivery"&&dt>2.5)&&fx!="poke"&&fx!="feed"&&fx!="angry"&&fx!="sulk"&&elapsed>=.24){
            double size=(sleep||flop?1.22:play?.5:.70)+.18*Math.Sin(t*3.4)-.28*press;
            rot(b.dragging?-b.sway:sleep||flop?-100:play?-25:-12+breath*8-29*flinch,0,0);
            g.PushTransform(new ScaleTransform(size,size));
            D("M-2 0 Q-2 7 -7 13 C-28 42 20 52 15 23 Q13 15 5 8 L2 0Z","foam",.7);
             
            L(-6,21,-7,27,3.1,"#F9FFFF");E(-4,32,1.9,1.9,"#FFFFFF");pop();pop();
        }else if(elapsed>=0&&elapsed<.24){
            double r=8+elapsed*68;
            g.PushOpacity(1-elapsed/.24);
            for(int j=0;j<6;j++){
                double x=Math.Cos(j*1.047),y=Math.Sin(j*1.047);
                L(6+x*r,18+y*r,6+x*(r+6),18+y*(r+6),3.3,"#ABF5FF");
            }
            pop();
        }
        pop();
        if(panic||caught){
            D("M249 83 Q266 106 251 108 Q237 109 249 83Z","foam",.55);E(246,100,1.6,3,white);
            if(!caught){L(267,86,280,76,5);L(269,96,290,93,5);}
        }
        pop();pop();
        if(theme!=0&&!bath)pop();

        if(!underCheeks&&!bare)keyboard(b,b.key,press);
        if(play)Phone(b,phoneY+breath*1.7,phoneTilt,phoneTime,1-slide);
        else if(!underCheeks&&!bed)Arms(b,t,ease,bare,flop||sleep,hand,breath);
        if(bed)Blanket(t);
        if(cap!=null){
            double cx=Math.Max(35,Math.Min(305,target));
            double cy=59-9*Smooth(age/.16);cx=cx<170?39:301;double half=cap.Length>3?31:22;g.PushOpacity(1-Smooth((age-.16)/.065));R(cx-half,cy-13,half*2,28,10,"base");R(cx-half,cy-17,half*2,28,10,"key");Text(cap,cx,cy-1,true);pop();
        }
        if(smoke)for(int i=0;i<6;i++){
            double a=(t*1.7+i/6.0)%1;
            g.PushOpacity(1-a*a); move(170+(i%2==0?1:-1)*(95+42*a+6*Math.Sin(8*a)),235-a*137); g.PushTransform(new ScaleTransform(.45+a,.45+a)); E(0,0,15,13,"#E4FFFAE9");E(8,-7,11,10,"#DDFFFAE9");E(-9,-8,10,9,"#EEFFFAE9");pop();pop();pop();
        }
        if(hit){L(254,104,269,85,4,"#FFCD57");L(262,110,281,104,4,"#FFCD57");}
        if(sleep||stare||caught){
            move(caught?287:267,stare?28:55+breath*5);
            if(sleep){string z="M0 0 L23 0 0 25 23 25 M29 -16 L43 -16 29 -3 43 -3";
                if(b.room==4){D(z,null,8);g.DrawGeometry(null,P(4,white),paths[z]);}else D(z,null,5);
            }
            else if(stare)D("M0 10 C0 -8 29 -5 21 10 Q11 16 11 22 M11 31 L11 32",null,7);
            else D("M9 -5 L9 17 M9 27 L9 28",null,6);
            pop();
        }
        pop();
    }
}
