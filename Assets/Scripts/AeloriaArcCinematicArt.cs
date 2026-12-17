using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        // Original pixel plates. Each is painted once at 384×216; the stroke and
        // stipple stay on that grid as the camera drifts over the ink.
        static Texture2D PaintArcCinematicInk(int plate,bool readable=false)
        {
            var c=new AelPrint();
            var rng=new System.Random(176411+plate*431);
            Color32 dark=AelInk(15,17,28),navy=AelInk(28,30,49),blue=AelInk(43,53,75),
                stone=AelInk(79,81,99),cut=AelInk(112,100,105),coal=AelInk(126,65,77),
                brass=AelInk(184,130,86),gold=AelInk(243,181,116),flare=AelInk(255,223,159);
            if(plate==5)
            {
                // Transparent skiff cel: keel, torn sails, braces and three lanterns.
                c.Poly(dark,136,113,156,117,204,117,229,109,220,121,199,133,167,129,150,124);
                c.Poly(cut,144,116,165,120,208,119,223,113,207,123,172,125);
                c.Poly(blue,157,123,178,126,208,123,199,130,169,127);
                CineInkLine(c,168,116,173,76,navy,2);CineInkLine(c,200,119,201,70,dark,2);
                CineInkLine(c,174,77,204,69,brass,1);CineInkLine(c,201,73,225,112,cut,1);
                c.Poly(AelInk(91,66,83),203,70,183,78,174,105,190,101,197,103,200,91);
                c.Poly(AelInk(155,98,93),200,73,185,80,177,98,188,94,194,97,195,85);
                c.Poly(cut,173,79,159,86,153,102,173,97,170,90);
                c.Poly(navy,201,90,215,97,221,111,209,108);
                for(int i=0;i<3;i++){int x=164+i*19;c.Disk(x,121,3,coal);c.Rect(x,120,2,2,gold);}
                c.Dot(200,70,flare);
                return c.Finish(readable);
            }

            Color32[] sky=plate==0?new[]{AelInk(25,24,40),AelInk(57,39,62),AelInk(99,52,75),AelInk(168,77,90)}:
                plate==1||plate==2?new[]{AelInk(19,20,33),AelInk(42,38,54),AelInk(75,55,70),AelInk(119,75,81)}:
                plate==3?new[]{AelInk(23,32,51),AelInk(43,59,81),AelInk(80,89,110),AelInk(135,123,136)}:
                         new[]{AelInk(26,33,52),AelInk(54,59,77),AelInk(102,87,96),AelInk(164,125,111)};
            for(int y=0;y<216;y++)
            {
                float t=Mathf.Min(2.99f,y/56f);
                int b=(int)t;
                var lower=(Color32)Color.Lerp(sky[b],sky[b+1],Mathf.Floor((t-b)*4)*.25f);
                var upper=(Color32)Color.Lerp(sky[b],sky[b+1],Mathf.Min(1,(Mathf.Floor((t-b)*4)+1)*.25f));
                c.Rect(0,y,384,1,lower);
                for(int x=y%2;x<384;x+=2)if(((x*17+y*71)&15)<((t-b)*4%1)*16)c.Dot(x,y,upper);
            }
            int sx=plate==0?204:plate==4?256:plate==3?283:172,sy=plate==0?77:plate==4?99:64;
            int sr=plate==0?48:plate==4?41:plate==3?36:26;
            c.Disk(sx,sy,sr+6,sky[2]);c.Disk(sx,sy,sr+2,plate>=3?sky[2]:coal);
            c.Disk(sx,sy,sr,plate==0?AelInk(190,85,102):plate==4?AelInk(204,159,125):AelInk(183,155,150));
            for(int j=0;j<530;j++)
            {
                int x=rng.Next(sx-sr,sx+sr),y=rng.Next(sy-sr,sy+sr);
                if((x-sx)*(x-sx)+(y-sy)*(y-sy)<(sr-2)*(sr-2))
                    c.Rect(x,y,rng.Next(1,4),1,j%6==0?brass:plate==0?AelInk(165,70,91):AelInk(174,124,132));
            }
            for(int i=0;i<76;i++){
                int x=rng.Next(384),y=rng.Next(13,99);
                if((x-sx)*(x-sx)+(y-sy)*(y-sy)>(sr+4)*(sr+4))c.Dot(x,y,i%8==0?brass:sky[2]);
            }
            CineClouds(c,rng,89,13,sky[1],sky[2]);
            CineClouds(c,rng,120,17,sky[2],sky[3]);

            if(plate==0)
            {
                CineRidge(c,rng,151,19,stone);CineRidge(c,rng,163,21,blue);
                int[] roots={61,126,197,258,324};
                for(int i=0;i<5;i++)
                {
                    int x=roots[i],tip=i==2?37:58+((i+1)%3)*14,baseY=167+i%2*8;
                    c.Poly(navy,x-25,baseY+4,x-17,baseY-6,x+14,baseY-12,x+23,baseY+3,x+16,baseY+18,x+4,baseY+41,x-10,baseY+22);
                    CineNeedle(c,x,tip,baseY,18,dark,stone,coal,rng);
                    CineInkLine(c,x+4,tip+43,x-2,tip+49,gold,1);
                    CineInkLine(c,x-2,tip+49,x+3,tip+54,flare,1);
                    CineInkLine(c,x+3,tip+54,x,tip+64,brass,1);
                }
                CineClouds(c,rng,171,13,sky[1],sky[2]);
                CineRidge(c,rng,193,21,dark);
            }
            else if(plate==1||plate==2)
            {
                CineRidge(c,rng,153,25,stone);CineRidge(c,rng,174,34,navy);
                CineNeedle(c,196,26,165,36,dark,stone,coal,rng);
                c.Poly(blue,190,62,197,52,205,79,199,82,210,103,201,113,203,149,196,164,184,151,187,121,181,95);
                c.Poly(dark,165,177,171,161,177,150,180,166,187,169,199,155,213,166,221,157,228,172,220,194,181,208);
                for(int i=0;i<20;i++)
                {
                    int x=29+i*17, y=177+rng.Next(5,29),r=rng.Next(-7,8);
                    c.Poly(i%3==0?blue:navy,194+r,136,195+r,158,x+7,y,x-4,y+3,x-12,y+6,x-4,y-3,175+r,160);
                    CineInkLine(c,189+r,155,x-6,y+2,i%2==0?stone:coal,1);
                }
                if(plate==2)
                {
                    for(int i=-6;i<7;i++){
                        int tip=198+i*16;
                        CineInkLine(c,195,112,tip*2/3+67,69,coal,4);
                        CineInkLine(c,195,112,tip,18+Mathf.Abs(i)*12,brass,1);
                    }
                    c.Disk(195,111,9,coal);c.Disk(195,111,5,gold);c.Disk(195,111,2,flare);
                }else{
                    CineInkLine(c,195,73,192,100,brass,1);CineInkLine(c,192,100,197,117,gold,1);
                    CineInkLine(c,197,117,191,146,brass,1);
                    c.Disk(197,117,4,brass);c.Disk(197,117,2,gold);
                }
                CineRidge(c,rng,205,15,dark);
            }
            else if(plate==3)
            {
                CineRidge(c,rng,151,26,blue);CineClouds(c,rng,153,30,stone,sky[2]);
                c.Poly(navy,0,101,43,108,54,116,69,115,93,124,116,139,130,142,101,157,96,171,68,181,59,199,27,211,0,216);
                c.Poly(blue,0,101,47,108,52,118,68,115,111,136,127,141,95,148,74,145,58,155,24,144,0,150);
                c.Rect(114,120,3,19,dark);c.Disk(115,119,5,coal);c.Disk(115,119,2,gold);
                c.Poly(dark,0,175,50,180,61,190,48,204,24,218,0,216);
                CineClouds(c,rng,181,16,sky[1],stone);CineClouds(c,rng,210,15,blue,sky[2]);
            }
            else
            {
                CineRidge(c,rng,169,32,blue);
                for(int i=0;i<19;i++)
                {
                    int x=65+i*15+rng.Next(-4,4),tip=rng.Next(101,143);
                    if(i%5==2)tip-=22;
                    int w=rng.Next(10,25);
                    CineNeedle(c,x,tip,181,w,i%3==0?blue:navy,stone,brass,rng);
                    if(i%3==1){
                        c.Poly(navy,x-9,151,x-9,134,x-5,126,x+3,123,x+10,133,x+10,151);
                        c.Rect(x-12,151,26,13,navy);
                    }
                }
                c.Poly(navy,166,166,175,127,194,143,203,110,210,141,240,137,250,159,276,153,300,175,316,182,159,182);
                CineNeedle(c,219,27,171,32,dark,cut,gold,rng);
                CineNeedle(c,192,74,168,19,navy,cut,brass,rng);
                CineNeedle(c,246,66,171,18,navy,cut,gold,rng);
                c.Disk(219,77,7,coal);c.Disk(219,77,3,gold);c.Disk(219,77,1,flare);
                CineClouds(c,rng,176,18,sky[1],sky[2]);
                c.Poly(dark,0,166,53,180,77,177,102,193,143,202,166,216,0,216);
                c.Poly(dark,384,160,344,187,320,193,309,216,384,216);
            }
            return c.Finish(readable);
        }

        static void CineInkLine(AelPrint c,int x,int y,int endX,int endY,Color32 ink,int size)
        {
            int d=Mathf.Max(1,Mathf.Max(Mathf.Abs(endX-x),Mathf.Abs(endY-y)));
            for(int i=0;i<=d;i++)c.Rect(x+(endX-x)*i/d-size/2,y+(endY-y)*i/d-size/2,size,size,ink);
        }

        static void CineClouds(AelPrint c,System.Random rng,int height,int depth,Color32 shade,Color32 edge)
        {
            int x=rng.Next(-41,-15);
            while(x<384)
            {
                int run=rng.Next(14,58),y=height+rng.Next(-depth,depth+1);
                for(int i=0;i<8;i++){
                    int left=x+rng.Next(-10,run),width=rng.Next(6,run);
                    c.Rect(left,y+i,width,1,i<2?edge:shade);
                    if(i%2==0)c.Rect(left+width+3,y+i+1,rng.Next(2,13),1,shade);
                }
                x+=run+rng.Next(3,32);
            }
        }

        static void CineRidge(AelPrint c,System.Random rng,int horizon,int depth,Color32 fill)
        {
            int[] pts=new int[38];
            for(int i=0;i<17;i++){pts[i*2]=i*24;pts[i*2+1]=horizon+rng.Next(-depth,depth+1);}
            pts[34]=384;pts[35]=216;pts[36]=0;pts[37]=216;
            c.Poly(fill,pts);
        }

        static void CineNeedle(AelPrint c,int x,int tip,int feet,int width,Color32 body,Color32 face,Color32 windows,System.Random rng)
        {
            int a=width/2,b=width/4;
            c.Poly(body,x-a-4,feet,x-a,tip+51,x-a+2,tip+39,x-b,tip+39,x-2,tip+13,x,tip,
                x+3,tip+16,x+b,tip+35,x+a-3,tip+37,x+a,tip+53,x+a+3,feet);
            c.Poly(face,x+1,tip+19,x+b,tip+37,x+a-4,tip+45,x+a,feet-1,x+1,feet-3);
            for(int y=tip+49;y<feet-5;y+=8){
                c.Rect(x-a+1,y,a*2-1,1,body);
                for(int j=-a+4;j<a-2;j+=4)
                    if(rng.Next(3)!=0)c.Rect(x+j,y+2,1,rng.Next(2,5),rng.Next(6)==0?windows:body);
            }
        }

        Texture2D ArcCinematicInk(int index)
        {
            if(!arcCinematicInks[index])
            {
                arcCinematicInks[index]=PaintArcCinematicInk(index);
                arcCinematicInks[index].name="Aeloria / cinematic ink "+index;
            }
            return arcCinematicInks[index];
        }

        void DrawArcCinematicInk(int index,float time,float opacity=1f)
        {
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(time));
            float scale=Mathf.Max(aelW/384f,aelH/216f)*(1.03f+.063f*t);
            var bounds=new Rect((aelW-384*scale)*.5f-8*t,(aelH-216*scale)*.5f+5*t,384*scale,216*scale);
            var old=GUI.color;GUI.color=new Color(1,1,1,Mathf.Clamp01(opacity));
            GUI.DrawTexture(bounds,ArcCinematicInk(index),ScaleMode.StretchToFill,opacity<.999f);
            if(index==3)
            {
                // Drift up and away from the last lantern. Sail and lantern follow
                // the vessel as a separate, sharp-edged pixel cel.
                float s=scale*Mathf.Lerp(1.04f,.82f,t);
                float x=aelW*.5f+Mathf.Lerp(-88,172,t),y=aelH*.5f-36-Mathf.Lerp(5,72,t);
                GUI.DrawTexture(new Rect(x-192*s,y-108*s,384*s,216*s),ArcCinematicInk(5),ScaleMode.StretchToFill,true);
            }
            GUI.color=old;
        }
    }
}
