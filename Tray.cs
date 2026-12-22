using System;
using System.Windows;
using System.Threading;
using System.Windows.Threading;
using System.Drawing;
using Forms=System.Windows.Forms;

partial class Pet {
    Forms.NotifyIcon tray;
    Forms.ContextMenuStrip quick;
    Forms.ToolStripMenuItem hideItem,mouseItem,keyboardItem,focusItem,quietItem;
    Icon trayImage;
    bool initialized,shut,shelved;
    Forms.ToolStripMenuItem TrayCommand(string name,Action action){
        var item=new Forms.ToolStripMenuItem(name);
        item.Click+=delegate{Dispatcher.BeginInvoke(DispatcherPriority.Normal,new Action(delegate{if(!shut)action();}));};
        quick.Items.Add(item);return item;
    }
    void InstallTray(){
        try{
            trayImage=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
            if(trayImage==null)return;
            quick=new Forms.ContextMenuStrip();
            TrayCommand("打开阿困的工位",Reveal);
            var fireworks=TrayCommand("桌面烟花",()=>{if(sky!=null)StopSky();else{Shelve(false);partyPage=false;OpenDesk();Page(7);}});
            hideItem=TrayCommand("隐藏桌宠",()=>Shelve(!shelved));
            TrayCommand("回到主屏右下角",()=>{Shelve(false);GoHome();RefreshPage();});
            quick.Items.Add(new Forms.ToolStripSeparator());
            keyboardItem=TrayCommand("暂停键鼠联动",()=>{SetMode(!listening?(prefs.rhythmOnly?1:2):0);RefreshPage();});
            mouseItem=TrayCommand("鼠标联动",ToggleMouse);
            quietItem=TrayCommand("安静陪伴",()=>{prefs.quiet=!prefs.quiet;Remember();RefreshPage();});
            focusItem=TrayCommand("开始专注",()=>{if(focus.phase==0){focus.Start(T);ResetShow();}else focus.phase=0;RefreshPage();});
            quick.Items.Add(new Forms.ToolStripSeparator());
            TrayCommand("退出 CapyDesk",Close);
            quick.Opening+=delegate{
                fireworks.Text=sky!=null?"停止桌面烟花":"桌面烟花";
                hideItem.Text=shelved?"显示桌宠":"隐藏桌宠";
                keyboardItem.Enabled=!shelved;
                mouseItem.Enabled=listening&&!shelved;mouseItem.Checked=b.mouseEnabled;
                keyboardItem.Text=!listening?"恢复键鼠联动":"暂停键鼠联动";
                quietItem.Checked=prefs.quiet;
                focusItem.Text=focus.phase==0?"开始 25 分钟专注":"结束计时 · "+focus.Label(T);
            };
            tray=new Forms.NotifyIcon{Icon=trayImage,Text="CapyDesk · 阿困",ContextMenuStrip=quick};
            tray.MouseClick+=(sender,e)=>{if(e.Button==Forms.MouseButtons.Left&&!shut)Reveal();};
            tray.Visible=true;
            ShowInTaskbar=false;
        }catch(Exception e){
            if(!(e is System.ComponentModel.Win32Exception||e is ArgumentException||e is InvalidOperationException))throw;
            DisposeTray();ShowInTaskbar=true;
        }
    }
    void DisposeTray(){
        if(tray!=null){tray.Visible=false;tray.Dispose();tray=null;}
        if(quick!=null){quick.Dispose();quick=null;}
        if(trayImage!=null){trayImage.Dispose();trayImage=null;}
    }
    void RefreshPage(){if(desk!=null)Page(page);}
    void SetMode(int mode){
        if(listening!=(mode!=0))Toggle();
        exact=mode==2&&listening;
        if(mode!=0)prefs.rhythmOnly=mode==1;
        prefs.paused=mode==0;
        ClearInputs();Remember();PaintFrame(T);
    }
    void Shelve(bool hidden){
        if(hidden==shelved)return;
        shelved=hidden;
        if(hidden){
            if(desk!=null)desk.Close();
            if(listening)Toggle();
            exact=false;b.key=0;b.icons.Clear();b.stack=0;
            ResetShow();Hide();timer.Interval=TimeSpan.FromSeconds(1);
        }else{
            ResetShow();Show();ClampToScreen();
            if(!prefs.paused&&!listening)Toggle();
            exact=listening&&!prefs.rhythmOnly;
            nextMeal=T+600;timer.Interval=TimeSpan.FromMilliseconds(40);PaintFrame(T);
        }
    }
    void Reveal(){
        if(shut)return;
        Shelve(false);WindowState=WindowState.Normal;ClampToScreen();OpenDesk();
    }
    void Startup(){
        if(initialized)return;
        initialized=true;
        RestorePreferences();
        if(!testing){
            InstallTray();
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=OnDisplayChange;
        }
        if(!prefs.paused)Toggle();
        exact=listening&&!prefs.rhythmOnly;
        PaintFrame(T);timer.Start();
        if(!testing&&exact&&tray!=null)
            tray.ShowBalloonTip(4500,"CapyDesk · 键名显示已开启","输入密码或录屏前，可在右键设置中选择「只跟节奏」或暂停。",Forms.ToolTipIcon.Info);
    }
    void OnDisplayChange(object sender,EventArgs e){
        if(shut)return;
        Dispatcher.BeginInvoke(new Action(delegate{if(!shut){StopSky();StopFlight();ClampToScreen();PlacePanel(false);if(!follow)Remember(true);}}));
    }
    void Finish(){
        shut=true;timer.Stop();StopSky();
        if(!testing)Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=OnDisplayChange;
        if(listening)Toggle();
        DisposeTray();audio.Dispose();SaveChanges();
    }
    static int StartSingle(){
        bool created;
        using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\CapyDesk_15_Show",out created)){
            if(!created){signal.Set();return 0;}
            var app=new Application();
            var main=new Pet();
            var listener=ThreadPool.RegisterWaitForSingleObject(signal,(state,timedOut)=>{
                if(!app.Dispatcher.HasShutdownStarted)app.Dispatcher.BeginInvoke(new Action(main.Reveal));
            },null,Timeout.Infinite,false);
            try{return app.Run(main);}
            finally{listener.Unregister(null);}
        }
    }
}
