using System;
using System.Runtime.InteropServices;
using System.Threading;

// No device is opened until the user opts into sound and a cue is sent.
// The renderer and the offline reel use identical procedural mono samples.
sealed class SkySound : IDisposable {
    const int Rate=44100, Block=441;
    static readonly double[] duration={.82,1.96,.91,2.52};
    static readonly int[] peak={5500,12300,7500,5400};
    static readonly Lazy<short[]>[] bank={
        new Lazy<short[]>(()=>Make(0)),new Lazy<short[]>(()=>Make(1)),
        new Lazy<short[]>(()=>Make(2)),new Lazy<short[]>(()=>Make(3))
    };
    public static short[] Sample(int kind){
        if(kind<0||kind>=bank.Length)throw new ArgumentOutOfRangeException("kind");
        return (short[])bank[kind].Value.Clone();
    }
    static short[] Make(int kind){
        var rng=new Random(61227+kind);
        var v=new double[(int)(duration[kind]*Rate)];
        double lo=0,mid=0,hi=0,phase=0;
        for(int i=0;i<v.Length;i++){
            double t=i/(double)Rate,u=t/duration[kind],n=rng.NextDouble()*2-1;
            lo+=(n-lo)*.013;mid+=(n-mid)*.086;hi+=(n-hi)*.47;
            if(kind==0){
                // Rising whistle against an airy rush; the note falls away before ignition.
                phase+=2*Math.PI*(395+740*u+320*u*u+14*Math.Sin(35*t)+42*mid)/Rate;
                v[i]=Math.Sin(Math.PI*u)*(.38*(hi-mid)+.65*mid+
                    (.08+.14*u)*Math.Sin(phase)+.035*Math.Sin(phase*2.02));
            }else if(kind==3){
                v[i]=(.53*(hi-mid)+.64*(mid-lo))*Math.Sin(Math.PI*u)*(.78+.19*Math.Sin(17*t));
            }else{
                // Pressure wave, brief dry crack, then a filtered low rumble.
                double z=t*(kind==1?1:2.25);
                double p=2*Math.PI*(52*z+2.4*(1-Math.Exp(-30*z)));
                v[i]=.8*Math.Sin(p)*Math.Exp(-13*z)+1.65*(hi-mid)*Math.Exp(-58*z)
                    +1.8*(mid-lo)*Math.Exp(-12*z)+5.4*lo*Math.Exp(-3.9*z);
            }
        }
        // Scattered, individually damped sparks, plus quiet reflections of the first report.
        int sparks=kind==3?380:kind==1?90:kind==2?16:0;
        for(int j=0;j<sparks;j++){
            double u=.045+.91*rng.NextDouble(),a=(.13+.69*rng.NextDouble())*
                (kind==3?Math.Sin(Math.PI*u):.49*(1-u));
            int at=(int)(u*v.Length);
            double roll=.974+.021*rng.NextDouble(),last=0;
            for(int i=at;i<v.Length&&a>.0003;i++,a*=roll){
                double n=rng.NextDouble()*2-1;
                v[i]+=a*(n-last*.45);last=n;
            }
        }
        if(kind==1||kind==2){
            int delay=(int)(Rate*(kind==1?.147:.086));
            for(int i=delay;i<v.Length;i++)v[i]+=.21*v[i-delay]+.09*v[i-delay+1];
        }
        double max=.001;
        for(int i=0;i<v.Length;i++){
            v[i]*=Math.Min(1,i/48.0)*Math.Min(1,(v.Length-1-i)/1800.0);
            max=Math.Max(max,Math.Abs(v[i]));
        }
        var pcm=new short[v.Length];
        for(int i=0;i<v.Length;i++)pcm[i]=(short)Math.Round(v[i]*peak[kind]/max);
        return pcm;
    }

