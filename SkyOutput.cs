using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

// One worker owns the mapper, the WAVEHDRs and the samples submitted to WinMM.
// The caller owns synthesis. A buffer holds 10 ms of 44.1 kHz interleaved L/R.
sealed class SkyOutput : IDisposable {
    const int Frames=441, Bytes=Frames*4, QueueSize=3;
    const uint Mapper=uint.MaxValue, PreferredGet=0x2000+21, CallbackEvent=0x50000;
    const int InQueue=0x10;
    [StructLayout(LayoutKind.Sequential,Pack=2)]
    struct Format { public ushort type,channels; public uint rate,bytes; public ushort align,bits,extra; }
    [StructLayout(LayoutKind.Sequential)]
    struct Header { public IntPtr data; public uint length,recorded; public IntPtr user; public uint flags,loops; public IntPtr next,reserved; }
    [DllImport("winmm.dll")] static extern uint waveOutMessage(UIntPtr dev,uint msg,out uint id,out uint flags);
    [DllImport("winmm.dll")] static extern uint waveOutOpen(out IntPtr device,uint id,ref Format format,IntPtr callback,IntPtr user,uint flags);
    [DllImport("winmm.dll")] static extern uint waveOutPrepareHeader(IntPtr device,IntPtr header,int size);
    [DllImport("winmm.dll")] static extern uint waveOutWrite(IntPtr device,IntPtr header,int size);
    [DllImport("winmm.dll")] static extern uint waveOutReset(IntPtr device);
    [DllImport("winmm.dll")] static extern uint waveOutUnprepareHeader(IntPtr device,IntPtr header,int size);
    [DllImport("winmm.dll")] static extern uint waveOutClose(IntPtr device);

    readonly Func<short[],bool> fill;
    readonly AutoResetEvent signal=new AutoResetEvent(false);
    readonly object gate=new object();
    volatile bool stopped,pending,active,flush;
    volatile string status="";
    bool reconnect;
    Thread worker;
    public string Status {get{return status;}}
    // Diagnostics count driver returns on this stream only. No recording.
    int blocks,done;
    public int Submitted{get{return Thread.VolatileRead(ref blocks);}}
    public int Completed{get{return Thread.VolatileRead(ref done);}}
    public bool Busy {get{return !stopped&&(pending||active);}}

    public SkyOutput(Func<short[],bool> fill){
        if(fill==null)throw new ArgumentNullException("fill");
        this.fill=fill;
    }
    public void Wake(){
        lock(gate){
            if(stopped)return;
            pending=true;
            if(worker==null){
                worker=new Thread(Run){Name="CapyDesk stereo fireworks",IsBackground=true};
                worker.Start();
            }
            signal.Set();
        }
    }
    public void Clear(){
        lock(gate){
            if(stopped)return;
            pending=active=false;flush=true;
            signal.Set();
        }
    }
    public void Reconnect(){
        lock(gate){
            if(stopped)return;
            reconnect=true;signal.Set();
        }
    }
    public void Dispose(){
        lock(gate){
            if(stopped)return;
            stopped=true;
            if(worker==null){signal.Dispose();return;}
            signal.Set();
        }
        // Only the worker may free buffers or the event while a driver owns them.
        if(worker!=Thread.CurrentThread)worker.Join(150);
    }

