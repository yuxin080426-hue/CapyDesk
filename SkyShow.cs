using System;
using System.Windows;
using System.Windows.Media;
using System.Collections.Generic;

sealed partial class SkyShow {
    public const double Cycle=20;
    const double Tau=Math.PI*2;
    public readonly bool year;
    public readonly SkyLight light;
    readonly double w,h,u,cx,cy;
    readonly bool eco;
    readonly Random rnd;
    readonly Point[] word;
    readonly Point[][] numbers;
    readonly List<Shell>[] score={new List<Shell>(),new List<Shell>()};
    public readonly string message;
    enum Shape { Peony, Willow, Halo, Heart, Jelly, Fan, Rain }
    struct Ray {
        public double dx,dy,life,seed,drag,gravity,size;
        public int color;
    }
    class Shell {
        public double start,x,y,r;
        public int color;
        public Shape type;
        public Ray[] rays;
    }
    public SkyShow(int width,int height,bool isYear,string label,bool low,Point pet,bool romantic=false,bool vertical=false){
        year=isYear;message=label;eco=low;love=romantic;portrait=vertical;
        light=new SkyLight(width,height);w=width;h=height;u=light.unit;
        cx=w*(portrait?.5:pet.X<.48?.56:.44);cy=h*(portrait?.295:pet.Y<.48?.59:love?.405:.326);
        rnd=new Random(isYear?123:412);
        word=SkyLight.SampleWords(label);
        if(love)PrepareLove();
        if(year)numbers=new[]{SkyLight.SampleWords("1"),SkyLight.SampleWords("2"),SkyLight.SampleWords("3")};
        for(int m=0;m<2;m++)Compose(m);
    }
    static double Clamp(double v){return Math.Min(1,Math.Max(0,v));}
    static double Smooth(double v){v=Clamp(v);return v*v*(3-2*v);}
    double R(){return rnd.NextDouble();}
    void Compose(int m){
        int warm=m==0?0:5,ice=m==0?3:4;
        bool flip=(m==1)^year;
        if(!love)Add(m,0,cx/w,cy/h,332,Shape.Peony,warm,205);
        Add(m,.36,.15,love?.225:.44,love?106:144,Shape.Peony,love?5:ice,90);
        Add(m,.67,.85,.27,love?115:169,Shape.Peony,5,102);
        Add(m,1.31,.735,.56,98,Shape.Halo,1,56);
        for(int j=0;j<5;j++)
            Add(m,2.61+j*.135,.12+j*.19,.31+.059*Math.Cos(j*3.14),j%2==0?115:81,Shape.Peony,flip?5:2,58);
        for(int j=0;j<3;j++)Add(m,3.68+j*.18,.24+.26*j,.97,j==1?505:421,Shape.Fan,0,29);
        Add(m,4.94,flip?.68:.32,.29,211,Shape.Jelly,ice,70);
        Add(m,5.78,flip?.26:.74,.39,160,Shape.Jelly,5,66);
        Add(m,6.21,.47,.17,105,Shape.Jelly,8,50);
        Add(m,7.39,.51,.349,234,Shape.Heart,5,202);
        Add(m,7.71,.51,.349,288,Shape.Halo,1,124);
        Add(m,8.38,.17,.36,120,Shape.Halo,ice,82);
        Add(m,8.67,.84,.38,136,Shape.Halo,ice,86);
        Add(m,9.6,.31,.23,213,Shape.Willow,0,97);
        Add(m,9.95,.70,.26,210,Shape.Willow,0,96);
        Add(m,10.47,.5,.31,281,Shape.Willow,1,128);
        for(int i=0;i<6;i++)Add(m,12.24+i*.155,.1+i*.16,.33+.073*Math.Cos(i*2.38+m*.7),.085*w/u,Shape.Rain,0,65);
        for(int j=0;j<4;j++)Add(m,14.48+j*.13,.18+.213*j,.97,321+80*(j%2),Shape.Fan,j%2==0?3:1,19);
        for(int j=0;j<5;j++)Add(m,15.49+Math.Abs(2-j)*.16,.104+j*.198,.26+.071*Math.Abs(j-2),j==2?209:145,Shape.Peony,j%2==0?2:ice,81);
        Add(m,16.59,.49,.32,337,Shape.Willow,warm,192);
        Add(m,16.93,.49,.32,218,Shape.Peony,1,91);
    }
    void Add(int m,double at,double x,double y,double radius,Shape style,int tint,int count){
        if(portrait&&at>0){
            if(style==Shape.Fan)y=.69;
            else if(style==Shape.Rain)y-=.087;
            else if(at<2&&love)y=.097;
            else if(at==7.39||at==7.71)y=.315;
            if(at>2&&style!=Shape.Rain&&style!=Shape.Fan&&style!=Shape.Heart&&style!=Shape.Halo)radius*=.87;
        }
        var b=new Shell{start=at,x=x*w,y=y*h,r=radius*u,type=style,color=tint,rays=new Ray[eco?count*2/3:count]};
        for(int i=0;i<b.rays.Length;i++){
            double f=(i+R()*.85)/b.rays.Length,theta=Tau*f,mag=.73+.33*R();
            var a=new Ray{dx=Math.Cos(theta)*mag,dy=Math.Sin(theta)*mag,seed=R()*230,
                life=1.38+R()*.99,drag=1.82,gravity=62,size=.7+.81*R(),color=i%5==0?6:tint};
            if(style==Shape.Peony){
                if(i%4==0){a.dx*=.61;a.dy*=.61;a.color=tint==0?2:1;}
                a.life*=radius<160?.71:1;
            }else if(style==Shape.Willow){
                a.dx*=1.02;a.dy*=.74;a.drag=1.55;a.gravity=57+R()*17;
                a.life=2.3+R()*.86;a.color=i%4==0?1:tint;
            }else if(style==Shape.Heart){
                double scale=i%4==0?.84:1;
                a.dx=Math.Pow(Math.Sin(theta),3)*scale;
                a.dy=-(13*Math.Cos(theta)-5*Math.Cos(2*theta)-2*Math.Cos(3*theta)-Math.Cos(4*theta)+2.3)/16*scale;
                a.size*=1.46;a.drag=3.2;a.gravity=25;a.life=1.96+R()*.63;a.color=i%4==0?2:5;
            }else if(style==Shape.Halo){
                a.dx=Math.Cos(theta);a.dy=Math.Sin(theta)*.38-.26*a.dx;
                a.size*=1.15;a.drag=3.2;a.gravity=21;a.life=1.73+R()*.57;
            }else if(style==Shape.Fan){
                theta=(f-.5)*1.79;
                a.dx=Math.Sin(theta);a.dy=-Math.Cos(theta)*(.80+.2*R());a.life=1.05+.68*R();a.gravity=105;a.drag=2.4;
            }else if(style==Shape.Jelly){
                a.dx=Math.Cos(theta)*.95;a.dy=-.67*Math.Abs(Math.Sin(theta))+(i%2==0?.06:.19);
                a.gravity=34;a.life=1.85+R()*.43;a.drag=2.65;
            }else if(style==Shape.Rain){
                a.dx=2*f-1;a.dy=.45+.96*R();a.life=1.1+R()*.66;a.gravity=175;
            }
            b.rays[i]=a;
        }
        score[m].Add(b);
    }
    void Curtain(Shell b,double age){
        for(int i=0;i<b.rays.Length;i++){
            Ray a=b.rays[i];double top=b.y+u*(38*a.dx*a.dx+12*Math.Sin(a.dx*2.6));
            double x=b.x+b.r*a.dx,t=age-.24*(a.dx+1);
            if(t<0)continue;
            double fade=Clamp((2.35-t)*2.6);
            if(fade>0)light.Star(x,top,1,fade*(.76+.2*Math.Cos(a.seed+t*23)),1.07);
            for(int j=0;j<5;j++){
                double d=t-(a.seed%1)*.38-j*.33;
                if(d<0||d>a.life)continue;
                double g=a.gravity*a.dy*u;
                double y=top+(45*u+g*d)*d,xx=x+u*(Math.Sin(a.seed+4*d)*3*d+8*d*d);
                double k=Clamp((a.life-d)*2.5);
                light.Line(xx,y,xx-.6,Math.Max(top,y-u*(6+d*20)),i%3==0?7:0,k*.66);
                light.Star(xx,y,i%3==0?0:1,k*.86,1.11);
            }
        }
    }
    void Bloom(Shell b,double age){
        if(age>4.1||age<-.76)return;
        if(b.type==Shape.Rain){if(age>0)Curtain(b,age);return;}
        bool fan=b.type==Shape.Fan;
        if(age<0){
            if(fan||b.start==0)return;
            double d=-age,dx=62*u*Math.Sin(b.start*51);
            double x=b.x+d*dx,y=b.y+(h-b.y)*d*(.6+d);
            light.Line(x,y,x+dx*.044,y+h*.054,b.color,.93);
            light.Star(x,y,b.color,1,2.4);
            for(int i=0;i<15;i++)light.Dot(x+dx*i*.004+u*3*Math.Sin(i*36.2),y+i*4*u,1,.8-i*.046);
            return;
        }
        bool willow=b.type==Shape.Willow,cloud=b.type==Shape.Jelly;
        if(!fan&&age<1.54){
            light.Glow(b.x,b.y+age*age*36*u,Math.Min(255*u,b.r)*(.9+age*.33),b.color,.17*Math.Exp(-age*1.18),true);
        }
        if(cloud&&age<2.28){
            double reach=b.r*.97*(1-Math.Exp(-age*2.65)),bottom=b.y+age*age*34*u;
            double intensity=Clamp((2.25-age)*1.66);
            for(int j=0;j<111;j++){
                double a=j*Tau/111;
                double x=b.x+reach*Math.Cos(a),y=bottom+reach*(.13*Math.Sin(a)+.09);
                light.Star(x,y,b.color,intensity*(.77+.21*Math.Sin(j*4+age*11)),1.18);
                if(j%5==0){
                    light.Star(x,bottom+reach*(-.66*Math.Abs(Math.Sin(a))+.11),1,intensity,1.65);
                }
            }
        }
        if(!fan&&age<.54){
            light.Glow(b.x,b.y,115*u,b.color,.43*Math.Exp(-age*6),true);
            light.Star(b.x,b.y,1,Math.Exp(-age*12),13);
        }
        for(int i=0;i<b.rays.Length;i++){
            Ray a=b.rays[i];double t=age-(fan?Math.Abs(a.dx)*.24:0);
            if(t<=0||t>=a.life)continue;
            double life=t/a.life,fade=Clamp((1-life)*3.1),k=1-Math.Exp(-a.drag*t);
            double dx=a.dx*b.r,dy=a.dy*b.r,g=a.gravity*u;
            double x=b.x+dx*k,y=b.y+dy*k+g*t*t;
            double glint=.80+.20*Math.Sin(a.seed+t*18);
            double tail=Math.Min(t,(willow?.53:fan?.45:.23)+life*(willow?.71:.49));
            int n=willow?10:fan?6:5;
            double xx=x,yy=y;
            for(int j=1;j<=n;j++){
                double q=(double)j/n,d=t-tail*q,v=1-Math.Exp(-a.drag*d);
                double x2=b.x+dx*v,y2=b.y+dy*v+g*d*d;
                int tint=willow&&q>.55?7:a.color;
                double density=fade*(1.14-q)*(willow?1.16:.95);
                light.Line(xx,yy,x2,y2,tint,density);
                if(!eco&&j<=3){
                    light.Line(xx+.95,yy+.45,x2+.95,y2+.45,tint,density*.34);
                    light.Line(xx-.4,yy-.82,x2-.4,y2-.82,tint,density*.25);
                }
                if((willow||fan||i%4==1)&&j%2==0){
                    double noise=Math.Sin(a.seed+j*74+Math.Floor(t*11)*.46);
                    light.Star(x2+noise*2*u,y2+q*noise*5*u,tint,(.66+.3*noise)*fade*(1-q),.89);
                }
                xx=x2;yy=y2;
            }
            light.Star(x,y,a.color,glint*fade,a.size*(fan?1.70:1.47));
            if(cloud&&i%5==0){
                double length=b.r*(.62+.46*Math.Abs(a.dx))*Smooth(t*.95);
                xx=x;yy=y;
                for(int j=1;j<=23;j++){
                    double q=j/23.0,x2=x+u*(13*Math.Sin(q*7+a.seed+t*3)*q)-a.dx*length*q*.17,y2=y+length*q;
                    light.Line(xx,yy,x2,y2,a.color,fade*(.90-.34*q));
                    if(j%4==1)light.Star(x2,y2,a.color,fade*(.84-.41*q),1.24);
                    xx=x2;yy=y2;
                }
            }
            if(b.type==Shape.Peony&&i%9==0&&t>.61&&t<1.49){
                double d=(t-.61)/.88;
                for(int j=0;j<8;j++){
                    double r=31*u*(1-Math.Pow(1-d,4));
                    light.Star(x+r*Math.Cos(j*Tau/8+a.seed),y+r*Math.Sin(j*Tau/8+a.seed),1,1-d,1.18);
                }
            }
        }
    }
    void Lettering(Point[] dots,double t,double size,double strength,bool digit){
        for(int j=0;j<dots.Length;j++){
            double f=(j*37%101)/101.0,p=j*78.234;
            // Let the wish resolve from left to right, with each spark already near its letter.
            double lag=love?.16*Clamp(.5+dots[j].X/Math.Max(134,message.Length*134)):0;
            double form=digit?1:1-Math.Pow(1-Clamp((t-.1*f-lag)/(love?.49:.72)),3);
            double fall=digit?0:Math.Max(0,t-1.97-f*.36);
            double a=strength*Clamp(1-fall*1.49)*(digit?1:Clamp(t*6));
            if(love)a*=Smooth((t-lag-f*.12)/.27);
            if(a<.018)continue;
            double shake=(1-form)*(love?42:97)+fall*86;
            double x=cx+size*(love?.87+.13*form:form)*(dots[j].X*(1+fall*.16)+Math.Sin(p+t*4)*shake);
            double y=cy+size*(dots[j].Y*form+Math.Cos(p)*shake+fall*fall*256);
            light.Star(x,y,f<.42?0:f>.88?6:1,a*(.81+.18*Math.Sin(p+t*8)),1.17*size/u);
        }
    }
    Point Rocket(double d,Point from){
        return new Point(from.X+(cx-from.X)*d,from.Y+(cy-from.Y)*d-Math.Min(116*u,from.Y*.31)*Math.Sin(d*Math.PI));
    }
    public void Render(double t,Point origin,bool more=false){
        light.Clear();
        if(t<0&&year){
            int num=Math.Max(0,Math.Min(2,(int)Math.Ceiling(-t)-1));
            double phase=Clamp(t+num+1);
            Lettering(numbers[num],t,u*(1.35+.24*phase),1-Smooth((phase-.76)/.24),true);
        }
        if(love&&t>-.8&&t<.69)WishTrails(t,origin);
        if(!love&&t>-.80&&t<.65){
            for(int j=0;j<170;j++){
                double q=j/170.0,age=t+.8-q*.8;
                if(age<0||age>.64)continue;
                Point r=Rocket(q,origin);double f=1-age/.64;
                light.Star(r.X+u*age*53*Math.Sin(j*3.57),r.Y+u*age*(126*age+42*Math.Cos(j)),j%4==0?7:1,f*.83,1.4);
            }
        }
        if(t>=0){
            int m=((int)(t/Cycle))%2;
            double time=t%Cycle;
            foreach(var b in score[m])Bloom(b,time-b.start);
            if(more&&time>Cycle-.84){
                double v=Clamp((time-Cycle+.84)/.84);
                for(int i=-1;i<=1;i++){
                    Point start=new Point(cx+i*295*u,h*1.01);
                    Point tip=Rocket(v,start);
                    light.Star(tip.X,tip.Y,1,1,2.8);
                    for(int j=0;j<35;j++){
                        Point dust=Rocket(Clamp(v-j*.007),start);
                        light.Star(dust.X+Math.Sin(j*34)*u*3,dust.Y,0,1-j/35.0,.86);
                    }
                }
            }
            if(t>=Cycle&&time<1.15)foreach(var b in score[1-m])Bloom(b,Cycle+time-b.start);
            if(love&&time<3.26)LoveBloom(time);
            else if(time<3.05)Lettering(word,time,portrait?u*1.38:u*1.07,1,false);
        }
        light.Present();
    }
    public void Draw(DrawingContext dc,double t,Point origin,double fruitSize,bool dim,double opacity){
        dc.PushOpacity(Clamp(opacity));
        if(dim){
            dc.DrawRectangle(Shade,null,new Rect(0,0,w,h));
            double local=t<0?1:Clamp((3.3-t%Cycle)*1.8);
            if(local>0){
                dc.PushOpacity(local);
                dc.DrawEllipse(Contrast,null,new Point(cx,cy),429*u,205*u);
                dc.Pop();
            }
        }
        dc.DrawImage(light.bitmap,new Rect(0,0,w,h));
        if(love&&t>=-.8&&t<0)LoveFlight(dc,t,origin,fruitSize);
        if(love&&t>=2.05&&t<3.03)SmallReturn(dc,t,fruitSize);
        if(!love&&t>=-.80&&t<0||t>=2.05&&t<3.03){
            double p=t<0?Clamp(1+t/.80):Clamp((t-2.05)/.64);
            Point pos=t<0?Rocket(p,origin):new Point(origin.X,origin.Y-Math.Min(490*u,origin.Y)*(1-p*p)
                -u*31*Math.Abs(Math.Sin((t-2.69)*10))*Math.Exp(-7*Math.Max(0,t-2.69))*(p==1?1:0));
            dc.PushTransform(new RotateTransform(p*360,pos.X,pos.Y));
            dc.DrawImage(Art.parts[1],new Rect(pos.X-fruitSize/2,pos.Y-fruitSize*.47,fruitSize,fruitSize*.94));
            dc.Pop();
        }
        dc.Pop();
    }
    static readonly Brush Contrast=new RadialGradientBrush(Color.FromArgb(130,3,9,26),Color.FromArgb(0,3,9,26));
    static readonly Brush Shade=new SolidColorBrush(Color.FromArgb(92,5,12,30));
}
