using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO;

partial class Brain {
    public int key;
    public Point grabPoint=new Point(170,100);
    public double splashAt=-100,splashX=170;
    public int hand=1,count;
    public double popped=-100,last=-100,start,shock=-1,scare=-1,noticeAt=-100; public bool noticeNear;
    public string State(double t){
        double a=t-last;
        if(t<shock)return "stare";
        if(t<scare)return "caught";
        if(count>=6&&a<.32)return count>=12?"smoke":"rush";
        if(count>=6&&a<2.6)return "flop";
        if(t-start>=45)return "sleep";
        if(t-start>=8)return "play";
        return a<.2?"tap":"idle";
    }
    public void Hit(double t){
        string was=State(t);
        shock=was=="flop"?t+.48:-1;
        scare=was=="play"?t+.32:-1;
        count=t-last<.18?count+1:1;
        if(count==6||was=="play"||was=="flop"||was=="sleep")popped=t;
        hand=-hand;last=start=t;
    }
}
