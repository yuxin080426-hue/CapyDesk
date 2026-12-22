using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;

partial class Pet {
    // Offline proof uses the production compositing code over a generated
    // test wallpaper. Never capture the user's desktop, windows or schedule.
    const int ReelW=1280,ReelH=720;
    static BitmapSource Wallpaper(){
        var paper=new DrawingVisual();var rnd=new Random(54);
        using(var g=paper.RenderOpen()){
            var wash=new LinearGradientBrush();
            wash.StartPoint=new Point(0,0);wash.EndPoint=new Point(0,1);
            wash.GradientStops.Add(new GradientStop(Color.FromRgb(10,26,54),0));
            wash.GradientStops.Add(new GradientStop(Color.FromRgb(36,72,110),.54));
            wash.GradientStops.Add(new GradientStop(Color.FromRgb(219,143,117),.86));
            wash.GradientStops.Add(new GradientStop(Color.FromRgb(42,82,118),1));
            g.DrawRectangle(wash,null,new Rect(0,0,ReelW,ReelH));
            for(int i=0;i<420;i++){
                double x=rnd.NextDouble()*ReelW,y=rnd.NextDouble()*513,size=.25+rnd.NextDouble()*.81;
                g.PushOpacity(.12+.61*rnd.NextDouble());g.DrawEllipse(Brushes.LightYellow,null,new Point(x,y),size,size);g.Pop();
            }
            for(int j=0;j<4;j++){
                var brush=new SolidColorBrush(Color.FromRgb((byte)(70-17*j),(byte)(85-15*j),(byte)(131-22*j)));
                var geo=new StreamGeometry();
                using(var h=geo.Open()){
                    h.BeginFigure(new Point(0,720),true,true);
                    for(int x=0;x<=ReelW;x+=2){
                        double y=505+j*30+36*Math.Sin(x*.007+2.1*j)+13*Math.Cos(x*.024+j)+6*Math.Sin(x*.068)+rnd.NextDouble()*5;
                        h.LineTo(new Point(x,y),true,false);
                    }
                    h.LineTo(new Point(ReelW,720),true,false);
                }
                g.DrawGeometry(brush,null,geo);
            }
            g.DrawRectangle(new LinearGradientBrush(Color.FromRgb(39,72,104),Color.FromRgb(10,31,58),90),null,new Rect(0,610,1280,110));
            for(int x=0;x<1280;){
                int width=rnd.Next(9,32),height=rnd.Next(14,77);
                g.DrawRectangle(new SolidColorBrush(Color.FromRgb(15,31,(byte)rnd.Next(47,68))),null,new Rect(x,610-height,width,height));
                for(int j=3;j<height;j+=6)for(int k=2;k<width-1;k+=6){
                    if(rnd.Next(5)!=0)continue;
                    g.PushOpacity(.35+rnd.NextDouble()*.54);
                    g.DrawRectangle(rnd.Next(3)==1?Brushes.LightSkyBlue:Brushes.PeachPuff,null,new Rect(x+k,610-j,2.5,2));g.Pop();
                }x+=width+1;
            }
            for(int i=0;i<1300;i++){
                g.PushOpacity(rnd.NextDouble()*.34);g.DrawRectangle(i%6==0?Brushes.Orange:Brushes.LightSkyBlue,null,
                    new Rect(rnd.NextDouble()*1280,610+Math.Pow(rnd.NextDouble(),2)*110,rnd.NextDouble()*14,.95));g.Pop();
            }
        }
        var bmp=new RenderTargetBitmap(ReelW,ReelH,96,96,PixelFormats.Pbgra32);bmp.Render(paper);bmp.Freeze();return bmp;
    }
    static void SkyReel(string path,bool movie,bool vertical=false){
        var bg=Wallpaper();
        var artist=new Art();var actor=new Brain();var subject=new Brain();
        int w=vertical?720:1280,h=vertical?1280:720;
        Rect pet=vertical?VerticalFrame.PetBox(new Rect(0,0,w,h),439,false):new Rect(930,416,340,300);
        double scale=pet.Width/340;
        var from=new Point(pet.Left+170*scale,pet.Top+40*scale);
        var spot=new Point(from.X/w,from.Y/h);
        var shows=new[]{new SkyShow(w,h,false,"下班啦",false,spot,false,vertical),new SkyShow(w,h,true,"2027",false,spot,false,vertical)};
        double[] samples={-.36,1.06,3.17,4.25,6.57,8.38,11.66,14.35,16.35,17.95,20.85,-1.32,1.18};
        int fps=30,n=movie?fps*29:samples.Length;
        var timer=Stopwatch.StartNew();
        for(int i=0;i<n;i++){
            bool year=movie?i>=fps*6:i>=11;
            double t=movie?(i/(double)fps-(year?9:1.04)):samples[i];
            var show=shows[year?1:0];
            show.Render(t,from);
            var v=new DrawingVisual();
            using(var dc=v.RenderOpen()){
                double bw=h*1280.0/720;
                dc.DrawImage(bg,new Rect((w-bw)*.5,0,bw,h));
                show.Draw(dc,t,from,81*scale,true,1);
                dc.PushTransform(new TranslateTransform(pet.Left,pet.Top));
                dc.PushTransform(new ScaleTransform(scale,scale));
                if(t<3.08)DrawLaunch(artist,actor,subject,dc,t,false,vertical);
                else{subject.start=t+3;artist.NoFruit=false;artist.Draw(dc,subject,t+3);}
                dc.Pop();dc.Pop();
            }
            if(!movie)Save(v,w,h,Path.Combine(path,"shot"+i+".png"));
            else{
                var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bmp.Render(v);
                var enc=new JpegBitmapEncoder{QualityLevel=96};enc.Frames.Add(BitmapFrame.Create(bmp));
                using(var f=File.Create(Path.Combine(path,i.ToString("0000")+".jpg")))enc.Save(f);
            }
        }
        if(movie){
            int[] mix=new int[29*44100];
            for(int p=0;p<2;p++)for(int j=0;j<skyCues.Length;j++){
                int first=(int)(((p==0?1.04:9)+skyCues[j])*44100);
                short[] pcm=SkySound.Sample(skyKinds[j]);
                int end=p==0?6*44100:mix.Length;
                for(int k=0;k<pcm.Length&&first+k<end;k++)mix[first+k]+=(int)(pcm[k]*Math.Min(1,(end-first-k)/6000.0));
            }
            using(var f=new BinaryWriter(File.Create(Path.Combine(path,"sky.pcm"))))
                foreach(int s in mix)f.Write((short)Math.Max(-32000,Math.Min(32000,s)));
        }
        File.WriteAllText(Path.Combine(path,"render.txt"),n+" frames in "+timer.Elapsed.TotalSeconds.ToString("0.00")+"s");
    }
}
