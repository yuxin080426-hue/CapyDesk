using System;
using System.Windows;
using System.Windows.Media;
using System.Globalization;
using System.IO;
using System.Windows.Media.Imaging;

partial class Art {
    string[] surface={"wood","blue","#45435E","rose"};
    string[] edge={"#AE7A46","#5D86B4","#28263E","#B66686"};
    string[] accent={"#F88C32","#1594B4","#B5FFDB","#EB698B"};
    string[] pad={"#DCEBE0","#DAECF5","#292943","#F6DDE6"};
    string[] shell={"#FFF5DC","#E8FAFF","#585573","#FFF0EB"};
    void Mouse(int n,Brain b){
        var floor=Geometry.Parse("M0 -26 C16 -26 19 -14 19 6 C19 21 11 26 0 26 C-11 26 -19 21 -19 6 C-19 -14 -16 -26 0 -26Z");
        E(1,Viewer?16:-12,23,16,"shadow");
        move(0,Viewer?3:-3);g.DrawGeometry(B(edge[n]),null,floor);pop();
        g.DrawGeometry(B(surface[n]),P(.65,edge[n]),floor);
        g.PushClip(floor);
        for(int j=1;j<3;j++){
            double x=j==1?-20:0;
            bool down=j==1?b.mouseLeft:b.mouseRight;
            R(x,-27,20,24,1,down?edge[n]:shell[n]);
            if(down)R(x,-24,20,21,1,accent[n]);
        }
        L(0,-26,0,-4,1,edge[n]);
        D("M-19 -4 Q0 -1 19 -4",null,0);
        g.DrawGeometry(null,P(.85,edge[n]),paths["M-19 -4 Q0 -1 19 -4"]);
        pop();
        R(-3.25,-19,6.5,14,3,edge[n]);R(-2.45,-18.5,4.9,12.3,2.35,b.mouseMiddle?"#FFF4CA":accent[n]);
        double spin=(time-b.wheelAt<.15?b.wheelPhase*.37:0);
        for(int z=0;z<4;z++){
            double line=-17+(z+(spin-Math.Floor(spin)))*2.34;
            L(-1.4,line,1.4,line,.57,edge[n]);
        }
        if(time-b.wheelAt<.18){
            double dy=MouseSide*(b.wheelDirection>=0?-1:1);
            L(21,-12-3*dy,24,-12+dy,2,edge[n]);L(27,-12-3*dy,24,-12+dy,2,edge[n]);
        }
        if(n==3){
            E(0,12,4,3.8,accent[n]);
            for(int q=-1;q<=1;q++)E(4*q,6+Math.Abs(q),1.65,1.9,accent[n]);
        }else{
            E(0,11.5,4.8,4.5,accent[n]);E(-1.8,10,1,1,"#9FFFFFFF");
            L(0,7,2.8,5,1.7,n==2?"#FFADC7":"#51856B");
        }
        L(-3,21.2,3,21.2,1.1,accent[n]);
        if(b.mouseLeft)L(-15,16,-9,22,3,accent[n]);
        if(b.mouseRight)L(15,16,9,22,3,accent[n]);
    }

    void DeskMouse(Brain b){
        int n=skin;
        if(!Viewer)rot(180,170,259.5);
        R(264,224,68,73,11,edge[n]);R(264,222,68,73,11,pad[n]);
        g.DrawRoundedRectangle(null,P(.6,edge[n]),new Rect(267,225,62,67),8,8);
        // Light strips stay readable even when the paw covers the key.
        if(b.mouseLeft)L(271,289,290,289,3.7,accent[n]);
        if(b.mouseRight)L(306,289,325,289,3.7,accent[n]);
        if(b.mouseMiddle)E(298,289,3,2,accent[n]);
        move(298+MouseSide*b.mouseX,259+MouseSide*b.mouseY);
        Mouse(n,b);pop();if(!Viewer)pop();
    }
}
