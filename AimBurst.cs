using System;
using System.Windows;

// One drag, one immutable score. Positions are pixels in the shared light
// buffer. Time is measured from release, independent of the render cadence.
sealed class AimBurst {
    const double Tau=2*Math.PI;
    enum Shape { Peony, Rings, Mum, Willow }
    struct Spark {
        public double dx,dy,g,drag,phase,life,radius;
        public int color;
    }
    sealed class Shell {
        public Shape shape;
        public Point at;
        public double delay,radius;
        public int color;
        public Spark[] sparks;
    }
    readonly SkyLight light;
    readonly Shell[] shells;
    readonly double scale;
    public double Duration {get;private set;}

    public AimBurst(SkyLight light,Point center,bool chain,int seed){
        this.light=light;
        Duration=chain?4.60:2.80;
        shells=new Shell[chain?6:1];
        Random rng=new Random(seed);
        double w=light.Width,h=light.Height;
        scale=Math.Min(w,h);
        // Always keep the first flash exactly under the release point.
        shells[0]=Make(rng,center,0,Shape.Peony,0,.345,196);
        if(!chain)return;

        // Keep the portrait echoes above the pet, even on a low release.
        // A landscape chain spans the long dimension of the workspace.
        bool landscape=w>=h;
        double major=landscape?w:h*.65,span=Math.Min(major,2.15*scale);
        double pivot=Bound(landscape?center.X:center.Y,.435*span,major-.435*span);
        double cross=Bound(landscape?center.Y:center.X,.34*scale,.62*scale);
        int dir=rng.Next(2)==0?1:-1;
        for(int i=0;i<2;i++){
            int side=i==0?-dir:dir;
            double x=pivot+side*.193*span,y=landscape?cross-(i==0?.13:.085)*scale:Bound(cross-side*.25*w,.18*w,.82*w);
            shells[1+i]=Make(rng,landscape?new Point(x,y):new Point(y,x),
                i==0?.38:.65,Shape.Rings,i==0?3:5,.158,88);
            x=pivot+side*.335*span;y=landscape?cross+(i==0?.12:.085)*scale:Bound(cross+side*.235*w,.18*w,.82*w);
            shells[3+i]=Make(rng,landscape?new Point(x,y):new Point(y,x),
                i==0?1.04:1.31,Shape.Mum,i==0?2:4,.141,76);
        }
        Point finale=landscape?new Point(pivot,.31*h):new Point(w*.5,Bound(pivot-.125*span,h*.21,h*.38));
        shells[5]=Make(rng,finale,1.92,Shape.Willow,1,.295,138);
    }
    public void Conduct(SkyMix mix,double prev,double age){
        foreach(Shell s in shells){
            if(s.delay<=prev||s.delay>age||age-s.delay>.23)continue;
            var type=s.shape==Shape.Peony?Report.Boom:s.shape==Shape.Willow?Report.Willow:
                s.shape==Shape.Mum?Report.Petal:Report.Ring;
            mix.Cue(type,s.at.X/light.Width,1,Math.Max(0,.32-s.at.Y/light.Height));
        }
    }
    static double Bound(double v,double min,double max){return Math.Max(min,Math.Min(max,v));}
    static double Clamp(double v){return Bound(v,0,1);}
    Shell Make(Random rng,Point pos,double start,Shape shape,int tint,double size,int count){
        double r=size*scale;
        var shell=new Shell{at=pos,delay=start,shape=shape,color=tint,radius=r,sparks=new Spark[count]};
        double spin=Tau*rng.NextDouble();
        double tilt=tint==3?.34:-.34;
        // Inward impulse only at the outer edge. Drag and gravity below
        // then move each spark freely without pinning it to the screen.
        double edgeX=Clamp(1-pos.X/r)-Clamp(1-(light.Width-pos.X)/r);
        double edgeY=Clamp(1-pos.Y/r)-Clamp(1-(light.Height-pos.Y)/r);
        for(int i=0;i<count;i++){
            double angle=spin+Tau*(i+.77*rng.NextDouble())/count;
            double x=Math.Cos(angle),y=Math.Sin(angle);
            double m=.76+.27*rng.NextDouble();
            var s=new Spark{drag=1.63+rng.NextDouble()*.27,phase=Tau*rng.NextDouble(),
                radius=.87+.84*rng.NextDouble(),color=tint,g=scale*(.052+.016*rng.NextDouble())};
            if(shape==Shape.Peony){
                // Rose-gold petals, a second pink layer and shorter white stamens.
                s.life=1.87+.93*rng.NextDouble();
                if(i%5==0){s.color=6;m*=.42;s.life*=.65;}
                else if(i%2==0){s.color=5;m*=.72;s.life*=.86;}
                else{s.color=i%3==0?1:0;m*=.96+.084*Math.Cos(angle*13);}
                y-=.15;
            }else if(shape==Shape.Rings){
                bool inside=(i&1)==0;
                m=inside?.70:1;
                if(inside)s.color=tint==3?4:8;
                y=y*(inside?.74:.56)+tilt*x;
                s.drag=3.48;s.life=1.31+.42*rng.NextDouble();s.g*=.47;
            }else if(shape==Shape.Mum){
                if(i%3==1){s.color=1;m*=.53;}
                s.life=1.15+.58*rng.NextDouble();s.drag=2.62;
            }else{
                // A broad dome of gold filaments that bend into falling threads.
                y=y*.71-.18;
                s.life=2.13+.55*rng.NextDouble();
                s.drag=1.56;s.g*=1.42;
                s.color=i%3==1?1:0;
            }
            s.dx=r*(x*m+.66*edgeX);
            s.dy=r*(y*m+(edgeY<0?.94:.59)*edgeY);
            shell.sparks[i]=s;
        }
        return shell;
    }
    // A delayed, tightly packed second break fills the peony as its
    // outer shell opens. Follow the inward drift for releases at the edge.
    void Pollen(Shell shell,double age){
        double t=age-.43;
        if(t<0||t>1.21)return;
        double r=shell.radius;
        double cx=shell.at.X+.40*(Clamp(1-shell.at.X/r)-Clamp(1-(light.Width-shell.at.X)/r))*r;
        double cy=shell.at.Y+(.39*Clamp(1-shell.at.Y/r)-.54*Clamp(1-(light.Height-shell.at.Y)/r))*r;
        double glow=Clamp(1-t/1.21);
        light.Glow(cx,cy,r*.39,5,.3*glow*glow,true);
        for(int i=0;i<53;i++){
            Spark s=shell.sparks[i];
            double theta=i*2.399963+s.phase*.029;
            double d=r*(.11+.21*Math.Sqrt(i/53.0));
            double dx=d*Math.Cos(theta),dy=d*Math.Sin(theta);
            double k=1-Math.Exp(-3.45*t),tail=Math.Max(0,t-.18);
            double m=1-Math.Exp(-3.45*tail);
            double x=cx+k*dx,y=cy+k*dy+t*t*scale*.046;
            int color=i%4==0?5:1;
            light.Line(x,y,cx+m*dx,cy+m*dy+tail*tail*scale*.046,color,glow*.83);
            light.Star(x,y,color,glow*(.9+.1*Math.Cos(s.phase+16*t)),1.6);
        }
    }
    public void Draw(double age){
        if(!(age>=0&&age<Duration))return;
        foreach(var shell in shells){
            double t=age-shell.delay;
            if(t<0||t>=2.80)continue;
            double cx=shell.at.X,cy=shell.at.Y;
            if(t<.83){
                double flash=Math.Exp(-t*8);
                light.Glow(cx,cy,shell.radius*(.46+t*.48),shell.color,.45*flash+.15*(1-t/.83),true);
                light.Star(cx,cy,6,flash,8.6);
            }
            bool willow=shell.shape==Shape.Willow,ring=shell.shape==Shape.Rings;
            if(shell.shape==Shape.Peony)Pollen(shell,t);
            int steps=willow?10:ring?4:6;
            double spread=Clamp(t/.095);
            if(spread==0)continue;
            for(int i=0;i<shell.sparks.Length;i++){
                Spark s=shell.sparks[i];
                if(t>=s.life)continue;
                double progress=t/s.life,fade=spread*Clamp((1-progress)*3.35);
                double flicker=.81+.19*Math.Cos(s.phase+t*20);
                double v=1-Math.Exp(-s.drag*t);
                double x=cx+s.dx*v,y=cy+s.dy*v+s.g*t*t;
                double len=Math.Min(t,ring?.135:willow?.48+.55*progress:.198+.31*progress);
                double tx=x,ty=y;
                for(int j=1;j<=steps;j++){
                    double q=j/(double)steps,p=t-len*q,k=1-Math.Exp(-p*s.drag);
                    double xx=cx+s.dx*k,yy=cy+s.dy*k+s.g*p*p;
                    int tint=willow&&q>.54?7:s.color;
                    double alpha=fade*(1.06-q);
                    light.Line(tx,ty,xx,yy,tint,alpha);
                    if(willow&&j<4)light.Line(tx+.81,ty+.55,xx+.81,yy+.55,tint,alpha*.39);
                    if((j&1)==0&&(willow||(i%3==0&&!ring))){
                        double shimmer=Math.Sin(s.phase+j*4.53+t*14);
                        light.Star(xx+shimmer*scale*.003,yy+q*q*scale*.015,tint,
                            alpha*(.60+.32*shimmer),.96);
                    }
                    tx=xx;ty=yy;
                }
                light.Star(x,y,s.color,fade*flicker,s.radius*(ring?1.18:1.29));
                // Tiny secondary breaks on selected tips, staggered in time.
                if(!willow&&!ring&&i%13==3){
                    double p=(t-.52-s.phase*.05)/.84;
                    if(p>0&&p<1){
                        double radius=shell.radius*.125*(1-Math.Pow(1-p,3));
                        for(int j=0;j<7;j++){
                            double angle=Tau*j/7+s.phase;
                            light.Star(x+radius*Math.Cos(angle),y+radius*Math.Sin(angle),1,1-p,1.22);
                        }
                    }
                }
            }
        }
    }
}
