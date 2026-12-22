using System;
using System.Windows;
using System.Windows.Media;

// A second launch point follows the mandarin between the little one's paws.
// Both arcs meet at exactly the same moment as the central burst.
sealed partial class SkyShow {
    public readonly bool love,portrait;
    public Point companion;
    Point[] outline;
    double scriptScale,heartScale;
    void PrepareLove(){
        double span=0;
        foreach(Point p in word)span=Math.Max(span,Math.Abs(p.X)*2);
        heartScale=Math.Min(334*u,Math.Min(w*.41,Math.Min(cy,h-cy)*.98));
        scriptScale=Math.Min(1.12*u,1.31*heartScale/Math.Max(1,span));
        outline=new Point[eco?198:322];
        for(int i=0;i<outline.Length;i++){
            double a=i*Tau/outline.Length;
            double x=Math.Pow(Math.Sin(a),3);
            double y=-(13*Math.Cos(a)-5*Math.Cos(2*a)-2*Math.Cos(3*a)-Math.Cos(4*a)+2.6)/16;
            outline[i]=new Point(x*heartScale,y*heartScale);
        }
    }
    Point Cross(Point start,double q,int side){
        double dx=cx-start.X,dy=cy-start.Y,dist=Math.Sqrt(dx*dx+dy*dy);
        double offset=Math.Sin(Tau*q)*Math.Min(dist*.225,132*u)*side;
        double progress=1-(1-q)*(1-.43*q);
        double x=start.X+dx*progress-dy/Math.Max(dist,1)*offset;
        double y=start.Y+dy*progress+dx/Math.Max(dist,1)*offset-Math.Min(87*u,cy*.35)*Math.Sin(q*Math.PI);
        double margin=28*u;
        return new Point(Math.Max(margin,Math.Min(w-margin,x)),Math.Max(margin,Math.Min(h-margin,y)));
    }
    void WishTrails(double time,Point origin){
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<194;i++){
                double q=i/194.0,age=time+.8-.8*q;
                if(age<0||age>.57)continue;
                Point p=Cross(s==1?origin:companion,q,s);
                double fade=1-age/.57;
                double x=p.X+u*age*68*Math.Sin(i*57.11),y=p.Y+u*age*(141*age+66*Math.Cos(2.32*i));
                light.Star(x,y,i%5==0?6:s==1?0:5,fade*.87,1.61);
            }
        }
    }
    static void Mandarin(DrawingContext g,Point p,double size,double degrees){
        g.PushTransform(new RotateTransform(degrees,p.X,p.Y));
        g.DrawImage(Art.parts[1],new Rect(p.X-size*.5,p.Y-size*.47,size,size*.94));g.Pop();
    }
    void LoveFlight(DrawingContext dc,double time,Point origin,double fruitSize){
        double q=Clamp(1+time/.8);
        Mandarin(dc,Cross(origin,q,1),fruitSize*(1-.69*q*q),360*q);
        Mandarin(dc,Cross(companion,q,-1),fruitSize*.41*(1-.48*q*q),-360*q);
    }
    void SmallReturn(DrawingContext dc,double t,double fruitSize){
        double q=Clamp((t-2.05)/.75);
        double bounce=u*15*Math.Abs(Math.Sin((t-2.8)*13))*Math.Exp(-9*Math.Max(0,t-2.8))*(q==1?1:0);
        Point p=new Point(companion.X-81*u*(1-q),companion.Y-Math.Min(430*u,companion.Y)*(1-q*q)-bounce);
        Mandarin(dc,p,fruitSize*.41,-360*q);
    }
    void LoveBloom(double t){
        double fade=Clamp((3.12-t)/.78);
        double open=1-Math.Exp(-4.7*t);
        double radius=open*(1+.016*Math.Sin(t*8));
        if(t<.48)light.Star(cx,cy,1,Math.Exp(-9*t),18);
        double outer=Clamp((t-.17)*3.4);
        for(int i=0;i<outline.Length;i++){
            Point p=outline[i];double phase=i*73.579,fall=Math.Max(0,t-2.1-.23*Math.Sin(phase));
            double dx=u*fall*49*Math.Sin(phase),dy=fall*fall*142*u;
            double x=cx+radius*p.X+dx,y=cy+radius*p.Y+dy;
            double shine=fade*(.79+.21*Math.Sin(phase+t*12));
            int c=i%11==0?6:i%3==0?2:5;
            if(t<.79){
                double prev=1-Math.Exp(-4.7*Math.Max(0,t-.134));
                light.Line(x,y,cx+prev*p.X,cy+prev*p.Y,c,shine*.66);
            }
            light.Star(x,y,c,shine,1.55+.39*Math.Sin(phase));
            if(i%2==0){
                double s=1.087+.024*Math.Cos(phase+t*4);
                light.Star(cx+radius*p.X*s+dx,cy+radius*p.Y*s+dy,1,shine*outer,1.18);
            }
            if(i%5==0){
                double f=(t*.79+i*.261)%1;
                light.Star(x+f*Math.Cos(phase)*24*u,y+f*f*83*u,5,shine*outer*(1-f),1.17);
                light.Glow(x,y,29*u,5,.25*shine,true);
            }
        }
        if(t>.12)Lettering(word,t-.12,scriptScale,1,false);
    }
}
