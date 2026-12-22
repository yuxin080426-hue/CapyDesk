using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.IO;
using System.Diagnostics;
using System.Windows.Controls;

partial class Pet {
    [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(System.Drawing.Point pt);
    static void SkyChecks(string dir){
        SkyEvents.Check();
        Assert(YearWord(new DateTime(2026,12,31))=="2027"&&YearWord(new DateTime(2027,1,1))=="2027","year label");
        var white=new SkyShow(1280,720,false,"下班啦",false,new Point(.87,.85));white.Render(1.15,new Point(1120,525));
        var light=new DrawingVisual();
        using(var g=light.RenderOpen()){
            g.DrawRectangle(Brushes.White,null,new Rect(0,0,1280,720));white.Draw(g,1.15,new Point(1120,525),81,true,1);
        }
        Save(light,1280,720,Path.Combine(dir,"white.png"));
        string path=Path.Combine(Path.GetFullPath(dir),"sky-"+Guid.NewGuid().ToString("N")+".json");
        var p=new Pet(path);p.Show();p.OpenDesk();
        var w=p.desk;p.Page(7);LayOutPanel(w);
        Save((Visual)w.Content,(int)w.ActualWidth,(int)w.ActualHeight,Path.Combine(dir,"fire-panel.png"));
        Assert(!p.prefs.workSky&&!p.prefs.newYearSky&&p.prefs.skyAudio&&!p.prefs.autoSkyAudio,"manual on and automatic silent by default");
        p.partyPage=true;p.Page(7);LayOutPanel(w);Assert(p.list.ActualHeight<=518,"holiday page height");
        p.partyPage=false;p.Page(7);LayOutPanel(w);
        var original=p.b.hat;
        var cards=(System.Windows.Controls.Primitives.UniformGrid)p.list.Children[2];
        ((Button)cards.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert(p.sky!=null&&p.desk==null&&!p.sky.show.year,"work start "+p.skyError);
        var overlay=p.sky;
        LayOutPanel(overlay);
        Assert(overlay.PassesInput&&!overlay.IsActive&&overlay.IsVisible&&overlay.IsHitTestVisible==false,"noninteractive HWND");
        Rect a=p.WorkArea();
        Assert(Math.Abs(overlay.ActualWidth-a.Width)<2&&Math.Abs(overlay.ActualHeight-a.Height)<2,"work area");
        var front=GetForegroundWindow();
        var watch=Stopwatch.StartNew();
        int rendered=0;EventHandler count=delegate{rendered++;};
        p.frame.Changed+=count;
        var loop=new System.Windows.Threading.DispatcherFrame();
        var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(2.45)};
        timer.Tick+=delegate{timer.Stop();loop.Continue=false;};
        timer.Start();System.Windows.Threading.Dispatcher.PushFrame(loop);p.frame.Changed-=count;
        double rate=rendered/watch.Elapsed.TotalSeconds;
        File.WriteAllText(Path.Combine(dir,"sky-run.txt"),"Screen "+a+" surface "+overlay.show.light.Width+" x "+overlay.show.light.Height+
            "  ticks/s "+rate.ToString("0.0")+" foreground unchanged "+(front==GetForegroundWindow()));
        Assert(overlay.IsVisible&&!overlay.IsActive&&rate>4,"live render loop");
        var pos=overlay.PointToScreen(new Point(a.Width*.44,a.Height*.326));
        IntPtr under=WindowFromPoint(new System.Drawing.Point((int)pos.X,(int)pos.Y));
        Assert(under!=IntPtr.Zero&&under!=overlay.Handle&&GetForegroundWindow()!=overlay.Handle,"click through under a lit pixel");
        p.KeyDownFrame(new KeyPacket{vkey=65});
        Assert(p.sky!=null,"typing does not cancel");
        p.OpenDesk();LayOutPanel(p.desk);
        Assert(p.desk!=null&&p.page==7,"reachable stop");
        p.StopSky();
        Assert(!overlay.IsVisible&&p.sky==null&&p.b.hat==original,"restore pet");
        p.prefs.skyLength=2;p.prefs.savePower=true;
        p.BeginSky(true);
        Assert(p.sky!=null&&p.sky.show.year&&double.IsInfinity(p.skyEnd),"looped New Year");
        p.timer.Stop();
        // Simulate a skipped countdown exactly on the 3-second boundary.
        p.skyLast=1.009;p.SkyFrame(1.009+3);
        Assert(p.sky!=null,"countdown rounding");
        p.skyLast=p.fireStart;
        var sw=Stopwatch.StartNew();
        for(int i=0;i<101;i++){
            double t=p.skyZero+i*.62;
            p.SkyFrame(t);
            Assert(p.sky!=null&&p.sky.IsVisible,"continuous playback at "+i);
        }
        File.AppendAllText(Path.Combine(dir,"sky-run.txt"),"  eco ms/frame "+(sw.Elapsed.TotalMilliseconds/101).ToString("0.0"));
        p.Shelve(true);Assert(p.sky==null,"hide cancels");
        p.Shelve(false);p.timer.Stop();
        p.BeginSky(false);p.SkyFrame(p.skyLast+3.01);Assert(p.sky==null,"sleep gap stops show");
        p.prefs.skyLength=1;p.BeginSky(false);
        Assert(p.skyEnd-p.skyZero>59.9,"one-minute option");p.SkyFrame(p.skyEnd+.1);Assert(p.sky==null,"timed end");
        p.prefs.skyLength=2;p.BeginSky(false,true);
        Assert(Math.Abs(p.skyEnd-p.skyZero-20)<.001,"auto always finite");
        p.ResetShow();Assert(p.sky==null,"stop");
        p.prefs.shift=new Schedule{begin=540,end=1080,days=127,pause=false};
        p.prefs.workSky=true;p.prefs.newYearSky=true;
        // Synthetic local times exercise the same path to the native layer.
        var stop=new DateTime(2026,12,28,18,0,0);
        p.alerts.Tick(stop.AddMilliseconds(-200),p.prefs.shift,true,true);
        p.CheckSky(stop);
        Assert(p.sky!=null&&p.skyAuto&&!p.sky.show.year,"work event to real layer");p.StopSky();
        p.CheckSky(stop.AddMilliseconds(120));Assert(p.sky==null,"no duplicate");
        var zero=new DateTime(2027,1,1);
        p.CheckSky(zero.AddSeconds(-3.5));p.CheckSky(zero.AddSeconds(-2.95));
        Assert(p.sky!=null&&p.skyAuto&&p.sky.show.message=="2027"&&p.skyZero-p.fireStart>2.9,"countdown to real layer");
        var before=p.sky;p.CheckSky(zero.AddSeconds(-1.5));p.CheckSky(zero);
        Assert(before==p.sky,"single ignition at midnight");p.StopSky();
        p.prefs.quiet=true;
        p.CheckSky(stop.AddDays(5).AddSeconds(-.2));p.CheckSky(stop.AddDays(5));
        Assert(p.sky==null,"quiet");
        p.prefs.quiet=false;p.prefs.shift=null;
        p.prefs.skyLength=1;p.prefs.clearSky=true;p.prefs.workSky=true;p.prefs.newYearSky=true;p.Remember();p.SaveChanges();
        var loaded=Preferences.Load(path);
        Assert(loaded.skyLength==1&&loaded.clearSky&&loaded.workSky&&loaded.newYearSky,"firework preferences");
        p.BeginSky(true);overlay=p.sky;p.Close();
        Assert(!overlay.IsVisible,"no orphan window");
        File.AppendAllText(Path.Combine(dir,"sky-run.txt"),Environment.NewLine+"PASS schedules, countdown, actual layered HWND, click-through, keyboard coexistence, continuous/timed runs, stop, hide, settings, exit");
    }
}
