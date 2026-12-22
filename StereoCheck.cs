using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Threading;

partial class Pet {
    static void StereoCheck(string dir){
        string cfg=Path.Combine(dir,"legacy.json");
        File.WriteAllText(cfg,"{\"version\":1,\"width\":312}");
        var settings=Preferences.Load(cfg);
        Assert(settings.skyAudio&&settings.skyVolume==60&&!settings.autoSkyAudio&&settings.skyStereo&&settings.skyEcho,"legacy without skyAudio");
        File.WriteAllText(cfg,"{\"version\":1,\"skyAudio\":false}");
        Assert(!Preferences.Load(cfg).skyAudio,"legacy off respected");
        settings.skyVolume=0;settings.skyStyle=2;settings.autoSkyAudio=true;settings.skyStereo=settings.skyEcho=false;
        Assert(settings.Store(cfg),"store audio");
        var saved=Preferences.Load(cfg);
        Assert(saved.skyVolume==0&&saved.skyStyle==2&&saved.autoSkyAudio&&!saved.skyEcho&&!saved.skyStereo,"audio round trip");
        foreach(string file in new[]{"Lift.pcm","Boom.pcm","Rain.pcm","Petal.pcm"}){
            using(var stream=typeof(SkyBank).Assembly.GetManifestResourceStream(file))
                Assert(stream!=null&&stream.Length>12000,"embedded "+file);
        }
        var block=new short[882];
        for(int style=0;style<3;style++)foreach(Report r in Enum.GetValues(typeof(Report))){
            double peak=0;
            var a=SkyBank.Get(r,style);
            foreach(float x in a)peak=Math.Max(peak,Math.Abs(x));
            Assert(peak>.1&&peak<1&&a[0]==0&&a[a.Length-1]==0,"sample shape "+style+" "+r);
        }
        foreach(double x in new double[]{.12,.88,.5}){
            var m=new SkyMix();
            m.Configure(0,60,true,false);m.Cue(Report.Boom,x);
            long l=0,r=0;
            for(int j=0;j<180;j++){
                m.Fill(block);
                for(int i=0;i<block.Length;i+=2){
                    l+=block[i]*block[i];r+=block[i+1]*block[i+1];
                }
            }
            Assert(l>0&&r>0&&(x<.5?l>r*4:x>.5?r>l*4:l==r),"stereo "+x);
        }
        var loud=new SkyMix();
        loud.Configure(0,100,false,true);
        for(int i=0;i<180;i++)loud.Cue(Report.Boom,.11,2);
        int high=0;
        for(int i=0;i<75;i++){
            loud.Fill(block);
            for(int j=0;j<block.Length;j+=2){
                Assert(block[j]==block[j+1],"dual mono");
                high=Math.Max(high,Math.Abs((int)block[j]));
            }
        }
        Assert(loud.Active<=80&&high<=28665&&high>20000,"limiter");
        loud.Configure(0,0,true,true);loud.Audition();
        Assert(!loud.Fill(block)&&Array.TrueForAll(block,x=>x==0),"mute clears queue");
        var shot=new AimBurst(new SkyLight(540,960),new Point(81,290),true,47);
        var sequence=new SkyMix();
        for(int i=0;i<=193;i++)shot.Conduct(sequence,(i-1)*.01,i*.01);
        Assert(sequence.Fired==6,"all six echoes");
        var show=new SkyShow(980,660,true,"2027",false,new Point(.84,.75));
        var mix=new SkyMix();
        int peakOut=0,biggest=0,blocks=0;
        var watch=Stopwatch.StartNew();
        for(int i=-300;i<30000;i++){
            double t=i*.01;
            if(i%10000==0)mix.Configure(i/10000,60,true,true);
            show.Conduct(mix,t-.005,t+.005,true);
            if(i==-300||i==-200||i==-100)Assert(mix.Fired==4+i/100,"3-2-1");
            if(i==0)Assert(mix.Fired==5,"first launch and report");
            biggest=Math.Max(biggest,mix.Active);
            if(mix.Fill(block))blocks++;
            for(int k=0;k<block.Length;k++)peakOut=Math.Max(peakOut,Math.Abs((int)block[k]));
        }
        watch.Stop();
        Assert(peakOut<=28665&&mix.Fired>470&&blocks>27500&&biggest<80,"long show");
        mix.Clear();Assert(!mix.Fill(block),"stop");
        SkySampler.Compare(Path.Combine(dir,"compare.wav"));
        File.WriteAllText(Path.Combine(dir,"mix.txt"),"PASS migration, 42 sound patches, pan, mono, mute, trigger times, six shells, limiter, stop. Stress peak "+high+
            ". Simulated 3+300s in "+watch.ElapsedMilliseconds+"ms. Peak "+peakOut+", events "+mix.Fired+", concurrent voices "+biggest+", active blocks "+blocks+"/30300");
    }