    [StructLayout(LayoutKind.Sequential,Pack=2)]
    struct Format {public ushort type,channels;public uint rate,bytes;public ushort align,bits,extra;}
    [StructLayout(LayoutKind.Sequential)]
    struct Header {public IntPtr data;public uint length,recorded;public IntPtr user;public uint flags,loops;public IntPtr next,reserved;}
    [DllImport("winmm.dll")]static extern uint waveOutOpen(out IntPtr h,uint id,ref Format f,IntPtr evt,IntPtr user,uint flags);
    [DllImport("winmm.dll")]static extern uint waveOutPrepareHeader(IntPtr h,IntPtr p,int n);
    [DllImport("winmm.dll")]static extern uint waveOutUnprepareHeader(IntPtr h,IntPtr p,int n);
    [DllImport("winmm.dll")]static extern uint waveOutWrite(IntPtr h,IntPtr p,int n);
    [DllImport("winmm.dll")]static extern uint waveOutReset(IntPtr h);
    [DllImport("winmm.dll")]static extern uint waveOutClose(IntPtr h);
    readonly AutoResetEvent wake=new AutoResetEvent(false);
    readonly int[] mix=new int[Rate*3];
    int pending,head,left;
    volatile bool stopped;
    Thread worker;
    public void Cue(int kind){
        if(kind<0||kind>=bank.Length)return;
        lock(wake){
            if(stopped)return;
            pending|=1<<kind; // coalesce simultaneous reports of the same type
            if(worker==null){
                worker=new Thread(Run){IsBackground=true,Name="CapyDesk fireworks"};
                worker.Start();
            }
            wake.Set();
        }
    }
    bool Fill(short[] output){
        int bits;
        lock(wake){bits=pending;pending=0;}
        for(int k=0;k<bank.Length;k++)if((bits&(1<<k))!=0){
            var clip=bank[k].Value;
            int p=head;
            for(int i=0;i<clip.Length;i++){
                mix[p]+=clip[i];
                if(++p==mix.Length)p=0;
            }
            left=Math.Max(left,clip.Length);
        }
        if(left<=0)return false;
        for(int i=0;i<output.Length;i++){
            int x=mix[head],m=Math.Abs(x);
            // Keep transients intact until multiple loud bursts coincide.
            output[i]=(short)(m<=15000?x:Math.Sign(x)*(15000+9000.0*(m-15000)/(m-6000)));
            mix[head]=0;
            if(++head==mix.Length)head=0;
        }
        left-=output.Length;return true;
    }
    void Run(){
        try{Stream();}
        catch(Exception){/* Device unavailable. Leave the visual show running. */}
        finally{lock(wake){stopped=true;wake.Dispose();}}
    }
    void Stream(){
        var fmt=new Format{type=1,channels=1,rate=Rate,bytes=Rate*2,align=2,bits=16};
        int size=Marshal.SizeOf(typeof(Header)),flags=Marshal.OffsetOf(typeof(Header),"flags").ToInt32();
        var block=new short[Block];var slots=new IntPtr[3];
        int count=0,next=0;
        IntPtr h;
        if(waveOutOpen(out h,uint.MaxValue,ref fmt,wake.SafeWaitHandle.DangerousGetHandle(),IntPtr.Zero,0x50000)!=0)return;
        try{
            for(int i=0;i<slots.Length;i++){
                var p=slots[i]=Marshal.AllocHGlobal(size+Block*2);
                Marshal.StructureToPtr(new Header{data=IntPtr.Add(p,size),length=Block*2},p,false);
                if(waveOutPrepareHeader(h,p,size)!=0)return;
                count++;
            }
            while(!stopped){
                while(!stopped&&(Marshal.ReadInt32(slots[next],flags)&16)==0&&Fill(block)){
                    Marshal.Copy(block,0,IntPtr.Add(slots[next],size),Block);
                    if(waveOutWrite(h,slots[next],size)!=0)return;
                    next=(next+1)%slots.Length;
                }
                if(!stopped)wake.WaitOne(250);
            }
        }finally{
            waveOutReset(h);
            for(int i=0;i<slots.Length;i++){
                if(i<count&&waveOutUnprepareHeader(h,slots[i],size)!=0)continue;
                if(slots[i]!=IntPtr.Zero)Marshal.FreeHGlobal(slots[i]);
            }
            waveOutClose(h);
        }
    }
    public void Dispose(){
        lock(wake){
            if(stopped)return;
            stopped=true;
            if(worker==null){wake.Dispose();return;}
            wake.Set();
        }
        worker.Join(150);
    }
}
