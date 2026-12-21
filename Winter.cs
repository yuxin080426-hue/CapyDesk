using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

partial class Art{
    static readonly BitmapSource[] winter=Sheet("Winter",3);
    static readonly DateTime NewYear=new DateTime(2027,1,1);
    int theme,season;
    double secondsToMidnight;
    public static int CalendarTheme(int option,DateTime local){
        if(option!=0)return option==3?0:option;
        if(local.Month==12&&local.Day>=20&&local.Day<=26)return 1;
        if(local>=NewYear.AddDays(-2)&&local<NewYear.AddDays(3))return 2;
        return 0;
    }
    public void SetSeason(int option,DateTime local){
        season=CalendarTheme(option,local);
        secondsToMidnight=(NewYear-local).TotalSeconds;
    }
    static readonly string[] lamp={"#FF6961","#FFE698","#62DBAF","#FFBB6A"};
    void Garland(double t){
        for(int i=0;i<2;i++){
            int side=i==0?1:-1;
            move(i==0?0:340,0);
            g.PushTransform(new ScaleTransform(side,1));
            const string cord="M8 13 Q54 48 108 11";
            D(cord,null,0);g.DrawGeometry(null,P(2.4,"#31644F"),paths[cord]);
            for(int j=0;j<6;j++){
                double q=(j+.35)/5.7,x=8+92*q+8*q*q,y=13+70*q-72*q*q;
                L(x,y,x,y+6,2,"#66422B");
                double glow=.5+.5*Math.Cos(t*3+j);
                g.PushOpacity(.11+.16*glow);E(x,y+9,8,8,lamp[(j+i)%4]);pop();
                E(x,y+9,3.6,4.6,lamp[(j+i)%4]);E(x-1,y+7.5,1.1,1.4,white);
            }
            pop();pop();
        }
    }
    void Snow(double t){
        for(int i=0;i<36;i++){
            double x=12+(i*73)%313+8*Math.Sin(t*1.4+i);
            double y=(i*113+t*(16+5*(i%5)))%294;
            if(x>75&&x<260&&y>58&&y<211)continue;
            double r=1+i%4*.48;
            E(x,y,r+.6,r+.6,"#664E80A4");E(x,y,r,r,"#EEFFFFFF");
            if(i%8==0){
                L(x-4,y,x+4,y,1.4,"#E2FFFFFF");L(x,y-4,x,y+4,1.4,"#E2FFFFFF");
            }
        }
    }
    static readonly string[] sparks={"#FFD567","#FF8479","#73E4EA","#F5AEFF"};
    void Firework(double x,double y,double phase,double radius,int n){
        if(phase<0||phase>1)return;
        string color=sparks[n%4];
        if(phase<.18){
            double py=y+radius*1.6*(1-phase/.18);
            L(x,py,x-2,py+12,2,color);E(x,py,2,2,white);return;
        }
        double u=(phase-.18)/.82;
        g.PushOpacity(1-Smooth((u-.5)*2));
        double r=radius*(1-Math.Pow(1-u,3));
        for(int j=0;j<18;j++){
            double angle=j*Math.PI/9+n*.3;
            double len=r*(j%2==0?1:.68),dx=Math.Cos(angle)*len,dy=Math.Sin(angle)*len,fall=u*u*23;
            double px=x+dx,py=y+dy+fall;
            L(x+dx*.72,y+dy*.72+fall*.67,px,py,3.7,"#453D2661");
            L(x+dx*.72,y+dy*.72+fall*.67,px,py,1.8,color);
            E(px,py,1.5,1.5,white);
        }
        pop();
    }
    void FestiveBack(double t){
        if(theme==1){
            Garland(t);
            Sprite(winter[3],52,160,123,143);
        }
        if(theme==2){
            double clock=fx=="midnight"?dt-3:-secondsToMidnight;
            bool show=fx=="midnight"||Math.Abs(clock)<12;
            double q=show?clock:t;
            if(!show||clock>=0){
                for(int i=0;i<4;i++){
                    double delay=show?i*.31:i*.49;
                    double u=(q-delay)%(show?1.8:5.4);
                    if(q>=delay)Firework(i%2==0?56:284,i<2?64:123,u/1.48,49,i);
                }
            }
        }
    }
    void FestiveFront(double t){
        if(theme==1)Snow(t);
        if(theme!=2)return;
        double delta=fx=="midnight"?3-dt:secondsToMidnight;
        if(delta>0&&delta<=(fx=="midnight"?3:10)){
            double pulse=(delta-Math.Floor(delta));
            move(170,194);Scale(1+.1*pulse);
            R(-32,-24,64,48,18,"#F22E234A");
            Say(((int)Math.Ceiling(delta)).ToString(),0,-1,31,"#FFDE88");
            pop();pop();
        }else if(delta<=0&&delta>-10){
            double since=-delta;
            for(int i=0;i<38;i++){
                double x=14+(i*87)%310+8*Math.Sin(since*4+i);
                double y=since*(68+i%5*12)-i*4;
                if(y<3||y>296||x>82&&x<252&&y>65&&y<177)continue;
                move(x,y);rot(i*55+since*205,0,0);R(-1.7,-3.2,3.4,6.4,1,sparks[i%4]);pop();pop();
            }
            move(170,198+Math.Sin(since*4)*3);
            Scale(.75+.25*Smooth(since/.16)+.08*Math.Sin(since*10)*Math.Exp(-since*2));
            Sprite(winter[4],0,0,154,126);pop();pop();
        }
    }
    public void HolidayPic(DrawingContext dc,int n){
        g=dc;
        if(n==1){Sprite(winter[3],-34,0,79,79);Sprite(winter[1],22,0,86,86);}
        if(n==2){Sprite(winter[5],-49,-2,65,65);Sprite(winter[4],28,3,103,103);}
        if(n==3)Sprite(winter[0],0,0,119,119);
    }
}
partial class Pet{
    void HolidayPage(){
        var modes=Label("节日装扮",15,dark,true);modes.Margin=new Thickness(0,12,0,8);list.Children.Add(modes);
        Choices("跟随日期|圣诞节|跨年 2027|日常",4,prefs.holiday,i=>{
            if(b.fx=="midnight"||b.fx=="santa")ResetShow();
            prefs.holiday=i;Remember();
        });
        Note("自动装扮时段为 12 月 20–26 日和 2026 年 12 月 30 日至 2027 年 1 月 3 日。");
        var previews=new UniformGrid{Rows=1,Margin=new Thickness(0,13,0,0)};
        for(int k=1;k<=3;k++){
            int n=k;
            var tile=Btn("",()=>{Run(n==1?"santa":n==2?"midnight":"chute",n==1?6:n==2?9:3.6);},
                n==1?"#1E5044":n==2?"#2A254C":"#FDE6C6",paper,126);
            var artPic=new DrawingGroup();
            using(var dc=artPic.Open())art.HolidayPic(dc,n);
            var panel=new StackPanel();
            panel.Children.Add(new Image{Source=new DrawingImage(artPic),Width=136,Height=79});
            var text=Label(n==1?"▶   圣诞初雪":n==2?"▶   模拟跨年":"▶   试开降落伞",14,n==3?dark:paper,true);
            text.HorizontalAlignment=HorizontalAlignment.Center;panel.Children.Add(text);
            tile.Content=panel;previews.Children.Add(tile);
        }
        list.Children.Add(previews);
        Note("点播只预览。跨年主题在本地零点前 10 秒倒数，零点放烟花。");
        Section("高处松手");
        Choices("自动跳伞|原地放下",2,prefs.noChute?1:0,i=>{prefs.noChute=i==1;Remember();});
        Note("拖到屏幕上方再松手，阿困会开伞飘到桌面底部。摇晃四下仍优先触发头晕。");
    }
}
