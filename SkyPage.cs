using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

partial class Pet {
    readonly BitmapSource[] skyCards=new BitmapSource[2];
    string cardYear;
    BitmapSource Cover(bool year){
        int idx=year?1:0;
        string word=year?YearWord(DateTime.Now):"下班啦";
        if(skyCards[idx]!=null&&(!year||word==cardYear))return skyCards[idx];
        if(year)cardYear=word;
        int w=750,h=232;
        var show=new SkyShow(w,h,year,word,false,new Point(.9,.8));
        show.Render(year?1.04:1.18,new Point(0,0));
        var v=new DrawingVisual();
        using(var g=v.RenderOpen()){
            g.DrawRectangle(new LinearGradientBrush(year?Color.FromRgb(15,23,55):Color.FromRgb(16,39,58),
                year?Color.FromRgb(88,41,66):Color.FromRgb(45,61,73),80),null,new Rect(0,0,w,h+100));
            g.DrawImage(show.light.bitmap,new Rect(0,9,w,h));
            g.DrawRectangle(new LinearGradientBrush(Color.FromArgb(0,8,20,29),Color.FromArgb(218,8,20,29),90),null,new Rect(0,h-29,w,129));
        }
        var bmp=new RenderTargetBitmap(w,h+100,96,96,PixelFormats.Pbgra32);bmp.Render(v);bmp.Freeze();
        skyCards[idx]=bmp;return bmp;
    }
    Button SkyCard(bool year){
        var box=Btn("",()=>BeginSky(year),year?"#281F37":"#142D3D",paper,112);
        var inner=Rows(64,34);
        box.Background=new ImageBrush(Cover(year)){Stretch=Stretch.Fill};
        RenderOptions.SetBitmapScalingMode(box,BitmapScalingMode.HighQuality);
        var text=Label(year?"▶    跨年倒数  ·  "+cardYear:"▶    下班啦  ·  橘子点火",15,"#FFEDD4",true);
        text.HorizontalAlignment=HorizontalAlignment.Center;InCell(inner,text,1);
        box.Content=inner;return box;
    }
    Button SkyOption(string name,bool value,Action changed){
        var btn=Btn(name+"    "+(value?"已开启":"已关闭"),()=>{
            changed();Remember();Page(7);
        },value?"#FFE8CE":"#F6F2EC",value?green:muted,39);
        if(value)btn.BorderBrush=Paint("#D98D4B");
        return btn;
    }
    void SkyPage(){
        var top=(TextBlock)list.Children[0];
        list.Children.Remove(top);
        var row=new DockPanel();
        var swap=Btn(partyPage?"返回桌面烟花":"节日装扮与跳伞",()=>{partyPage=!partyPage;pageScroll.ScrollToTop();Page(7);},"#F6F0E8",green,34);
        swap.Width=144;swap.Margin=new Thickness(0,0,7,0);
        DockPanel.SetDock(swap,Dock.Right);row.Children.Add(swap);row.Children.Add(top);list.Children.Insert(0,row);
        if(partyPage){HolidayPage();return;}
        var cards=new UniformGrid{Rows=1,Margin=new Thickness(0,10,0,0)};
        cards.Children.Add(SkyCard(false));cards.Children.Add(SkyCard(true));list.Children.Add(cards);
        if(sky!=null){
            list.Children.Add(Btn("■    停止当前烟花",StopSky,dark,paper,41));
            Note(Aim!=null?"从头顶拖出橘子，在想放烟花的位置松手。拖得越远，烟花越多。":"演出中仍能操作桌面。点阿困可立即停止，也可使用托盘菜单。");
            return;
        }
        if(skyError!="")Note(skyError);
        AddWish();
        var actions=new UniformGrid{Rows=1};
        aimButton=Btn("拖橘子点火",()=>BeginSky(false,false,null,null,false,true),"#FFDFAB",dark,38);
        aimButton.ToolTip="进入后拖动头顶橘子，短拖一朵，长拖一串。点身体退出。";
        actions.Children.Add(aimButton);
        frameButton=Btn(portraitWanted?"竖屏取景  9∶16   ·   开":"竖屏取景  9∶16   ·   关",delegate{
            portraitWanted=!portraitWanted;Page(7);
        },portraitWanted?"#D8ECE0":"#F6F2EC",portraitWanted?"#28553F":dark,38);
        frameButton.ToolTip="仅手动演出。阿困临时居中，隐藏键名和工资条，结束后还原。";
        actions.Children.Add(frameButton);list.Children.Add(actions);
        Choices("一场 20 秒|连放 1 分钟|持续播放",3,prefs.skyLength,i=>{prefs.skyLength=i;Remember();});
        var options=new UniformGrid{Columns=2};
        options.Children.Add(SkyOption("下班自动放",prefs.workSky,()=>prefs.workSky=!prefs.workSky));
        options.Children.Add(SkyOption("跨年自动放",prefs.newYearSky,()=>prefs.newYearSky=!prefs.newYearSky));
        options.Children.Add(SkyOption("烟花音效",prefs.skyAudio,()=>prefs.skyAudio=!prefs.skyAudio));
        options.Children.Add(SkyOption("桌面压暗",!prefs.clearSky,()=>prefs.clearSky=!prefs.clearSky));
        list.Children.Add(options);
        Note(prefs.quiet?"安静陪伴中，仅手动点火。":
            prefs.workSky&&prefs.shift==null?"先在「上班」页保存班次，才能在下班时自动放烟花。":
            portraitWanted?"竖屏取景仅用于手动演出，期间隐藏键名和工资条，结束后还原。":"点阿困可停止。拖橘子模式可反复点火，不受播放时长限制。");

    }
}
