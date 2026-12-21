using System;
using System.IO;
partial class Pet{
    void AudioCheck(string dir){
        ResetShow();SetMode(2);played=0;
        var key=new KeyPacket{vkey=65,scan=30};
        KeyDownFrame(key);KeyDownFrame(key);
        Assert(played==1,"held key");
        key.flags=1;KeyDownFrame(key);key.flags=0;KeyDownFrame(key);
        Assert(played==2,"repeat after release");
        SetMode(1);KeyDownFrame(key);KeyDownFrame(key);
        Assert(played==3&&b.key==0,"rhythm only");
        prefs.muteTyping=true;KeyDownFrame(new KeyPacket{vkey=66});
        Assert(played==3,"muted typing");
        MouseFrame(new MousePacket{buttons=1},10);MouseFrame(new MousePacket{dx=11},10.1);
        MouseFrame(new MousePacket{buttons=2},10.2);
        Assert(played==5,"click + release");
        for(int i=0;i<10;i++)MouseFrame(new MousePacket{buttons=1024,wheel=120},11+i*.005);
        Assert(played==6,"wheel throttle");
        prefs.muteClicks=true;MouseFrame(new MousePacket{buttons=4},12);
        Assert(played==6,"mute clicks");
        prefs.muteClicks=prefs.muteTyping=false;
        SetMode(0);KeyDownFrame(key);MouseFrame(new MousePacket{buttons=1},13);
        Assert(played==6,"paused");
        SetMode(2);ResetShow();
        var file=Path.Combine(dir,"volume.json");
        File.WriteAllText(file,"{\"version\":1,\"hat\":3}");
        var config=Preferences.Load(file);
        Assert(config.hat==3&&config.tapLevel==36&&config.clickLevel==31,"defaults for old installs");
        config.clickLevel=0;config.tapLevel=70;config.muteTyping=true;config.softSound=true;
        Assert(config.Store(file),"audio preferences save");
        config=Preferences.Load(file);
        Assert(config.clickLevel==0&&config.tapLevel==70&&config.softSound&&config.muteTyping,"saved mute and levels");
        Foley.Example(Path.Combine(dir,"crisp.wav"),false);
        Foley.Example(Path.Combine(dir,"soft.wav"),true);
        foreach(HitSound sound in Enum.GetValues(typeof(HitSound)))foreach(bool soft in new[]{false,true}){
            double peak=0;foreach(float x in Foley.Clip(sound,soft))peak=Math.Max(peak,Math.Abs(x));
            Assert(peak>.1&&peak<.99,"sample levels");
        }
    }
}
