using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

partial class Pet {
    readonly DrawingGroup workStrip=new DrawingGroup();
    bool ShowStrip{get{return !isFramed&&prefs.shift!=null&&prefs.shift.strip;}}
    double DesignHeight{get{return ShowStrip?346:300;}}
    long workSecond=-1;
    TextBlock amount,remaining,detail,notice;
    ScaleTransform meter;
    TextBox salary,from,to,restAt,backAt;
    CheckBox restBox,stripBox,maskBox;
    readonly Button[] weekdays=new Button[7];
    int selectedDays;
    Schedule draft;
    bool editing;
    void ClearWorkPage(){
        editing=false;draft=null;amount=remaining=detail=notice=null;meter=null;
        salary=from=to=restAt=backAt=null;restBox=stripBox=maskBox=null;
        Array.Clear(weekdays,0,7);workSecond=-1;
    }
    void WorkTick(DateTime now){
        if(!ShowStrip&&amount==null)return;
        long tick=now.Ticks/TimeSpan.TicksPerSecond;
        if(tick==workSecond)return;
        workSecond=tick;
        if(ShowStrip)using(var g=workStrip.Open())DrawStrip(g,prefs.shift.At(now));
        if(amount==null)return;
        if(draft==null){
            amount.Text="—";remaining.Text="请检查班次";detail.Text="之前保存的设置保持不变";meter.ScaleX=0;return;
        }
        var s=draft.At(now);
        amount.Text=s.money;remaining.Text=s.caption+"   "+s.timer;detail.Text=s.detail;
        meter.ScaleX=s.ratio;
    }
    static void StripText(DrawingContext dc,string value,double x,double y,double size,string color,bool bold){
        var f=new FormattedText(value,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,bold?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal),
            size,(Brush)new BrushConverter().ConvertFromString(color),1);
        dc.DrawText(f,new Point(x,y));
    }
    static void DrawStrip(DrawingContext dc,Schedule.Snapshot s){
        var brown=new SolidColorBrush(Color.FromArgb(247,53,39,31));
        var gold=new SolidColorBrush(Color.FromRgb(255,184,100));
        dc.DrawRoundedRectangle(brown,null,new Rect(8,301,324,43),12,12);
        StripText(dc,s.caption,20,310,12,"#FFE5C4",false);
        StripText(dc,s.timer,65,306,s.timer.Length>8?14:18,"#FFFFFF",true);
        dc.DrawLine(new Pen(new SolidColorBrush(Color.FromRgb(123,97,79)),1),new Point(171,310),new Point(171,325));
        StripText(dc,s.phase=="休息中"?"休息":s.money=="仅计时"?"班次":"已赚",182,310,12,"#FFE5C4",false);
        StripText(dc,s.money,220,307,s.money.Length>=11?14:17,"#FFBF72",true);
        dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(108,85,68)),null,new Rect(21,333,298,4),2,2);
        if(s.ratio>0)dc.DrawRoundedRectangle(gold,null,new Rect(21,333,298*s.ratio,4),2,2);
    }
    TextBox Field(Panel parent,string caption,string value,int max){
        var stack=new StackPanel{Margin=new Thickness(0,0,7,0)};
        stack.Children.Add(Label(caption,13,muted,true));
        var field=new TextBox{Text=value,MaxLength=max,FontSize=16,FontWeight=FontWeights.SemiBold,Padding=new Thickness(7,2,0,2),
            BorderThickness=new Thickness(0),Background=Brushes.Transparent,Foreground=Paint(dark),VerticalContentAlignment=VerticalAlignment.Center};
        field.GotKeyboardFocus+=delegate{ClearInputs();field.SelectAll();};
        field.TextChanged+=delegate{EditShift();};
        stack.Children.Add(new Border{Child=field,Background=Paint("#FAF6F0"),BorderBrush=Paint("#E8DBCA"),BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(9),Height=37,Margin=new Thickness(0,5,0,0)});
        parent.Children.Add(stack);return field;
    }
    CheckBox SwitchField(Panel row,string text,bool value){
        var box=new CheckBox{Content=text,IsChecked=value,FontSize=13,VerticalAlignment=VerticalAlignment.Center,
            VerticalContentAlignment=VerticalAlignment.Center,Foreground=Paint(dark),Cursor=System.Windows.Input.Cursors.Hand};
        box.Click+=delegate{EditShift();};row.Children.Add(box);return box;
    }
    void WorkPage(){
        var title=(TextBlock)list.Children[0];list.Children.RemoveAt(0);
        var header=new DockPanel();
        var celebrate=new CheckBox{Content="下班自动放烟花",IsChecked=prefs.workSky,Cursor=System.Windows.Input.Cursors.Hand,
            VerticalAlignment=VerticalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center,
            FontSize=14,Foreground=Paint(green),Margin=new Thickness(0,0,8,0),ToolTip="按已保存的班次结束时间播放一场。烟花偏好即时保存。"};
        celebrate.Click+=delegate{
            prefs.workSky=celebrate.IsChecked==true;Remember();
            notice.Text=prefs.workSky?"已开启。按保存后的班次点火，请保持桌宠可见并关闭控制台。":"下班自动烟花已关闭。";
        };
        DockPanel.SetDock(celebrate,Dock.Right);header.Children.Add(celebrate);header.Children.Add(title);
        list.Children.Insert(0,header);
        var a=prefs.shift??new Schedule();
        var card=Rows(20,42,28,12);card.Margin=new Thickness(19,10,19,11);
        list.Children.Add(new Border{CornerRadius=new CornerRadius(17),Background=Paint(dark),Child=card,Margin=new Thickness(0,8,7,12)});
        InCell(card,Label("本班已赚  ·  估算",13,"#F1D9BE"),0);
        var totals=new UniformGrid{Rows=1,Columns=2};
        amount=Label("",29,"#FFBF72",true);totals.Children.Add(amount);
        remaining=Label("",18,paper,true);remaining.HorizontalAlignment=HorizontalAlignment.Right;
        totals.Children.Add(remaining);InCell(card,totals,1);
        detail=Label("",12,"#F1D9BE");InCell(card,detail,2);
        var track=new Border{Height=6,Background=Paint("#715548"),CornerRadius=new CornerRadius(3)};
        meter=new ScaleTransform(0,1);
        track.Child=new Border{Background=Paint(accent),CornerRadius=new CornerRadius(3),RenderTransform=meter};
        InCell(card,track,3);
        var times=new UniformGrid{Rows=1,Margin=new Thickness(0,0,0,13)};list.Children.Add(times);
        salary=Field(times,"日薪（元）",a.cents==0?"":(a.cents/100m).ToString("0.00",CultureInfo.InvariantCulture),9);
        from=Field(times,"上班",Schedule.Hm(a.begin),5);to=Field(times,"下班",Schedule.Hm(a.end),5);
        restAt=Field(times,"休息开始",Schedule.Hm(a.rest),5);backAt=Field(times,"休息结束",Schedule.Hm(a.resume),5);
        var days=new UniformGrid{Rows=1};list.Children.Add(days);selectedDays=a.days;
        for(int i=0;i<7;i++){
            int bit=1<<i;
            weekdays[i]=Btn("周"+"一二三四五六日"[i],()=>{selectedDays^=bit;EditShift();},paper,dark,36);
            days.Children.Add(weekdays[i]);
        }
        var checks=new UniformGrid{Rows=1,Height=36};list.Children.Add(checks);
        restBox=SwitchField(checks,"扣除休息时间",a.pause);
        stripBox=SwitchField(checks,"桌面显示工资条",a.strip);
        maskBox=SwitchField(checks,"隐藏已赚金额",a.mask);
        notice=Label("",13,green);notice.Height=37;list.Children.Add(notice);
        var buttons=new Grid();buttons.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)});
        buttons.ColumnDefinitions.Add(new ColumnDefinition());list.Children.Add(buttons);
        buttons.Children.Add(Btn("保存并启用",()=>{EditShift();if(draft!=null)CommitShift(draft);},accent));
        var off=Btn("停用并清空",()=>CommitShift(null),"#F5EFE7",muted);Grid.SetColumn(off,1);buttons.Children.Add(off);
        Note("日薪留空只计时。下班早于上班按跨夜班计算。日薪由当前 Windows 账户加密保存。");
        editing=true;EditShift();
        notice.Text=prefs.shift==null?"预览中，输入日薪并保存即可启用。":prefs.shift.TemporaryPay?"系统加密不可用，当前日薪仅本次运行有效。":"已启用  ·  修改后请重新保存。";
    }
    void EditShift(){
        if(!editing)return;
        var a=new Schedule{days=selectedDays,pause=restBox.IsChecked==true,strip=stripBox.IsChecked==true,mask=maskBox.IsChecked==true};
        restAt.IsEnabled=backAt.IsEnabled=a.pause;
        for(int i=0;i<7;i++)weekdays[i].Background=Paint((selectedDays&(1<<i))!=0?"#FFE4C4":"#F4F2EF");
        string error=null;
        if(!Schedule.ReadMoney(salary.Text,out a.cents))error="日薪请填 0 到 999999.99 元，最多两位小数。";
        else if(!Schedule.ReadTime(from.Text,out a.begin)||!Schedule.ReadTime(to.Text,out a.end)||a.Span==0)error="请用 24 小时制填写时间，如 09:00。上下班时间不能相同。";
        else if(a.days==0)error="请至少选一个上班日。";
        else if(a.pause&&(!Schedule.ReadTime(restAt.Text,out a.rest)||!Schedule.ReadTime(backAt.Text,out a.resume)||!a.Valid()))
            error="休息要在班次内，结束晚于开始，并留出计薪时间。";
        draft=error==null?a:null;
        notice.Text=error??("预览  ·  每班计薪 "+Schedule.Hm(a.Paid)+"   ·   "+(a.mask||a.cents==0?"每秒更新":"每小时约 ¥ "+(a.cents*.6m/a.Paid).ToString("0.00")));
        workSecond=-1;WorkTick(DateTime.Now);
    }
    void CommitShift(Schedule next){
        StopSky();
        StopFlight();if(next!=null)next.ProtectPay();
        var previous=prefs.shift;prefs.shift=next;
        Remember();SaveChanges();
        if(saveError){prefs.shift=previous;notice.Text="未能写入本机设置，请检查文件权限。";return;}
        Height=Width*DesignHeight/340;InvalidateVisual();ClampToScreen();Remember(true);SaveChanges();
        Page(6);notice.Text=next==null?"已停用，已从本机配置清除日薪和班次。":next.TemporaryPay?"班次已保存，系统加密不可用，日薪仅本次运行有效。":next.strip?"已保存  ·  桌宠下方每秒更新。":"已保存  ·  仅在此页显示。";
    }
}
