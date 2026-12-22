using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

partial class Pet {
    readonly TapPlayer audio=new TapPlayer();
    readonly bool[] pressedSound=new bool[768];
    int variant,played,cueIndex;
    double lastWheel=-10;
    TextBlock soundStatus;
    void Sound(HitSound type,bool preview=false){
        bool mouse=type>=HitSound.Left;
        if(!preview&&(!listening||shelved||flying||b.dragging||focus.phase==2||b.Effect(T)=="bath"||mouse&&!b.mouseEnabled))return;
        int gain=mouse?prefs.clickLevel:prefs.tapLevel;
        if(gain==0||(mouse?prefs.muteClicks:prefs.muteTyping))return;
        if(testing){played++;return;}
        audio.Play(type,prefs.softSound,gain);
    }
    void SoundReset(){
        Array.Clear(pressedSound,0,pressedSound.Length);lastWheel=-10;audio.Clear();
    }
    void KeySound(KeyPacket p,int key,bool up){
        int id=p.scan>0&&p.scan<256?p.scan+((p.flags&2)!=0?256:0):512+(p.vkey&255);
        bool was=pressedSound[id];pressedSound[id]=!up;
        if(up||was)return;
        Sound(key==32?HitSound.Space:key==13?HitSound.Enter:key==8?HitSound.Back:
            (++variant&1)==0?HitSound.Tap:HitSound.Alternate);
    }
    void ButtonSound(int flags,int bit,bool heldBefore,HitSound sound){
        bool down=(flags&bit)!=0;
        if(down&&!heldBefore)Sound(sound);
        if((flags&(bit<<1))!=0&&(down||heldBefore))Sound(HitSound.Up);
    }
    void MouseSounds(int flags,double t){
        ButtonSound(flags,1,leftSwitch.held,HitSound.Left);
        ButtonSound(flags,4,rightSwitch.held,HitSound.Right);
        ButtonSound(flags,16,middleSwitch.held,HitSound.Middle);
        if((flags&0xc00)!=0&&t-lastWheel>=.078){lastWheel=t;Sound(HitSound.Wheel);}
    }
    void FeatureSounds(double t){
        while(cueIndex<Foley.times.Length&&Foley.times[cueIndex]<=t){
            if(t-Foley.times[cueIndex]<.15)Sound(Foley.cues[cueIndex]);
            cueIndex++;
        }
    }
    void AudioRow(bool mouse){
        bool muted=mouse?prefs.muteClicks:prefs.muteTyping;
        int level=mouse?prefs.clickLevel:prefs.tapLevel;
        var line=new DockPanel{Height=36,Margin=new Thickness(0,7,7,5)};
        string title=mouse?"鼠标音量":"键盘音量";
        var caption=Label(title,15,dark,true);caption.Width=80;line.Children.Add(caption);
        var button=Btn(muted?"已关闭":"已开启",()=>{
            if(mouse)prefs.muteClicks=!prefs.muteClicks;else prefs.muteTyping=!prefs.muteTyping;
            audio.Clear();Remember();Page(8);
        },muted?"#F5F0EC":"#FFE4C4",dark,33);button.Width=102;button.Margin=new Thickness(3,0,0,0);
        System.Windows.Automation.AutomationProperties.SetName(button,title+(muted?"已关闭":"已开启"));
        DockPanel.SetDock(button,Dock.Right);line.Children.Add(button);
        var slider=AddVolume(line,title,level,val=>{
            if(mouse)prefs.clickLevel=val;else prefs.tapLevel=val;
            if(val==0)audio.Clear();Remember();
        });
        slider.IsEnabled=!muted;
        list.Children.Add(line);
        var row=new UniformGrid{Rows=1};
        var names=mouse?new[]{"左键","右键","中键","滚轮"}:new[]{"字母","空格","回车","退格"};
        var samples=mouse?new[]{HitSound.Left,HitSound.Right,HitSound.Middle,HitSound.Wheel}:new[]{HitSound.Tap,HitSound.Space,HitSound.Enter,HitSound.Back};
        for(int i=0;i<4;i++){
            var sound=samples[i];var play=Btn("▶  "+names[i],()=>Sound(sound,true),"#F8F5F0",dark,33);
            play.Margin=new Thickness(0,0,7,4);
            play.IsEnabled=!muted;if(muted)play.Opacity=.48;row.Children.Add(play);
        }
        list.Children.Add(row);
    }
    void SoundPage(){
        FireControls(false);
        var row=new DockPanel{Margin=new Thickness(0,1,4,1)};
        var title=Label("键鼠音色",15,dark,true);title.Width=85;
        row.Children.Add(title);
        row.Children.Add(SoundChoices(new[]{"清脆机械键","柔和奶油键"},prefs.softSound?1:0,
            i=>{prefs.softSound=i==1;Remember();Sound(HitSound.Tap,true);}));
        list.Children.Add(row);
        AudioRow(false);AudioRow(true);
        soundStatus=Label("",13,muted);soundStatus.Margin=new Thickness(0,8,4,0);list.Children.Add(soundStatus);
    }
    void SoundNote(){
        if(soundStatus==null)return;
        soundStatus.Text=audio.unavailable?"暂时无法播放，请检查系统输出设备后再试听。":
            !listening?"联动已暂停，仍可单独试听。":!b.mouseEnabled?"鼠标联动已关闭，仍可单独试听。":
            "长按只响一次。暂停联动或隐藏桌宠后，键鼠音效会一起暂停。";
    }
}
