using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

partial class Pet {
    void GestureChecks(string dir){
        double now=T;
        ResetShow();pendingClick=now+.4;
        Assert(MultipleClick(2)&&pendingClick<0&&demo<0&&b.fx=="sulk","double click");
        Stroke(new Point(125,78),now);
        Stroke(new Point(212,78),now+.16);
        Assert(b.fx=="sulk","one pass");
        Stroke(new Point(120,78),now+.33);
        Assert(b.fx=="pat","soothe");
        for(int j=0;j<20;j++)Stroke(new Point(j%2==0?90:233,75),now+.4+j*.1);
        Assert(b.fx=="pat","petting never shakes");
        ResetShow();
        for(int j=0;j<12;j++)Stroke(new Point(j%2==0?100:233,202),now+j*.1);
        Assert(b.fx=="","keyboard hover");
        for(int n=0;n<=4;n++){
            ResetShow();b.dragging=true;
            rocking.Reset();Shake(0,now);
            for(int j=1;j<=n;j++)Shake(j%2==1?-62:0,now+.16*j);
            Assert(b.fx==""&&shaken==(n==4),"four strokes only");
            DropPet(now+.8);
            Assert((b.fx=="dizzy")== (n==4),"dizzy on release");
        }
        rocking.Reset();Shake(0,now);
        for(int j=1;j<24;j++)Shake(j*14,now+j*.03);
        Assert(!shaken,"ordinary drag");
        rocking.Reset();Shake(0,now);
        for(int j=1;j<=8;j++)Shake(j%2*60,now+j);
        Assert(!shaken,"slow moves");
        ResetShow();b.landed=b.popped=-100;
        var shots=new DrawingVisual();
        using(var g=shots.RenderOpen()){
            g.DrawRectangle(Brushes.FloralWhite,null,new Rect(0,0,1020,1200));
            for(int i=0;i<12;i++){
                var m=new Brain{hair=i<6?i:0};
                m.food=2;if(i>=6)m.Act(new[]{"sulk","pat","dizzy","loud","feed","phone"}[i-6],0,3);
                m.soothe=.72;
                g.PushTransform(new TranslateTransform(i%3*340,i/3*300));
                new Art().Draw(g,m,.77);
                g.Pop();
            }
        }
        Save(shots,1020,1200,Path.Combine(dir,"expressions.png"));
    }
    static void Reel(string dir){
        var art=new Art();var m=new Brain();
        for(int i=0;i<450;i++){
            double t=i/30.0;
            if(i<84&&i%9==0){m.Hit(t);m.key="CAPY DESK!"[i/9];if(i==81)m.key=13;}
            if(i==90)m.Act("sulk",t,2.15);
            if(i==132)m.Act("pat",t,1.7);
            if(i>=132&&i<183)m.soothe=Math.Sin(7*t)*.88;
            if(i==186)m.dragging=true;
            if(m.dragging)m.sway=Math.Sin((t-6.2)*Math.PI*3)*15;
            if(i==226){m.dragging=false;m.landed=t;m.Act("dizzy",t,2.85);}
            if(i==315){m.shirt=4;m.Act("phone",t,5);}
            m.Tick(t);
            var v=new DrawingVisual();
            using(var g=v.RenderOpen()){
                g.DrawRectangle(Brushes.FloralWhite,null,new Rect(0,0,680,600));
                g.PushTransform(new ScaleTransform(2,2));
                art.Draw(g,m,t);
                g.Pop();
            }
            Save(v,680,600,Path.Combine(dir,i.ToString("000")+".png"));
        }
    }
}
