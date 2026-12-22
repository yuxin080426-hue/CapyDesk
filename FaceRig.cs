using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Art {
    sealed class RigFrame {
        public BitmapSource head,leftEye,rightEye,mouth;
    }
    static RigFrame[] rig;
    internal const int CuriousPose=9; const int LeftX=81,RightX=309,EyeTop=173,EyeW=124,EyeH=116;
    static BitmapSource Patch(BitmapSource source,int x,int y,int w,int h){
        var crop=new CroppedBitmap(source,new Int32Rect(x,y,w,h));
        var rgba=new FormatConvertedBitmap(crop,PixelFormats.Bgra32,null,0);
        int stride=w*4;var p=new byte[h*stride];rgba.CopyPixels(p,stride,0);
        for(int iy=0;iy<h;iy++)for(int ix=0;ix<w;ix++){
            double d=Math.Min(Math.Min(ix,w-1-ix),Math.Min(iy,h-1-iy));
            int pos=iy*stride+ix*4+3;
            p[pos]=(byte)(p[pos]*Smooth(d/17.0));
        }
        var outImage=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,p,stride);
        outImage.Freeze();return outImage;
    }
    static void EnsureRig(){
        if(rig!=null)return;
        var result=new RigFrame[10];
        for(int pose=0;pose<result.Length;pose++){
            BitmapSource raw=pose==SkepticalPose?skepticalFace:pose==SneakPose?sneakyFace:faces[pose==SparklePose||pose==CuriousPose?2:pose];
            BitmapSource head=faces[0];
            if(pose!=0){
                head=DetailFace(head,raw,72,170,215,286,13);
                head=DetailFace(head,raw,299,170,436,286,13);
                if(pose!=CuriousPose)head=DetailFace(head,raw,210,330,310,416,13);
            }
            result[pose]=new RigFrame{head=head,leftEye=Patch(head,LeftX,EyeTop,EyeW,EyeH),rightEye=Patch(head,RightX,EyeTop,EyeW,EyeH),mouth=Patch(head,210,330,100,86)};
        }
        rig=result;
    }
    double eyeFollowX,eyeFollowY,headFollowX,headFollowY,lastLook=-100,targetLookX,targetLookY; bool faceAwake;
    double lastPoseTime=-100,poseBegan=-100;
    int priorPose=-1,activePose=-1;
    internal double EyeFollowX {get{return eyeFollowX;}}
    internal double HeadFollowX {get{return headFollowX;}}
    internal double PoseBlend {get;private set;}
    internal double BlinkAmount {get;private set;}
    double FaceLookX {get{return headFollowX*.32;}}
    double FaceLookY {get{return headFollowY*.32;}}
    static double Approach(double value,double target,double seconds,double tau){
        return value+(target-value)*(1-Math.Exp(-Math.Max(0,seconds)/tau));
    }
    void UpdateLook(double t,Brain b,bool active,bool phone){
        double tx=active?b.eyeX:0,ty=active?b.eyeY:0;
        if(phone){tx=1.4*Math.Sin(t*2.1);ty=3.8;}
        if(skyPose>=0){tx=skyLookX;ty=skyLookY;}
        targetLookX=tx;targetLookY=ty;faceAwake=active||skyPose>=0;
        double elapsed=t-lastLook;
        if(lastLook<0||elapsed<-.005||elapsed>1){eyeFollowX=headFollowX=tx;eyeFollowY=headFollowY=ty;}
        else{
            double dt=Math.Max(0,Math.Min(.12,elapsed));
            eyeFollowX=Approach(eyeFollowX,tx,dt,.065);eyeFollowY=Approach(eyeFollowY,ty,dt,.08);
            headFollowX=Approach(headFollowX,eyeFollowX,dt,.27);headFollowY=Approach(headFollowY,eyeFollowY,dt,.30);
        }
        lastLook=t;
    }
    // Maintain smooth short reactions and blinks at the existing fast cadence,
    // while retaining slow idle and the separate power-saving limits.
    internal bool NeedsFaceFrames(double t){
        if(!faceAwake)return false;
        return Math.Abs(targetLookX-eyeFollowX)+Math.Abs(targetLookY-eyeFollowY)>.22||
            Math.Abs(eyeFollowX-headFollowX)+Math.Abs(eyeFollowY-headFollowY)>.24||
            (activePose>=0&&PoseBlend<.999&&t-poseBegan<.20)||
            NaturalBlink(t,0)>0||NaturalBlink(t,1)>0||NaturalBlink(t+.09,0)>0||NaturalBlink(t+.155,1)>0;
    }
    static double BlinkPulse(double t,double at){
        double d=t-at;if(d<0||d>.207)return 0;
        if(d<.063)return Smooth(d/.063);
        if(d<.095)return 1;
        return 1-Smooth((d-.095)/.112);
    }
    static double NaturalBlink(double t,int eye){
        if(t<0)return 0;
        double group=Math.Floor(t/4.7);
        double first=group*4.7+1.44+.61*Math.Sin(group*2.399+.72)+eye*.026;
        double closure=BlinkPulse(t,first);
        if(((int)group)%4==2)closure=Math.Max(closure,BlinkPulse(t,first+.37));
        return closure;
    }
    double SetPose(int target,double t){
        bool reset=activePose<0||t<lastPoseTime-.005||t-lastPoseTime>1;
        if(reset){priorPose=activePose=target;poseBegan=t-.20;}
        else if(target!=activePose){priorPose=activePose;activePose=target;poseBegan=t;}
        lastPoseTime=t;
        PoseBlend=Smooth((t-poseBegan)/.14);
        return PoseBlend;
    }
    void EyePatch(BitmapSource source,Rect box,int side,double dx,double dy,double alpha=1){
        if(alpha<=0)return;
        int x=side<0?LeftX:RightX;
        double sx=box.Width/506.0,sy=box.Height/506.0;
        g.PushOpacity(alpha);
        g.DrawImage(source,new Rect(box.X+x*sx+dx,box.Y+EyeTop*sy+dy,EyeW*sx,EyeH*sy));
        pop();
    }
    void RigLayer(int pose,double t,Rect box,bool active,double opacity,double transitionBlink){
        if(opacity<=0)return;
        g.PushOpacity(opacity);
        var f=rig[pose];g.DrawImage(f.head,box);
        bool open=pose==0||pose==2||pose==4||pose==SkepticalPose||pose==SneakPose||pose==SparklePose||pose==CuriousPose;
        if(open&&active){
            double dx=eyeFollowX*.64,dy=eyeFollowY*.75;
            // Only the eyes lead the gaze; the brow/face/body catch up later.
            for(int side=-1;side<=1;side+=2){
                if(pose==SneakPose&&side<0)continue;
                if(Math.Abs(dx)+Math.Abs(dy)>.06)EyePatch(side<0?f.leftEye:f.rightEye,box,side,dx,dy);
                double close=Math.Max(NaturalBlink(t,side>0?1:0),transitionBlink);
                if(close>0)EyePatch(side<0?rig[1].leftEye:rig[1].rightEye,box,side,dx*.28,dy*.2,close);
                if(pose==SparklePose){
                    double x=box.X+box.Width*(side<0?141:371)/506.0+dx;
                    double y=box.Y+box.Height*236.0/506.0+dy;
                    g.PushOpacity(1-close);
                    move(x,y);Scale(.88+.055*Math.Sin(t*4+side));
                    E(0,0,5.0,5.0,"#91F7CE88");
                    D("M0 -5 Q1.3 -1.3 5 0 Q1.3 1.3 0 5 Q-1.3 1.3 -5 0 Q-1.3 -1.3 0 -5Z","#FFF5D6",0);
                    pop();pop();pop();
                }
            }
        }else if(pose==SparklePose){
            // Instant stills and special costume states retain the same gold reflection.
            for(int side=-1;side<=1;side+=2){move(box.X+box.Width*(side<0?141:371)/506.0,box.Y+box.Height*236.0/506.0);D("M0 -5 Q1.3 -1.3 5 0 Q1.3 1.3 0 5 Q-1.3 1.3 -5 0 Q-1.3 -1.3 0 -5Z","#FFF5D6",0);pop();}
        }
        pop();
    }
    void DrawLivingFace(int pose,double t,Rect box,bool active){
        EnsureRig();
        double blend=SetPose(pose,t);
        BlinkAmount=active?Math.Max(NaturalBlink(t,0),NaturalBlink(t,1)):0;
        // Change the eyes during a short asymmetric blink, rather than letting
        // two sets of eyes ghost over one another. Only the small mouth patch
        // blends into the stable felt texture.
        bool change=blend<1&&priorPose!=activePose;
        int shown=change&&blend<.5?priorPose:activePose;
        double lid=change?Math.Pow(Math.Sin(Math.PI*blend),1.3):0;
        RigLayer(shown,t,box,active,1,lid);
        if(change){
            int other=shown==priorPose?activePose:priorPose;
            double alpha=shown==priorPose?blend:1-blend;
            g.PushOpacity(alpha);
            g.DrawImage(rig[other].mouth,new Rect(box.X+210*box.Width/506,box.Y+330*box.Height/506,100*box.Width/506,86*box.Height/506));
            pop();
        }
    }
}