    readonly IntPtr[] slots=new IntPtr[QueueSize];
    readonly int size=Marshal.SizeOf(typeof(Header));
    readonly int flagsOffset=Marshal.OffsetOf(typeof(Header),"flags").ToInt32();
    IntPtr handle;
    int next,prepared;
    uint route;
    static uint Preferred(){
        uint id,flags;
        return waveOutMessage(new UIntPtr(Mapper),PreferredGet,out id,out flags)==0?id:Mapper;
    }
    bool Open(){
        route=Preferred();
        var fmt=new Format{type=1,channels=2,rate=44100,bytes=176400,align=4,bits=16};
        IntPtr device;
        if(waveOutOpen(out device,Mapper,ref fmt,signal.SafeWaitHandle.DangerousGetHandle(),IntPtr.Zero,CallbackEvent)!=0)
            return false;
        handle=device;
        for(int i=0;i<slots.Length;i++){
            IntPtr p=slots[i]=Marshal.AllocHGlobal(size+Bytes);
            Marshal.StructureToPtr(new Header{data=IntPtr.Add(p,size),length=Bytes},p,false);
            if(waveOutPrepareHeader(handle,p,size)!=0)return false;
            prepared++;
        }
        next=0;
        return true;
    }
    bool Queued(int index){return (Marshal.ReadInt32(slots[index],flagsOffset)&InQueue)!=0;}
    bool Write(short[] block){
        IntPtr p=slots[next];
        if((Marshal.ReadInt32(p,flagsOffset)&1)!=0)Interlocked.Increment(ref done);
        Marshal.Copy(block,0,IntPtr.Add(p,size),block.Length);
        if(waveOutWrite(handle,p,size)!=0)return false;
        Interlocked.Increment(ref blocks);
        next=(next+1)%QueueSize;
        return true;
    }
    bool CloseDevice(){
        if(handle==IntPtr.Zero)return true;
        waveOutReset(handle);
        // Unprepare only successfully prepared slots. A driver may need a moment
        // after a disconnect to return its final buffer.
        while(prepared>0){
            if(waveOutUnprepareHeader(handle,slots[prepared-1],size)!=0)break;
            prepared--;
        }
        uint result=waveOutClose(handle);
        if(result!=0&&result!=5)return false; // MMSYSERR_INVALHANDLE is already closed
        handle=IntPtr.Zero;prepared=0;
        for(int i=0;i<slots.Length;i++){
            if(slots[i]!=IntPtr.Zero)Marshal.FreeHGlobal(slots[i]);
            slots[i]=IntPtr.Zero;
        }
        return true;
    }

    void Run(){
        var clock=Stopwatch.StartNew();
        var block=new short[2*Frames];
        bool feed=false,closing=false;
        int failures=0;
        long nextProbe=0,retry=0,lastWrite=0,drain=0,releaseAfter=0;
        try{
            while(!stopped){
                lock(gate){
                    if(flush||reconnect){
                        if(flush)feed=false;
                        closing=true;flush=reconnect=false;retry=drain=0;
                    }
                    if(pending){active=feed=true;pending=false;}
                }
                long now=clock.ElapsedMilliseconds;
                if(closing){
                    // A failed reset can itself signal the callback event. Back off
                    // by elapsed time so a stuck driver cannot cause a tight loop.
                    if(now<releaseAfter){signal.WaitOne((int)(releaseAfter-now));continue;}
                    if(!CloseDevice()){
                        status="正在重试释放音频设备";
                        releaseAfter=clock.ElapsedMilliseconds+300;continue;
                    }
                    closing=false;now=clock.ElapsedMilliseconds;
                }
                bool opened=handle!=IntPtr.Zero;
                if(opened&&now>=nextProbe){
                    nextProbe=now+850;
                    if(Preferred()!=route){closing=true;continue;}
                }
                bool queued=opened&&Queued((next+QueueSize-1)%QueueSize);
                bool stalled=queued&&now-lastWrite>=700;
                if(!stalled&&!feed){
                    active=queued;
                    if(!queued&&opened&&now-lastWrite>=950){closing=true;continue;}
                    signal.WaitOne(queued?50:opened?950:Timeout.Infinite);continue;
                }
                if(!stalled&&opened&&Queued(next)){signal.WaitOne(25);continue;}
                if(!stalled){
                    if(now<drain){signal.WaitOne((int)(drain-now));continue;}
                    if(!fill(block)){feed=false;drain=0;continue;}
                    if(stopped||flush)continue;
                    // Keep consuming at real time while no endpoint exists. Reconnecting
                    // must not replay an entire countdown or several late explosions.
                    if(now<retry){
                        // Windows waits can overshoot 10 ms. Advance on an absolute
                        // sample clock instead of accumulating a missed tick.
                        drain=drain==0?now+10:Math.Max(now-50,drain)+10;
                        continue;
                    }
                    if(opened||Open()){
                        if(!opened)nextProbe=clock.ElapsedMilliseconds+850;
                        if(stopped||flush)continue;
                        if(Write(block)){
                            lastWrite=clock.ElapsedMilliseconds;
                            failures=0;status="";continue;
                        }
                    }
                }
                closing=true;
                failures=Math.Min(4,failures+1);
                retry=clock.ElapsedMilliseconds+(200<<(failures-1));
                drain=clock.ElapsedMilliseconds+10;
                status="音频设备不可用，将自动重试";
            }
        }catch(Exception){
            status="音频异常，请重新开启烟花音效";
        }finally{
            lock(gate){stopped=true;}
            for(int i=0;i<4&&!CloseDevice();i++)Thread.Sleep(15);
            if(handle==IntPtr.Zero)signal.Dispose();
        }
    }
}
