using System;
using System.Windows;

// All values are in WPF desktop coordinates (DIPs), including on a left-hand monitor.
internal static class VerticalFrame {
    const double Aspect=9.0/16.0;
    const double BottomMargin=.08;

    public static Rect Crop(Rect area){
        if(area.IsEmpty||area.Width<=0||area.Height<=0)return Rect.Empty;
        double width=Math.Min(area.Width,area.Height*Aspect);
        double height=width/Aspect;
        return new Rect(area.X+(area.Width-width)/2,area.Y+(area.Height-height)/2,width,height);
    }

    public static Rect PetBox(Rect crop,double requestedWidth,bool strip){
        if(crop.IsEmpty||crop.Width<=0||crop.Height<=0)return Rect.Empty;
        double ratio=(strip?346.0:300.0)/340.0;
        // Keep the pet legible on phones and reserve the upper half for the fireworks.
        // Relative limits also allow a crop narrower than the regular pet size slider.
        double width=Math.Max(.56*crop.Width,Math.Min(.68*crop.Width,requestedWidth));
        width=Math.Min(width,.40*crop.Height/ratio);
        double height=width*ratio;
        return new Rect(crop.X+(crop.Width-width)/2,crop.Bottom-crop.Height*BottomMargin-height,width,height);
    }

    public static Point Clamp(Point point,Rect area){
        if(area.IsEmpty)return point;
        return new Point(Math.Max(area.Left,Math.Min(point.X,area.Right)),
                         Math.Max(area.Top,Math.Min(point.Y,area.Bottom)));
    }

    static void Expect(bool ok,string name){
        if(!ok)throw new InvalidOperationException("VerticalFrame "+name);
    }

    public static void Check(){
        const double eps=.00001;
        foreach(Rect area in new[]{
            new Rect(0,0,1920,1040),new Rect(-1080,-240,1080,2160),
            new Rect(16,32,360,640),new Rect(-800,-500,640,360),
            new Rect(136.5,33.25,1024.25,712.5),new Rect(0,0,63,100)
        }){
            Rect c=Crop(area);
            Expect(Math.Abs(c.Width/c.Height-Aspect)<eps,"aspect");
            Expect(c.Width<=area.Width+eps&&c.Height<=area.Height+eps&&
                (Math.Abs(c.Width-area.Width)<eps||Math.Abs(c.Height-area.Height)<eps),"maximal crop");
            Expect(Math.Abs(c.Left+c.Right-area.Left-area.Right)<eps&&
                   Math.Abs(c.Top+c.Bottom-area.Top-area.Bottom)<eps,"crop center");
            Expect(Clamp(new Point(c.Left-50,c.Bottom+10),c)==c.BottomLeft,"clamp");
            foreach(bool strip in new[]{false,true})foreach(double requested in new[]{1.0,374.0,10000.0}){
                Rect pet=PetBox(c,requested,strip);
                Expect(c.Contains(pet)&&Math.Abs(pet.Left+pet.Right-c.Left-c.Right)<eps,"pet containment");
                Expect(Math.Abs((c.Bottom-pet.Bottom)/c.Height-.08)<eps,"bottom margin");
                Expect(Math.Abs(pet.Height*340-pet.Width*(strip?346:300))<eps,"pet aspect");
                Expect(pet.Width>=c.Width*.56-eps&&pet.Width<=c.Width*.68+eps,"pet scale");
            }
        }
        Expect(PetBox(Crop(new Rect(0,0,1920,1080)),374,false).Width==374,"requested size");
        Expect(Crop(Rect.Empty).IsEmpty&&PetBox(Rect.Empty,374,true).IsEmpty,"empty area");
    }
}
