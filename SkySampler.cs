using System;
using System.IO;

// Deterministic rendering for listening tests and the release reels.
// One 10 ms block per step, using the same queue and limiter as waveOut.
static class SkySampler {
    public static void Render(string file,int ticks,Action<int,SkyMix> score,bool wav){
        var mix=new SkyMix();
        var block=new short[882];var raw=new byte[block.Length*2];
        using(var output=new BinaryWriter(File.Create(file))){
            int bytes=ticks*raw.Length;
            if(wav){
                output.Write(0x46464952);output.Write(bytes+36);output.Write(0x45564157);
                output.Write(0x20746d66);output.Write(16);
                output.Write((short)1);output.Write((short)2);output.Write(SkyMix.Rate);output.Write(SkyMix.Rate*4);
                output.Write((short)4);output.Write((short)16);output.Write(0x61746164);output.Write(bytes);
            }
            for(int i=0;i<ticks;i++){
                score(i,mix);
                mix.Fill(block);Buffer.BlockCopy(block,0,raw,0,raw.Length);
                output.Write(raw);
            }
        }
    }
    public static void Compare(string path){
        Render(path,2400,delegate(int i,SkyMix m){
            int t=i%800;
            if(t==0){m.Clear();m.Configure(i/800,60,true,true);}
            if(t==12)m.Audition();
            if(t==270)m.Cue(Report.Heart,.5);
            if(t==397)m.Cue(Report.Jelly,.27,.82,.18);
            if(t==452)m.Cue(Report.Jelly,.73,.76,.42);
            if(t==527)m.Cue(Report.Willow,.50);
            if(t==571)m.Cue(Report.Rain,.17,.82);
            if(t==615)m.Cue(Report.Rain,.84,.85);
        },true);
    }
}
