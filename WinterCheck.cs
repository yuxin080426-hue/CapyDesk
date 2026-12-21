using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
partial class Pet{
    static void WinterScene(DrawingContext dc,Art artist,int n,double t){
        var actor=new Brain{shirt=1,room=4,hat=0};
        if(n==0)actor.Act("chute",0,3.6);
        if(n==1)actor.Act("santa",0,6);
        if(n==2)actor.Act("midnight",0,9);
        if(n>=3){actor.room=0;actor.shirt=0;actor.Hit(t-.1);actor.key=65;}
        artist.SetSeason(n==0?3:n==1||n==3?1:2,new DateTime(2026,12,21));
        artist.Draw(dc,actor,t);
    }
    static void WinterReel(string dir){
        var artist=new Art();
        var actor=new Brain{room=4,hat=0,shirt=1};
        for(int i=0;i<420;i++){
            double t=i/30.0;
            var v=new DrawingVisual();
            using(var dc=v.RenderOpen()){
                var sky=new LinearGradientBrush(Color.FromRgb(26,29,66),Color.FromRgb(93,108,152),90);
                dc.DrawRectangle(sky,null,new Rect(0,0,680,880));
                dc.PushTransform(new ScaleTransform(2,2));
                for(int j=0;j<74;j++)dc.DrawEllipse(Brushes.LemonChiffon,null,new Point((j*133)%340,(j*47+t*14)%440),.9,.9);
                var label=new FormattedText(t<3.6?"阿困的圣诞空降":t<6?"圣诞快乐":t<9?"一起倒数":"新年快乐",
                    System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Microsoft YaHei UI Bold"),23,Brushes.FloralWhite,1);
                dc.DrawText(label,new Point(170-label.Width/2,t<3.6?399:38));
                dc.PushTransform(new TranslateTransform(0,t<3.6?10+104*DropDistance(t/3.6):114));
                artist.SetSeason(t<6?1:2,new DateTime(2026,12,24));
                if(i==0)actor.Act("chute",0,3.6);
                if(i==108){actor.landed=t;actor.Act("santa",t,2.4);}
                if(i==180)actor.Act("midnight",t,9);
                actor.Tick(t);artist.Draw(dc,actor,t);dc.Pop();dc.Pop();
            }
            Save(v,680,880,Path.Combine(dir,i.ToString("000")+".png"));
        }
    }
    void WinterCheck(string dir){
        var d=new DateTime(2027,1,1);
        Assert(Art.CalendarTheme(0,d)==2&&Art.CalendarTheme(0,d.AddDays(-7))==1&&Art.CalendarTheme(0,d.AddDays(3))==0&&Art.CalendarTheme(3,d)==0,"season dates");
        var area=new Rect(0,0,1920,1040);
        Assert(HighEnough(area,130,330)&&!HighEnough(area,690,330),"height");
        double old=Top;Top=40;shaken=true;Assert(!Launch(T,false),"shake wins");shaken=false;
        prefs.noChute=true;Assert(!Launch(T,false),"disabled");prefs.noChute=false;
        double t=T;
        Assert(Launch(t,false),"open chute");
        FlyTick(t+skyDuration*.6);Assert(flying&&Top>skyTop&&Top<skyFloor,"descent");
        KeyDownFrame(new KeyPacket{vkey=65});Assert(b.fx=="chute","flight");
        FlyTick(t+skyDuration+.01);Assert(!flying&&Math.Abs(Top-skyFloor)<2,"land");
        Top=old;ResetShow();b.landed=-100;
        var v=new DrawingVisual();
        using(var dc=v.RenderOpen()){
            dc.DrawRectangle(Brushes.FloralWhite,null,new Rect(0,0,1020,900));
            for(int i=0;i<9;i++){
                dc.PushTransform(new TranslateTransform(i%3*340,i/3*300));
                WinterScene(dc,new Art(),new[]{0,0,0,1,2,2,3,4,2}[i],new[]{.46,.78,2.58,2.2,1.34,4.16,2,2,5.47}[i]);dc.Pop();
            }
        }
        Save(v,1020,900,Path.Combine(dir,"winter.png"));
    }
}
