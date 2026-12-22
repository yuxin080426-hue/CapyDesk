using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

partial class Pet {
    static void EmotionChecks(string dir){
        var stamps=new[]{-2.8,-2.45,-.65,.18,.88,1.65,7.80,17.8,18.94,19.12,19.8};
        var expected=new[]{2,0,2,2,8,3,3,3,5,1,0};
        for(int i=0;i<stamps.Length;i++){
            double t=stamps[i];
            var a=new Art();var actor=new Brain();var actual=new Brain();
            var v=new DrawingVisual();
            using(var dc=v.RenderOpen()){
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(19,30,45)),null,new Rect(0,0,680,600));
                dc.PushTransform(new ScaleTransform(2,2));
                if(t<3.08)DrawLaunch(a,actor,actual,dc,t,false,true,true);
                else{a.SkyGesture(t,true,false,true);actual.start=t+3;a.Draw(dc,actual,t+3);}
                dc.Pop();
            }
            Assert(a.LastFace==expected[i],"firework pose at "+t+": "+a.LastFace+" expected "+expected[i]);
            Save(v,680,600,Path.Combine(dir,"sky-"+i+".png"));
        }
        for(int i=0;i<5;i++){
            var a=new Art();var b=new Brain();double t=100;
            b.start=t;
            if(i==1)b.Act("sulk",t-.9,2);
            if(i==2){b.Act("phone",t-1.3,6);}
            if(i==3){b.food=5;b.Act("feed",t-.85,4);}
            if(i==4){a.SkyGesture(.9,true,false,true);a.SkyGesture(0,false,false,false);}
            var v=new DrawingVisual();
            using(var dc=v.RenderOpen()){
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(19,30,45)),null,new Rect(0,0,680,600));
                dc.PushTransform(new ScaleTransform(2,2));a.Draw(dc,b,t);dc.Pop();
            }
            int[] want={0,6,7,8,0};
            Assert(a.LastFace==want[i],"daily pose "+i+": "+a.LastFace+" expected "+want[i]);
            Save(v,680,600,Path.Combine(dir,"daily-"+i+".png"));
        }
        Assert(Art.SkyFaceAt(.9,false,true,true)==3,"wish heart reaction");
        Assert(Art.SkyFaceAt(.9,true,false,false)==-1,"disabled reaction");
        Assert(Art.SkyFaceAt(20.9,true,false,true)==8,"next cycle");
        File.WriteAllText(Path.Combine(dir,"emotion-check.txt"),"PASS: 11 fireworks beats, 5 daily faces, wish / disabled / next cycle.");
    }
}