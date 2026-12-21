using System;
using System.Collections.Generic;
using System.Windows.Media;

partial class Brain {
    public double soothe,landed=-100;
    public int portion,reward;
    public bool giftReady,finishedMeal;
    public int hair,hat,shirt,board,room,food,stress,slacks,meals;
    public bool family,dragging;
    public string fx="";
    public double since=-100,until=-100,eyeX,eyeY,sway,fruit=-100,stackAt=-100,pat=-100;
    public List<ImageSource> icons=new List<ImageSource>();
    public int stack;
    public void Act(string action,double t,double seconds){
        fx=action;since=t;until=t+seconds;
        if(action=="feed"||action=="delivery"){portion=food;reward=(hat+1)%5;finishedMeal=false;start=t;}
        if(action=="sulk")popped=t+.22;
        if(action=="angry"||action=="dizzy"||action=="poke")popped=t;
        if(action=="phone"){start=t-8;last=-100;count=0;shock=scare=-1;}
        if(action=="nap"){start=t-50;last=-100;count=0;shock=scare=-1;}
        if(action=="fruit")fruit=t;
        if(action=="stack"){stack=5;stackAt=t;icons.Clear();}
        if(action=="pat"){pat=t;stress=Math.Max(0,stress-1);}
    }
    public string Effect(double t){return t<until?fx:"";}
    public void Tick(double t){
        if(!finishedMeal&&(fx=="feed"||fx=="delivery")&&t>=until-.28){
            finishedMeal=true;
            if(portion==5)giftReady=true;else meals++;
        }
        if(t>=until){if(fx=="chute"||fx=="santa"||fx=="midnight"||fx=="phone"||fx=="feed"||fx=="delivery"||fx=="bath")start=until;fx="";}
        if(t-last>=.225)key=0;
        if(t-stackAt>(stack>=5?4.4:16)){stack=0;icons.Clear();}
    }
    public const int Duration=36;
    public const int OutfitDuration=12;
    public int Outfit{
        get{
            if(hat==3&&shirt==1&&board==0&&room==1)return 0;
            if(hat==2&&shirt==4&&board==1&&room==2)return 1;
            if(hat==0&&shirt==2&&board==3&&room==4)return 2;
            return -1;
        }
    }
    public void Dress(int i){
        if(i==0){hat=3;shirt=1;board=0;room=1;}
        else if(i==1){hat=2;shirt=4;board=1;room=2;}
        else{hat=0;shirt=2;board=3;room=4;}
    }
    public static Brain OutfitDemo(double t){
        Brain b;
        if(t<4)b=Demo(t);
        else if(t<8){
            b=new Brain();b.Act("phone",4,4);
        }else{
            b=new Brain();b.Act("nap",8,4);
        }
        b.Dress(Math.Min(2,(int)t/4));return b;
    }
    public static Brain Demo(double t){
        var b=new Brain();
        b.eyeX=Math.Sin(t*3)*4;
        if(t<5){
            foreach(double v in new double[]{.35,.67,1})if(t>=v)b.Hit(v);
            for(int i=0;i<21;i++)if(t>=1.35+i*.073)b.Hit(1.35+i*.073);
            if(t>=3.65)b.Hit(3.65);
            if(t-b.last<.17)b.key="CAPYDESK"[((int)(b.last*14))%8];
        }else if(t<10){b.Act("phone",5,5);if(t>9.45)b.Hit(9.45);}
        else if(t<13){b.Act("fruit",10,3);b.shirt=2;}
        else if(t<17.4){b.Act("stack",13,4.4);b.board=3;}
        else if(t<21.4){b.Act("bath",17.4,4);b.family=true;}
        else if(t<25.4){b.food=1;b.Act("delivery",21.4,4);b.room=2;}
        else if(t<27.4){b.Act("hug",25.4,2);b.board=1;b.shirt=1;}
        else if(t<32.4){b.Act("angry",27.4,5);b.board=2;}
        else {b.family=true;b.room=1;b.hat=2;b.shirt=3;b.Act("nap",32.4,4);}
        return b;
    }
}
class Focus {
    public int phase,rounds;
    public double due;
    public void Start(double t){phase=1;due=t+1500;}
    public void Bath(double t){phase=2;due=t+300;}
    public void Tick(double t){
        if(phase==1&&t>=due){rounds++;phase=2;due+=300;}
        if(phase==2&&t>=due)phase=0;
    }
    public string Label(double t){
        if(phase==0)return "尚未开始";
        int left=(int)Math.Ceiling(Math.Max(0,due-t));
        return (phase==1?"专注  ":"泡汤  ")+(left/60).ToString("00")+":"+(left%60).ToString("00");
    }
}
