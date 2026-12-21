using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

partial class Pet{
    static void ShiftReel(string dir){
        var art=new Art();var a=new Schedule{cents=32000};
        var start=new DateTime(2026,12,14,17,59,54);
        for(int i=0;i<240;i++){
            var v=new DrawingVisual();double t=i/30.0;
            using(var dc=v.RenderOpen()){
                dc.DrawRectangle(Brushes.FloralWhite,null,new Rect(0,0,680,692));
                dc.PushTransform(new ScaleTransform(2,2));
                var scene=Brain.Features(t);
                if(t>=6){scene=new Brain{shirt=1,hat=3,room=1};scene.Act("pat",6,2.4);}
                art.Draw(dc,scene,t);
                DrawStrip(dc,a.At(start.AddSeconds(t)));dc.Pop();
            }
            Save(v,680,692,Path.Combine(dir,i.ToString("000")+".png"));
        }
    }
    void CheckShift(string dir){
        var mon=new DateTime(2026,12,14);
        var a=new Schedule{cents=32000};
        Assert(a.Valid()&&a.Paid==480,"480 minutes");
        Assert(a.At(mon.AddHours(8)).timer=="01:00:00","before work");
        Assert(a.At(mon.AddHours(9)).earned==0,"start");
        Assert(a.At(mon.AddHours(12.5)).earned==12000&&a.At(mon.AddHours(12.5)).phase=="休息中","break");
        Assert(a.At(mon.AddHours(14)).earned==16000,"after lunch");
        Assert(a.At(mon.AddHours(18)).earned==32000&&a.At(mon.AddHours(21)).earned==32000,"cap");
        Assert(a.At(mon.AddDays(5)).earned==0&&a.At(mon.AddDays(5)).phase=="休息日","weekend");
        Assert(a.At(mon.AddHours(9).AddSeconds(1)).earned==1,"one second");
        a.begin=1320;a.end=420;a.rest=60;a.resume=120;a.days=16;
        var sat=mon.AddDays(5);
        Assert(a.Valid()&&a.At(sat.AddHours(1.5)).earned==12000&&a.At(sat.AddHours(7)).earned==32000,"overnight");
        a.resume=1300;Assert(!a.Valid(),"break beyond shift");
        a.pause=false;Assert(a.Valid()&&a.Paid==540,"no lunch");
        int cents;
        Assert(!Schedule.ReadMoney("-25",out cents)&&!Schedule.ReadMoney("5.001",out cents)&&Schedule.ReadMoney("189.88",out cents)&&cents==18988,"money checks");
        Assert(art.KeyX(65)>art.KeyX(76),"A to right of L");
        art.Viewer=true;Assert(art.KeyX(65)<art.KeyX(76),"viewer");art.Viewer=false;
        Page(6);salary.Text="320.00";Assert(draft!=null&&draft.cents==32000,"edit");
        KeyDownFrame(new KeyPacket{vkey=65});ClearInputs();
        CommitShift(draft);
        Assert(ShowStrip&&Math.Abs(Height-Width*346/340)<=1&&Preferences.Load(prefsPath).shift.cents==(prefs.shift.TemporaryPay?0:32000)&&prefs.shift.cents==32000,"save schedule "+Height+" "+Width+" "+ShowStrip);
        File.WriteAllText(Path.Combine(dir,"storage.txt"),prefs.shift.TemporaryPay?"Session only":"DPAPI");
        Assert(!File.ReadAllText(prefsPath).Contains("32000"),"no clear daily pay");
        var at=mon.AddHours(15).AddMinutes(18).AddSeconds(48);
        WorkTick(at);desk.UpdateLayout();
        Save((Visual)desk.Content,956,625,Path.Combine(dir,"work.png"));
        var v=new DrawingVisual();
        using(var dc=v.RenderOpen()){
            dc.DrawRectangle(Brushes.FloralWhite,null,new Rect(0,0,1360,692));
            dc.PushTransform(new ScaleTransform(2,2));
            for(int i=0;i<2;i++){
                dc.PushTransform(new TranslateTransform(i*340,0));
                var scene=Brain.Features(i==0?.1:3.32);
                if(i==0){scene.key=65;scene.SetKey(65,true);}
                new Art().Draw(dc,scene,i==0?.1:3.32);
                DrawStrip(dc,prefs.shift.At(i==0?at:at.AddSeconds(3)));
                dc.Pop();
            }dc.Pop();
        }
        Save(v,1360,692,Path.Combine(dir,"desk.png"));
        SizeTo(282);UpdateLayout();PaintFrame(T);WorkTick(at);
        Save(this,(int)Width,(int)Math.Ceiling(Height),Path.Combine(dir,"compact.png"));
        SizeTo(374);
        maskBox.IsChecked=true;EditShift();Assert(amount.Text.Contains("••"),"hide");
        to.Text="09:00";Assert(draft==null,"invalid shift");
        CommitShift(null);Assert(!ShowStrip&&Preferences.Load(prefsPath).shift==null,"off");
        Page(0);
    }
}
