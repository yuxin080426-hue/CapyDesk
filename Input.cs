using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;

partial class Pet:Window {
    Brain b=new Brain();
    Art art=new Art();
    Stopwatch clock=Stopwatch.StartNew();
    double demo=-20;
    double T { get{return clock.Elapsed.TotalSeconds;} }
    DispatcherTimer timer=new DispatcherTimer();

    // Both Raw Input classes use the pet's own HWND. Keep normal dispatch
    // intact, including mouse capture, clicks, double clicks and wheel events.
    [StructLayout(LayoutKind.Sequential)]
    struct DeviceRegistration {
        public ushort page,usage;
        public uint flags;
        public IntPtr hwnd;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct KeyPacket {
        public uint type,size;
        public IntPtr device,param;
        public ushort scan,flags,reserved,vkey;
        public uint message,extra;
    }
    [StructLayout(LayoutKind.Explicit)]
    struct RawPacket {
        [FieldOffset(0)] public KeyPacket key;
        [FieldOffset(0)] public MousePacket mouse;
    }
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool RegisterRawInputDevices(ref DeviceRegistration device,uint count,uint size);
    [DllImport("user32.dll")]
    static extern uint GetRawInputData(IntPtr input,uint command,out RawPacket packet,ref uint size,uint header);
    static bool RegisterInput(ushort usage,IntPtr hwnd){
        // REMOVE or INPUTSINK | DEVNOTIFY. Never request NOLEGACY.
        var device=new DeviceRegistration{page=1,usage=usage,flags=hwnd==IntPtr.Zero?1u:0x2100u,hwnd=hwnd};
        return RegisterRawInputDevices(ref device,1,(uint)Marshal.SizeOf(device));
    }
    static readonly uint packetSize=(uint)Marshal.SizeOf(typeof(KeyPacket));
    static readonly uint mouseSize=(uint)Marshal.SizeOf(typeof(MousePacket));
    static readonly uint rawSize=(uint)Marshal.SizeOf(typeof(RawPacket));
    HwndSource source;
    bool listening;
    IntPtr InputMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr data,ref bool handled){
        if(!listening||shelved||shut)return IntPtr.Zero;
        if(msg==0xff){
            RawPacket packet;
            uint size=rawSize;
            uint n=GetRawInputData(data,0x10000003,out packet,ref size,(uint)(8+IntPtr.Size*2));
            if(n==packetSize&&packet.key.type==1)KeyDownFrame(packet.key);
            else if(n==mouseSize&&packet.mouse.type==0&&b.mouseEnabled)MouseFrame(packet.mouse,T);
        }else if((msg==0xfe && w.ToInt64()==2)||msg==0x218){ // device removed or power transition
            ClearInputs();
            RequestFeedback();
        }
        return IntPtr.Zero;
    }
    void ClearInputs(){
        b.ReleaseKeys();ClearMouse();SoundReset();
    }
    void KeyDownFrame(KeyPacket p){
        if(flying)return;
        if(isFramed||WishFocused){b.key=0;b.ReleaseKeys();SoundReset();return;}
        if(desk!=null&&page==6&&desk.IsActive){b.ReleaseKeys();SoundReset();return;}
        if(!listening||shelved||shut||p.vkey==255||p.scan==255)return;
        int key=exact?(int)p.vkey:0;
        if(key==16)key=p.scan==54?161:160;
        if(key==17)key=(p.flags&2)!=0?163:162;
        if(key==18)key=(p.flags&2)!=0?165:164;
        if(key>=96&&key<=105)key-=48;
        if((p.flags&1)!=0){
            KeySound(p,key,true);
            if(b.IsDown(key)){b.SetKey(key,false);RequestFeedback();}
            return;
        }
        if(demo>=0)ResetShow();
        double t=T;
        string action=b.Effect(t);
        // These scenes do not contain a desk. Do not convert a keystroke
        // into a change of scene or reset the eating/soaking timeline.
        if(focus.phase==2||b.dragging||action=="bath")return;
        KeySound(p,key,false);
        pendingClick=-1;
        b.Hit(t);
        if(action!="sulk"&&action!="pat"&&action!="dizzy"&&action!="feed"&&action!="delivery"){b.fx="";b.until=t;}
        if(b.stack>0){b.stack=0;b.icons.Clear();}
        b.key=Art.Known(key)?key:0;
        if(b.key!=0)b.SetKey(b.key,true);
        RequestFeedback();
    }
    bool pendingPaint;
    void RequestFeedback(){
        if(timer.Interval.TotalMilliseconds>22)timer.Interval=TimeSpan.FromMilliseconds(16);
        if(pendingPaint)return;
        pendingPaint=true;
        Dispatcher.BeginInvoke(DispatcherPriority.Render,new Action(delegate{
            pendingPaint=false;
            if(listening&&!shut&&!shelved)PaintFrame(T);
        }));
    }
    void Toggle(){
        if(listening){
            listening=false;
            ConfigureMouse();
            if(!testing){
                RegisterInput(6,IntPtr.Zero);
                if(source!=null&&!source.IsDisposed)source.RemoveHook(InputMessage);
            }
            b.ReleaseKeys();SoundReset();
            return;
        }
        if(!testing){
            source=(HwndSource)PresentationSource.FromVisual(this);
            if(source==null||!RegisterInput(6,source.Handle)){
                b.mouseEnabled=false;
                MessageBox.Show("键鼠联动未能启动，请在设置中重试。");
                return;
            }
            source.AddHook(InputMessage);
        }
        listening=true;ConfigureMouse();
    }
}
