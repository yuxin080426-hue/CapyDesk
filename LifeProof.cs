using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Pet {
    static void LifeProof(string dir){
        var art=new Art();var b=new Brain();
        b.start=0;b.last=-100;double eye=0,head=0,maxBlink=0;bool noticed=false,cadence=false;
        for(int i=0;i<240;i++){
            double t=i/24.0;
            b.eyeX=t<.75?0:t<2.1?-6:t<3.5?6:t<4.4?0:t<5.75?-4:t<6.15?0:0;
            b.eyeY=t>=.75&&t<2.1?-2:t>=2.1&&t<3.5?2:0;
            if(i==18)b.noticeAt=t;
            if(i==105)b.Act("sulk",t,1.55);
            if(i==145)b.Act("pat",t,1.15);
            if(i>=145&&i<171)b.soothe=.85*Math.Sin((t-145/24.0)*3.4);
            if(i==177){b.food=5;b.Act("feed",t,2.4);}
            b.Tick(t);
            var v=new DrawingVisual();
            using(var dc=v.RenderOpen()){
                dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(27,39,57),Color.FromRgb(10,22,41),90),null,new Rect(0,0,680,600));
                dc.PushTransform(new ScaleTransform(2,2));
                art.Draw(dc,b,t);
                if(t<4.35)art.ShowPointer(dc,new Point(170+b.eyeX*19,111+b.eyeY*50),.64);
                dc.Pop();
            }
            if(i==20){eye=Math.Abs(art.EyeFollowX);head=Math.Abs(art.HeadFollowX);cadence=art.NeedsFaceFrames(t);}
            maxBlink=Math.Max(maxBlink,art.BlinkAmount);if(i>20&&i<41&&art.LastFace==Art.CuriousPose)noticed=true;
            var bmp=new RenderTargetBitmap(680,600,96,96,PixelFormats.Pbgra32);
            bmp.Render(v);var jpeg=new JpegBitmapEncoder{QualityLevel=92};jpeg.Frames.Add(BitmapFrame.Create(bmp));
            using(var f=File.Create(Path.Combine(dir,i.ToString("0000")+".jpg")))jpeg.Save(f);
        }
        Assert(eye>head+.5,"eyes should lead the head");
        Assert(maxBlink>.85,"natural blink closure");Assert(noticed,"cursor curiosity reaction");Assert(cadence,"fast cadence during gaze catch up");
        File.WriteAllText(Path.Combine(dir,"life-proof.txt"),"PASS gaze leads head: eye="+eye.ToString("F2")+" head="+head.ToString("F2")+"; blink peak="+maxBlink.ToString("F2")+"; adaptive cadence; 240 frames");
    }
}