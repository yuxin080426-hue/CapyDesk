using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Art{
    static readonly BitmapSource[] clothes=Sheet("Wardrobe",3);
    static readonly Brush[] fabrics=new Brush[3];
    void Body(Brain b,double t,bool bare){
        double since=t-b.landed;
        double bend=since<.28?Math.Sin(Math.PI*since/.28)*5:0;
        for(int side=-1;side<=1;side+=2){
            if(bare){
                move(170+side*54,225);
                rot(-side*9+(b.dragging?b.sway*-.86+side*Math.Sin(t*8)*9:0),0,0);
                Sprite(clothes[4],0,25-bend+ (b.dragging?side*4*Math.Sin(t*8):0),100,106);
                pop();pop();
            }
        }
        Sprite(parts[2],170,194+bend,247,157-bend);
    }
    void Collar(Brain b){
        bool hanging=b.dragging||fx=="angry"||fx=="bin"||fx=="peek";
        if(b.shirt!=0){
            double height=hanging?139:121;
            if(b.shirt==4)Sprite(clothes[3],167,hanging?218:215,227,hanging?124:114);
            else Sprite(clothes[b.shirt-1],b.shirt==1?166:170,hanging?215:209,242,height);
        }
        if(!hanging){
            for(int side=-1;side<=1;side+=2){
                move(170+side*104,214);
                rot(side*(27+Math.Sin(time*3+side)*3),0,0);
                Sprite(clothes[5],0,0,71,73);
                pop();pop();
            }
        }
    }
    static Brush Cloth(int index){
        if(fabrics[index]==null){
            Rect[] swatches={new Rect(.264,.52,.16,.08),new Rect(.53,.51,.14,.16),new Rect(.21,.43,.08,.14)};
            var texture=new ImageBrush(clothes[index]){ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,
                Viewbox=swatches[index],ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,19,16),TileMode=TileMode.FlipXY};
            texture.Freeze();fabrics[index]=texture;
        }
        return fabrics[index];
    }
    void Sleeve(Brain b,int side,double degrees){
        if(b.shirt==0||b.shirt==4)return;
        int n=b.shirt-1;
        rot(degrees,0,0);
        move(0,1);
        var seamColor=n==0?"#33334A":n==1?"#8F719B":"#54643B";
        const string path="M-23 10 Q-27 -23 -4 -24 Q26 -27 23 10 Q20 17 0 17 Q-20 17 -22 10Z";
        D(path,null,0);
        g.DrawGeometry(Cloth(n),P(.7,seamColor),paths[path]);
        var shadow=new LinearGradientBrush(Color.FromArgb(35,255,245,202),Color.FromArgb(61,56,22,6),100);
        g.DrawGeometry(shadow,null,paths[path]);
        const string hem="M-21 10 Q0 18 21 10";
        D(hem,null,0);g.DrawGeometry(null,P(n==0?2.4:3.3,n==0?"#F1DEC6":n==1?"#FBEBCE":"#A3B06F"),paths[hem]);
        pop();pop();
    }
}
