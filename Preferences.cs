using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows;
using System.Windows.Media;
using Forms=System.Windows.Forms;

// Explicit allowlist. No raw input, transient actions, counters or filenames belong here.
[DataContract]
sealed class Preferences {
    [DataMember] public int version=1;
    [DataMember] public int hair,hat,shirt,board,room,family;
    [DataMember] public bool viewer,noChute;
    [DataMember] public int holiday;
    [DataMember] public Schedule shift;
    [DataMember] public int width=374;
    [DataMember] public int tapLevel=36,clickLevel=31;
    [DataMember] public bool muteTyping,muteClicks,softSound;
    [OnDeserializing] void AudioDefaults(StreamingContext state){tapLevel=36;clickLevel=31;}
    [DataMember] public bool placed,paused,mouseOff,rhythmOnly,quiet,savePower;
    [DataMember] public double x,y;
    static int Within(int v,int n){return v<0||v>=n?0:v;}
    public void Normalize(){
        if(tapLevel<0||tapLevel>100)tapLevel=36;
        if(clickLevel<0||clickLevel>100)clickLevel=31;
        if(width<238||width>560)width=374;
        if(!(Math.Abs(x)<100000&&Math.Abs(y)<100000)){placed=false;x=y=0;}
        if(shift!=null&&!shift.Valid())shift=null;
        holiday=Within(holiday,4);hair=Within(hair,6);hat=Within(hat,5);shirt=Within(shirt,5);board=Within(board,4);
        room=Within(room,5);family=Within(family,3);
    }
    static bool ConfigError(Exception e){
        return e is System.Security.Cryptography.CryptographicException||e is IOException||e is UnauthorizedAccessException||e is SerializationException||
            e is System.Xml.XmlException||e is FormatException||e is OverflowException||e is System.Security.SecurityException;
    }
    public static Preferences Load(string path){
        try{
            if(File.Exists(path)&&new FileInfo(path).Length<=4096){
                using(var file=File.OpenRead(path)){
                    var p=new DataContractJsonSerializer(typeof(Preferences)).ReadObject(file) as Preferences;
                    if(p!=null&&p.version==1){p.Normalize();return p;}
                }
            }
        }catch(Exception e){if(!ConfigError(e))throw;}
        return new Preferences();
    }
    public bool Store(string path){
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp=path+".tmp";
            using(var file=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){
                new DataContractJsonSerializer(typeof(Preferences)).WriteObject(file,this);
                file.Flush(true);
            }
            if(File.Exists(path))File.Replace(tmp,path,null);
            else File.Move(tmp,path);
            return true;
        }catch(Exception e){if(!ConfigError(e))throw;return false;}
    }
}

partial class Pet {
    readonly string prefsPath;
    Preferences prefs;
    bool dirty,saveError;
    double saveAfter;
    Point fixedPlace;
    void RestorePreferences(){
        prefs=Preferences.Load(prefsPath);art.Viewer=prefs.viewer;
        b.hair=prefs.hair;b.hat=prefs.hat;b.shirt=prefs.shirt;b.board=prefs.board;b.room=prefs.room;
        b.family=prefs.family==2;unlocked=prefs.family!=0;
        Width=prefs.width;Height=Width*DesignHeight/340;
        if(prefs.placed){Left=prefs.x;Top=prefs.y;ClampToScreen();}
        else Home();
        fixedPlace=new Point(Left,Top);
    }
    void Remember(bool location=false){
        if(location&&!follow){fixedPlace=new Point(Left,Top);prefs.placed=true;}
        prefs.hair=b.hair;prefs.hat=b.hat;prefs.shirt=b.shirt;prefs.board=b.board;prefs.room=b.room;
        prefs.width=(int)Math.Round(Width);
        prefs.x=fixedPlace.X;prefs.y=fixedPlace.Y;
        dirty=true;saveAfter=T+.45;
    }
    void SaveChanges(){
        if(!dirty)return;
        saveError=!prefs.Store(prefsPath);dirty=false;
        if(saveError&&desk!=null)live.Text="未能保存";
    }
    static Point SafePosition(Point origin,Size size,Rect area){
        return new Point(Math.Max(area.Left,Math.Min(origin.X,area.Right-size.Width)),
                         Math.Max(area.Top,Math.Min(origin.Y,area.Bottom-size.Height)));
    }
    Rect WorkArea(){
        var source=PresentationSource.FromVisual(this);
        var view=source==null?Matrix.Identity:source.CompositionTarget.TransformFromDevice;
        var area=SystemParameters.WorkArea;
        var center=new Point(Left+Width/2,Top+Height/2);
        bool found=false;
        foreach(var screen in Forms.Screen.AllScreens){
            var r=screen.WorkingArea;
            var bounds=screen.Bounds;
            if(!new Rect(view.Transform(new Point(bounds.Left,bounds.Top)),view.Transform(new Point(bounds.Right,bounds.Bottom))).Contains(center))continue;
            area=new Rect(view.Transform(new Point(r.Left,r.Top)),view.Transform(new Point(r.Right,r.Bottom)));found=true;break;
        }
        return found?area:Rect.Empty;
    }
    void ClampToScreen(){
        var area=WorkArea();if(area.IsEmpty){Home();return;}
        var pos=SafePosition(new Point(Left,Top),new Size(Width,Height),area);
        Left=pos.X;Top=pos.Y;
    }
    void SizeTo(double width){
        StopFlight();
        double right=Left+Width,bottom=Top+Height;
        Width=Math.Round(width);Height=Width*DesignHeight/340;
        Left=right-Width;Top=bottom-Height;ClampToScreen();Remember(true);
    }
    void Follow(bool enabled){
        StopFlight();
        if(enabled&&!follow)fixedPlace=new Point(Left,Top);
        follow=enabled;tracked=IntPtr.Zero;
        if(!enabled){Left=fixedPlace.X;Top=fixedPlace.Y;ClampToScreen();}
    }
    void GoHome(){
        Follow(false);Home();Remember(true);
    }
    void ResetPreferences(){
        StopFlight();
        prefs=new Preferences();art.Viewer=false;b=new Brain{start=T};unlocked=false;activeAct=-1;
        Width=374;Height=330;GoHome();ResetShow();nextMeal=T+600;
        SetMode(2);ConfigureMouse();
        Remember(true);SaveChanges();
    }
}
