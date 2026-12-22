using System;

partial class Art {
    double nod,flinch,friendJump;
    bool skySmile;
    public void SkyGesture(double seconds,bool year,bool love,bool enabled){
        nod=flinch=friendJump=0;skySmile=false;
        if(!enabled)return;
        if(seconds<0){
            if(year&&seconds>=-3){
                double beat=seconds-Math.Floor(seconds);
                nod=8.1*Math.Sin(Math.PI*Unit(beat/.38));
            }
            return;
        }
        double t=seconds%SkyShow.Cycle;
        if(t<.55)flinch=Math.Exp(-t*5.8)*Math.Sin(39*t);
        if(love&&t>=.5&&t<2.01){
            double q=t-.5;
            friendJump=13*Math.Abs(Math.Sin(q*7.5))*Math.Exp(-q*1.17);
            nod=-.61*friendJump;
        }
        if(t>2.61&&t<3.52||t>15.48&&t<16.4){
            double q=t<4?t-2.61:t-15.48;
            flinch=.6*Math.Sin(32*q)*Math.Sin(Math.PI*q/.92);
            nod=4*Math.Sin(Math.PI*q/.92);
        }
        if(t>17.4){
            nod=-4.8*Math.Sin(Math.PI*(t-17.4)/2.6);
            skySmile=t>=18.22;
        }
    }
}
