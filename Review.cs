using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Runtime.InteropServices;

partial class Brain {
    public static Brain Features(double t){
        var m=new Brain{start=t,hat=3,shirt=1,room=1};
        if(t<2.8){
            int[] keys={164,67,65,80,89,32,13,165};
            int i=Math.Min(keys.Length-1,(int)(t/.35));
            m.Hit(t-t%.35);
            if(t%.35<.225)m.key=keys[i];
        }else if(t<6){
            m.mouseActive=true;
            m.mouseX=5*Math.Sin(5*t);m.mouseY=4*Math.Cos(4*t);
            m.mouseLeft=t>3.12&&t<3.56||t>5.18&&t<5.76;m.mouseRight=t>3.85&&t<4.31;
            m.wheelAt=t>4.48&&t<5.04?t:-100;m.wheelPhase=t*7;m.wheelDirection=1;
        }else if(t<7.4)m.Act("loud",6,1.4);
        else if(t<10.4){
            m.shirt=4;m.hat=2;m.room=2;m.board=1;
            if(t<9.35){m.dragging=true;m.sway=13*Math.Sin((t-7.4)*6.45);}
            else {m.landed=9.35;m.Act("dizzy",9.35,2.8);}
        }else if(t<16.8){
            m.room=2;m.hat=0;m.shirt=4;m.board=1;
            m.food=t<13.6?1:4;m.Act("feed",t<13.6?10.4:13.6,3.2);
        }else{
            m.room=4;m.family=t>=18.4;
            m.Act("bath",16.8,5.2);
            if(t>19.4){m.splashAt=19.4;m.splashX=184;}
        }
        return m;
    }
}
partial class Pet {
    void Regression(){
        ResetShow();
        Assert(mouseSize==48&&rawSize==48&&Marshal.OffsetOf(typeof(MousePacket),"buttons").ToInt32()==28,"raw mouse layout");
        Assert(b.mouseEnabled&&listening,"defaults");
        for(int i=1;i<=60;i++){
            MouseFrame(new MousePacket{dx=7,dy=-5},i);
            UpdateMouse(i+.05);
            Assert(b.mouseActive&&b.State(i+.05)=="idle","mouse only, second "+i);
        }
        Assert(b.mouseX>0&&b.mouseX<=6&&b.mouseY<0&&b.mouseY>=-5,"movement");
        MouseFrame(new MousePacket{buttons=1},61);
        UpdateMouse(62);
        Assert(b.mouseLeft&&b.mouseActive,"held drag");
        KeyDownFrame(new KeyPacket{vkey=18});
        KeyDownFrame(new KeyPacket{vkey=84});
        Assert(b.IsDown(164)&&b.IsDown(84)&&b.mouseLeft,"chord with mouse");
        KeyDownFrame(new KeyPacket{vkey=18,flags=1});
        Assert(!b.IsDown(164)&&b.IsDown(84),"separate up");
        MouseFrame(new MousePacket{buttons=2|4|16},62.1);
        UpdateMouse(62.2);
        Assert(!b.mouseLeft&&b.mouseRight&&b.mouseMiddle,"independent buttons");
        MouseFrame(new MousePacket{buttons=8|32|1024,wheel=-120},63);
        UpdateMouse(63.1);
        Assert(b.wheelPhase==-1&&!b.mouseRight&&!b.mouseMiddle&&b.wheelDirection==-1,"wheel down");
        MouseFrame(new MousePacket{buttons=1024,wheel=120},63.2);UpdateMouse(63.22);
        Assert(b.wheelPhase==0&&b.wheelDirection==1,"wheel reverse");
        SetMode(0);Assert(!b.mouseActive&&!b.AnyDown&&!b.mouseEnabled,"pause");
        SetMode(2);ResetShow();
        for(int k=0;k<6;k++){
            b.food=k;int before=b.meals;
            ActionNow("feed",3.2);
            b.food=(k+1)%6;
            KeyDownFrame(new KeyPacket{vkey=65});
            Assert(b.fx=="feed"&&b.portion==k&&b.key==65,"food lock");
            b.Tick(b.since+2.5);Assert(before==b.meals,"pre swallow");
            b.Tick(b.since+3);b.Tick(b.since+3.21);
            Assert(b.meals==before+(k==5?0:1)&&b.giftReady==(k==5),"completion");
            b.giftReady=false;
        }
        b.meals=0;b.food=0;
        ActionNow("delivery",5.75);b.Tick(b.since+2);ResetShow();b.Tick(T+7);
        Assert(b.meals==0,"cancel delivery");
        ActionNow("bath",10);KeyDownFrame(new KeyPacket{vkey=32});
        Assert(b.fx=="bath"&&b.key==0,"trial bath");
        ResetShow();focus.Bath(T);KeyDownFrame(new KeyPacket{vkey=32});
        Assert(focus.phase==2&&b.key==0,"timed bath");
        focus.phase=0;ResetShow();
    }
    static void Showcase(string dir){
        var artist=new Art();
        for(int i=0;i<660;i++){
            double t=i/30.0;
            var v=new DrawingVisual();
            using(var dc=v.RenderOpen()){
                dc.DrawRectangle(Brushes.FloralWhite,null,new Rect(0,0,680,600));
                dc.PushTransform(new ScaleTransform(2,2));
                artist.Draw(dc,Brain.Features(t),t);
                dc.Pop();
            }
            Save(v,680,600,Path.Combine(dir,i.ToString("000")+".png"));
        }
    }
}