    // Explicit, short, local output check. Does not touch the system volume,
    // microphone, the live pet, keyboard registration or the user's settings.
    static void SpeakerCheck(string dir){
        using(var speaker=new SkySound())
        using(var taps=new TapPlayer()){
            speaker.Setup(new Preferences{skyVolume=14});
            speaker.mix.Audition();speaker.Play();
            Thread.Sleep(330);taps.Play(HitSound.Tap,true,9);
            Thread.Sleep(790);taps.Play(HitSound.Left,false,9);
            var check=Stopwatch.StartNew();
            while(speaker.Busy&&check.ElapsedMilliseconds<4000)Thread.Sleep(20);
            string report="Stereo 44100 Hz. Blocks sent "+speaker.Submitted+", returned before reuse "+speaker.Completed+
                ", busy "+speaker.Busy+", output status ["+speaker.Status+"], keyboard/mouse unavailable "+taps.unavailable;
            File.WriteAllText(Path.Combine(dir,"speaker.txt"),report);
            Assert(!taps.unavailable&&speaker.Status==""&&speaker.Completed>240&&!speaker.Busy,"driver check "+report);
            speaker.Cue(Report.Fuse);Thread.Sleep(60);speaker.Clear();
            Assert(!speaker.Busy&&speaker.mix.Active==0,"manual stop");
            File.AppendAllText(Path.Combine(dir,"speaker.txt"),Environment.NewLine+"PASS output, overlap, drain, cancel");
        }
    }

    static void AudioPanelCheck(string dir){
        string cfg=Path.Combine(Path.GetFullPath(dir),"demo.json");
        var p=new Pet(cfg);p.Show();p.OpenDesk();p.timer.Stop();
        p.Page(8);LayOutPanel(p.desk);
        Save((Visual)p.desk.Content,(int)p.desk.ActualWidth,(int)p.desk.ActualHeight,Path.Combine(dir,"audio.png"));
        p.fireToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert(!p.prefs.skyAudio,"manual toggled off");
        p.firePreview.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert(p.skyPreview!=null&&p.skyPreview.mix.Fired==4&&!p.prefs.skyAudio,"one shot does not unmute");
        p.fireLevel.Value=0;
        Assert(p.skyPreview==null&&!p.firePreview.IsEnabled,"zero");
        p.fireLevel.Value=67;p.Page(7);LayOutPanel(p.desk);
        Assert(p.fireLevel.Value==67&&!p.prefs.skyAudio,"shared controls");
        p.BeginSky(false);Assert(p.sky!=null&&p.skyAudio==null,"muted");
        p.OpenDesk();p.Page(7);LayOutPanel(p.desk);
        p.fireToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert(p.skyAudio!=null&&p.skyAudio.Submitted==0,"live unmute without physical audio");
        p.SkyFrame(p.skyZero+.06);
        Assert(p.skyAudio.mix.Fired==1,"live main report");
        p.fireToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert(p.sky!=null&&p.skyAudio==null,"live mute");
        p.StopSky();p.desk.Close();p.BeginSky(false,true);
        Assert(p.skyAudio==null,"auto default silent");
        p.OpenDesk();LayOutPanel(p.desk);
        p.fireToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert(p.prefs.autoSkyAudio&&!p.prefs.skyAudio&&p.skyAudio!=null,"auto independent");
        p.StopSky();p.desk.Close();p.prefs.skyAudio=true;
        p.ActionNow("midnight",9);p.SoundTick(p.b.since+1.02);p.SoundTick(p.b.since+2.02);p.SoundTick(p.b.since+3.31);
        Assert(p.skyAudio!=null&&p.skyAudio.mix.Fired==4,"small celebration countdown and shell");
        p.ResetShow();Assert(p.skyAudio==null,"stop small show");
        p.BeginSky(false,false,1.25,"阿困",true);
        p.SkyFrame(p.skyZero+.04);
        Assert(p.skyAudio!=null&&p.skyAudio.mix.Fired==1,"heart");
        p.Shelve(true);Assert(p.skyAudio==null&&p.skyPreview==null,"hidden silent");
        p.Close();
        File.WriteAllText(Path.Combine(dir,"controls.txt"),"PASS muted audition, shared controls, volume 0, live unmute/mute, auto isolation, countdown, mini event, heart, stop and hide");
    }
}
