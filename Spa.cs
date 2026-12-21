using System;
using System.Windows;
using System.Windows.Media;

partial class Art {
    // The inner rim runs from x=32 to x=308. Its front lip is composited last.
    void Tub(){Sprite(snacks[4],170,201,350,202);}
    void Ripple(double x,double y,double width,double phase){
        double k=phase-Math.Floor(phase);
        g.PushOpacity((1-k)*.88);
        g.DrawEllipse(null,P(1.5,"#C7E5FFFA"),new Point(x,y),width+10*k,3+4*k);pop();
    }
    void Spa(Brain b,double t){
        double age=t-b.splashAt;
        double dip=age<1.6?Smooth(age/.27)*(1-Smooth((age-.62)/.92)):0;
        double x=b.family?129:170,y=111+2.6*Math.Sin(t*2.65)+dip*52;
        E(170,286,151,11,"shadow");
        Tub();
        // No body pixels can reach the exterior of the tub.
        const string inside="M29 0 H311 V191 Q301 218 170 219 Q39 218 29 191Z";
        D(inside,null,0);g.PushClip(paths[inside]);
        Sprite(parts[2],x,180+dip*35,225,144);
        for(int side=-1;side<=1;side+=2){
            Paw(0,side,x+side*72,177+dip*25,side*5,73);
        }
        move(x,y);Scale(.89);rot(2.5*Math.Sin(2*t),0,0);move(-170,-126);
        Face(age<.25?2:Math.Sin(t*1.4)>.3?3:1,t,b,false);Towel();
        pop();pop();pop();pop();
        double pupX=240+9*Math.Sin(t*1.8),pupY=164+Math.Sin(t*3)*3;
        if(b.family){
            move(pupX,pupY);Scale(.92);Pup(0,0,t,"bath");pop();pop();
        }
        pop();
        // Reuse the basin's felt texture. The water, meniscus and front rim
        // have separate clipping masks so the rear rim stays behind both bodies.
        const string lip="M0 185 L31 190 Q49 227 170 222 Q294 225 308 190 L340 185 V300 H0Z";
        const string line="M19 183 Q45 188 74 193 Q122 203 175 195 Q226 191 248 196 Q278 199 318 182 V236 H19Z";
        D(line,null,0);g.PushClip(paths[line]);
        Tub();
        g.PushClip(new EllipseGeometry(new Point(170,195),133,20));
        for(int j=-1;j<=1;j+=2){
            double u=j<0?55:287;
            move(u+Math.Sin(t*1.4+j)*4,201+Math.Sin(t*2+j)*1.7);Scale(.43);Orange();pop();pop();
            Ripple(u,206,13,t*.7+j*.24);
        }
        Ripple(x,197,62,t*.6);if(b.family)Ripple(pupX,198,27,t*.77);
        if(age<1.4)Ripple(b.splashX,202,10,age*.74);
        pop();pop();
        D(lip,null,0);g.PushClip(paths[lip]);Tub();pop();
        for(int side=-1;side<=1;side+=2){
            double handX=x+side*66,handY=202+Math.Sin(2*t+side)*1.25;
            E(handX,handY+13,30,11,"shadow");
            Paw(1,side,handX,handY,side*6,62);
        }
        if(age<.58)for(int i=-3;i<=3;i++){
            double p=age/.58;
            E(b.splashX+i*12*p,198-4*p*(1-p)*(44-i*i*2.5),3*(1-p),6*(1-p),"foam");
        }
        for(int i=0;i<4;i++){
            double f=(i*.25+t*.36)%1;
            g.PushOpacity(.24*Math.Sin(Math.PI*f));move(i%2==0?39:300,183-96*f);
            for(int j=0;j<10;j++)E(6*Math.Sin(f*7+.65*j),-j*3,5+j*.46,6,"#B8FFFFFF");
            pop();pop();
        }
    }
}
