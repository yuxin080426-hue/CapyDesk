using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

// All samples are generated locally from short mechanical impulses.
// No microphone, network, external sound packs or temporary files.
enum HitSound { Tap, Alternate, Space, Enter, Back, Left, Right, Middle, Wheel, Up }
static class Foley {
    internal const int Rate=48000;
    static readonly float[][] clips=MakeBank();
    static float[][] MakeBank(){
        var all=new float[20][];
        for(int i=0;i<all.Length;i++)all[i]=Make(i%10,i>=10);
        return all;
    }
    static float[] Make(int kind,bool soft){
        var random=new Random(127+kind);
        bool mouse=kind>=5;
        double body=new double[]{415,450,212,290,358,1240,1480,960,670,1740}[kind];
        double duration=mouse?.048:kind==2?.128:.092;
        var sample=new float[(int)(Rate*duration)];
        // Switch snap, bottom-out thock, and the much quieter case reflection.
        for(int contact=0;contact<3;contact++){
            double f=body*(soft?.83:1)*(contact==0?1.7:contact==1?1:.86);
            double intensity=contact==0?(mouse?.89:.47):contact==1?1:.17;
            int start=(int)(Rate*(contact==0?0:contact==1?(mouse?.0024:kind==2?.009:.0055):(mouse?.01:.021)));
            double decay=(mouse?.0037:kind==2?.016:.010)*(contact==0?.47:1);
            double low=0,mid=0,wood=0;
            for(int i=0;i+start<sample.Length;i++){
                double t=i/(double)Rate,w=2*Math.PI*f*t;
                double noise=random.NextDouble()*2-1;
                low+=(noise-low)*.12;mid+=(noise-mid)*(soft?.28:.64);
                wood+=(low-wood)*.052;
                double tick=(mid-low)*(mouse?1.75:1.24)*Math.Exp(-t/(decay*.57));
                double ring=(.45*Math.Sin(w)+.23*Math.Sin(w*1.78)+.12*Math.Sin(w*3.11))*Math.Exp(-t/decay);
                double bass=(wood*2.4+.24*Math.Sin(w*.61))*Math.Exp(-t/(1.35*decay));
                sample[start+i]+=(float)(intensity*(tick+ring*(mouse?.56:.78)+bass)*Math.Min(1,t*9600));
            }
        }
        double peak=.001;
        foreach(float x in sample)peak=Math.Max(peak,Math.Abs(x));
        double gain=(kind==8?.24:kind==9?.37:kind==2?.86:.72)*(soft?.8:1)/peak;
        for(int i=0;i<sample.Length;i++)sample[i]*=(float)(gain*Math.Min(1,(sample.Length-1-i)/96.0));
        return sample;
    }
    internal static float[] Clip(HitSound sound,bool soft){return clips[(int)sound+(soft?10:0)];}
    internal static short Pcm(float x){return (short)(32766*Math.Max(-1,Math.Min(1,x)));}
    internal static readonly double[] times={0,.35,.70,1.05,1.4,1.75,2.1,2.45,3.12,3.56,3.85,4.31,4.48,4.60,4.72,4.84,4.96,5.18,5.76};
    internal static readonly HitSound[] cues={HitSound.Tap,HitSound.Alternate,HitSound.Tap,HitSound.Alternate,HitSound.Tap,HitSound.Space,HitSound.Enter,HitSound.Tap,HitSound.Left,HitSound.Up,HitSound.Right,HitSound.Up,HitSound.Wheel,HitSound.Wheel,HitSound.Wheel,HitSound.Wheel,HitSound.Wheel,HitSound.Left,HitSound.Up};
    public static void Example(string file,bool soft){
        var mix=new float[8*Rate];
        for(int k=0;k<times.Length;k++){
            var clip=Clip(cues[k],soft);
            for(int i=0;i<clip.Length;i++)mix[(int)(times[k]*Rate)+i]+=clip[i]*.66f;
        }
        using(var w=new BinaryWriter(File.Create(file))){
            w.Write(0x46464952);w.Write(mix.Length*2+36);w.Write(0x45564157);w.Write(0x20746d66);w.Write(16);
            w.Write((short)1);w.Write((short)1);w.Write(Rate);w.Write(Rate*2);w.Write((short)2);w.Write((short)16);
            w.Write(0x61746164);w.Write(mix.Length*2);foreach(float v in mix)w.Write(Pcm(v));
        }
    }
}

