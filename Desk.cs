using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Shapes;
using System.Collections.Generic;

partial class Pet{
    Window desk;
    StackPanel list,menu;
    TextBlock[] stats;
    TextBlock clockText;
    Image preview;
    int page;
    TextBlock live,modeHint;Button demoButton;int activeAct=-1;
    double nextPreview;
    const string dark="#35271F",green="#97502B",paper="#FFFDFA",muted="#79695E",accent="#FFAF5C";
    readonly string[] pages={"小剧场","换装","工位","投喂","温泉","设置","上班","节日","音效"};
    readonly string[] hints={"双击惹它生气，左右摸头能哄好。按住左右摇四下再松手，会头晕。","睡帽和恐龙帽会暂时遮住发型。","空格朝向阿困，鼠标在它的右手边。可在下方切换视角。","选好零食，再决定亲手投喂还是叫外卖。","专注 25 分钟后，阿困会泡 5 分钟温泉。","外观、位置和键盘模式自动保存，跟随窗口仅本次有效。","按本地时间估算，休息时暂停累计。金额仅作展示，不涉及实际转账。","节日装扮临时盖住头饰。换回日常后，原来的搭配会自动回来。","点下方按键试听。音量单独保存，不改变电脑的系统音量。"};
    Brush Paint(string c){return (Brush)new BrushConverter().ConvertFromString(c);}
    TextBlock Label(string text,double size=14,string c=dark,bool bold=false){
        return new TextBlock{Text=text,Foreground=Paint(c),FontSize=size,FontWeight=bold?FontWeights.Bold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
    }
    ControlTemplate template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
    <Border Name='bg' Background='{TemplateBinding Background}' CornerRadius='13' Padding='3' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'>
    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
    <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bg' Property='BorderBrush' Value='#D98849'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='bg' Property='Opacity' Value='.49'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
    Button Btn(string label,Action action,string bg="#EFEDE3",string fg=dark,double h=40){
        var btn=new Button{Content=label,Height=h,Foreground=Paint(fg),FontSize=14,BorderThickness=new Thickness(1),BorderBrush=Brushes.Transparent,FontWeight=FontWeights.SemiBold,Background=Paint(bg),Template=template,Cursor=Cursors.Hand,Margin=new Thickness(0,0,7,8)};
        btn.Click+=delegate{action();};return btn;
    }
    void Add(Canvas c,FrameworkElement e,int x,int y,double width){
        Canvas.SetLeft(e,x);Canvas.SetTop(e,y);e.Width=width;c.Children.Add(e);
    }
    void OpenDesk(){
        if(desk!=null){desk.Activate();return;}
        if(demo>=0)ResetShow();
        var w=desk=new Window{Title="CapyDesk 1.5  ·  阿困的工位",Width=956,Height=625,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,WindowStartupLocation=WindowStartupLocation.CenterScreen,Topmost=true,Owner=this,FontFamily=new FontFamily("Microsoft YaHei UI")};
        double factor=Math.Min(1,Math.Min(SystemParameters.WorkArea.Height/635,SystemParameters.WorkArea.Width/966));
        w.Width*=factor;w.Height*=factor;
        Canvas root=new Canvas{Width=956,Height=625};
        var frame=new Border{Width=956,Height=625,CornerRadius=new CornerRadius(26),Background=Paint(paper),BorderThickness=new Thickness(1),BorderBrush=Paint("#C0BBA7"),Child=root};
        w.Content=new Viewbox{Child=frame};

        Add(root,new Image{Source=Art.parts[1],Height=50},18,11,51);
        Add(root,Label("CapyDesk",23,dark,true),71,22,142);
        menu=new StackPanel{Orientation=Orientation.Horizontal};Add(root,menu,202,19,687);
        Add(root,Btn("×",w.Close,"#F4EFE9",dark,36),890,20,45);
        Add(root,new Border{Background=Paint("#EDE6DF"),Height=1},0,73,956);
        var fill=new LinearGradientBrush(Color.FromRgb(252,236,209),Color.FromRgb(238,202,169),82);
        Add(root,new Border{CornerRadius=new CornerRadius(23),Background=fill,Height=460},24,98,352);
        Add(root,Label("阿困",28,dark,true),48,116,135);
        modeHint=Label("",13,"#795537");Add(root,modeHint,49,159,310);
        var pill=new Border{CornerRadius=new CornerRadius(13),Height=27,Background=Paint("#A9FFFDF9")};
        live=Label("●   发呆中",12,"#815235",true);live.HorizontalAlignment=HorizontalAlignment.Center;pill.Child=live;Add(root,pill,249,124,103);
        preview=new Image{Source=PreviewImage(),Height=284,Stretch=Stretch.Uniform};RenderOptions.SetBitmapScalingMode(preview,BitmapScalingMode.HighQuality);
        Add(root,preview,39,182,322);
        Add(root,new Border{Background=Paint("#B8FFF9EF"),CornerRadius=new CornerRadius(15),Height=62},39,479,322);
        stats=new TextBlock[3];
        for(int i=0;i<3;i++){
            var caption=Label(new[]{"陪伴时长","摸鱼","投喂"}[i],12,"#826348");
            caption.TextAlignment=TextAlignment.Center;
            Add(root,caption,43+105*i,488,103);
            stats[i]=Label("",15,"#54331E",true);stats[i].TextAlignment=TextAlignment.Center;
            Add(root,stats[i],43+105*i,508,103);
        }
        demoButton=Btn("▶    播放 36 秒演示",()=>{if(demo>=0)ResetShow();else Run("demo",36);},dark,paper,39);
        Add(root,demoButton,25,570,248);Add(root,Btn("退出程序",Close,"#F4EFE9",muted,39),274,570,109);
        list=new StackPanel();Add(root,list,407,101,531);
        w.MouseLeftButtonDown+=delegate{if(Mouse.LeftButton==MouseButtonState.Pressed&&Mouse.GetPosition(root).Y<76)w.DragMove();};
        w.KeyDown+=(o,e)=>{if(e.Key==Key.Escape)w.Close();};
        w.Closed+=delegate{ClearWorkPage();soundStatus=null;desk=null;preview=null;menu=null;list=null;stats=null;live=null;clockText=null;demoButton=null;SaveChanges();};
        Page(page);w.Show();
    }
    void RefreshDesk(double t){
        if(t<nextPreview)return;
        nextPreview=t+.16;SoundNote();
        modeHint.Text=page==6&&desk.IsActive?"填写班次时不显示键名":!listening?"键盘联动已暂停":exact?"正在显示键名  ·  输入密码前请在设置中暂停":"只跟节奏  ·  不显示键名";
        stats[0].Text=(int)(t/60)+" 分钟";
        stats[1].Text=b.slacks+" 次";
        stats[2].Text=b.meals+" 次";
        string state=b.State(t);
        live.Text=saveError?"未能保存":"●  "+(flying?"跳伞中":demo>=0?"放映中":b.Effect(t)!=""?"互动中":focus.phase==2?"泡温泉":state=="play"?"摸鱼中":b.mouseActive?"用鼠标":state=="sleep"?"睡着了":state=="idle"?"发呆中":"上班中");
        demoButton.Content=demo>=0?"■    停止演示    "+Math.Max(0,ShowLength-(int)(t-demo))+" s":"▶    播放 36 秒演示";
        if(clockText!=null)clockText.Text=focus.Label(t);
    }
    void Run(string name,double length){ActionNow(name,length);nextPreview=0;}
    void Section(string s){var x=Label(s,15,dark,true);x.Margin=page==5||page==1||page==2?new Thickness(0,8,0,5):new Thickness(0,18,0,11);list.Children.Add(x);}
    void Note(string s){var x=Label(s,13,muted);x.LineHeight=20;x.Margin=new Thickness(0,4,0,2);list.Children.Add(x);}
    void Choices(string labels,int cols,int active,Action<int> choose,int pictures=0){
        var row=new UniformGrid{Columns=cols};
        string[] options=labels.Split('|');
        for(int j=0;j<options.Length;j++){
            int i=j;
            var choice=Btn(options[i],()=>{if(demo>=0)ResetShow();choose(i);if(desk!=null)Page(page);},i==active?"#FFE8CE":"#F8F5F0",dark,pictures==6?86:pictures>0?81:42);
            if(i==active)choice.BorderBrush=Paint("#DF8B49");
            if(pictures>0){
                var wrap=new StackPanel{Orientation=Orientation.Vertical};
                var pic=new DrawingGroup();
                using(var g=pic.Open())new Art{Viewer=art.Viewer}.Picture(g,pictures,i);
                wrap.Children.Add(new Image{Source=new DrawingImage(pic),Width=pictures==3?124:78,Height=pictures==6?55:49,Margin=new Thickness(0,0,0,2)});
                var caption=Label(options[i],13,dark,true);caption.HorizontalAlignment=HorizontalAlignment.Center;wrap.Children.Add(caption);
                choice.Content=wrap;
            }
            row.Children.Add(choice);
        }
        list.Children.Add(row);
    }
    void Page(int n){
        if(n==6||page==6)ClearInputs();soundStatus=null;ClearWorkPage();page=n;nextPreview=0;clockText=null;menu.Children.Clear();list.Children.Clear();
        foreach(int i in new[]{0,1,2,3,4,6,7,8,5}){
            int j=i;
            var tab=Btn("",()=>Page(j),i==n?"#FCE6CA":paper,dark,39);tab.Width=i==0?83:68;
            var horizontal=new StackPanel{Orientation=Orientation.Horizontal};
            var mark=Label(new[]{"\uE714","\uE790","\uE7F8","\uE7BF","\uE916","\uE713","\uE823","\uE734","\uE767"}[i],16,i==n?green:muted);
            mark.FontFamily=new FontFamily("Segoe MDL2 Assets");mark.Margin=new Thickness(0,0,4,0);horizontal.Children.Add(mark);
            horizontal.Children.Add(Label(pages[i],14,i==n?green:muted,i==n));tab.Content=horizontal;menu.Children.Add(tab);
        }
        list.Children.Add(Label(new[]{"阿困的小剧场","今天怎么穿","布置工位","给阿困加餐","温泉休息室","桌宠设置","上班倒计时","阿困的冬日派对","键鼠音效"}[n],25,dark,true));Note(hints[n]);
        if(n==0){
            Section("动作点播");
            string[] acts={"phone","fruit","stack","angry","sulk","nap","poke","hug","pat","fall","bin","loud"};
            double[] len={5,3,4.4,5,2.4,6,1.4,3,2,1,3,2};
            Choices("手机砸脸|橘子出逃|文件雪崩|辞职出走|小生气|打个盹|戳鼻涕泡|抱住鼠标|摸摸头|掉下窗口|翻回收站|捂住耳朵",4,activeAct,i=>{activeAct=i;Run(acts[i],len[i]);},6);
            Section("水豚家庭");
            Choices("自动加入|独自上班|小水豚作伴",3,prefs.family,i=>{prefs.family=i;b.family=i==2;unlocked=i!=0;Remember();});
            Note("自动加入会在启动 30 分钟后唤来小水豚。");
        }else if(n==1){
            Section("头顶放什么");
            Choices("橘子|西瓜|小黄鸭|咖啡|迷你水豚",5,b.hat,i=>{b.hat=i;ResetShow();Remember();},1);
            Section("今天穿什么");
            Choices("原毛色|西装|睡衣|恐龙服|背带裤",5,b.shirt,i=>{b.shirt=i;ResetShow();Remember();},2);
            Section("发型");
            Choices("原生毛|小呆毛|锅盖头|中分|爆炸头|小卷毛",6,b.hair,i=>{b.hair=i;ResetShow();Remember();});
            Section("一键搭配");
            Choices("早八上班族|海边摸鱼|晚安阿困",3,b.Outfit,i=>{
                b.Dress(i);
                ResetShow();Remember();
            });
            var row=new DockPanel{Margin=new Thickness(0,3,0,0)};
            var play=Btn("▶   连播 12 秒",()=>Run("outfits",12),dark,paper,35);play.Width=135;DockPanel.SetDock(play,Dock.Right);row.Children.Add(play);row.Children.Add(Label("连播只做预览，结束后保留当前搭配。",13,muted));list.Children.Add(row);
        }else if(n==2){
            Section("键鼠配色");
            Choices("奶油橘子|冰透蓝|流光 RGB|粉色猫爪",2,b.board,i=>{b.board=i;ResetShow();Remember();},3);
            Section("工位场景");
            Choices("透明桌面|办公室|海边|便利店|出租屋",5,b.room,i=>{b.room=i;Remember();},4);
            list.Children.Add(Btn("▶   预览新版动作  ·  22 秒",()=>Run("features",22),accent));
            Choices("朝向阿困  ·  默认|朝向屏幕",2,art.Viewer?1:0,i=>{prefs.viewer=art.Viewer=i==1;Remember();});
        }else if(n==3){
            Section("选择一份零食");
            Choices("珍珠奶茶|西瓜|咖啡|橘子|泡面|神秘快递",3,b.food,i=>b.food=i,5);
            Section("送到工位");
            Choices("亲手投喂|叫份外卖",2,1,i=>{Run(i==0?"feed":"delivery",i==0?3.2:5.75);});
            Note(prefs.quiet?"安静陪伴已关闭自动外卖。仍可手动投喂。":"空闲时每 10 分钟随机配送一次。手选神秘快递可以随机换装。");
        }else if(n==4){
            Section("已完成 "+focus.rounds+" 轮专注");
            clockText=Label(focus.Label(T),32,green,true);clockText.Margin=new Thickness(0,10,0,24);list.Children.Add(clockText);
            Choices("开始 25 分钟|直接泡 5 分钟|停止计时",3,focus.phase-1,i=>{ResetShow();if(i==0)focus.Start(T);else if(i==1)focus.Bath(T);else focus.phase=0;});
            list.Children.Add(Btn("先试泡 10 秒",()=>Run("bath",10),accent));
            Note("点击水面会溅起水花。泡汤时保留当前计时，结束后自动返回工位。");
            list.Children.Add(new Image{Source=Art.snacks[4],Height=150});
        }else if(n==8){SoundPage();}else if(n==7){HolidayPage();}else if(n==6){WorkPage();}else{
            Section("键鼠联动");
            Choices("暂停联动|只跟节奏|显示键名",3,!listening?0:exact?2:1,SetMode);
            Note("默认显示键名。输入密码或录屏前请切换为「只跟节奏」或暂停。");
            Section("桌面互动");
            Choices("固定位置|跟随窗口|回到主屏",3,follow?1:0,i=>{if(i==2)GoHome();else Follow(i==1);});
            Section("陪伴方式");
            Choices("日常互动|安静陪伴",2,prefs.quiet?1:0,i=>{prefs.quiet=i==1;nextMeal=T+600;Remember();});
            Note("安静陪伴会关闭自动外卖、小水豚自动加入和悬停彩蛋。");
            Section("桌宠大小与动画");
            var row=new DockPanel();
            var sizeText=Label(((int)Width)+" px",13,green,true);sizeText.Width=65;
            DockPanel.SetDock(sizeText,Dock.Right);row.Children.Add(sizeText);
            var slider=new Slider{Minimum=238,Maximum=560,Value=Width,Margin=new Thickness(0,4,16,3)};
            slider.ValueChanged+=delegate{SizeTo(slider.Value);sizeText.Text=((int)Width)+" px";};
            row.Children.Add(slider);list.Children.Add(row);
            var opts=new UniformGrid{Rows=1,Margin=new Thickness(0,10,0,0)};
            opts.Children.Add(Btn(prefs.savePower?"节能 · 开":"节能模式  ·  关",()=>{prefs.savePower=!prefs.savePower;Remember();Page(5);},prefs.savePower?"#FFE8CE":"#F8F5F0"));
            var mouseBtn=Btn("鼠标 · "+MouseStatus,ToggleMouse,b.mouseEnabled?"#FFE8CE":"#F8F5F0");
            mouseBtn.IsEnabled=listening;opts.Children.Add(mouseBtn);
            if(tray!=null||testing)opts.Children.Add(Btn("隐藏到托盘",()=>Shelve(true),"#F8F5F0"));
            opts.Children.Add(Btn("恢复默认",()=>{ResetPreferences();Page(5);},"#F8F5F0"));
            list.Children.Add(opts);
        }
        PaintFrame(T);
        RefreshDesk(T);
    }
}
