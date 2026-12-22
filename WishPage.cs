using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;

partial class Pet {
    // A wish is an in-memory draft only. Do not add this to Preferences,
    // process arguments, the tray, diagnostics or the normal key overlay.
    string wishDraft="喜欢你";
    TextBox wishBox;
    Button wishFire,aimButton,frameButton;
    bool WishFocused {get{return wishBox!=null&&wishBox.IsKeyboardFocusWithin;}}
    void ClearWish(){
        wishBox=null;wishDraft="喜欢你";wishFire=null;aimButton=null;frameButton=null;
    }
    static bool AcceptEnter(Key key,bool repeat,bool composing){
        return key==Key.Return&&!repeat&&!composing;
    }
    void AddWish(){
        var panel=new DockPanel{LastChildFill=true,Margin=new Thickness(0,1,7,0)};
        var name=Label("告白烟花",14,"#8A3942",true);
        name.Margin=new Thickness(12,0,13,0);panel.Children.Add(name);
        var input=wishBox=new TextBox{
            Text=wishDraft,MaxLength=64,IsUndoEnabled=false,AcceptsReturn=false,FontSize=16,
            FontWeight=FontWeights.SemiBold,Padding=new Thickness(9,0,0,0),
            VerticalContentAlignment=VerticalAlignment.Center,VerticalAlignment=VerticalAlignment.Stretch,
            Foreground=Paint("#552735"),Background=Brushes.Transparent,BorderThickness=new Thickness(0),
            ToolTip="输入 1–6 个字，支持姓名和祝福。不会保存。"};
        System.Windows.Automation.AutomationProperties.SetName(input,"烟花祝福，最多六个字");
        var status=Label("",12,"#895258");
        status.Margin=new Thickness(5,0,0,4);status.Height=21;
        var counter=Label("",12,"#9B6A70");counter.Margin=new Thickness(4,0,9,0);
        var launch=wishFire=Btn("点亮爱心",delegate{
            string word,why;if(!WishText.Try(input.Text,out word,out why))return;
            BeginSky(false,false,1.25,word,true);
        },"#A33A50",paper,37);
        launch.Margin=new Thickness(8,0,7,0);launch.Width=105;
        DockPanel.SetDock(launch,Dock.Right);panel.Children.Add(launch);
        var editor=new DockPanel{Height=35};
        DockPanel.SetDock(counter,Dock.Right);editor.Children.Add(counter);editor.Children.Add(input);
        panel.Children.Add(new Border{CornerRadius=new CornerRadius(9),Background=Paint("#FFFFFD"),Child=editor,
            Margin=new Thickness(0,7,0,7)});
        list.Children.Add(new Border{Child=panel,CornerRadius=new CornerRadius(13),Background=Paint("#FBE6E5")});
        list.Children.Add(status);
        Action validate=delegate{
            string word,reason;
            bool ok=WishText.Try(input.Text,out word,out reason);
            wishDraft=input.Text;
            counter.Text=(ok?word.Length:wishDraft.Trim().Length)+" / 6";
            launch.IsEnabled=ok;launch.Opacity=ok?1:.48;
            status.Text=ok?"写下名字或祝福，按回车点火。文字仅本次使用。":reason;
            status.Foreground=Paint(ok?"#805E56":"#A32E3E");
        };
        bool composing=false;
        TextCompositionManager.AddPreviewTextInputStartHandler(input,(o,e)=>{composing=true;});
        TextCompositionManager.AddPreviewTextInputHandler(input,(o,e)=>{composing=false;});
        input.GotKeyboardFocus+=delegate{ClearInputs();b.key=0;input.SelectAll();};
        input.LostKeyboardFocus+=delegate{composing=false;ClearInputs();b.key=0;};
        input.TextChanged+=delegate{validate();};
        input.KeyDown+=(o,e)=>{
            // IME commit events belong to the candidate window.
            if(!AcceptEnter(e.Key,e.IsRepeat,composing))return;
            e.Handled=true;if(launch.IsEnabled)launch.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        };
        validate();
    }
}
