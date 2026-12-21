using System;
using System.Runtime.Serialization;
using System.Globalization;
using System.Security.Cryptography;

[DataContract]
sealed class Schedule {
    // Civil time in minutes. A shift belongs to the day it starts.
    [DataMember] public int begin=540,end=1080,rest=720,resume=780,days=31;
    public int cents;
    [DataMember] string protectedPay;
    public bool TemporaryPay{get{return cents>0&&String.IsNullOrEmpty(protectedPay);}}
    public void ProtectPay(){
        if(cents==0){protectedPay=null;return;}
        try{protectedPay=Convert.ToBase64String(ProtectedData.Protect(BitConverter.GetBytes(cents),null,DataProtectionScope.CurrentUser));}
        catch(CryptographicException){protectedPay=null;}
    }
    [OnDeserialized] void LoadPay(StreamingContext context){
        if(String.IsNullOrEmpty(protectedPay))return;
        try{
            var data=ProtectedData.Unprotect(Convert.FromBase64String(protectedPay),null,DataProtectionScope.CurrentUser);
            if(data.Length==4)cents=BitConverter.ToInt32(data,0);
        }catch(FormatException){cents=0;}catch(CryptographicException){cents=0;}
    }
    [DataMember] public bool pause=true,strip=true,mask;
    public int Span {get{return (end-begin+1440)%1440;}}
    int BreakStart {get{return (rest-begin+1440)%1440;}}
    int BreakEnd {get{return (resume-begin+1440)%1440;}}
    public int Paid {get{return Span-(pause?BreakEnd-BreakStart:0);}}
    public bool Valid(){
        return days>0&&days<128&&cents>=0&&cents<=99999999&&begin>=0&&begin<1440&&end>=0&&end<1440&&Span>0
            &&(!pause||rest>=0&&rest<1440&&resume>=0&&resume<1440&&BreakStart<BreakEnd&&BreakEnd<=Span&&Paid>0);
    }
    bool Works(DateTime d){return (days&(1<<(((int)d.DayOfWeek+6)%7)))!=0;}
    public static string Hm(int m){return (m/60).ToString("00")+":"+(m%60).ToString("00");}
    public static bool ReadTime(string s,out int minutes){
        minutes=0; DateTime t;
        if(!DateTime.TryParseExact(s.Trim().Replace('：',':'),new[]{"H:mm","HH:mm"},CultureInfo.InvariantCulture,DateTimeStyles.None,out t))return false;
        minutes=t.Hour*60+t.Minute;return true;
    }
    public static bool ReadMoney(string s,out int value){
        value=0;s=s.Trim();if(s=="")return true;
        decimal price;
        if(!decimal.TryParse(s,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out price)||price>999999.99M||(s.Contains(".")&&s.Length-s.IndexOf('.')>3))return false;
        value=(int)(price*100);return true;
    }
    public sealed class Snapshot{
        public string phase,caption,timer,money,detail;
        public int earned,seconds;
        public double ratio;
    }
    static string Countdown(TimeSpan delta){
        int secs=(int)Math.Ceiling(delta.TotalSeconds);
        int d=secs/86400;
        return (d>0?d+"天 ":"")+Hm(secs/60%1440)+":"+(secs%60).ToString("00");
    }
    public Snapshot At(DateTime now){
        var today=now.Date.AddMinutes(begin);
        var last=today>now?today.AddDays(-1):today;
        while(!Works(last))last=last.AddDays(-1);
        var stop=last.AddMinutes(Span);
        bool active=now<stop;
        var next=today>now?today:today.AddDays(1);
        while(!Works(next))next=next.AddDays(1);
        var s=new Snapshot();
        bool finished=!active&&stop.Date==now.Date;
        int elapsed=active?(int)(now-last).TotalSeconds:finished?Span*60:0;
        int unpaid=pause?Math.Max(0,Math.Min(elapsed,BreakEnd*60)-BreakStart*60):0;
        bool resting=active&&pause&&elapsed>=BreakStart*60&&elapsed<BreakEnd*60;
        s.seconds=elapsed-unpaid;
        int total=Paid*60;
        s.ratio=s.seconds/(double)total;
        s.earned=(int)((long)cents*s.seconds/total);
        s.phase=resting?"休息中":active?"上班中":finished?"已下班":Works(now)?"待上班":"休息日";
        s.caption=active?"距下班":"距上班";
        s.timer=Countdown((active?stop:next)-now);
        s.money=mask?"¥ ••••":cents==0?"仅计时":"¥ "+(s.earned/100m).ToString("N2",CultureInfo.InvariantCulture);
        s.detail=(resting?Hm(resume)+" 继续累计":s.phase)+"   ·   已计时 "+Hm(s.seconds/60)+"   /   "+Hm(Paid);
        return s;
    }
}
