using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms=System.Windows.Forms;

// Explicit allowlist. No raw input, transient actions, counters or filenames belong here.
[DataContract]
sealed class Preferences {
    [DataMember] public int version=1;
    [DataMember] public int hair,hat,shirt,board,room,family;
    [DataMember] public bool viewer,noChute;
    [DataMember] public int holiday;
    [DataMember] public int skyLength;
    [DataMember] public bool clearSky,workSky,newYearSky;
    [DataMember] public bool skyAudio=true,autoSkyAudio,skyStereo=true,skyEcho=true;
    [DataMember] public int skyVolume=60,skyStyle;
    [DataMember] public Schedule shift;
    [DataMember] public int width=374;
    [DataMember] public int panelWidth,panelHeight;
    [DataMember] public int tapLevel=36,clickLevel=31;
    [DataMember] public bool muteTyping,muteClicks,softSound;
    // DataContract skips initializers. Set the defaults before loading fields so
    // a saved "false" or volume 0 survives an upgrade from an earlier version.
    [OnDeserializing] void AudioDefaults(StreamingContext state){
        tapLevel=36;clickLevel=31;
        skyAudio=skyStereo=skyEcho=true;skyVolume=60;
    }
    [DataMember] public bool placed,paused,mouseOff,rhythmOnly,quiet,savePower;
    [DataMember] public double x,y;
    static int Within(int v,int n){return v<0||v>=n?0:v;}
    public void Normalize(){
        if(tapLevel<0||tapLevel>100)tapLevel=36;
        if(clickLevel<0||clickLevel>100)clickLevel=31;
        if(skyVolume<0||skyVolume>100)skyVolume=60;
        skyStyle=Within(skyStyle,3);
        if(width<238||width>560)width=374;
        if(panelWidth<1||panelHeight<1||panelWidth>32768||panelHeight>32768)panelWidth=panelHeight=0;
        if(!(Math.Abs(x)<100000&&Math.Abs(y)<100000)){placed=false;x=y=0;}
        if(shift!=null&&!shift.Valid())shift=null;
        skyLength=Within(skyLength,3);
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
        if(location&&!follow&&!isFramed){fixedPlace=new Point(Left,Top);prefs.placed=true;}
        prefs.hair=b.hair;prefs.hat=b.hat;prefs.shirt=b.shirt;prefs.board=b.board;prefs.room=b.room;
        if(!isFramed)prefs.width=(int)Math.Round(Width);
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
        return WorkArea(this);
    }
    static Rect WorkArea(Window w){
        var source=PresentationSource.FromVisual(w);
        var view=source==null?Matrix.Identity:source.CompositionTarget.TransformFromDevice;
        var area=SystemParameters.WorkArea;
        var center=new Point(w.Left+w.Width/2,w.Top+w.Height/2);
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
    Slider petSize;
    void SizeTo(double width,Point? anchorPoint=null){
        if(b.dragging||held||isFramed||sky!=null)return;
        StopFlight();
        Point focus=anchorPoint??new Point(Width,Height);
        double fx=focus.X/Width,fy=focus.Y/Height;
        Width=Math.Round(width);Height=Width*DesignHeight/340;
        Left+=focus.X-fx*Width;Top+=focus.Y-fy*Height;ClampToScreen();Remember(true);
        if(petSize!=null&&Math.Round(petSize.Value)!=Width)petSize.Value=Width;
    }
    void ZoomPet(int delta,Point? focus=null){
        if(held||flying||b.dragging||delta==0)return;
        double width=Math.Max(238,Math.Min(560,Width+delta/10.0));
        if(Math.Round(width)!=Width)SizeTo(width,focus);
    }
    void Follow(bool enabled){
        StopSky();
        StopFlight();
        if(enabled&&!follow)fixedPlace=new Point(Left,Top);
        follow=enabled;tracked=IntPtr.Zero;
        if(!enabled){Left=fixedPlace.X;Top=fixedPlace.Y;ClampToScreen();}
    }
    void GoHome(){
        Follow(false);Home();Remember(true);
    }
    void ResetPreferences(){
        StopSky();portraitWanted=false;StopFlight();
        prefs=new Preferences();art.Viewer=false;b=new Brain{start=T};unlocked=false;activeAct=-1;
        Width=374;Height=330;GoHome();ResetShow();ResetPanel();nextMeal=T+600;
        SetMode(2);ConfigureMouse();
        Remember(true);SaveChanges();
    }
}
