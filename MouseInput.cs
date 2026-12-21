using System;
using System.Runtime.InteropServices;

partial class Brain {
    // Current animation state only. No event queue, input text or path.
    public bool mouseEnabled=true,mouseActive,mouseLeft,mouseRight,mouseMiddle;
    public double mouseX,mouseY,wheelPhase,wheelAt=-100;
    public int wheelDirection;
    readonly bool[] down=new bool[256];
    int heldKeys;
    public bool IsDown(int k){return k>0&&k<down.Length&&down[k];}
    public bool AnyDown { get{return heldKeys!=0;} }
    public void SetKey(int k,bool value){
        if(k<=0||k>=down.Length||value==down[k])return;
        down[k]=value;heldKeys+=value?1:-1;
    }
    public void ReleaseKeys(){
        Array.Clear(down,0,down.Length);key=heldKeys=0;
    }
}

partial class Pet {
    [StructLayout(LayoutKind.Sequential)]
    struct MousePacket {
        public uint type,size;
        public IntPtr device,param;
        public ushort flags,padding,buttons;
        public short wheel;
        public uint rawButtons;
        public int dx,dy;
        public uint extra;
    }
    bool mouseRegistered,absoluteValid;
    int absoluteX,absoluteY;
    double mouseDX,mouseDY,mouseAt=-100,mouseTick=-100;
    struct Switch {
        public bool held;
        double until,blink;
        public void Edge(int flags,int mask,double t){
            if((flags&mask)!=0){blink=t<until?t+.032:t;held=true;until=t+.084;}
            if((flags&(mask<<1))!=0)held=false;
        }
        public bool Visible(double t){return t>=blink&&(held||t<until);}
    }
    Switch leftSwitch,rightSwitch,middleSwitch;
    void ClearMouse(){
        mouseAt=mouseTick=b.wheelAt=-100;
        b.wheelPhase=b.mouseX=b.mouseY=mouseDX=mouseDY=0;
        absoluteValid=false;absoluteX=absoluteY=0;
        leftSwitch=rightSwitch=middleSwitch=new Switch();
        b.mouseActive=b.mouseLeft=b.mouseRight=b.mouseMiddle=false;
    }
    void ConfigureMouse(){
        ClearMouse();
        bool enable=listening&&!prefs.mouseOff&&!shelved&&!shut;
        if(enable!=mouseRegistered){
            if(testing||RegisterInput(2,enable?source.Handle:IntPtr.Zero))
                mouseRegistered=enable;
        }
        b.mouseEnabled=enable&&mouseRegistered;
    }
    void ToggleMouse(){
        if(!listening)return;
        prefs.mouseOff=b.mouseEnabled;
        ConfigureMouse();
        Remember();RefreshPage();
    }
    string MouseStatus {
        get {
            return !listening?"已暂停":prefs.mouseOff?"关":b.mouseEnabled?"开":"重试";
        }
    }
    // Accumulate deltas until the next render tick. A fast mouse must not
    // queue one WPF redraw per packet. Short clicks retain a visible pulse.
    void MouseFrame(MousePacket p,double t){
        if(!listening||!b.mouseEnabled||shut||shelved)return;
        if(held||b.dragging||demo>=0||(!testing&&(IsMouseOver||(desk!=null&&desk.IsMouseOver)||(quick!=null&&quick.Visible)))){
            ClearMouse();return;
        }
        double dx=p.dx,dy=p.dy;
        if((p.flags&1)!=0){ // Absolute tablets and some remote desktops
            dx=absoluteValid?(p.dx-absoluteX)*.04:0;
            dy=absoluteValid?(p.dy-absoluteY)*.04:0;
            absoluteX=p.dx;absoluteY=p.dy;absoluteValid=true;
        }else absoluteValid=false;
        int flags=p.buttons;
        if((flags&0xc3f)==0&&Math.Abs(dx)+Math.Abs(dy)<1.01&&t-mouseAt>.5)return;
        if(dx==0&&dy==0&&(flags&0xc3f)==0)return;
        if(flags!=0)MouseSounds(flags,t);
        leftSwitch.Edge(flags,1,t);rightSwitch.Edge(flags,4,t);middleSwitch.Edge(flags,16,t);
        if((flags&0xc00)!=0){
            b.wheelDirection=Math.Sign(p.wheel);b.wheelPhase+=p.wheel/120.0;b.wheelAt=t;
        }
        mouseDX+=dx;mouseDY+=dy;mouseAt=t;
        if(timer.Interval.TotalMilliseconds>42)timer.Interval=TimeSpan.FromMilliseconds(16);
    }
    static double Limited(double v,double limit){
        return Math.Max(-limit,Math.Min(limit,v));
    }
    void UpdateMouse(double t){
        if(!b.mouseEnabled||!listening||shut||shelved||mouseAt<0)return;
        double elapsed=Math.Max(0,Math.Min(.2,t-mouseTick));mouseTick=t;
        bool pressed=leftSwitch.held||rightSwitch.held||middleSwitch.held;
        b.mouseLeft=leftSwitch.Visible(t);b.mouseRight=rightSwitch.Visible(t);b.mouseMiddle=middleSwitch.Visible(t);
        double age=t-mouseAt;
        double decay=pressed?1:Math.Exp(-elapsed*(age>.2?9:2));
        b.mouseX=Limited(b.mouseX*decay+mouseDX*.055,6);
        b.mouseY=Limited(b.mouseY*decay+mouseDY*.055,5);
        mouseDX=mouseDY=0;
        if(!pressed&&age>.8){ClearMouse();return;}
        // Wake from automatic phone/nap without interrupting a requested
        // animation or treating mouse movement as a typed character.
        bool work=demo<0&&!held&&!b.dragging&&focus.phase!=2&&b.Effect(t)==""&&b.stack==0;
        if(work)b.start=pressed?t:Math.Max(b.start,mouseAt);
        b.mouseActive=work&&t-b.fruit>=3&&(pressed||age<.46&&(mouseAt>b.last||age<.15));
    }
}
