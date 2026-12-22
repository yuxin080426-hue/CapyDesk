using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;

partial class Art {
    static double Smooth(double t){t=Unit(t);return t*t*(3-2*t);}
    static BitmapSource[] Sheet(string name,int cols){
        BitmapSource source;
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name+".png")){
            source=BitmapFrame.Create(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
            source.Freeze();
        }
        // Mask faint generator matte at sprite boundaries when compositing wigs.
        if(name=="Hair"){
            var src=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
            int stride=src.PixelWidth*4;
            var pixels=new byte[stride*src.PixelHeight];
            src.CopyPixels(pixels,stride,0);
            for(int i=0;i<pixels.Length;i+=4){
                double a=Smooth((pixels[i+3]-124)/122.0)*Smooth((230-pixels[i])/100.0);
                pixels[i+3]=(byte)(255*a);
            }
            source=BitmapSource.Create(src.PixelWidth,src.PixelHeight,96,96,PixelFormats.Bgra32,null,pixels,stride);
            source.Freeze();
        }
        int size=source.PixelWidth/cols, inset=cols==2?4:3;
        var cells=new BitmapSource[cols*2];
        for(int i=0;i<cells.Length;i++){
            cells[i]=new CroppedBitmap(source,new Int32Rect(i%cols*size+inset,i/cols*size+inset,size-inset*2,size-inset*2));
            cells[i].Freeze();
        }
        return cells;
    }
    public static readonly BitmapSource[] faces=Sheet("Smooth",3),paws=Sheet("Paws",3),haircuts=Sheet("Hair",3), parts=Sheet("Props",3), snacks=Sheet("Treats",3), rooms=Sheet("Rooms",2), kit=Sheet("Kit",3);
    // Feather only a small eye region into an original portrait. Head outline,
    // ears, felt shading, nose and cheeks are untouched. No new raster assets.
    static BitmapSource DetailFace(BitmapSource basis,BitmapSource detail,int left,int top,int right,int bottom,int feather){
        var a=new FormatConvertedBitmap(basis,PixelFormats.Bgra32,null,0);
        var b=new FormatConvertedBitmap(detail,PixelFormats.Bgra32,null,0);
        int width=a.PixelWidth,height=a.PixelHeight,stride=width*4;
        var x=new byte[height*stride];var y=new byte[x.Length];
        a.CopyPixels(x,stride,0);b.CopyPixels(y,stride,0);
        for(int py=Math.Max(0,top);py<Math.Min(height,bottom);py++)
          for(int px=Math.Max(0,left);px<Math.Min(width,right);px++){
            double d=Math.Min(Math.Min(px-left,right-1-px),Math.Min(py-top,bottom-1-py));
            double k=Smooth(d/feather);int i=py*stride+px*4;
            for(int c=0;c<3;c++)x[i+c]=(byte)Math.Round(x[i+c]+(y[i+c]-x[i+c])*k);
          }
        var outBmp=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,x,stride);
        outBmp.Freeze();return outBmp;
    }
    static readonly BitmapSource skepticalFace=DetailFace(faces[0],faces[4],322,180,415,232,11);
    static readonly BitmapSource sneakyFace=DetailFace(faces[3],faces[0],323,202,419,277,13);
    static void Dye(string name,string stops,bool round=false){
        GradientBrush brush=round?(GradientBrush)new RadialGradientBrush{Center=new Point(.4,.37),GradientOrigin=new Point(.34,.26),RadiusX=.62,RadiusY=.64}:new LinearGradientBrush{StartPoint=new Point(.5,0),EndPoint=new Point(.5,1)};
        var palette=stops.Split(' ');
        for(int i=0;i<palette.Length;i++)brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#"+palette[i]),(double)i/(palette.Length-1)));
        brush.Freeze();colors[name]=brush;
    }
    static Art(){
        Dye("foam","54FFFFFF 87C4F2FF A564B9CB EDF6FFFF",true);
        Dye("shadow","90421F0E 00421F0E",true);
        Dye("cheekLight","BFFF7C84 66FF7C84 00FF7C84",true);
        Dye("pearl","F9FAFD E5E7EB C9CDD8");
        Dye("key","FFFFFF FFF9EB EDE1CB");
        Dye("jade","DBEFDC B4D6C4 9DC2B3");
        Dye("base","E0C09E B49275 987257");
        Dye("warm","FFCD89 FFA34E E0783E");
        Dye("blue","D9FAFF C2E2F5 A7B9E7");
        Dye("rose","FFF1F5 FBD7DF EFB8CD");
        Dye("wood","FFF6DF E8D5B8 C89668");
        Dye("linen","ABD6D3 82AFA8 4F8881");
        Dye("pool","C8FDFB 78C9D8 599FBB");
    }
    void Sprite(ImageSource pic,double x,double y,double w,double h){
        g.DrawImage(pic,new Rect(x-w/2,y-h/2,w,h));
    }
    void Orange(){Sprite(parts[1],0,-4,81,77);}
    // Whole felt forelimbs pivot about the shoulder. No geometry grows towards a key.
    void Paw(int pose,int side,double x,double y,double angle,double size){
        move(x,y);rot(angle,0,0);
        if(side>0)g.PushTransform(new ScaleTransform(-1,1));
        Sprite(paws[pose],0,0,size,size);
        if(side>0)pop();
        pop();pop();
    }
    void PhoneShoulders(Brain b){
        // Occlude the upper arm at the cuff. Only the gripping paw has toes.
        for(int side=-1;side<=1;side+=2){
            move(170+side*72+lean,184+torsoY);
            g.PushClip(new RectangleGeometry(new Rect(-27,-31,54,59)));
            Paw(0,side,side*4,15,0,82);pop();
            Sleeve(b,side,0);pop();
        }
    }
    void Phone(Brain b,double y,double tilt,double u,double grip){
        E(170,236,89,13,"shadow");
        move(170,y);rot(tilt,0,0);
        g.PushClip(new RectangleGeometry(new Rect(-96,-56,192,Math.Max(0,56+224-y+25*grip))));
        Sprite(kit[4],3,1,169,157);pop();
        for(int side=-1;side<=1;side+=2){
            double tap=side>0?Math.Pow(Math.Max(0,Math.Sin(u*9)),4):0;
            double py=14-3*tap-30*(1-grip);
            E(side*72,py+6,23,20,"shadow");
            Paw(2,side,side*79,py,-side*(5+tap*6),76);
        }
        pop();pop();
    }
    void Face(int pose,double t,Brain b,bool resting,double blush=0){
        move(resting?FaceLookX:0,resting?FaceLookY:0);
        E(172,197,93,20,"shadow");
        bool dino=b.shirt==3&&!bath;
        if(dino)Sprite(kit[2],187,119,342,261);
        var box=dino?new Rect(63.5,34.5,213,193):new Rect(64.5,28,211,196);
        DrawLivingFace(pose,t,box,resting);
        double offset=dino?4.5:0;
        if(blush>0){
            g.PushOpacity(Math.Min(.52,blush));
            E(104,156+offset,17,16,"cheekLight");E(238,156+offset,17,16,"cheekLight");pop();
        }
        if(theme==0&&b.hair>0&&b.shirt!=2&&b.shirt!=3&&!bath){
            double width=new double[]{0,103,174,179,200,172}[b.hair];
            rot(Math.Sin(t*3)*1.4,170,65);
            Sprite(haircuts[b.hair-1],170,b.hair==1?69:62,width,b.hair==1?94:125);
            pop();
        }
        if(theme==0&&b.shirt==2&&!bath)Sprite(kit[1],188,65,228,139);
        pop();
    }
}
