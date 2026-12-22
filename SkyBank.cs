using System;
using System.IO;
using System.Reflection;

// Mono, dry, nominal full scale. Panning, perspective, room reflections
// and the safety limiter live in SkyMix and are shared by export and playback.
enum Report { Lift, Boom, Petal, Rain, Heart, Jelly, Fan, Willow, Ring, Fuse, Three, Two, One, Smile }

static class SkyBank {
    public const int Rate=44100;
    const double Tau=2*Math.PI;
    static readonly double[] lengths={.80,2.25,.91,1.50,2.15,1.64,.76,2.54,1.02,.185,.32,.32,.35,.72};
    static readonly double[] levels={.56,.97,.72,.38,.73,.60,.51,.94,.48,.23,.39,.41,.44,.24};
    static readonly Lazy<float[]>[,] bank=new Lazy<float[]>[3,lengths.Length];
    static SkyBank(){
        for(int j=0;j<3;j++)for(int i=0;i<lengths.Length;i++){
            int a=j,b=i;
            bank[j,i]=new Lazy<float[]>(()=>Create((Report)b,a));
        }
    }
    public static float[] Get(Report type,int style){return bank[style,(int)type].Value;}
    public static void Warm(int style){
        System.Threading.ThreadPool.QueueUserWorkItem(delegate{
            for(int k=0;k<lengths.Length;k++)Get((Report)k,style);
        });
    }
    static double Sin(double cycles){return Math.Sin(Tau*cycles);}
    // Swept resonator with a short attack and an independently decaying overtone.
    static void Note(float[] a,double at,double hz,double bend,double amp,double decay){
        int start=(int)(Rate*at);
        double p=0,d=1,step=Math.Exp(-1.0/(decay*Rate)),glide=1,fall=Math.Exp(-1.0/(.047*Rate));
        for(int i=start;i<a.Length&&d>.00024;i++){
            p+=(hz+bend*glide)/Rate;
            a[i]+=(float)(amp*d*Math.Min(1,(i-start)/121.0)*(Sin(p)+.21*d*Sin(p*2.013)));
            d*=step;glide*=fall;
        }
    }
    static void Sparks(float[] a,Random rng,int n,double amp,double offset,bool rain){
        for(int k=0;k<n;k++){
            double u=rng.NextDouble(),strength=rng.NextDouble(),time=offset+(a.Length/(double)Rate-offset)*u;
            int start=(int)(Rate*time);
            double shape=rain?Math.Sin(Math.PI*u):1-u;
            double vol=amp*shape*(.12+.88*strength*strength),tail=.974+.023*rng.NextDouble(),last=0;
            for(int j=start;j<a.Length&&vol>.0001;j++){
                double v=rng.NextDouble()*2-1;
                a[j]+=(float)(vol*(v-last*.48));last=v;vol*=tail;
            }
        }
    }
    static void Charge(float[] a,Random rng,double strength,double speed){
        double low=0,mid=0,rumble=0;
        for(int i=0;i<a.Length;i++){
            double t=i*speed/Rate,n=rng.NextDouble()*2-1;
            low+=.019*(n-low);mid+=.17*(n-mid);rumble+=.005*(low-rumble);
            // Impact, noisy air pressure and rolling tail, including an upper
            // register that stays present on small speakers.
            double pulse=Sin(47*t+2.9*(1-Math.Exp(-46*t)))+.35*Sin(142*t);
            a[i]+=(float)(strength*(.72*pulse*Math.Exp(-12*t)+1.28*(n-mid)*Math.Exp(-83*t)
                +2.0*(mid-low)*Math.Exp(-14*t)+5.8*(low-.58*rumble)*Math.Exp(-2.95*t)));
        }
    }
    static void Hiss(float[] a,Random rng,bool rising,bool fuse,double amp){
        double low=0,mid=0,p=0;
        for(int i=0;i<a.Length;i++){
            double u=i/(double)a.Length,n=rng.NextDouble()*2-1;
            low+=.07*(n-low);mid+=.38*(n-mid);
            double f=340+1080*u*u+65*low+10*Sin(6.4*u);
            p+=f/Rate;
            double air=.57*(mid-low)+.32*low;
            if(rising)air+=.18*Sin(p)+.034*Sin(p*2.01);
            a[i]+=(float)(amp*air*(fuse?.72+.23*Sin(u*8):Math.Sin(Math.PI*u)));
        }
    }
    static void Bells(float[] a,Random rng,int count,double amp,double time){
        double[] notes={523.251,659.255,783.991,987.767,1174.659,1567.982,1975.53,2349.32};
        for(int i=0;i<count;i++){
            double at=i==0?0:(.05+Math.Pow(i/(double)count,1.35)*time);
            Note(a,at,notes[i<4?i:rng.Next(2,8)],-5,amp/(1+.37*i),i==0?.45:.23);
        }
    }
    static void Bubble(float[] a,double t,double hz,double level){
        Note(a,t,hz,hz*1.94,level,.040);Note(a,t+.002,hz*1.57,hz*2.2,.32*level,.027);
    }
    static float[] Create(Report kind,int style){
        int k=(int)kind;
        var a=new float[(int)(Rate*lengths[k])];
        var rng=new Random(49361+17*k+style*719);
        bool warm=style==1,cute=style==2;
        double level=levels[k];
        if(k>=(int)Report.Three&&k<=(int)Report.One){
            double hz=new[]{523.251,659.255,783.991}[k-(int)Report.Three];
            Note(a,0,hz,cute?210:0,.77,.077);
            Note(a,.01,hz*2.001,0,.17,.058);
        }else if(kind==Report.Smile){
            Note(a,0,659,-165,.41,.093);Note(a,.13,988,-179,.36,.122);
        }else if(kind==Report.Lift){
            Hiss(a,rng,true,false,warm?.40:cute?.23:.91);
            if(warm)Bells(a,rng,5,.12,.61);
            if(cute)for(int j=0;j<5;j++)Bubble(a,.14*j,220+j*90,.19);
        }else if(kind==Report.Rain||kind==Report.Fuse||kind==Report.Fan){
            bool fuse=kind==Report.Fuse;
            Hiss(a,rng,false,fuse,kind==Report.Fan?.82:.29);
            Sparks(a,rng,fuse?19:kind==Report.Fan?75:270,.36,0,true);
            if(!fuse&&warm)Bells(a,rng,5,.097,.57);
            if(!fuse&&cute)for(int j=0;j<5;j++)Bubble(a,.032+j*.1,360+47*j,.18);
        }else{
            bool main=kind==Report.Boom||kind==Report.Willow;
            bool melodic=kind==Report.Heart||kind==Report.Jelly||kind==Report.Ring;
            if(cute){
                Bubble(a,0,main?129:253,.84);
                Bubble(a,.067,main?238:385,.43);
                if(main||melodic)for(int j=0;j<6;j++)Bubble(a,.18+j*.071,250+rng.Next(390),.23-j*.018);
                Sparks(a,rng,43,.16,.055,false);
            }else{
                Charge(a,rng,(warm?.34:1)*(melodic?.42:1),main?1:kind==Report.Petal?2.3:1.45);
                Sparks(a,rng,kind==Report.Willow?330:main?127:38,main?.64:.34,.12,false);
                if(kind==Report.Willow)Hiss(a,rng,false,false,.19);
            }
            if(warm||kind==Report.Heart||cute&&kind==Report.Jelly)
                Bells(a,rng,kind==Report.Heart?10:kind==Report.Jelly?6:main?5:2,
                    cute?.16:warm?(main?.49:.33):.21,kind==Report.Heart?1.44:.74);
            if(kind==Report.Jelly)Note(a,.19,371,433,warm?.19:.058,.25);
        }
        if(style==0)Field(a,kind);
        double max=.00001;
        for(int i=0;i<a.Length;i++){
            a[i]*=(float)(Math.Min(1,i/65.0)*Math.Min(1,(a.Length-1-i)/1260.0));
            max=Math.Max(max,Math.Abs(a[i]));
        }
        for(int i=0;i<a.Length;i++)a[i]*=(float)(level/max);
        return a;
    }
    static void Field(float[] a,Report kind){
        // Only the realistic voice uses embedded mono field recordings.
        Report part=kind;
        if(kind==Report.Willow||kind==Report.Heart)part=Report.Boom;
        if(kind==Report.Ring||kind==Report.Jelly)part=Report.Petal;
        if(kind==Report.Fan)part=Report.Rain;
        using(Stream input=Assembly.GetExecutingAssembly().GetManifestResourceStream(part+".pcm")){
            if(input==null)return;
            using(var r=new BinaryReader(input)){
                int count=Math.Min(a.Length,(int)(input.Length/2));
                double dry=kind==Report.Lift?.17:kind==Report.Petal?.27:kind==Report.Boom?.34:
                    kind==Report.Willow?.44:kind==Report.Rain?.68:.75;
                double field=kind==Report.Heart?.19:kind==Report.Fan?.39:kind==Report.Rain?.69:.94;
                for(int i=0;i<a.Length;i++){
                    double mic=i<count?r.ReadInt16()/32768.0:0;
                    a[i]=(float)(a[i]*dry+field*mic);
                }
            }
        }
    }
}
