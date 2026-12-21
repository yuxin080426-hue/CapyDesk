using System;
using System.Windows;
using System.Windows.Media;

partial class Art {
    // The plate, both grips and the lip use one clock. Selecting another
    // snack in the console never changes the portion currently in the paws.
    static double Bell(double t,double begin,double end,double ramp){
        return Smooth((t-begin)/ramp)*Smooth((end-t)/ramp);
    }
    static readonly Brush muzzle=MuzzleTexture();
    static Brush MuzzleTexture(){
        var br=new RadialGradientBrush();
        br.GradientStops.Add(new GradientStop(Color.FromRgb(108,54,28),.35));
        br.GradientStops.Add(new GradientStop(Color.FromArgb(0,112,58,31),1));
        br.Freeze();return br;
    }
    void Bite(double open,double chew,double swallow,bool sip){
        move(mouth.X,mouth.Y+swallow*2);
        if(open+chew+swallow>.01){
            g.DrawEllipse(muzzle,null,new Point(0,0),32,18);
            double h=.95+open*(sip?4:7.3)+chew*5.4;
            double width=(sip?4.1:10)+2*open-3.4*chew;
            E(0,1,width,h,"#432015",.5);
            if(h>4&&!sip)E(0,1+h*.45,width*.63,h*.39,"#E88B73");
            if(chew>0){
                for(int j=-1;j<=1;j+=2){
                    double puff=(j<0?chew:1-chew);
                    E(58*j,-7,14+7*puff,13+6*puff,"#88FF8860");
                    L(47*j,-6,44*j,-3-puff*2,1.6,"#854520");
                    L(51*j,-3,48*j,0-puff*2,1.4,"#854520");
                }
            }
            if(swallow>0)E(0,14+swallow*5,10,3.5*swallow,"shadow");
        }
        pop();
    }
    void Melon(double t){
        var mask=new GeometryGroup{FillRule=FillRule.EvenOdd};
        mask.Children.Add(new RectangleGeometry(new Rect(-52,-51,104,104)));
        if(t>.51){
            var bite=new GeometryGroup{FillRule=FillRule.Nonzero};
            for(int j=-2;j<=2;j++)
                bite.Children.Add(new EllipseGeometry(new Point(j*8,-25-1.2*j*j),7,17));
            Geometry cut=Geometry.Combine(mask.Children[0],bite,GeometryCombineMode.Exclude,null);
            if(t>1.61)cut=Geometry.Combine(cut,new EllipseGeometry(new Point(0,-20),44,35),GeometryCombineMode.Exclude,null);
            g.PushClip(cut);
            Sprite(snacks[0],0,0,86,86);pop();
        }else Sprite(snacks[0],0,0,86,86);
    }
    void Noodles(double t,double sy){
        double lift=Bell(t,.08,1.36,.38)+Bell(t,1.46,2.75,.4);
        double top=sy-14-(sy-mouth.Y-14)*lift;
        double slurp=Smooth((t-(t>1.4?1.91:.59))/.49);
        if(t<2.75&&slurp<1){
            for(int j=-1;j<=1;j++){
                var path=new StreamGeometry();
                using(var line=path.Open()){
                    line.BeginFigure(new Point(170+j*3,sy-10+(top-sy+10)*slurp),false,false);
                    for(int i=1;i<=12;i++){
                        double f=slurp+(1-slurp)*i/12.0;
                        line.LineTo(new Point(170+(mouth.X-170)*f+3*j+Math.Sin(10*f+t*16+j)*2.3,sy-10+(top-sy+10)*f),true,true);
                    }
                }
                g.DrawGeometry(null,P(3.8,"#AC6723"),path);g.DrawGeometry(null,P(2.4,"#FFE698"),path);
            }
        }
        L(169,top+4,234,top-13,4,"#9F5523");L(174,top+7,238,top+1,4,"#D88437");
        g.PushClip(new RectangleGeometry(new Rect(126,sy-18,90,62)));
        Sprite(snacks[2],170,sy,86,82);pop();
    }
    void MealShoulders(Brain b){
        for(int side=-1;side<=1;side+=2){
            move(170+side*72,184);
            g.PushClip(new RectangleGeometry(new Rect(-26,-29,52,49)));
            Paw(0,side,0,11,0,86);pop();
            Sleeve(b,side,side*22);pop();
        }
    }
    void Meal(Brain b,double elapsed){
        double t=elapsed*3.2/Math.Max(.4,b.until-b.since-(fx=="delivery"?2.55:0));
        int n=b.portion;
        bool sip=n==0||n==2;
        double lift=Bell(t,.04,.94,.35)+Bell(t,1.14,1.99,.36);
        double chew=(Bell(t,.56,1.23,.13)+Bell(t,1.63,2.58,.15))*(.55+.45*Math.Sin(t*23));
        double swallow=Math.Exp(-Math.Pow((t-2.71)*10,2));
        double open=Bell(t,.23,.64,.13)+Bell(t,1.35,1.74,.13);
        double cx=170,cy=211;
        if(n==5){
            // Tear off only the lid and bow. A surprise is never a meal.
            double k=Smooth((t-.56)/.56);
            g.PushClip(new RectangleGeometry(new Rect(112,207,116,56)));
            Sprite(snacks[3],170,211,98,94);pop();
            move(k*111,-k*74);rot(k*28,170,193);
            g.PushClip(new RectangleGeometry(new Rect(112,142,116,65)));Sprite(snacks[3],170,211,98,94);
            pop();pop();pop();
            if(k>0){move(170-108*k,206-k*100);Scale(.92*k);Hat(b.reward,time);pop();pop();}
        }else if(n==4){
            Bite(Bell(t,.4,1.01,.2)+Bell(t,1.8,2.41,.2),chew*.6,swallow,true);
            Noodles(t,cy);
        }else if(sip){
            lift=Bell(t,.06,2.45,.5);
            Bite(lift,0,swallow,true);
            if(n==0){
                cy=218+(mouth.Y+29-218)*lift;
                cx=mouth.X;
                Sprite(snacks[1],cx,cy,79,79);
                if(lift>.2){
                    // The empty section grows down from the top inside the cup.
                    double h=Smooth((t-.45)/2)*22;
                    R(cx-15,cy-6,30,h,2,"#DDF9E8D5");
                    L(cx,cy-11,mouth.X,mouth.Y+1,4,"#F1D5BB");
                }
            }else{
                cy=215+(mouth.Y+18-215)*lift;
                move(mouth.X,cy-20);rot(-13*lift,0,0);
                Sprite(parts[4],4,20,89,79);pop();pop();
            }
        }else{
            Bite(open,chew,swallow,false);
            if(n==1){
                cy=214+((t>1?mouth.Y+8:mouth.Y+29)-214)*lift;
                cx=mouth.X;
                move(cx,cy);Melon(t);pop();
            }else{
                // A separate slice leaves the pile and travels to the lips.
                cy=209-20*(Bell(t,.06,.67,.19)+Bell(t,.92,1.53,.19)+Bell(t,1.78,2.39,.19));
                for(int j=0;j<3;j++){
                    double start=.09+.86*j,f=Smooth((t-start)/.53);
                    if(f>=1)continue;
                    move(170+(j-1)*16*(1-f),cy+(mouth.Y-cy)*f-8*Math.Sin(f*Math.PI));
                    rot(30*(j-1)+f*60,0,0);Scale(1-.67*f);
                    D("M-16 0 Q0 -5 16 0 C14 22 -14 22 -16 0Z","#FFF3BC",.6);
                    D("M-14 1 Q0 -2 14 1 C12 19 -12 19 -14 1Z","warm",0);
                    L(0,1,-5,11,1,"#FFE1A0");L(0,1,6,11,1,"#FFE1A0");
                    pop();pop();pop();
                }
            }
        }
        for(int side=-1;side<=1;side+=2){
            double x=cx+side*(n==0?45:n==3?43:52),y=cy+5;
            if(n==4&&side==1){
                double liftN=Bell(t,.08,1.36,.38)+Bell(t,1.46,2.75,.4);
                double top=cy-14-(cy-mouth.Y-14)*liftN;
                Paw(2,1,239,top+5,16,79);
                continue;
            }
            Paw(3,side,x,y,side*10,91);

        }
        if(t>2.5){
            move(263,113-(t-2.5)*42);Scale(Smooth((t-2.5)/.22));
            D("M0 13 Q-32 -8 -13 -14 Q-6 -17 0 -9 Q7 -18 14 -14 Q31 -4 0 13Z",pink,2);pop();pop();
        }
    }
}
