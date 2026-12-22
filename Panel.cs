using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Shapes;

// Keep both panes alive while resizing. In particular, an unfinished shift
// must never be reconstructed from the last saved schedule during a drag.
partial class Pet {
    [StructLayout(LayoutKind.Sequential)]
    struct PanelBounds {
        public System.Drawing.Point reserved,maximum,origin,minTrack,maxTrack;
    }
    // The stock maximized borderless window can extend under the taskbar.
    // These values are monitor-relative device pixels, even on a left screen.
    static IntPtr PanelLimits(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled){
        if(msg==0x0024){ // WM_GETMINMAXINFO
            var screen=System.Windows.Forms.Screen.FromHandle(hwnd);
            var a=screen.WorkingArea;
            var limits=(PanelBounds)Marshal.PtrToStructure(lp,typeof(PanelBounds));
            limits.origin=new System.Drawing.Point(a.Left-screen.Bounds.Left,a.Top-screen.Bounds.Top);
            limits.maximum=new System.Drawing.Point(a.Width,a.Height);
            Marshal.StructureToPtr(limits,lp,false);
            handled=true;
        }
        return IntPtr.Zero;
    }
    const double NormalW=956, NormalH=625, CompactW=760, CompactH=420;
    static Size PanelSize(double width,double height,Rect area){
        return new Size(Math.Min(area.Width,Math.Max(CompactW,width>0?width:NormalW)),
                        Math.Min(area.Height,Math.Max(CompactH,height>0?height:NormalH)));
    }
    void PlacePanel(bool center){
        Window w=desk;
        if(w==null)return;
        Rect a=WorkArea(w.IsVisible?w:this);
        if(a.IsEmpty)a=SystemParameters.WorkArea;
        Size size=PanelSize(prefs.panelWidth,prefs.panelHeight,a);
        w.MinWidth=Math.Min(CompactW,a.Width); w.MinHeight=Math.Min(CompactH,a.Height);
        if(w.WindowState!=WindowState.Normal)return;
        Point pos=center?new Point(a.Left+(a.Width-size.Width)/2,a.Top+(a.Height-size.Height)/2)
                        :SafePosition(new Point(w.Left,w.Top),size,a);
        w.Width=size.Width;w.Height=size.Height;w.Left=pos.X;w.Top=pos.Y;
    }
    void ResetPanel(){
        if(desk==null)return;
        desk.WindowState=WindowState.Normal;
        prefs.panelWidth=prefs.panelHeight=0;
        PlacePanel(true);
    }
    static void InCell(Grid grid,FrameworkElement child,int row,int col=0){
        Grid.SetColumn(child,col);Grid.SetRow(child,row);grid.Children.Add(child);
    }
    static Grid Rows(params double[] sizes){
        var grid=new Grid();
        foreach(double h in sizes)grid.RowDefinitions.Add(new RowDefinition{
            Height=h<0?new GridLength(1,GridUnitType.Star):new GridLength(h)});
        return grid;
    }
    Button TitleButton(string glyph,string name,Action action){
        var btn=Btn(glyph,action,"#F6F1EB",dark,33);
        btn.FontFamily=new FontFamily("Segoe MDL2 Assets");btn.FontSize=13;
        btn.Width=35;btn.Margin=new Thickness(5,0,0,0);btn.ToolTip=name;
        System.Windows.Automation.AutomationProperties.SetName(btn,name);
        return btn;
    }
    FrameworkElement Header(Window w,Border frame){
        var row=new DockPanel{Margin=new Thickness(15,0,16,0)};
        var icon=new Image{Source=Art.parts[1],Width=47,Height=47};
        row.Children.Add(icon);
        var brand=Label("CapyDesk",21,dark,true);
        brand.Margin=new Thickness(4,0,0,0);
        brand.ToolTip="拖动标题区移动窗口，双击最大化或还原";
        row.Children.Add(brand);
        var close=TitleButton("\uE8BB","关闭控制台",w.Close);
        DockPanel.SetDock(close,Dock.Right);row.Children.Add(close);
        var zoom=TitleButton("\uE922","最大化",delegate{
            w.WindowState=w.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
        });
        DockPanel.SetDock(zoom,Dock.Right);row.Children.Add(zoom);
        w.StateChanged+=delegate{
            bool full=w.WindowState==WindowState.Maximized;
            zoom.Content=full?"\uE923":"\uE922";zoom.ToolTip=full?"还原":"最大化";
            System.Windows.Automation.AutomationProperties.SetName(zoom,(string)zoom.ToolTip);
            frame.CornerRadius=new CornerRadius(full?0:18);
        };
        menu=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
        row.Children.Add(menu);
        // Let Windows handle dragging, snapping and double-clicking the caption.
        foreach(UIElement e in new UIElement[]{close,zoom,menu})WindowChrome.SetIsHitTestVisibleInChrome(e,true);
        return new Border{Child=row,BorderBrush=Paint("#EDE6DF"),BorderThickness=new Thickness(0,0,0,1)};
    }
    Grid Companion(){
        var pane=Rows(-1,52);
        var fill=new LinearGradientBrush(Color.FromRgb(252,236,209),Color.FromRgb(238,202,169),82);
        var card=Rows(44,25,-1,60);card.Margin=new Thickness(15,10,15,14);
        InCell(pane,new Border{Background=fill,CornerRadius=new CornerRadius(22),Child=card},0);
        var name=Label("阿困",27,dark,true);name.Margin=new Thickness(6,0,0,0);
        InCell(card,name,0);
        live=Label("●   发呆中",12,"#815235",true);live.HorizontalAlignment=HorizontalAlignment.Center;
        InCell(card,new Border{Background=Paint("#ABFFFDF9"),Child=live,CornerRadius=new CornerRadius(14),
            Width=102,Height=27,HorizontalAlignment=HorizontalAlignment.Right},0);
        modeHint=Label("",13,"#795537");modeHint.Margin=new Thickness(6,0,0,0);InCell(card,modeHint,1);
        preview=new Image{Source=PreviewImage(),Stretch=Stretch.Uniform,Margin=new Thickness(0,1,0,6)};
        RenderOptions.SetBitmapScalingMode(preview,BitmapScalingMode.HighQuality);
        InCell(card,preview,2);
        var info=new UniformGrid{Rows=1,Margin=new Thickness(1,0,1,0)};
        stats=new TextBlock[3];
        for(int i=0;i<3;i++){
            var pair=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            var caption=Label(new[]{"陪伴时长","摸鱼","投喂"}[i],12,"#826348");
            stats[i]=Label("",15,"#54331E",true);
            stats[i].Margin=new Thickness(0,2,0,0);
            stats[i].TextAlignment=caption.TextAlignment=TextAlignment.Center;
            pair.Children.Add(caption);pair.Children.Add(stats[i]);info.Children.Add(pair);
        }
        InCell(card,new Border{Child=info,Background=Paint("#B8FFF9EF"),CornerRadius=new CornerRadius(14)},3);
        var actions=new DockPanel{Margin=new Thickness(0,12,0,0)};
        var quit=Btn("退出程序",Close,"#F4EFE9",muted,40);
        quit.Width=104;quit.Margin=new Thickness(0);DockPanel.SetDock(quit,Dock.Right);
        actions.Children.Add(quit);
        demoButton=Btn("▶    播放 36 秒演示",()=>{if(demo>=0)ResetShow();else Run("demo",36);},dark,paper,40);
        demoButton.Margin=new Thickness(0,0,8,0);actions.Children.Add(demoButton);
        InCell(pane,actions,1);return pane;
    }
    void OpenDesk(){
        if(sky!=null&&desk==null){partyPage=false;page=7;}
        if(desk!=null){
            if(desk.WindowState==WindowState.Minimized)desk.WindowState=WindowState.Normal;
            desk.Activate();return;
        }
        if(demo>=0)ResetShow();
        var w=desk=new Window{Title="CapyDesk 1.9  ·  阿困的工位",WindowStyle=WindowStyle.None,
            ResizeMode=ResizeMode.CanResize,AllowsTransparency=true,Background=Brushes.Transparent,
            Topmost=true,Owner=this,FontFamily=new FontFamily("Microsoft YaHei UI")};
        PlacePanel(true);
        w.SourceInitialized+=delegate{
            ((HwndSource)PresentationSource.FromVisual(w)).AddHook(PanelLimits);
        };
        var chrome=new WindowChrome{ResizeBorderThickness=new Thickness(8),GlassFrameThickness=new Thickness(0),
            CornerRadius=new CornerRadius(0),CaptionHeight=62,UseAeroCaptionButtons=false};
        WindowChrome.SetWindowChrome(w,chrome);
        var frame=new Border{CornerRadius=new CornerRadius(18),Background=Paint(paper),
            BorderThickness=new Thickness(1),BorderBrush=Paint("#C0BBA7")};
        var layout=Rows(71,-1);frame.Child=layout;
        InCell(layout,Header(w,frame),0);
        var panes=new Grid{Margin=new Thickness(24,20,17,17)};
        panes.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(39,GridUnitType.Star)});
        panes.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(27)});
        panes.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(61,GridUnitType.Star)});
        InCell(layout,panes,1);
        InCell(panes,Companion(),0);
        list=new StackPanel();
        pageScroll=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=false};
        InCell(panes,pageScroll,0,2);
        var grip=new Border{Width=22,Height=22,Background=Brushes.Transparent,HorizontalAlignment=HorizontalAlignment.Right,
            VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,4,4),Cursor=Cursors.SizeNWSE,
            ToolTip="拖动调整窗口大小",Child=new Path{Data=Geometry.Parse("M4 17 L17 4 M10 17 L17 10"),
            Stroke=Paint("#B59C85"),StrokeThickness=1.6,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round}};
        WindowChrome.SetResizeGripDirection(grip,ResizeGripDirection.BottomRight);InCell(layout,grip,1);
        var scale=new ScaleTransform();layout.LayoutTransform=scale;
        w.Content=frame;
        w.StateChanged+=delegate{grip.Visibility=w.WindowState==WindowState.Normal?Visibility.Visible:Visibility.Collapsed;};
        w.SizeChanged+=delegate{
            if(w.WindowState==WindowState.Minimized)return;
            double factor=Math.Min((w.ActualWidth-2)/(NormalW-2),Math.Max(1,(w.ActualHeight-2)/(NormalH-2)));
            factor=Math.Max(.1,Math.Min(factor,(w.ActualHeight-2)/(CompactH-2)));
            scale.ScaleX=scale.ScaleY=factor;
            chrome.CaptionHeight=Math.Max(0,71*factor-8);
            if(w.IsLoaded&&w.WindowState==WindowState.Normal){
                prefs.panelWidth=(int)Math.Round(w.ActualWidth);prefs.panelHeight=(int)Math.Round(w.ActualHeight);
                Remember();
            }
        };
        w.KeyDown+=(o,e)=>{if(e.Key==Key.Escape)w.Close();};
        w.Closed+=delegate{
            ClearWish();
            ClearWorkPage();ClearSoundControls();desk=null;preview=null;menu=null;list=null;pageScroll=null;
            stats=null;live=null;clockText=null;demoButton=null;modeHint=null;petSize=null;SaveChanges();
        };
        Page(page);w.Show();
    }
}