// Event-driven waveOut playback. Three 8 ms blocks can overlap short clicks.
// Only a PCM mix survives between callbacks, never a history of input events.
sealed class TapPlayer : IDisposable {
    [StructLayout(LayoutKind.Sequential,Pack=2)]
    struct Format {public ushort type,channels;public uint rate,bytes;public ushort align,bits,extra;}
    [StructLayout(LayoutKind.Sequential)]
    struct Header {public IntPtr data;public uint length,recorded;public IntPtr user;public uint flags,loops;public IntPtr next,reserved;}
    [DllImport("winmm.dll")]static extern uint waveOutOpen(out IntPtr h,uint device,ref Format f,IntPtr callback,IntPtr instance,uint flags);
    [DllImport("winmm.dll")]static extern uint waveOutPrepareHeader(IntPtr h,IntPtr p,int n);
    [DllImport("winmm.dll")]static extern uint waveOutUnprepareHeader(IntPtr h,IntPtr p,int n);
    [DllImport("winmm.dll")]static extern uint waveOutWrite(IntPtr h,IntPtr p,int n);
    [DllImport("winmm.dll")]static extern uint waveOutReset(IntPtr h);
    [DllImport("winmm.dll")]static extern uint waveOutClose(IntPtr h);
    const int Block=384;
    readonly AutoResetEvent wake=new AutoResetEvent(false);
    readonly float[] mix=new float[Foley.Rate/6];
    int used;
    Thread thread;
    volatile bool quit;
    public volatile bool unavailable;
    public void Play(HitSound sound,bool soft,int volume){
        if(quit||volume<=0)return;
        var clip=Foley.Clip(sound,soft);
        lock(mix){
            for(int i=0;i<clip.Length;i++)mix[i]+=clip[i]*(volume*.01f);
            used=Math.Max(used,clip.Length);
        }
        if(thread==null){
            thread=new Thread(Run){IsBackground=true,Name="CapyDesk sounds"};
            thread.Start();
        }
        wake.Set();
    }
    public void Clear(){lock(mix){Array.Clear(mix,0,used);used=0;}}
    bool Fill(short[] pcm){
        lock(mix){
            if(used==0)return false;
            for(int i=0;i<Block;i++)pcm[i]=Foley.Pcm(mix[i]);
            int left=Math.Max(0,used-Block);
            Array.Copy(mix,Block,mix,0,left);Array.Clear(mix,left,used-left);used=left;
            return true;
        }
    }
    void Run(){
        while(!quit){
            wake.WaitOne();
            if(quit)break;
            lock(mix){if(used==0)continue;}
            if(!Stream()){
                unavailable=true;Clear();Thread.Sleep(350);Clear();
            }
        }
    }
    bool Stream(){
        var f=new Format{type=1,channels=1,rate=Foley.Rate,bytes=Foley.Rate*2,align=2,bits=16};
        IntPtr device;
        if(waveOutOpen(out device,uint.MaxValue,ref f,wake.SafeWaitHandle.DangerousGetHandle(),IntPtr.Zero,0x50000)!=0)return false;
        int size=Marshal.SizeOf(typeof(Header)),flag=Marshal.OffsetOf(typeof(Header),"flags").ToInt32();
        var pcm=new short[Block];
        IntPtr[] hdr=new IntPtr[3];
        int prepared=0;
        try{
            for(int i=0;i<3;i++){
                var p=hdr[i]=Marshal.AllocHGlobal(size+Block*2);
                Marshal.StructureToPtr(new Header{data=IntPtr.Add(p,size),length=Block*2},p,false);
                if(waveOutPrepareHeader(device,p,size)!=0)return false;
                prepared++;
            }
            unavailable=false;
            int next=0;
            while(!quit){
                while((Marshal.ReadInt32(hdr[next],flag)&16)==0&&Fill(pcm)){
                    Marshal.Copy(pcm,0,IntPtr.Add(hdr[next],size),Block);
                    if(waveOutWrite(device,hdr[next],size)!=0)return false;
                    next=(next+1)%3;
                }
                if(!wake.WaitOne(5000))break;
            }
            return true;
        }finally{
            waveOutReset(device);
            for(int i=0;i<hdr.Length;i++){
                if(i<prepared&&waveOutUnprepareHeader(device,hdr[i],size)!=0)continue;
                if(hdr[i]!=IntPtr.Zero)Marshal.FreeHGlobal(hdr[i]);
            }
            waveOutClose(device);
        }
    }
    public void Dispose(){
        quit=true;wake.Set();
        if(thread==null||thread.Join(500))wake.Dispose();
    }
}
