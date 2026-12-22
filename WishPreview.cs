using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Art {
    public void ShowPointer(DrawingContext dc,Point p,double size){
        g=dc;move(p.X,p.Y);Scale(size);Cursor(0,0,-6);pop();pop();
    }
}

partial class Pet {
    // Sample the same overlay, gesture physics and pet drawing path as the live window.
    // This renderer uses a generated backdrop and fictional text only.
    static void Wishes(string dir,bool movie,bool vertical){
        int w=vertical?720:1280,h=vertical?1280:720;
        var bounds=new Rect(0,0,w,h);
        var petRect=vertical?VerticalFrame.PetBox(bounds,439,false):new Rect(930,416,340,300);
        double scale=petRect.Width/340;
        var from=new Point(petRect.Left+170*scale,petRect.Top+40*scale);
        var placement=new Point(from.X/w,from.Y/h);
        var scene=new SkyShow(w,h,false,"喜欢你",false,placement,true,vertical);
        scene.companion=new Point(petRect.Left+297*scale,petRect.Top+178*scale);
        var six=new SkyShow(w,h,false,"愿你平安喜乐",false,placement,true,vertical);
        six.companion=scene.companion;
        var actor=new Brain();var bear=new Brain();
        var bg=Wallpaper();var art=new Art();
        var touch=new FireAim(new SkyLight(w,h),from,81*scale);
        double[] stamps={-.95,-.57,-.29,.32,1.31,2.57,4.53,6.56,7.17,8.67,9.37,10.46,11.46,14.71};
        int count=movie?540:stamps.Length;
        double prev=-5;
        for(int i=0;i<count;i++){
            double t=movie?i/30.0-1.25:stamps[i];
            var choice=t>12.25?six:scene;
            bool drag=t>=5.25&&t<=12.25;
            double local=t>12.25?t-13.5:t;
            var v=new DrawingVisual();
            using(var dc=v.RenderOpen()){
                double bw=h*1280.0/720;
                dc.DrawImage(bg,new Rect((w-bw)/2,0,bw,h));
                if(!drag){
                    choice.Render(local,from);
                    choice.Draw(dc,local,from,81*scale,true,1);
                }
                Point mouse=from;
                if(drag){
                    for(int j=0;j<2;j++){
                        double start=j==0?5.55:7.55,end=j==0?6.13:8.44;
                        var target=j==0?new Point(from.X-w*.097,from.Y-h*(vertical?.13:.11)):new Point(w*.49,h*.30);
                        if(prev<start&&t>=start)touch.Press();
                        if(t>=start&&t<end){
                            double q=(t-start)/(end-start);
                            mouse=from+(target-from)*q+new Vector(-12*Math.Sin(q*Math.PI),-28*Math.Sin(q*Math.PI));
                            touch.Move(mouse);
                        }else if(t>=end){
                            double progress=Math.Min(1,(t-end)/(j==0?1.15:.76));
                            var rest=j==0?from:new Point(w+60,h*.58);
                            mouse=target+(rest-target)*(progress*progress*(3-2*progress))+new Vector(48*Math.Sin(Math.PI*progress),0);
                        }
                        if(prev<end&&t>=end)touch.Release(target,end,null);
                    }
                    touch.Render(t,null);
                }
                dc.PushTransform(new TranslateTransform(petRect.Left,petRect.Top));
                dc.PushTransform(new ScaleTransform(scale,scale));
                if(!drag&&local<3.08)DrawLaunch(art,actor,bear,dc,local,true,vertical);
                else{
                    bear.start=t+3;art.NoFruit=drag&&touch.dragging;art.DragFruit=drag;
                    art.WithFriend=!drag;art.Draw(dc,bear,t+3);art.DragFruit=false;
                }
                dc.Pop();dc.Pop();
                if(drag){touch.Draw(dc,true,t-5.25);art.ShowPointer(dc,mouse,.76);}
            }
            if(movie){
                var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bmp.Render(v);
                var enc=new JpegBitmapEncoder{QualityLevel=97};enc.Frames.Add(BitmapFrame.Create(bmp));
                using(var f=File.Create(Path.Combine(dir,i.ToString("0000")+".jpg")))enc.Save(f);
            }else Save(v,w,h,Path.Combine(dir,(vertical?"phone":"desk")+i+".png"));
            prev=t;
        }
        if(movie){
            double[] starts={.45,1.25,1.7,1.96,2.55,3.91,4.24,4.97,6.19,7.38,9.69,10.07,10.34,10.73,11,11.61,13.95,14.75,15.19,15.46,16.05,17.41,17.74};
            int[] types={0,1,2,2,2,2,2,0,1,1,1,2,2,2,2,1,0,1,2,2,2,2,2};
            int[] mix=new int[18*44100];
            for(int j=0;j<starts.Length;j++){
                int first=(int)(starts[j]*44100);var pcm=SkySound.Sample(types[j]);
                for(int k=0;k<pcm.Length&&first+k<mix.Length;k++){
                    mix[first+k]+=(int)(pcm[k]*Math.Min(1,(mix.Length-first-k)/11025.0));
                }
            }
            using(var file=new BinaryWriter(File.Create(Path.Combine(dir,"sound.pcm"))))
                foreach(int sample in mix)file.Write((short)Math.Max(-32000,Math.Min(32000,sample)));
        }
    }
}
