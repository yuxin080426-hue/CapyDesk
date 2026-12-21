using System.Windows.Media.Imaging;
using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

partial class Pet {
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Info {
        public IntPtr icon;
        public int index;
        public uint attrs;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string name;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)]public string type;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SHGetFileInfo(string path,uint attributes,ref Info info,uint size,uint flags);
    [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr h);
    static ImageSource FileIcon(string path){
        var info=new Info();
        try{
            // SHGFI_USEFILEATTRIBUTES: look up a synthetic name, never the dropped path.
            string ext=Path.GetExtension(path);
            if(ext.Length>20)ext="";
            SHGetFileInfo("item"+ext,128,ref info,(uint)Marshal.SizeOf(info),0x110);
            if(info.icon!=IntPtr.Zero){
                var im=Imaging.CreateBitmapSourceFromHIcon(info.icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());im.Freeze();return im;
            }
        }catch(ArgumentException){}finally{if(info.icon!=IntPtr.Zero)DestroyIcon(info.icon);}
        return null;
    }
    void AddFiles(string[] files,double t){
        ResetShow();
        if(b.stack>=5||b.icons.Count!=b.stack){b.stack=0;b.icons.Clear();}
        foreach(string file in files){
            if(b.stack>=5)break;
            b.icons.Add(FileIcon(file));b.stack++;b.stackAt=t;
        }
    }
    [StructLayout(LayoutKind.Sequential)]struct Box {public int x,y,r,d;}
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr w,out Box rect);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr w);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr w,StringBuilder s,int n);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr w,StringBuilder s,int n);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr w,out int pid);
    [DllImport("user32.dll")]static extern bool GetCursorPos(out System.Drawing.Point p);
    bool follow;
    IntPtr tracked,bin;
    double nextCheck,nextAudio;
    bool wasLoud;
    int ownPid=System.Diagnostics.Process.GetCurrentProcess().Id;
    void DesktopTick(double t){
        if(!follow||t<nextCheck||desk!=null||b.dragging||demo>=0||focus.phase==2)return;
        nextCheck=t+.12;
        if(tracked!=IntPtr.Zero&&IsIconic(tracked)){
            tracked=IntPtr.Zero;if(Launch(t,true))return;Top=SystemParameters.WorkArea.Bottom-Height;b.Act("fall",t,1);return;
        }
        if(t>nextAudio){
            nextAudio=t+2;
            bool loud=Volume.Loud();
            if(loud&&!wasLoud)b.Act("loud",t,2.4);
            wasLoud=loud;
        }
        if(b.Effect(t)!=""&&b.fx!="peek")return;
        IntPtr w=GetForegroundWindow();int pid;Box a;
        if(w==IntPtr.Zero||GetWindowThreadProcessId(w,out pid)==0||pid==ownPid||!GetWindowRect(w,out a))return;
        StringBuilder name=new StringBuilder(128);GetClassName(w,name,128);
        string cls=name.ToString();
        if(cls=="WorkerW"||cls=="Progman"||cls=="Shell_TrayWnd")return;
        if(cls=="CabinetWClass"){
            name.Clear();GetWindowText(w,name,128);
            if(name.ToString().StartsWith("回收站")||name.ToString().StartsWith("Recycle Bin")){
                if(bin!=w)b.Act("bin",t,3);bin=w;return;
            }
        }
        bin=IntPtr.Zero;
        var rect=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
        if(a.x<=0&&a.y<=0&&a.r>=rect.Width&&a.d>=rect.Height){
            Left=SystemParameters.WorkArea.Right-Width;Top=SystemParameters.WorkArea.Bottom-Height;
            b.Act("peek",t,.35);return;
        }
        if(a.x<0||a.y<0||a.r>rect.Right||a.d>rect.Bottom)return;
        Point right=PointFromScreen(new Point(a.r,a.y));
        double x=Left+right.X,y=Top+right.Y;
        if(y>Height*.65&&x>Width){
            tracked=w;Left=x-Width;Top=Math.Max(0,y-Height*.94);
        }
    }
}
// Read the output level only. No audio samples, no volume changes.
static class Volume{
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class Enumerator{}
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Devices{void Skip();void Default(int flow,int role,out Device d);}
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Device{void Activate(ref Guid id,uint context,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object o);}
    [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Endpoint{void A();void B();void C();void D();void E();void F();void Scalar(out float level);}
    public static bool Loud(){
        Devices e=null;Device d=null;object o=null;
        try{e=(Devices)new Enumerator();e.Default(0,1,out d);var id=typeof(Endpoint).GUID;d.Activate(ref id,23,IntPtr.Zero,out o);float n;((Endpoint)o).Scalar(out n);return n>=.82f;}
        catch(COMException){return false;}catch(InvalidCastException){return false;}
        finally{foreach(object item in new object[]{o,d,e})if(item!=null)Marshal.ReleaseComObject(item);}
    }
}
