using System;

// The score comes from the shells that are actually visible, including
// mirrored second rounds, portrait compositions and love's custom outline.
sealed partial class SkyShow {
    static bool Due(double t,double prev,double now,bool primary=false){
        return prev<t&&now>=t&&now-t<(primary?.46:.19);
    }
    public void Conduct(SkyMix sound,double prev,double now,bool more){
        if(year)for(int j=0;j<3;j++){
            if(Due(-3+j,prev,now))sound.Cue((Report)((int)Report.Three+j));
        }
        if(Due(-.8,prev,now,true))sound.Cue(Report.Lift,love?.31:cx/w,.96);
        if(love&&Due(-.73,prev,now))sound.Cue(Report.Lift,.77,.54);
        if(now<0)return;
        int turn=(int)(now/Cycle);
        double from=prev-turn*Cycle,to=now-turn*Cycle;
        if(love&&Due(0,from,to,true))sound.Cue(Report.Heart,cx/w,1.12);
        if(love&&Due(.62,from,to))sound.Cue(Report.Smile,.68,.67);
        if(more&&Due(Cycle-.83,from,to))sound.Cue(Report.Lift,.5,.69);
        foreach(Shell s in score[turn%2]){
            if(!Due(s.start,from,to,s.start==0||s.r>245*u))continue;
            double x=s.x/w;
            double depth=Clamp(.92-s.r/(310*u));
            Report kind;
            double gain=1;
            switch(s.type){
                case Shape.Heart: kind=Report.Heart;break;
                case Shape.Willow: kind=Report.Willow;gain=s.r>250*u?1:.7;break;
                case Shape.Fan: kind=Report.Fan;gain=.61;break;
                case Shape.Jelly: kind=Report.Jelly;gain=.85;break;
                case Shape.Halo: kind=Report.Ring;gain=.75;break;
                case Shape.Rain: kind=Report.Rain;gain=.57;break;
                default:
                    kind=s.start==0||s.r>=190*u?Report.Boom:Report.Petal;
                    gain=s.start==0?1.16:s.start<1&&love?.56:.84;
                    break;
            }
            sound.Cue(kind,x,gain,depth);
        }
    }
}
