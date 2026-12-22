using System;

partial class Art {
    double nod,flinch,friendJump,skyTilt,skyBlush,skyLookX,skyLookY;
    int skyPose=-1;
    internal const int SkepticalPose=6,SneakPose=7,SparklePose=8;
    // A few readable beats, not a smile for every particle. The shell timeline
    // is shared by the live show, offline reel, and emotion checks.
    internal static int SkyFaceAt(double seconds,bool year,bool love,bool enabled){
        if(!enabled||Double.IsNaN(seconds)||Double.IsInfinity(seconds))return -1;
        if(seconds<0){
            if(year&&seconds>=-3){
                double beat=seconds-Math.Floor(seconds);
                return seconds>=-1.35||beat<.36?2:0;
            }
            return seconds>=-.85?2:-1;
        }
        double t=seconds%SkyShow.Cycle;
        if(t<.58)return 2;
        if(love&&t<2.8)return 3;
        if(t<1.20)return SparklePose;
        if(t<2.37)return 3;
        if(t>=2.61&&t<3.10)return 2;
        if(t>=3.10&&t<4.32)return 3;
        if(t>=4.94&&t<5.68)return SparklePose;
        if(t>=7.39&&t<9.05)return 3;
        if(t>=9.60&&t<10.44)return SparklePose;
        if(t>=10.44&&t<11.32)return 3;
        if(t>=15.49&&t<16.12)return 2;
        if(t>=16.59&&t<17.34)return SparklePose;
        if(t>=17.34&&t<18.80)return 3;
        if(t>=18.80&&t<19.08)return 5; // yawn, then eyes close again
        if(t>=19.08&&t<19.44)return 1;
        return 0;
    }
    public void SkyGesture(double seconds,bool year,bool love,bool enabled){
        nod=flinch=friendJump=skyTilt=skyBlush=skyLookX=skyLookY=0;
        skyPose=SkyFaceAt(seconds,year,love,enabled);
        if(!enabled||skyPose<0)return;
        if(seconds<0){
            double beat=seconds-Math.Floor(seconds);
            if(year&&seconds>=-3)nod=5.3*Math.Sin(Math.PI*Unit(beat/.38))-2.8*Unit((seconds+3)/3);
            skyTilt=-3.3*Unit((seconds+3)/3);skyLookX=0;skyLookY=-3.7*Unit((seconds+3)/2.25);
            return;
        }
        double t=seconds%SkyShow.Cycle;
        // Track the launch and the subsequent left/right blooms before the
        // expression settles. The gaze itself is eased by the face rig.
        skyLookY=-3.6;
        if(t>=.36&&t<.68)skyLookX=-5.6;
        else if(t>=.68&&t<1.34)skyLookX=5.6;
        else if(t>=2.61&&t<3.35)skyLookX=-5+10*Unit((t-2.61)/.65);
        else if(t>=4.94&&t<5.78)skyLookX=-4.8;
        else if(t>=5.78&&t<6.65)skyLookX=4.8;
        else if(t>=8.38&&t<8.67)skyLookX=-4.2;
        else if(t>=8.67&&t<9.2)skyLookX=4.2;
        else if(t>=9.6&&t<10.05)skyLookX=-4.4;
        else if(t>=10.05&&t<10.6)skyLookX=4.4;
        else if(t>=12.24&&t<13.22)skyLookX=-5+10*Unit(t-12.24);
        else if(t>=15.49&&t<16.4)skyLookX=-4+8*Unit(t-15.49);
        if(t>=18.3)skyLookY=-3.6*(1-Smooth((t-18.3)/1.15));
        if(t<.55)flinch=Math.Exp(-t*5.8)*Math.Sin(39*t);
        if(t<.65){double q=Unit(t/.65);nod=-7*Math.Sin(q*Math.PI);skyTilt=-5*Math.Sin(q*Math.PI);}
        if(love&&t>=.5&&t<2.01){
            double q=t-.5;
            friendJump=13*Math.Abs(Math.Sin(q*7.5))*Math.Exp(-q*1.17);
            nod=-.61*friendJump;
        }
        if(t>2.61&&t<3.52||t>15.48&&t<16.4){
            double q=t<4?t-2.61:t-15.48;
            flinch=.6*Math.Sin(32*q)*Math.Sin(Math.PI*q/.92);
            nod=-4*Math.Sin(Math.PI*q/.92);
        }
        if(skyPose==SparklePose){nod-=3.2;skyTilt=-2.8;}
        if(skyPose==3){
            nod-=2.5*Math.Sin(t*6);
            if(love&&t<2.8||t>=7.39&&t<9.05)skyBlush=.50;
        }
        if(t>17.4){nod-=4.8*Math.Sin(Math.PI*(t-17.4)/2.6);}
        if(skyPose==1||skyPose==5){nod+=3.7;skyTilt=2.9;}
    }
}