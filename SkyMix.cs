using System;
using System.Collections.Generic;

// Fixed number of concurrent dry and reflected voices. A tick can carry
// multiple flowers, even when two adjacent shells have the same timbre.
sealed class SkyMix {
    public const int Rate=SkyBank.Rate;
    struct Voice {
        public Report kind;
        public int style;
        public float[] clip;
        public double position,step;
        public float l,r;
        public int delay;
        public bool echo;
    }
    readonly Voice[] voices=new Voice[80];
    int count,style;
    bool stereo,space;
    float volume;
    readonly Random random;
    public int Fired {get;private set;}
    public int Active{get{lock(voices)return count;}}
    public SkyMix(int seed=1581){random=new Random(seed);Configure(0,60,true,true);}
    public void Configure(int mode,int level,bool pan,bool reflections){
        lock(voices){
            style=Math.Min(2,Math.Max(0,mode));volume=Math.Max(0,Math.Min(100,level))*.01f;
            stereo=pan;space=reflections;
            if(volume==0)count=0;
        }
    }
    public void Clear(){lock(voices){count=0;}}
    void Add(Report kind,double pan,double gain,double rate,double delay,bool echo){
        if(count==voices.Length){
            if(echo)return;
            int oldest=0;
            for(int i=0;i<count;i++)if(voices[i].echo){oldest=i;break;}
            Remove(oldest);
        }
        double angle=Math.PI*(.25+pan*.205);
        voices[count++]=new Voice{kind=kind,style=style,step=rate,
            l=(float)(gain*Math.Cos(angle)),r=(float)(gain*Math.Sin(angle)),
            delay=(int)(delay*Rate+.5),echo=echo};
    }
    public void Cue(Report kind,double x=.5,double gain=1,double distance=0,double after=0){
        lock(voices){
            if(volume==0||gain<=0)return;
            Fired++;
            bool beat=kind>=Report.Three;
            double pan=stereo?Math.Min(1,Math.Max(-1,2*x-1)):0;
            double speed=beat?1:.937+.125*random.NextDouble();
            double delay=Math.Max(0,after)+distance*.047;
            double amount=gain*(beat?1:.94+.085*random.NextDouble())*(1-.24*distance);
            Add(kind,pan,amount,speed,delay,false);
            if(space&&!beat&&kind!=Report.Fuse&&kind!=Report.Lift){
                Add(kind,-.67*pan,amount*.225,speed*.977,delay+.109+.067*distance,true);
                if(kind==Report.Boom||kind==Report.Willow||kind==Report.Heart)
                    Add(kind,.65*pan,amount*.108,speed*.929,delay+.274+.1*distance,true);
            }
        }
    }
    void Remove(int j){
        count--;voices[j]=voices[count];voices[count]=default(Voice);
    }
    float[] sum=new float[882];
    public bool Fill(short[] output){
        lock(voices){
            Array.Clear(output,0,output.Length);
            if(count==0)return false;
            if(sum.Length<output.Length)sum=new float[output.Length];
            Array.Clear(sum,0,output.Length);
            int frames=output.Length/2;
            for(int j=count-1;j>=0;j--){
                Voice v=voices[j];
                if(v.echo&&!space){Remove(j);continue;}
                int begin=Math.Min(frames,v.delay);
                v.delay-=begin;
                if(begin<frames){
                    var data=v.clip??(v.clip=SkyBank.Get(v.kind,v.style));
                    float l=v.l,r=v.r;
                    if(!stereo)l=r=(l+r)*.5f;
                    for(int i=begin*2;i<output.Length;i+=2){
                        int pos=(int)v.position;
                        if(pos+1>=data.Length)break;
                        float x=data[pos]+(data[pos+1]-data[pos])*(float)(v.position-pos);
                        sum[i]+=l*x;sum[i+1]+=r*x;
                        v.position+=v.step;
                    }
                    if((int)v.position+1>=data.Length){Remove(j);continue;}
                }
                voices[j]=v;
            }
            // Stereo-linked soft knee; an overload on one side must not
            // pull a central shell towards the quieter side.
            float trim=volume*1.64f;
            for(int i=0;i<output.Length;i+=2){
                float l=sum[i]*trim,r=sum[i+1]*trim;
                float m=Math.Max(Math.Abs(l),Math.Abs(r));
                float k=32760;
                if(m>.61f)k*=(.61f+.265f*(m-.61f)/(m-.345f))/m;
                output[i]=(short)(k*l);output[i+1]=(short)(k*r);
            }
            return true;
        }
    }
    // The same short gesture is used for the button and comparison tracks.
    public void Audition(){
        Cue(Report.Lift,.34,.8);Cue(Report.Boom,.46,.95,0,.79);
        Cue(Report.Petal,.12,.8,.42,1.12);Cue(Report.Ring,.89,.89,.31,1.42);
    }
}
