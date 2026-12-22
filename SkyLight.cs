using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;
using System.Collections.Generic;

// Premultiplied light layer. The background always comes from Windows.
// A single reusable surface avoids thousands of animated WPF elements.
sealed class SkyLight {
    public readonly int Width,Height;
    readonly int[] data;
    public readonly WriteableBitmap bitmap;
    public readonly double unit;
    static readonly int[] palette={0xffba48,0xffe39a,0xff7953,0x6af6dd,0x75beff,0xff75a0,0xfff7e0,0xff8933,0xc09aff};
    readonly int[][] colors=new int[palette.Length][];
    public SkyLight(int width,int height){
        Width=width; Height=height;unit=Math.Min(height/800.0,width/(width<height*.8?880.0:1170.0));
        data=new int[width*height];
        bitmap=new WriteableBitmap(width,height,96,96,PixelFormats.Pbgra32,null);
        for(int c=0;c<palette.Length;c++){
            colors[c]=new int[256];int rgb=palette[c];
            for(int j=0;j<256;j++){
                int r=(rgb>>16)*j/255,g=((rgb>>8)&255)*j/255,b=(rgb&255)*j/255;
                colors[c][j]=(j<<24)|(r<<16)|(g<<8)|b;
            }
        }
    }
    public void Clear(){Array.Clear(data,0,data.Length);}
    public void Present(){bitmap.WritePixels(new Int32Rect(0,0,Width,Height),data,Width*4,0);}
    // Saturating RGB addition, independent of draw order. Preserve alpha >= RGB.
    void Mix(int off,int color){
        int dst=data[off];
        int rb=(dst&0xff00ff)+(color&0xff00ff);
        int overflow=rb&0x1000100;
        rb=(rb|overflow-(overflow>>8))&0xff00ff;
        int g=Math.Min(0xff00,(dst&0xff00)+(color&0xff00));
        int a=Math.Min(255,(int)((uint)dst>>24)+(int)((uint)color>>24));
        data[off]=(a<<24)|rb|g;
    }
    public void Dot(double x,double y,int c,double a){
        if(a<=.01||x<0||y<0||x>=Width-1||y>=Height-1)return;
        int i=(int)x,j=(int)y,off=i+j*Width;
        int[] p=colors[c];
        double u=x-i,v=y-j;
        a=Math.Min(a,1)*255;
        Mix(off,p[(int)(a*(1-u)*(1-v))]);Mix(off+1,p[(int)(a*u*(1-v))]);
        Mix(off+Width,p[(int)(a*(1-u)*v)]);Mix(off+Width+1,p[(int)(a*u*v)]);
    }
    public void Line(double x,double y,double xx,double yy,int c,double a){
        if(a<.018)return;
        double dx=xx-x,dy=yy-y;
        int n=1+(int)Math.Max(Math.Abs(dx),Math.Abs(dy));
        dx/=n;dy/=n;
        for(int i=0;i<n;i++){Dot(x,y,c,a);x+=dx;y+=dy;}
    }
    // Small hot cores and a much softer colored falloff.
    public void Glow(double x,double y,double radius,int c,double a,bool soft=false){
        if(a<.013||radius<.45)return;
        int x0=Math.Max(0,(int)(x-radius)),x1=Math.Min(Width-1,(int)(x+radius));
        int y0=Math.Max(0,(int)(y-radius)),y1=Math.Min(Height-1,(int)(y+radius));
        double k=1/(radius*radius);
        int[] p=colors[c];a=Math.Min(1,a)*255;
        for(int j=y0;j<=y1;j++){
            double f=1-(y-j)*(y-j)*k;
            int offset=j*Width;
            for(int i=x0;i<=x1;i++){
                double d=f-(x-i)*(x-i)*k;
                if(d<=0)continue;
                int q=(int)(a*d*d/(1+(soft?4:31)*(1-d)));
                if(q>0)Mix(offset+i,p[q]);
            }
        }
    }
    public void Star(double x,double y,int c,double a,double r){
        if(a<=.02)return;
        double size=Math.Max(.64,unit)*r;
        Glow(x,y,8.2*size,c,a*.84);
        if(r>1.48)Glow(x,y,13.7*size,c,a*.18);
        Glow(x,y,2.28*size,c,a,true);
        Dot(x,y,6,a*.91);
    }
    public static Point[] SampleWords(string word){
        var text=new FormattedText(word,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),
            134,Brushes.White,1.0);
        var v=new DrawingVisual();
        using(var g=v.RenderOpen())g.DrawText(text,new Point(4,4));
        int w=(int)Math.Ceiling(text.Width)+8,h=(int)Math.Ceiling(text.Height)+8;
        var b=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);b.Render(v);
        int[] p=new int[w*h];b.CopyPixels(p,w*4,0);
        var dots=new List<Point>();var rng=new Random(23);
        var bounds=Rect.Empty;
        for(int j=1;j<h-1;j+=4)for(int i=1;i<w-1;i+=4){
            int x=i+rng.Next(2),y=j+rng.Next(2);
            if((uint)p[y*w+x]>>24<100)continue;
            var d=new Point(x+rng.NextDouble()*.7,y+rng.NextDouble()*.7);
            bounds.Union(d);dots.Add(d);
        }
        if(bounds.IsEmpty)return new Point[0];
        var delta=new Vector(bounds.Left+bounds.Width/2,bounds.Top+bounds.Height/2);
        for(int i=0;i<dots.Count;i++)dots[i]-=delta;
        return dots.ToArray();
    }
}
