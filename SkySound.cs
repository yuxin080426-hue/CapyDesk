using System;
using System.Threading;

// One output per active performance. Testing runs the identical score and
// mixer, with physical output explicitly disabled unless a device test is run.
sealed class SkySound : IDisposable {
    public readonly SkyMix mix;
    readonly SkyOutput output;
    public string Status {get{return output==null?"":output.Status;}}
    public int Submitted {get{return output==null?0:output.Submitted;}}
    public int Completed {get{return output==null?0:output.Completed;}}
    public bool Busy {get{return output==null?mix.Active>0:output.Busy;}}
    public SkySound(bool silent=false){
        mix=new SkyMix(Environment.TickCount);
        if(!silent)output=new SkyOutput(mix.Fill);
    }
    public void Setup(Preferences p){
        mix.Configure(p.skyStyle,p.skyVolume,p.skyStereo,p.skyEcho);
        if(output!=null)SkyBank.Warm(p.skyStyle);
    }
    public void Clear(){mix.Clear();if(output!=null)output.Clear();}
    public void Play(){if(output!=null)output.Wake();}
    public void Cue(Report kind,double x=.5,double gain=1,double distance=0){
        mix.Cue(kind,x,gain,distance);Play();
    }
    public void Conduct(SkyShow show,double from,double to,bool more){
        int before=mix.Fired;show.Conduct(mix,from,to,more);
        if(before!=mix.Fired)Play();
    }
    public void Dispose(){if(output!=null)output.Dispose();mix.Clear();}
}

partial class Pet {
    SkySound skyPreview;
    double previewEnd;
    string recentSkyIssue="";
    bool wasOffline;
    double restoredUntil;
    bool SkyEnabled {get{return prefs.skyVolume>0&&(skyAuto?prefs.autoSkyAudio:prefs.skyAudio);}}
    string SkyAudioStatus {
        get{
            if(prefs.skyVolume==0)return "音量为零，调高后试听";
            var channel=skyPreview??skyAudio;
            if(channel!=null&&channel.Status.Length!=0){wasOffline=true;return channel.Status;}
            if(wasOffline&&channel!=null&&channel.Busy){wasOffline=false;restoredUntil=T+2.2;}
            if(T<restoredUntil)return "声音输出已恢复";
            if((skyPreview!=null||skyAudio!=null)&&T<previewEnd)return "正在试听 · 不改变开关";
            if(skyAudio!=null)return skyAuto?"自动庆祝有声":"演出中 · 可随时静音";
            if(recentSkyIssue!="")return recentSkyIssue;
            if(sky!=null)return skyAuto?"自动庆祝已静音":"手动烟花已静音";
            return prefs.skyAudio?"手动有声 · 可单独试听":"手动静音 · 仍可试听";
        }
    }
    void StopAudition(){
        previewEnd=0;
        if(skyPreview==null)return;
        recentSkyIssue=skyPreview.Status;
        skyPreview.Dispose();skyPreview=null;
    }
    void PreviewSkySound(){
        if(prefs.skyVolume==0||shelved||shut)return;
        StopAudition();recentSkyIssue="";
        SkySound stream=skyAudio;
        if(stream==null){
            skyPreview=stream=new SkySound(testing);
            stream.Setup(prefs);
        }else stream.Clear();
        stream.mix.Audition();stream.Play();
        previewEnd=T+3.6;
    }
    void UpdateSkyAudio(){
        StopAudition();recentSkyIssue="";
        if((sky!=null||b.Effect(T)=="midnight")&&SkyEnabled){
            if(skyAudio==null)skyAudio=new SkySound(testing);
            skyAudio.Setup(prefs);
        }else if(skyAudio!=null){
            skyAudio.Dispose();skyAudio=null;
        }
    }
    double miniLast;
    void SoundTick(double t){
        if(skyPreview!=null&&t>=previewEnd)StopAudition();
        var channel=skyPreview??skyAudio;
        if(channel!=null&&channel.Status.Length!=0)wasOffline=true;
        if(sky!=null||skyAudio==null)return;
        if(b.Effect(t)!="midnight"){
            skyAudio.Dispose();skyAudio=null;return;
        }
        double age=t-b.since;
        for(int j=0;j<3;j++){
            if(miniLast<j&&age>=j&&age-j<.19)skyAudio.Cue((Report)((int)Report.Three+j));
        }
        // FestiveBack draws four small shells, each after 18% of a 1.48 s lift.
        for(int round=0;round<4;round++)for(int j=0;j<4;j++){
            double at=3+1.8*round+.31*j+1.48*.18;
            if(miniLast<at&&age>=at&&age-at<.24)
                skyAudio.Cue(j==0?Report.Boom:Report.Petal,j%2==0?.22:.78,j==0?.72:.64);
        }
        miniLast=age;
    }
}
