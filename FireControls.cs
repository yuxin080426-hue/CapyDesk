using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Automation;

partial class Pet {
    static readonly string[] fireStyles={"真实烟花","浪漫梦幻","可爱治愈"};
    Button fireToggle,firePreview;
    Slider fireLevel;
    TextBlock fireStatus;

    void ClearSoundControls(){
        fireToggle=firePreview=null;fireLevel=null;
        fireStatus=soundStatus=null;
    }
    void SaveSkySound(){
        Remember();UpdateSkyAudio();RefreshSoundControls();
    }
    void RefreshSoundControls(){
        if(fireStatus==null)return;
        bool silent=prefs.skyVolume==0;
        firePreview.IsEnabled=!silent;
        firePreview.Opacity=silent?.48:1;
        string text=SkyAudioStatus;
        if(silent)text="烟花音量为 0，向右拖动滑块即可试听。";
        if(String.IsNullOrEmpty(text)){
            if(sky!=null&&skyAuto)text=prefs.autoSkyAudio?"自动演出正在使用烟花音效。":"本场为自动演出，请开启自动音效。";
            else if(!prefs.skyAudio)text="手动音效已关闭。试听不会改变开关。";
            else text=page==8?"自动音效只用于定时下班和跨年。":"手动演出有声。自动演出的声音可在「音效」页单独设置。";
        }
        if(fireStatus.Text!=text){fireStatus.Text=text;fireStatus.ToolTip=text;}
    }

    // A real Slider keeps native drag, keyboard, and accessibility behavior.
    static readonly ControlTemplate volumeTrack=(ControlTemplate)XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Slider'>
  <Grid Background='Transparent' Height='28'>
    <Border Name='focus' BorderThickness='1' CornerRadius='7'/>
    <Track Name='PART_Track' Margin='3,0'>
      <Track.DecreaseRepeatButton>
        <RepeatButton Command='Slider.DecreaseLarge' Focusable='False'>
          <RepeatButton.Template>
            <ControlTemplate TargetType='RepeatButton'>
              <Grid Background='Transparent'><Border Height='5' Background='#DE8137' CornerRadius='3'/></Grid>
            </ControlTemplate>
          </RepeatButton.Template>
        </RepeatButton>
      </Track.DecreaseRepeatButton>
      <Track.Thumb>
        <Thumb Width='16'>
          <Thumb.Template>
            <ControlTemplate TargetType='Thumb'>
              <Grid Background='Transparent'><Ellipse Height='16' Fill='#FFFCF6' Stroke='#B65D26' StrokeThickness='3'/></Grid>
            </ControlTemplate>
          </Thumb.Template>
        </Thumb>
      </Track.Thumb>
      <Track.IncreaseRepeatButton>
        <RepeatButton Command='Slider.IncreaseLarge' Focusable='False'>
          <RepeatButton.Template>
            <ControlTemplate TargetType='RepeatButton'>
              <Grid Background='Transparent'><Border Height='5' Background='#DFD2C3' CornerRadius='3'/></Grid>
            </ControlTemplate>
          </RepeatButton.Template>
        </RepeatButton>
      </Track.IncreaseRepeatButton>
    </Track>
  </Grid>
  <ControlTemplate.Triggers>
    <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='focus' Property='BorderBrush' Value='#E6AB77'/></Trigger>
    <Trigger Property='IsEnabled' Value='False'><Setter TargetName='PART_Track' Property='Opacity' Value='0.42'/></Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>");

