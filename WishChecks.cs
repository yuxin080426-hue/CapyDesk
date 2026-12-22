using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

partial class Pet {
    static void WishChecks(string dir){
        WishText.Check();VerticalFrame.Check();
        Assert(!AcceptEnter(Key.ImeProcessed,false,false)&&!AcceptEnter(Key.Return,false,true)&&
            !AcceptEnter(Key.Return,true,false)&&AcceptEnter(Key.Return,false,false),"IME and Enter");
        string config=Path.Combine(Path.GetFullPath(dir),"wish-"+Guid.NewGuid().ToString("N")+".json");
        var p=new Pet(config);
        p.Show();p.OpenDesk();p.timer.Stop();
        p.prefs.shift=new Schedule{strip=true,mask=false};
        p.Height=p.Width*p.DesignHeight/340;p.ClampToScreen();p.Remember(true);p.SaveChanges();
        var previous=new Rect(p.Left,p.Top,p.Width,p.Height);
        p.Page(7);p.desk.Activate();LayOutPanel(p.desk);
        p.wishBox.Focus();Keyboard.Focus(p.wishBox);LayOutPanel(p.desk);
        Assert(p.WishFocused,"edit focus");
        p.KeyDownFrame(new KeyPacket{vkey=65});
        Assert(p.b.key==0&&!p.b.IsDown(65),"typed key is hidden");
        string greeting="诸事平安顺遂";
        p.wishBox.Text=greeting+"呀";Assert(!p.wishFire.IsEnabled,"too long");
        p.wishBox.Text=greeting;Assert(p.wishFire.IsEnabled,"valid message");
        p.frameButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));LayOutPanel(p.desk);
        Assert(p.portraitWanted&&p.wishBox.Text==greeting,"preserve text on layout change");
        Save((Visual)p.desk.Content,(int)p.desk.ActualWidth,(int)p.desk.ActualHeight,Path.Combine(dir,"portrait-panel.png"));
        p.wishFire.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert(p.sky!=null&&p.sky.show.love&&p.sky.show.message==greeting&&p.desk==null,"wish: "+p.skyError);
        LayOutPanel(p.sky);
        Assert(p.wishBox==null&&p.wishDraft!=greeting&&p.isFramed&&!p.ShowStrip,"temporary state");
        Assert(p.sky.PassesInput&&!p.sky.IsActive&&Math.Abs(p.sky.Width/p.sky.Height-9.0/16)<.001,"portrait HWND");
        p.KeyDownFrame(new KeyPacket{vkey=65});
        Assert(p.b.key==0&&!p.b.IsDown(65),"portrait key guard");
        p.SkyFrame(p.skyZero+1.2);p.PaintFrame(p.skyZero+1.2);
        p.Remember(true);p.SaveChanges();
        var saved=Preferences.Load(config);
        Assert(saved.width==previous.Width&&Math.Abs(saved.x-previous.X)<2&&Math.Abs(saved.y-previous.Y)<2&&
            !File.ReadAllText(config).Contains(greeting),"no temporary state in settings");
        p.StopSky();
        Assert(p.sky==null&&!p.isFramed&&p.ShowStrip&&p.Width==previous.Width&&
            Math.Abs(p.Height-previous.Height)<1&&Math.Abs(p.Left-previous.Left)<2&&Math.Abs(p.Top-previous.Top)<2,"restore size, location, wage");
        p.KeyDownFrame(new KeyPacket{vkey=65});
        Assert(p.b.key==65&&p.b.IsDown(65),"restore keyboard");
        p.BeginSky(false,true);Assert(!p.isFramed&&p.ShowStrip,"automatic show ignores portrait");p.StopSky();
        p.OpenDesk();p.Page(7);LayOutPanel(p.desk);
        p.aimButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert(p.Aim!=null&&p.isFramed&&p.sky.PassesInput,"interactive portrait layer");
        LayOutPanel(p.sky);
        var here=new Point(p.Left,p.Top);
        var tip=new Point(p.Width/2,p.Width*40/340);
        var far=p.PointFromScreen(p.sky.PointToScreen(new Point(p.sky.Width*.46,p.sky.Height*.31)));
        Assert(!p.StartAim(new Point(tip.X,p.Height*.6)),"body is not an orange");
        Assert(p.StartAim(tip)&&p.Aim.dragging&&p.IsMouseCaptured,"retrieve orange");
        p.ReleaseAim(tip);Assert(p.Aim.Shots==0&&!p.IsMouseCaptured,"no accidental click");
        Assert(p.StartAim(tip),"short drag capture");
        p.ReleaseAim(tip-new Vector(.2*p.Width,0));
        Assert(p.Aim.Shots==1&&!p.Aim.LastChain&&!p.Aim.dragging&&!p.IsMouseCaptured,"single");
        for(int j=0;j<4;j++){
            Assert(p.StartAim(tip),"long drag capture");
            p.Aim.Move(p.AimPoint(far));
            Assert(Math.Abs(p.Aim.target.X/p.sky.show.light.Width-.46)<.01&&Math.Abs(p.Aim.target.Y/p.sky.show.light.Height-.31)<.01,"cursor conversion");
            p.ReleaseAim(far);
        }
        Assert(p.Aim.Shots==5&&p.Aim.LastChain&&p.Aim.Live==3&&!p.IsMouseCaptured&&
            (here-new Point(p.Left,p.Top)).Length<1,"chain, bounded load, pet stays fixed");
        p.SkyFrame(p.T+.3);p.SkyFrame(p.T+2.4);p.SkyFrame(p.T+5);
        Assert(p.Aim.Live==0,"retired");
        Assert(p.StartAim(tip),"cancel drag");p.ReleaseMouseCapture();LayOutPanel(p.sky);
        Assert(!p.Aim.dragging&&p.Aim.Shots==5,"capture lost without fireworks");
        Assert(p.StartAim(tip),"capture on hide");
        p.Shelve(true);Assert(p.sky==null&&!p.IsMouseCaptured&&!p.isFramed&&p.ShowStrip,"clean hide");
        p.Shelve(false);p.timer.Stop();
        p.portraitWanted=false;p.BeginSky(false,false,null,null,false,true);
        Assert(p.Aim!=null&&!p.isFramed&&p.ShowStrip,"regular interactive");
        var layer=p.sky;p.Close();Assert(!layer.IsVisible,"clean exit");
        File.WriteAllText(Path.Combine(dir,"wish-run.txt"),"PASS wish limits, IME key logic, editor focus, input guard, portrait native layer, settings, restore, auto bypass, drag samples, single, chain, limit, expiry, capture loss, hide, exit");
    }
}
