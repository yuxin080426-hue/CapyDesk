using System;
using System.Windows;
using System.Windows.Media;
using System.Globalization;

partial class Art {
    int skin;
    double time,dt;
    string fx;
    bool bath;
    string[] rainbow={"#FF96BD","#FCAD8A","#FFEFA1","#9AF1AE","#7CDAFF","#D6B3FF"};
    void Scale(double k){g.PushTransform(new ScaleTransform(k,k));}
    void Say(string text,double x,double y,double size,string c=ink){
        var f=new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),size,B(c),1);
        g.DrawText(f,new Point(x-f.Width/2,y-f.Height/2));
    }
    public void Picture(DrawingContext dc,int type,int index){
        g=dc;
        if(type==1)Hat(index,0);
        if(type==2){

            Sprite(index==0?faces[0]:clothes[index-1],0,0,82,82);
        }
        if(type==3){skin=index;keyboard(new Brain(),0,0);}
        if(type==4){
            if(index!=0)Backdrop(index,0);
            else for(int i=0;i<16;i++)R(i%4*9,i/4*9,9,9,0,(i%4+i/4)%2==0?"#E6DBCE":"#C6BBAE");
        }
        if(type==5)Snack(index);
        if(type==6){
            int[] moods={0,2,5,4,4,1,2,0,3,2,0,5};
            Sprite(faces[moods[index]],0,0,88,84);
            if(index==0)Sprite(kit[4],0,25,53,55);
            if(index==1)Sprite(parts[1],29,-23,40,40);
            if(index==2){R(-18,-43,36,16,4,white);Say("ZIP",0,-35,11);}
            if(index==3){R(-26,8,52,22,4,white);Say("辞职信",0,18,12);}
            if(index==4)Say("!",34,-21,24,pink);
            if(index==5)Say("Z",32,-22,19);
            if(index==6)E(11,17,9,10,"foam");
            if(index==7)Cursor(5,0,-13);
            if(index==8)Say("♥",33,-24,23,pink);
            if(index==9)Say("↓",42,0,26);
            if(index==10)R(-22,13,44,20,5,"jade");
            if(index==11){Sprite(parts[0],-35,-14,30,32);Sprite(parts[0],35,-14,30,32);}
        }
    }

    void Blanket(double t){
        Sprite(snacks[5],170,249+Math.Sin(2*t)*2,314,124);
    }
    void Towel(){rot(-9,170,51);Sprite(parts[5],170,45,91,58);pop();}
    void Hat(int n,double t){
        if(n==0)Orange();
        else if(n==1)Sprite(snacks[0],0,0,68,65);
        else if(n==2)Sprite(parts[3],0,-2,84,76);
        else if(n==3)Sprite(parts[4],0,-4,76,74);
        else{Scale(.63);Pup(0,-3,t,"idle");pop();}
    }
    void Pup(double x,double y,double t,string mood){
        move(x,y+2*Math.Sin(t*4));rot(5*Math.Sin(3*t),0,8);
        Sprite(parts[2],0,23,72,57);
        Sprite(faces[mood=="bath"?3:mood=="tap"?4:mood=="sleep"?1:0],0,0,82,79);
        if(mood=="gift")Sprite(parts[1],0,28,42,40);
        if(mood=="tap"){
            R(-28,27,56,28,6,"jade");
            for(int i=0;i<8;i++)R(-22+i%4*12,31+i/4*10,9,8,2,"key");
        }
        for(int i=-1;i<=1;i+=2)Sprite(parts[0],i*20,32+(mood=="tap"?i*Math.Sin(23*t)*5:0),24,25);
        pop();pop();
    }
    void Snack(int n){
        ImageSource[] all={snacks[1],snacks[0],parts[4],parts[1],snacks[2],snacks[3]};
        Sprite(all[n],0,0,78,78);
    }

    void Stars(double x,double y,double t){
        for(int i=0;i<4;i++){
            double a=t*4+i*Math.PI*.5;
            move(x+88*Math.Cos(a),y+21*Math.Sin(a));rot(t*95,0,0);
            D("M0 -12 Q1 -1 11 0 Q1 2 0 12 Q-2 1 -11 0 Q-1 -1 0 -12Z","warm",0);
            E(0,0,3,3,white);pop();pop();
        }
    }
}
