using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Threading;

partial class Pet {
    [DllImport("user32.dll",EntryPoint="SendMessageW")]
    static extern IntPtr PanelMessage(IntPtr hwnd,uint msg,IntPtr wp,IntPtr lp);
    static int HitPanel(Window w,double x,double y){
        Point p=w.PointToScreen(new Point(x,y));
        return (int)PanelMessage(new WindowInteropHelper(w).Handle,0x84,IntPtr.Zero,
            new IntPtr((((int)p.X)&0xffff)|(((int)p.Y)<<16)));
    }
    static void LayOutPanel(Window w){
        w.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
        w.UpdateLayout();
    }
    static void PanelChecks(string dir){
        string path=Path.Combine(Path.GetFullPath(dir),"panel-"+Guid.NewGuid().ToString("N")+".json");
        File.WriteAllText(path,"{\"version\":1,\"width\":320,\"paused\":true}");
        var p=new Pet(path);p.Show();p.OpenDesk();
        var w=p.desk;LayOutPanel(w);
        Rect area=WorkArea(w);if(area.IsEmpty)area=SystemParameters.WorkArea;
        Size normal=PanelSize(0,0,area);
        Assert(Math.Abs(w.ActualWidth-normal.Width)<2&&Math.Abs(w.ActualHeight-normal.Height)<2&&p.Width==320,"1.5 migration");
        Assert(PanelSize(2550,1400,new Rect(-600,0,600,395))==new Size(600,395),"small display");
        double a=w.ActualWidth,b=w.ActualHeight;
        double[] xs={4,a-4,a/2,7,a-7,a/2,7,a-7};
        double[] ys={b/2,b/2,4,7,7,b-4,b-7,b-7};
        for(int i=0;i<8;i++){
            int hit=HitPanel(w,xs[i],ys[i]);
            Assert(hit==10+i,"border "+i+" hit "+hit);
        }
        Assert(HitPanel(w,55,33)==2,"drag caption");
        Point menu=p.menu.TranslatePoint(new Point(28,35),w);
        Assert(HitPanel(w,menu.X,menu.Y)==1,"tab hit");
        Assert(HitPanel(w,a-16,b-12)==17,"visible corner grip");
        p.Page(6);p.salary.Text="255.55";
        var draftBox=p.salary;
        w.Width=CompactW;w.Height=CompactH;LayOutPanel(w);
        Assert(p.salary==draftBox&&p.salary.Text=="255.55"&&p.draft.cents==25555,"unsaved draft");
        p.Page(5);p.ZoomPet(120);Assert(p.Width==332&&p.petSize.Value==332,"pet size sync");
        p.ZoomPet(5000);Assert(p.Width==560,"zoom upper limit");p.ZoomPet(-6000);Assert(p.Width==238,"zoom lower limit");
        p.SizeTo(320);
        foreach(Size s in new[]{new Size(760,420),new Size(956,625),new Size(1130,460),new Size(794,740),new Size(1220,790)}){
            w.Width=s.Width;w.Height=s.Height;
            for(int i=0;i<9;i++){
                p.Page(i);LayOutPanel(w);
                Assert(p.list.ActualWidth>=499,"content width page "+i+" "+p.list.ActualWidth);
                Assert(p.pageScroll.ScrollableWidth<1&&p.preview.ActualHeight>=95,"panel fit "+s+" "+i);
                Assert(p.menu.ActualWidth>=666,"tabs clipped");
                var end=p.menu.TranslatePoint(new Point(p.menu.ActualWidth,0),w);
                Assert(end.X<w.ActualWidth-65,"overlapping controls");
                if(i==0&&s.Height==420)Assert(p.pageScroll.ScrollableHeight>0,"scroll available");
                if((s.Width==760&&(i==0||i==5))||(s.Width==1220&&i==1)||(s.Width==1130&&i==6)||(s.Width==794&&i==7)){
                    Save((Visual)w.Content,(int)Math.Ceiling(w.ActualWidth),(int)Math.Ceiling(w.ActualHeight),
                         Path.Combine(dir,"size-"+(int)s.Width+"-"+i+".png"));
                }
                p.pageScroll.ScrollToEnd();LayOutPanel(w);
                Assert(p.pageScroll.ScrollableHeight-p.pageScroll.VerticalOffset<1,"scroll to last row");
            }
        }
        Size chosen=PanelSize(805,485,area);
        w.Width=chosen.Width;w.Height=chosen.Height;LayOutPanel(w);
        w.WindowState=WindowState.Maximized;LayOutPanel(w);
        var origin=w.PointToScreen(new Point(0,0));
        var screen=System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(w).Handle);
        File.WriteAllText(Path.Combine(dir,"panel-bounds.txt"),"area "+area+" maximized origin (px) "+origin+" size "+w.ActualWidth+" x "+w.ActualHeight);
        Assert(Math.Abs(origin.X-screen.WorkingArea.Left)<2&&Math.Abs(origin.Y-screen.WorkingArea.Top)<2,"maximized origin");
        Assert(Math.Abs(w.ActualHeight-area.Height)<3&&Math.Abs(w.ActualWidth-area.Width)<3,"maximize to working area");
        Assert(Math.Abs(p.prefs.panelWidth-chosen.Width)<2&&Math.Abs(p.prefs.panelHeight-chosen.Height)<2,"remember normal size");
        w.WindowState=WindowState.Normal;LayOutPanel(w);
        Assert(Math.Abs(w.ActualWidth-chosen.Width)<2&&Math.Abs(w.ActualHeight-chosen.Height)<2,"restore normal size");
        w.Close();p.Close();
        p=new Pet(path);p.Show();p.OpenDesk();w=p.desk;LayOutPanel(w);
        Assert(Math.Abs(w.ActualWidth-chosen.Width)<2&&Math.Abs(w.ActualHeight-chosen.Height)<2&&p.Width==320,"size persistence");
        p.ResetPreferences();LayOutPanel(w);
        Assert(Math.Abs(w.ActualWidth-normal.Width)<2&&Math.Abs(w.ActualHeight-normal.Height)<2,"default panel");
        w.Close();p.Close();
        File.AppendAllText(Path.Combine(dir,"panel-bounds.txt"),Environment.NewLine+"PASS 8 borders, caption, tabs, grip, 45 layouts, scroll, draft, maximize, restore, zoom, persistence, defaults");
    }
}