    Slider AddVolume(DockPanel parent,string title,int start,Action<int> changed){
        var number=Label(start+"%",14,green,true);
        number.Width=53;number.TextAlignment=TextAlignment.Center;
        DockPanel.SetDock(number,Dock.Right);parent.Children.Add(number);
        var slider=new Slider{Minimum=0,Maximum=100,Value=start,TickFrequency=1,LargeChange=10,
            IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Margin=new Thickness(9,0,3,0),
            VerticalAlignment=VerticalAlignment.Center};
        if(!SystemParameters.HighContrast)slider.Template=volumeTrack;
        AutomationProperties.SetName(slider,title);
        slider.ValueChanged+=delegate{
            int value=(int)Math.Round(slider.Value);
            number.Text=value+"%";changed(value);
        };
        parent.Children.Add(slider);return slider;
    }
    void MarkSoundButton(Button button,bool on){
        button.Background=Paint(on?"#FFE4C4":"#FBF8F4");
        button.BorderBrush=Paint(on?"#D98240":"#EADFD5");
        button.Foreground=Paint(on?"#82401D":muted);
    }
    Button FireSwitch(string label,string hint,Func<bool> read,Action<bool> write){
        var button=Btn("",delegate{},"#FBF8F4",dark,33);
        button.ToolTip=hint;button.FontSize=13;button.Margin=new Thickness(3,0,3,0);
        Action mark=delegate{
            bool on=read();
            button.Content=label+"  "+(on?"开":"关");
            MarkSoundButton(button,on);
        };
        button.Click+=delegate{write(!read());mark();SaveSkySound();};
        mark();return button;
    }
    Button ShowSoundSwitch(bool automatic){
        return automatic?
            FireSwitch("自动音效","仅影响定时触发的下班和跨年烟花，不改变自动播放设置。",
                ()=>prefs.autoSkyAudio,value=>prefs.autoSkyAudio=value):
            FireSwitch("手动音效","控制手动点火、告白和拖橘子的声音。",
                ()=>prefs.skyAudio,value=>prefs.skyAudio=value);
    }
    UniformGrid SoundChoices(string[] labels,int active,Action<int> change){
        var grid=new UniformGrid{Rows=1};
        var buttons=new Button[labels.Length];
        for(int i=0;i<labels.Length;i++){
            int option=i;
            var button=buttons[i]=Btn(labels[i],delegate{
                for(int j=0;j<buttons.Length;j++)MarkSoundButton(buttons[j],j==option);
                change(option);
            },"#FBF8F4",dark,33);
            MarkSoundButton(button,i==active);
            button.Margin=new Thickness(3,0,3,0);grid.Children.Add(button);
        }
        return grid;
    }
    void FireControls(bool compact){
        var box=new StackPanel();
        var line=new DockPanel{Height=34,Margin=new Thickness(3,0,3,0)};
        if(compact){
            fireToggle=ShowSoundSwitch(sky!=null&&skyAuto);
            fireToggle.Width=108;fireToggle.Margin=new Thickness(0);
            line.Children.Add(fireToggle);
        }else{
            var label=Label("烟花音量",15,dark,true);
            label.Width=76;line.Children.Add(label);
        }
        firePreview=Btn(compact?"▶  试听":"▶  试听烟花",delegate{
            PreviewSkySound();RefreshSoundControls();
        },dark,paper,33);
        firePreview.Width=compact?80:114;firePreview.Margin=new Thickness(3,0,0,0);
        firePreview.ToolTip="按当前风格和音量试听一次，不会改变演出开关。";
        DockPanel.SetDock(firePreview,Dock.Right);line.Children.Add(firePreview);
        fireLevel=AddVolume(line,"烟花音量",prefs.skyVolume,value=>{prefs.skyVolume=value;SaveSkySound();});
        box.Children.Add(line);
        if(!compact){
            var tones=SoundChoices(fireStyles,prefs.skyStyle,i=>{prefs.skyStyle=i;SaveSkySound();});
            tones.Margin=new Thickness(0,8,0,8);box.Children.Add(tones);
            var options=new UniformGrid{Rows=1};
            options.Children.Add(fireToggle=ShowSoundSwitch(false));
            options.Children.Add(ShowSoundSwitch(true));
            options.Children.Add(FireSwitch("立体声","烟花在左边绽放时，左边听起来更响。",
                ()=>prefs.skyStereo,value=>prefs.skyStereo=value));
            options.Children.Add(FireSwitch("回声","为烟花保留远处的回响。",
                ()=>prefs.skyEcho,value=>prefs.skyEcho=value));
            box.Children.Add(options);
        }
        var info=new DockPanel{Margin=new Thickness(4,compact?1:6,4,0),Height=20};
        var caption=Label(compact?fireStyles[prefs.skyStyle]:"已启用防爆音",12,green,true);
        caption.Margin=new Thickness(6,0,0,0);DockPanel.SetDock(caption,Dock.Right);
        info.Children.Add(caption);
        fireStatus=Label("",12,muted);
        fireStatus.TextWrapping=TextWrapping.NoWrap;
        fireStatus.TextTrimming=TextTrimming.CharacterEllipsis;info.Children.Add(fireStatus);
        box.Children.Add(info);
        list.Children.Add(new Border{
            Background=Paint("#FFF2DF"),CornerRadius=new CornerRadius(14),Child=box,
            Padding=compact?new Thickness(5,5,5,3):new Thickness(9,11,9,8),
            Margin=compact?new Thickness(0,0,7,7):new Thickness(0,9,7,11)
        });
        RefreshSoundControls();
    }
}
