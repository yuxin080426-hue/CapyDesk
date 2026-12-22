using System;

// Call with local wall time at least once a second, including when muted.
// Only the saved shift boundaries matter. No pay or draft data is retained.
sealed class SkyEvents {
    DateTime seenThrough;
    bool workArmed,yearArmed;
    int begin,end,days;

    // 0 = none, 1 = end of shift, 2 = New Year.
    public int Tick(DateTime now,Schedule saved,bool afterWork,bool newYear){
        bool checkYear=newYear&&yearArmed;
        yearArmed=newYear;
        bool work=afterWork&&saved!=null&&saved.days>0&&saved.days<128
            &&saved.begin>=0&&saved.begin<1440&&saved.end>=0&&saved.end<1440
            &&saved.begin!=saved.end;
        bool checkWork=work&&workArmed&&begin==saved.begin&&end==saved.end&&days==saved.days;
        workArmed=work;
        if(work){begin=saved.begin;end=saved.end;days=saved.days;}

        // Keep the high-water mark through clock rollbacks. Consume even
        // muted boundaries and skip gaps caused by suspension or clock jumps.
        if(now<=seenThrough)return 0;
        DateTime before=seenThrough;
        seenThrough=now;
        if(before==DateTime.MinValue||(now-before).TotalSeconds>2)return 0;
        if(checkYear&&before.Year!=now.Year)return 2;
        if(!checkWork)return 0;
        DateTime stop=now.Date.AddMinutes(end);
        if(before>=stop||now<stop)return 0;
        // Schedule uses bit 0 for Monday. Overnight shifts belong to yesterday.
        int weekday=((int)stop.DayOfWeek+6-(end<begin?1:0))%7;
        return (days&(1<<weekday))!=0?1:0;
    }

    static void Expect(int actual,int expected,string name){
        if(actual!=expected)throw new InvalidOperationException("SkyEvents "+name+" expected "+expected+" got "+actual);
    }
    public static void Check(){
        var a=new Schedule{strip=false,mask=true};
        var stop=new DateTime(2026,12,14,18,0,0); // Monday
        var justBefore=stop.AddMilliseconds(-170);
        var events=new SkyEvents();
        Expect(events.Tick(stop,a,true,true),0,"first launch");
        Expect(events.Tick(stop.AddSeconds(1),a,true,true),0,"late start");
        events=new SkyEvents();
        Expect(events.Tick(justBefore,a,true,true),0,"before");
        Expect(events.Tick(stop,a,true,true),1,"regular shift");
        Expect(events.Tick(stop.AddMilliseconds(15),a,true,true),0,"second frame");
        Expect(events.Tick(justBefore,a,true,true),0,"rollback");
        Expect(events.Tick(stop.AddMilliseconds(90),a,true,true),0,"no replay");
        events.Tick(stop.AddDays(1).AddSeconds(-1),a,true,true);
        Expect(events.Tick(stop.AddDays(1).AddMilliseconds(130),a,true,true),1,"next day");
        events.Tick(justBefore.AddDays(5),a,true,true);
        Expect(events.Tick(stop.AddDays(5),a,true,true),0,"weekend");

        var night=new Schedule{begin=22*60,end=7*60,days=16,pause=false};
        var morning=new DateTime(2026,12,19,7,0,0); // Friday shift ends Saturday
        events=new SkyEvents();
        events.Tick(morning.AddDays(-1).AddSeconds(-1),night,true,false);
        Expect(events.Tick(morning.AddDays(-1),night,true,false),0,"no Thursday shift");
        events.Tick(morning.AddSeconds(-1),night,true,false);
        Expect(events.Tick(morning.AddMilliseconds(70),night,true,false),1,"overnight");

        events=new SkyEvents();
        events.Tick(justBefore,a,true,true);
        Expect(events.Tick(stop.AddMinutes(20),a,true,true),0,"wake");
        events=new SkyEvents();
        events.Tick(justBefore,a,false,true);
        Expect(events.Tick(stop,a,true,true),0,"enabled at end");
        events=new SkyEvents();
        events.Tick(justBefore,null,true,true);
        Expect(events.Tick(stop,a,true,true),0,"first schedule");
        events=new SkyEvents();
        a.end+=30;
        events.Tick(justBefore,a,true,true);
        a.end-=30;
        Expect(events.Tick(stop,a,true,true),0,"changed end time");

        var zero=new DateTime(2027,1,1);
        var last=new Schedule{begin=16*60,end=0,pause=false,days=8};
        events=new SkyEvents();
        events.Tick(zero.AddSeconds(-1),last,true,true);
        Expect(events.Tick(zero,last,true,true),2,"New Year wins");
        Expect(events.Tick(zero.AddSeconds(1),last,true,true),0,"no second celebration");
        events.Tick(zero.AddSeconds(-1),last,true,true);
        Expect(events.Tick(zero,last,true,true),0,"New Year rollback");
        events.Tick(zero.AddYears(1).AddSeconds(-1),null,false,true);
        Expect(events.Tick(zero.AddYears(1),null,false,true),2,"annual, no shift");
        events=new SkyEvents();
        events.Tick(zero.AddSeconds(-1),last,true,false);
        Expect(events.Tick(zero,last,true,false),1,"midnight shift");
        events=new SkyEvents();
        events.Tick(zero.AddSeconds(-1),null,false,false);
        Expect(events.Tick(zero,null,false,true),0,"enabled at midnight");
    }
}
