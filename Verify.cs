using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
partial class Pet {
    static void Assert(bool test,string what){if(!test)throw new Exception(what);}
    static void Save(Visual visual,int width,int height,string path){
        var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);bmp.Render(visual);
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
        using(var file=File.Create(path))enc.Save(file);
    }
    static void Export(string dir,bool outfits){
        var art=new Art();
        int n=outfits?Brain.OutfitDuration:Brain.Duration;int fps=outfits?30:25;
        int width=outfits?680:510,height=outfits?600:450;
        for(int i=0;i<n*fps;i++){
            double t=(double)i/fps;var visual=new DrawingVisual();
            using(var g=visual.RenderOpen()){
                g.DrawRectangle(new SolidColorBrush(Color.FromRgb(251,240,220)),null,new Rect(0,0,width,height));
                g.PushTransform(new ScaleTransform(width/340.0,width/340.0));art.Draw(g,outfits?Brain.OutfitDemo(t):Brain.Demo(t),t);g.Pop();
            }
            Save(visual,width,height,Path.Combine(dir,i.ToString("000")+".png"));
        }
    }
    static void Pump(Pet p){
        var loop=new System.Windows.Threading.DispatcherFrame();
        int frames=0;
        EventHandler count=(o,e)=>{frames++;};
        p.frame.Changed+=count;
        var guard=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(1.5)};
        guard.Tick+=delegate{guard.Stop();loop.Continue=false;};
        guard.Start();
        System.Windows.Threading.Dispatcher.PushFrame(loop);
        p.frame.Changed-=count;
        Assert(frames>=3,"live render loop");
    }
    static int Verify(string[] args){
        if(args[0]=="--life-proof"){
            Directory.CreateDirectory(args[1]);
            try{LifeProof(args[1]);return 0;}catch(Exception e){File.WriteAllText(Path.Combine(args[1],"error.txt"),e.ToString());return 1;}
        }
        if(args[0]=="--emotion-test"){
            Directory.CreateDirectory(args[1]);
            try{EmotionChecks(args[1]);return 0;}catch(Exception e){File.WriteAllText(Path.Combine(args[1],"error.txt"),e.ToString());return 1;}
        }
        if(args[0]=="--stereo-test"||args[0]=="--audio-panel"||args[0]=="--speaker-check"){
            Directory.CreateDirectory(args[1]);
            try{
                if(args[0]=="--speaker-check")SpeakerCheck(args[1]);
                else if(args[0]=="--audio-panel")AudioPanelCheck(args[1]);
                else StereoCheck(args[1]);
                return 0;
            }catch(Exception e){File.WriteAllText(Path.Combine(args[1],"error.txt"),e.ToString());return 1;}
        }
        if(args[0]=="--wish-stills"||args[0]=="--wish-film"||args[0]=="--vertical-film"){
            Directory.CreateDirectory(args[1]);
            try{
                if(args[0]=="--wish-stills"){Wishes(args[1],false,false);Wishes(args[1],false,true);}
                else Wishes(args[1],true,args[0]=="--vertical-film");
                return 0;
            }catch(Exception e){File.WriteAllText(Path.Combine(args[1],"error.txt"),e.ToString());return 1;}
        }
        if(args[0]=="--sky-stills"||args[0]=="--sky-film"||args[0]=="--celebrate-film"){
            Directory.CreateDirectory(args[1]);
            try{SkyReel(args[1],args[0]!="--sky-stills",args[0]=="--celebrate-film");return 0;}
            catch(Exception e){File.WriteAllText(Path.Combine(args[1],"error.txt"),e.ToString());return 1;}
        }
        if(args[0]=="--panel"||args[0]=="--sky-test"||args[0]=="--wish-test"){
            Directory.CreateDirectory(args[1]);
            try{if(args[0]=="--panel")PanelChecks(args[1]);else if(args[0]=="--wish-test")WishChecks(args[1]);else SkyChecks(args[1]);return 0;}
            catch(Exception e){File.WriteAllText(Path.Combine(args[1],"error.txt"),e.ToString());return 1;}
        }
        if(args[0]!="--winter"&&args[0]!="--shift"&&args[0]!="--v11"&&args[0]!="--motion"&&args[0]!="--export"&&args[0]!="--outfits"&&args[0]!="--test")return 2;
        Directory.CreateDirectory(args[1]);
        try{
            if(args[0]=="--winter"){WinterReel(args[1]);return 0;}
            if(args[0]=="--shift"){ShiftReel(args[1]);return 0;}
            if(args[0]=="--v11"){Showcase(args[1]);return 0;}
            if(args[0]=="--motion"){Reel(args[1]);return 0;}
            if(args[0]!="--test"){Export(args[1],args[0]=="--outfits");return 0;}
            var p=new Pet(Path.Combine(Path.GetFullPath(args[1]),"test-"+Guid.NewGuid().ToString("N")+".json"));p.Show();p.OpenDesk();
            var w=p.desk;
            p.GestureChecks(args[1]);p.Regression();p.CheckShift(args[1]);p.WinterCheck(args[1]);p.AudioCheck(args[1]);
            Assert(p.listening&&p.exact,"default mapping");
            for(int i=0;i<9;i++){
                p.Page(i);w.UpdateLayout();
                Save((Visual)w.Content,956,625,Path.Combine(args[1],"panel"+i+".png"));
                Assert(p.list.ActualHeight<518,"page height "+i+" "+p.list.ActualHeight);
            }
            p.Page(1);
            var hats=(System.Windows.Controls.Primitives.UniformGrid)p.list.Children[3];
            ((Button)hats.Children[2]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert(p.b.hat==2,"costume button");
            p.Page(0);
            var acts=(System.Windows.Controls.Primitives.UniformGrid)p.list.Children[3];
            ((Button)acts.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert(p.b.fx=="phone"&&p.desk!=null,"play button");
            p.OpenDesk();p.Page(5);
            var modes=(System.Windows.Controls.Primitives.UniformGrid)p.list.Children[3];
            ((Button)modes.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert(!p.listening&&!p.exact,"pause");
            modes=(System.Windows.Controls.Primitives.UniformGrid)p.list.Children[3];
            ((Button)modes.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert(p.listening&&!p.exact,"resume");
            var f=p.focus;f.Start(0);f.Tick(1499);Assert(f.phase==1,"focus");f.Tick(1500);Assert(f.phase==2,"bath");f.Tick(1800);Assert(f.phase==0&&f.rounds==1,"end");
            p.AddFiles(new[]{"test.txt","test.png","test.zip","test.pdf","test.mp4"},0);Assert(p.b.stack==5&&p.b.icons[0]!=null,"drop");
            p.b.Tick(5);Assert(p.b.stack==0,"clear");
            for(int k=65;k<=90;k++)Assert(Art.Known(k),"keyboard");
            p.KeyDownFrame(new KeyPacket{vkey=65});Assert(p.b.key==0,"rhythm privacy");
            p.SetMode(2);
            Assert(packetSize==40&&Marshal.OffsetOf(typeof(KeyPacket),"vkey").ToInt32()==30,"x64 RAWKEYBOARD layout");
            p.ActionNow("phone",5);
            p.KeyDownFrame(new KeyPacket{vkey=65});
            Assert(p.b.key==65&&p.b.fx==""&&p.b.State(p.T)=="caught","wake from phone");
            p.KeyDownFrame(new KeyPacket{vkey=66,flags=1});Assert(p.b.key==65,"ignore release");
            p.KeyDownFrame(new KeyPacket{vkey=16,scan=54});Assert(p.b.key==161,"right shift");
            p.KeyDownFrame(new KeyPacket{vkey=97});Assert(p.b.key==49,"number pad");
            p.KeyDownFrame(new KeyPacket{vkey=17,flags=2});Assert(p.b.key==163,"right ctrl");
            p.ActionNow("demo",36);p.KeyDownFrame(new KeyPacket{vkey=90});
            Assert(p.demo<0&&p.b.key==90,"interrupt preview");
            for(int j=0;j<80;j++)p.KeyDownFrame(new KeyPacket{vkey=(ushort)(65+j%26)});
            Assert(p.b.key==66&&p.b.count>=80,"burst");
            p.b.Tick(p.T+.3);Assert(p.b.key==0,"clear key");
            p.SetMode(0);p.KeyDownFrame(new KeyPacket{vkey=65});Assert(p.b.key==0,"paused input");p.SetMode(2);
            for(int i=0;i<5;i++){p.Shelve(true);p.Shelve(false);p.KeyDownFrame(new KeyPacket{vkey=90});Assert(p.b.key==90,"resume input");}
            p.Reveal();
            string[] states={"idle","tap","rush","smoke","flop","stare","play","caught","sleep"};
            double[] times={0,.36,1.8,2.4,3.4,3.98,6,9.6,34};
            for(int i=0;i<states.Length;i++)Assert(Brain.Demo(times[i]).State(times[i])==states[i],states[i]);
            var art=new Art();
            foreach(string action in new[]{"pat","probe","hug","poke","dizzy","angry","fruit","bin","fall","peek","loud","nap","phone","bath","feed","delivery","stack","idle"}){
                for(int i=0;i<6;i++){
                    var b=new Brain{family=true,board=i%4,hat=i%5,room=i%5,shirt=i%5,food=i};
                    b.Act(action,0,6);var dv=new DrawingVisual();
                    using(var g=dv.RenderOpen())art.Draw(g,b,i*.77);
                    Save(dv,340,300,Path.Combine(args[1],action+i+".png"));
                }
            }
            var poses=new DrawingVisual();
            using(var dc=poses.RenderOpen()){
                dc.DrawRectangle(Brushes.WhiteSmoke,null,new Rect(0,0,1020,900));
                for(int i=0;i<9;i++){
                    var model=new Brain{shirt=i%5,hat=0};
                    if(i>=6)model.Act("phone",0,5);
                    else if(i>0){model.Hit(0);model.key="0AGLX "[i];}
                    dc.PushTransform(new TranslateTransform(i%3*340,i/3*300));
                    new Art().Draw(dc,model,i<6?.075:i==6?1:i==7?2.85:3.14);
                    dc.Pop();
                }
            }
            Save(poses,1020,900,Path.Combine(args[1],"poses.png"));
            var icon=new DrawingVisual();using(var g=icon.RenderOpen())art.Draw(g,new Brain(),0);
            Save(icon,340,300,Path.Combine(args[1],"hero.png"));
            foreach(var color in new[]{Colors.White,Colors.MidnightBlue}){
                var card=new DrawingVisual();using(var g=card.RenderOpen()){
                    g.DrawRectangle(new SolidColorBrush(color),null,new Rect(0,0,340,300));art.Draw(g,new Brain(),1);
                }
                Save(card,340,300,Path.Combine(args[1],color==Colors.White?"light.png":"dark.png"));
            }
            Volume.Loud();
            p.Page(1);
            var hairstyles=(System.Windows.Controls.Primitives.UniformGrid)p.list.Children[7];
            ((Button)hairstyles.Children[3]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert(p.b.hair==3,"hair choice");
            var sets=(System.Windows.Controls.Primitives.UniformGrid)p.list.Children[9];
            for(int k=0;k<3;k++){
                ((Button)sets.Children[k]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                p.desk.UpdateLayout();
                Save((Visual)p.desk.Content,956,625,Path.Combine(args[1],"style"+k+".png"));
                sets=(System.Windows.Controls.Primitives.UniformGrid)p.list.Children[9];
            }
            Assert(p.b.hat==0&&p.b.shirt==2&&p.b.room==4&&p.b.board==3,"presets");
            p.ActionNow("outfits",12);
            Assert(p.ShowLength==12&&p.outfitDemo,"preview");
            for(int i=0;i<3;i++){
                Assert(Brain.OutfitDemo(i*4+.1).Outfit==i,"preview look");
                p.Advance(p.demo+i*4+.1);
                Save(p,(int)p.Width,(int)p.Height,Path.Combine(args[1],"desktop"+i+".png"));
            }
            p.Advance(p.demo+12.1);
            Assert(p.demo<0&&p.b.Outfit==2,"preserved outfit");
            p.InstallTray();Assert(p.tray!=null&&p.tray.Visible,"notify icon");
            p.Run("phone",5);Pump(p);p.ResetShow();
            p.SetMode(2);p.b.key=65;
            p.Shelve(true);Assert(p.shelved&&!p.IsVisible&&!p.exact&&!p.listening&&p.b.key==0,"shelve");
            p.Shelve(false);Assert(!p.shelved&&p.IsVisible&&p.exact&&p.listening,"restore");
            p.Reveal();Assert(p.desk!=null&&p.desk.IsVisible,"reopen desk");p.SetMode(0);p.Shelve(true);p.Shelve(false);
            Assert(!p.listening,"paused on resume");
            p.SetMode(2);p.b.key=65;
            p.ToggleMouse();Assert(!p.b.mouseEnabled,"toggle mouse");p.prefs.quiet=true;p.prefs.savePower=true;p.prefs.family=2;p.SizeTo(303);
            p.SaveChanges();
            Assert(!p.saveError&&File.Exists(p.prefsPath),"write settings");
            var saved=File.ReadAllText(p.prefsPath);
            Assert(!saved.Contains("exact")&&!saved.Contains("key")&&!saved.Contains("follow")&&!saved.Contains("meals"),"privacy allowlist");
            string path=p.prefsPath;
            p.Close();
            var q=new Pet(path);q.Show();
            Assert(q.b.hair==3&&q.Width==303&&q.b.room==4&&q.b.shirt==2&&q.b.family&&q.prefs.quiet&&q.prefs.savePower,"restored setup");
            Assert(q.exact&&!q.follow&&q.listening&&!q.b.mouseEnabled,"safe restart");
            q.SetMode(1);q.Close();
            var rhythm=new Pet(path);rhythm.Show();Assert(rhythm.listening&&!rhythm.exact,"rhythm restart");
            rhythm.SetMode(0);rhythm.Close();
            Assert(Preferences.Load(path).paused,"write pause");
            var next=new Pet(path);next.Show();Assert(!next.listening,"paused restart");
            next.ResetPreferences();Assert(next.Width==374&&next.b.room==0&&!next.b.family&&next.exact&&next.b.mouseEnabled,"defaults");
            next.Close();
            File.WriteAllText(path,"{invalid");
            Assert(Preferences.Load(path).width==374,"truncated config");
            var bad=new Preferences{hat=100,shirt=-1,width=65000,board=5};
            Assert(bad.Store(path),"overwrite invalid");
            var safe=Preferences.Load(path);
            Assert(safe.width==374&&safe.shirt==0&&safe.hat==0&&safe.board==0,"range checks");
            Assert(SafePosition(new Point(-5000,1000),new Size(300,250),new Rect(-1920,0,1920,1080))==new Point(-1920,830),"multi-screen");
            var delay=new Focus();delay.Start(0);delay.Tick(1950);Assert(delay.phase==0&&delay.rounds==1,"late timer");
            File.WriteAllText(Path.Combine(args[1],"result.txt"),"PASS");
            return 0;
        }catch(Exception e){File.WriteAllText(Path.Combine(args[1],"error.txt"),e.ToString());return 1;}
    }
}
