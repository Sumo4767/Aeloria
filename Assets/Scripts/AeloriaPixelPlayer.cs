using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign : MonoBehaviour
 {
    // Everything in the atlas is drawn by these pixel masks. It is not a rasterized 3D model.
    const int pixelW=112,pixelH=90,pixelFrames=pxSwimStart+pxSwimStrokeCount+pxSwimTreadCount,pixelAngles=5,pixelBaseline=81;
    const int pixelAtlasColumns=25,pixelAtlasRows=(pixelFrames+pixelAtlasColumns-1)/pixelAtlasColumns;
    static readonly Color32 pxInk=new Color32(13,13,23,255),pxShadow=new Color32(23,25,40,255),
        pxSteelDark=new Color32(37,46,65,255),pxSteel=new Color32(58,73,94,255),pxCool=new Color32(91,108,130,255),
        pxSilver=new Color32(152,163,174,255),pxGleam=new Color32(213,213,195,255),
        pxRagDark=new Color32(50,19,35,255),pxRag=new Color32(89,24,42,255),pxRagLight=new Color32(129,37,52,255),
        pxThread=new Color32(151,57,62,255),pxHide=new Color32(56,42,48,255),pxTan=new Color32(147,105,86,255),
        pxBrass=new Color32(157,108,72,255),pxGlass=new Color32(131,182,195,255);
    Texture2D walkerPixelAtlas;
    Material walkerPixelMaterial;
    SpriteRenderer walkerPixelRenderer;
    Sprite[] walkerPixelFrames;
    float walkerPixelStep,walkerPixelClock,walkerPixelRunBlend;
    int walkerPixelFrame,walkerPixelLast=-1;
    bool walkerPixelSprinting,walkerPixelWasDashing;

    sealed class WalkerPixels
    {
        readonly Color32[] atlas;
        readonly int row,col,stride;
        public readonly int WeaponStyle,ArmorStyle,BookStyle;
        public WalkerPixels(Color32[] data,int weapon,int armor,int book){atlas=data;row=0;col=0;stride=pixelW;WeaponStyle=weapon;ArmorStyle=armor;BookStyle=book;}
        public WalkerPixels(Color32[] data,int direction,int frame,int weapon,int armor,int book)
        { atlas=data;row=(direction*pixelAtlasRows+frame/pixelAtlasColumns)*pixelH;
          col=(frame%pixelAtlasColumns)*pixelW;stride=pixelW*pixelAtlasColumns;
          WeaponStyle=weapon;ArmorStyle=armor;BookStyle=book; }

        public void Set(int x,int y,Color32 c)
        {
            if((uint)x>=pixelW||(uint)y>=pixelH)return;
            atlas[(row+pixelH-1-y)*stride+col+x]=GearClothColor(c,ArmorStyle);
        }

        public void Line(Color32 c,int x0,int y0,int x1,int y1)
        {
            int dx=Mathf.Abs(x1-x0),sx=x0<x1?1:-1,dy=-Mathf.Abs(y1-y0),sy=y0<y1?1:-1,err=dx+dy;
            while(true){
                Set(x0,y0,c);if(x0==x1&&y0==y1)break;
                int e=err*2;if(e>=dy){err+=dy;x0+=sx;}if(e<=dx){err+=dx;y0+=sy;}
            }
        }

        public void P(Color32 c,params int[] q)=>Paint(c,q);
        public void P(Color32 c,int p0,int p1,int p2,int p3,int p4,int p5)=>Paint(c,stackalloc int[]{p0,p1,p2,p3,p4,p5});
        public void P(Color32 c,int p0,int p1,int p2,int p3,int p4,int p5,int p6,int p7)=>Paint(c,stackalloc int[]{p0,p1,p2,p3,p4,p5,p6,p7});
        public void P(Color32 c,int p0,int p1,int p2,int p3,int p4,int p5,int p6,int p7,int p8,int p9)=>Paint(c,stackalloc int[]{p0,p1,p2,p3,p4,p5,p6,p7,p8,p9});
        public void P(Color32 c,int p0,int p1,int p2,int p3,int p4,int p5,int p6,int p7,int p8,int p9,int p10,int p11)=>Paint(c,stackalloc int[]{p0,p1,p2,p3,p4,p5,p6,p7,p8,p9,p10,p11});
        public void P(Color32 c,int p0,int p1,int p2,int p3,int p4,int p5,int p6,int p7,int p8,int p9,int p10,int p11,int p12,int p13)=>Paint(c,stackalloc int[]{p0,p1,p2,p3,p4,p5,p6,p7,p8,p9,p10,p11,p12,p13});
        public void P(Color32 c,int p0,int p1,int p2,int p3,int p4,int p5,int p6,int p7,int p8,int p9,int p10,int p11,int p12,int p13,int p14,int p15)=>Paint(c,stackalloc int[]{p0,p1,p2,p3,p4,p5,p6,p7,p8,p9,p10,p11,p12,p13,p14,p15});
        public void P(Color32 c,int p0,int p1,int p2,int p3,int p4,int p5,int p6,int p7,int p8,int p9,int p10,int p11,int p12,int p13,int p14,int p15,int p16,int p17)=>Paint(c,stackalloc int[]{p0,p1,p2,p3,p4,p5,p6,p7,p8,p9,p10,p11,p12,p13,p14,p15,p16,p17});
        public void P(Color32 c,int p0,int p1,int p2,int p3,int p4,int p5,int p6,int p7,int p8,int p9,int p10,int p11,int p12,int p13,int p14,int p15,int p16,int p17,int p18,int p19)=>Paint(c,stackalloc int[]{p0,p1,p2,p3,p4,p5,p6,p7,p8,p9,p10,p11,p12,p13,p14,p15,p16,p17,p18,p19});
        public void P(Color32 c,int p0,int p1,int p2,int p3,int p4,int p5,int p6,int p7,int p8,int p9,int p10,int p11,int p12,int p13,int p14,int p15,int p16,int p17,int p18,int p19,int p20,int p21)=>Paint(c,stackalloc int[]{p0,p1,p2,p3,p4,p5,p6,p7,p8,p9,p10,p11,p12,p13,p14,p15,p16,p17,p18,p19,p20,p21});
        public void P(Color32 c,int p0,int p1,int p2,int p3,int p4,int p5,int p6,int p7,int p8,int p9,int p10,int p11,int p12,int p13,int p14,int p15,int p16,int p17,int p18,int p19,int p20,int p21,int p22,int p23)=>Paint(c,stackalloc int[]{p0,p1,p2,p3,p4,p5,p6,p7,p8,p9,p10,p11,p12,p13,p14,p15,p16,p17,p18,p19,p20,p21,p22,p23});
        public void P(Color32 c,int p0,int p1,int p2,int p3,int p4,int p5,int p6,int p7,int p8,int p9,int p10,int p11,int p12,int p13,int p14,int p15,int p16,int p17,int p18,int p19,int p20,int p21,int p22,int p23,int p24,int p25)=>Paint(c,stackalloc int[]{p0,p1,p2,p3,p4,p5,p6,p7,p8,p9,p10,p11,p12,p13,p14,p15,p16,p17,p18,p19,p20,p21,p22,p23,p24,p25});
        public void P(Color32 c,int p0,int p1,int p2,int p3,int p4,int p5,int p6,int p7,int p8,int p9,int p10,int p11,int p12,int p13,int p14,int p15,int p16,int p17,int p18,int p19,int p20,int p21,int p22,int p23,int p24,int p25,int p26,int p27)=>Paint(c,stackalloc int[]{p0,p1,p2,p3,p4,p5,p6,p7,p8,p9,p10,p11,p12,p13,p14,p15,p16,p17,p18,p19,p20,p21,p22,p23,p24,p25,p26,p27});
        public void P(Color32 c,int p0,int p1,int p2,int p3,int p4,int p5,int p6,int p7,int p8,int p9,int p10,int p11,int p12,int p13,int p14,int p15,int p16,int p17,int p18,int p19,int p20,int p21,int p22,int p23,int p24,int p25,int p26,int p27,int p28,int p29)=>Paint(c,stackalloc int[]{p0,p1,p2,p3,p4,p5,p6,p7,p8,p9,p10,p11,p12,p13,p14,p15,p16,p17,p18,p19,p20,p21,p22,p23,p24,p25,p26,p27,p28,p29});

        void Paint(Color32 c,System.ReadOnlySpan<int> q)
        {
            int n=q.Length,yMin=pixelH,yMax=0,xMin=pixelW,xMax=0;
            for(int i=0;i<n;i+=2){xMin=Mathf.Min(xMin,q[i]);xMax=Mathf.Max(xMax,q[i]);yMin=Mathf.Min(yMin,q[i+1]);yMax=Mathf.Max(yMax,q[i+1]);}
            for(int y=Mathf.Max(0,yMin);y<=Mathf.Min(pixelH-1,yMax);y++)
                for(int x=Mathf.Max(0,xMin);x<=Mathf.Min(pixelW-1,xMax);x++){
                    bool inside=false;
                    for(int i=0,j=n-2;i<n;j=i,i+=2)
                        if((q[i+1]>y)!=(q[j+1]>y)&&x+.4f<(q[j]-q[i])*(y+.4f-q[i+1])/(q[j+1]-q[i+1])+q[i])inside=!inside;
                    if(inside)Set(x,y,c);
                }
        }
    }


    const int pxIdleStart=0,pxWalkStart=3,pxSlashStart=9,pxCastStart=19,pxDodgeStart=23,
        pxHurt=31,pxRunStart=32,pxRunBlendStart=44,pxGuardStart=56,pxParryStart=59,pxBackhandStart=62,pxChopStart=72;
    static readonly int[] pxWalkFoot={7,3,-2,-7,-4,3},pxWalkLift={0,0,0,1,4,3},
        pxWalkArm={-7,-4,0,6,7,0},pxWalkBob={0,1,1,0,-1,-1},
        pxSlashHandX={0,-4,-9,-12,-11,-3,7,11,9,4},pxSlashHandY={-2,-6,-10,-13,-14,-12,-12,-8,-3,-1},
        pxSlashLean={0,-1,-2,-3,-3,0,4,5,4,2},pxSlashBob={0,-1,0,1,2,2,0,2,2,0},
        pxSlashBrace={0,0,0,0,0,5,10,10,10,4},pxSlashLift={0,0,0,0,0,3,0,0,0,1},
        pxSlashAngle={28,2,-33,-70,-91,-30,52,98,128,71},
        pxBackHandX={0,6,10,12,14,8,-3,-10,-12,-4},pxBackHandY={-1,0,1,3,4,2,-2,-6,-5,-1},
        pxBackAngle={30,58,79,102,118,76,-55,-83,-101,-37},
        pxChopHandX={0,-1,-3,-5,-5,0,5,8,6,2},pxChopHandY={-1,-6,-12,-17,-19,-15,-3,7,10,3},
        pxChopAngle={21,12,0,-17,-20,23,104,138,159,72},
        pxCastArm={-2,0,8,16},pxCastHand={-4,-11,-16,-13};
    static readonly float[] pxSlashBeats={.08f,.17f,.27f,.38f,.45f,.495f,.555f,.645f,.82f};

    static int PixelSlashCel(float phase)
    {
        int i=0;
        while(i<pxSlashBeats.Length&&phase>=pxSlashBeats[i])i++;
        return i;
    }

    // Build the blade around the actual closed glove. The attack changes angle, not blade length.
    static void PixelKnightBlade(WalkerPixels p,int x,int y,int kind,int frame,int direction,int pattern=0,float walkToRun=-1f,float overrideDegrees=float.NaN,float lengthScale=1f)
    {
        float degrees=kind==2?(pattern==1?pxBackAngle[frame]:pattern==2?pxChopAngle[frame]:pxSlashAngle[frame]):kind==3?-12+22*frame:kind==4?pxDashBlade[frame]:
            kind==6?-108+Mathf.Sin((frame-1)*Mathf.PI/6f)*7:
            kind==7?(frame==0?-22:frame==1?-38:-36):
            kind==8?(frame==0?-38:frame==1?27:-24):direction>=3?-22:26;
        if(walkToRun>=0f)degrees=Mathf.Lerp(direction>=3?-22f:26f,-108f+Mathf.Sin((frame-1)*Mathf.PI/6f)*7f,walkToRun);
        if(!float.IsNaN(overrideDegrees))degrees=overrideDegrees;
        float a=degrees*Mathf.Deg2Rad;
        float vx=Mathf.Sin(a),vy=-Mathf.Cos(a),nx=-vy,ny=vx;
        float foreshorten=direction==0||direction==4?.83f:direction==2?1f:.94f;
        bool flat=kind==2&&frame>=5&&frame<=7;
        float len=(flat?31.5f:30f)*foreshorten*lengthScale+(p.WeaponStyle==3?3.4f:p.WeaponStyle==1?1.7f:0);
        int X(float f,float w){return Mathf.RoundToInt(x+vx*f+nx*w);}
        int Y(float f,float w){return Mathf.RoundToInt(y+vy*f+ny*w);}
        if(p.WeaponStyle==2||p.WeaponStyle==4){
            float t=33f*foreshorten;
            Color32 oak=p.WeaponStyle==4?new(110,89,70,255):new(104,70,49,255);
            Color32 rune=p.WeaponStyle==4?new(137,193,190,255):new(139,181,130,255);
            p.P(pxInk,X(-17,-2),Y(-17,-2),X(-17,2),Y(-17,2),X(t-6,2),Y(t-6,2),
                X(t+3,7),Y(t+3,7),X(t+6,2),Y(t+6,2),X(t+4,-5),Y(t+4,-5),X(t-5,-3),Y(t-5,-3));
            p.Line(oak,X(-16,-1),Y(-16,-1),X(t+2,-2),Y(t+2,-2));
            p.Line(oak,X(-16,0),Y(-16,0),X(t-4,0),Y(t-4,0));
            p.Line(pxBrass,X(-15,1),Y(-15,1),X(t-5,1),Y(t-5,1));
            p.P(rune,X(t-4,0),Y(t-4,0),X(t,4),Y(t,4),X(t+4,2),Y(t+4,2),X(t+2,-2),Y(t+2,-2));
            p.Line(pxGleam,X(t,1),Y(t,1),X(t+2,2),Y(t+2,2));
            if(p.WeaponStyle==4)p.Line(pxBrass,X(t-4,1),Y(t-4,1),X(t+1,5),Y(t+1,5));
            p.Line(pxTan,X(-4,1),Y(-4,1),X(3,1),Y(3,1));
            return;
        }
        Color32 edge=p.WeaponStyle==3?new(201,181,124,255):pxCool;
        p.P(pxInk,X(-7,-1),Y(-7,-1),X(-7,1),Y(-7,1),X(4,1),Y(4,1),X(4,6),Y(4,6),
            X(7,6),Y(7,6),X(8,4),Y(8,4),X(len-7,3),Y(len-7,3),X(len,1),Y(len,1),
            X(len-5,-3),Y(len-5,-3),X(8,-4),Y(8,-4),X(7,-6),Y(7,-6),X(4,-6),Y(4,-6),
            X(4,-2),Y(4,-2),X(-7,-2),Y(-7,-2));
        p.P(pxSteel,X(8,-3),Y(8,-3),X(8,3),Y(8,3),X(len-7,2),Y(len-7,2),X(len-1,1),Y(len-1,1),
            X(len-6,-2),Y(len-6,-2));
        p.Line(edge,X(8,2),Y(8,2),X(len-2,1),Y(len-2,1));
        p.Line(pxSteelDark,X(8,-2),Y(8,-2),X(len-6,-1),Y(len-6,-1));
        float gleam=flat&&frame==6?.90f:.64f;
        p.Line(flat&&frame==6?pxGleam:pxSilver,X(len*(gleam-.16f),2),Y(len*(gleam-.16f),2),X(len*gleam,2),Y(len*gleam,2));
        p.Line(p.WeaponStyle==1?new Color32(202,124,75,255):pxBrass,X(5,-5),Y(5,-5),X(6,5),Y(6,5));
        p.Line(pxHide,X(-5,0),Y(-5,0),X(3,0),Y(3,0));
        p.Set(X(8,0),Y(8,0),pxGlass);
    }


    static void PixelKnightLeg(WalkerPixels p,int x,int y,int footX,int footY,bool near,int toe,bool running)
    {
        int kx=(x+footX)/2+toe*(running?3:2);
        int ky=(y+footY)/2-(running?3:1);
        var steel=near?pxSteel:pxSteelDark;
        var shine=near?pxCool:pxSteel;
        int boot=footX+toe*5;
        p.P(pxInk,x-4,y,x+3,y-1,kx+4,ky-2,footX+3,footY-9,boot+3,footY-5,boot+2,footY,footX-4,footY,
            footX-5,footY-7,kx-4,ky+1);
        p.P(pxHide,x-3,y+1,x+2,y,kx+2,ky-2,kx-2,ky+2);
        p.P(steel,kx-3,ky-2,kx+2,ky-3,kx+3,ky+2,footX+1,footY-7,footX-2,footY-6);
        p.P(steel,footX-3,footY-7,footX+2,footY-8,boot+2,footY-5,boot+1,footY-2,footX-3,footY-2);
        p.Line(shine,kx-2,ky-2,kx+1,ky-3);
        p.Line(shine,kx+2,ky+1,footX+1,footY-8);
        p.Line(pxSteelDark,footX-2,footY-3,boot+1,footY-3);
    }

    static void PixelKnightArm(WalkerPixels p,int x,int y,int handX,int handY,bool near,int forward)
    {
        int elx=(x+handX)/2+2*forward,ely=(y+handY)/2+2;
        var mid=near?pxSteel:pxSteelDark;
        var hi=near?pxCool:pxSteel;
        p.P(pxInk,x-4,y-2,x+4,y-2,elx+3,ely-2,handX+3,handY-3,handX+3,handY+2,
            handX-2,handY+3,elx-3,ely+2,x-4,y+7);
        p.P(mid,x-4,y-2,x+3,y-2,x+5,y+3,x+2,y+6,x-5,y+5,x-5,y+1);
        p.P(pxSteelDark,x-4,y+5,x+4,y+3,elx+2,ely,elx-2,ely+2);
        p.P(mid,elx-2,ely,elx+2,ely-2,handX+2,handY-2,handX-1,handY+1,elx-1,ely+2);
        p.P(pxHide,handX-3,handY-1,handX+2,handY-2,handX+2,handY+2,handX-2,handY+2);
        p.Line(hi,x-3,y,x+1,y-2);p.Line(hi,x-3,y+3,x+3,y+2);
        p.Line(hi,elx,ely-2,handX+1,handY-2);
        if(near){p.Set(x-2,y,pxSilver);p.Set(x+1,y-2,pxSilver);}
    }

    static void PixelKnightCloth(WalkerPixels p,int x,int y,int stretch,int wind,int drift,bool cape)
    {
        if(cape){
            int hem=y+40-stretch/2;
            p.P(pxInk,x-10,y-1,x+8,y-3,x+12,y+6,x+8+wind,hem-18,x+12+wind,hem-2,x+7+wind,hem-5,
                x+2+wind,hem+4,x-2+wind,hem-4,x-9+wind,hem+1,x-7+wind,hem-10,x-13+wind,hem-15,x-9,y+10);
            p.P(pxRagDark,x-9,y,x+7,y-2,x+10,y+6,x+7+wind,hem-17,x+11+wind,hem-3,x+6+wind,hem-7,
                x+2+wind,hem+3,x-2+wind,hem-6,x-8+wind,hem-1,x-6+wind,hem-11,x-12+wind,hem-15,x-8,y+11);
            p.P(pxRag,x-7,y+2,x-3,y+1,x-2+wind/2,y+20,x-1+wind,hem-6,x-5+wind,hem-3,x-4+wind,hem-13,x-8,y+13);
            p.P(pxRag,x+4,y,x+8,y+2,x+5+wind/2,y+16,x+8+wind,hem-8,x+4+wind,hem-9,x+1+wind/2,y+20);
            p.Line(pxRagLight,x-7,y+3,x-9,y+12);p.Line(pxRagLight,x-9,y+12,x-6+wind/2,y+20);
            p.Line(pxRagLight,x+5,y+2,x+3+wind/2,y+16);p.Line(pxRagLight,x-1+wind,hem-6,x+1+wind,hem);
            p.Set(x+1+wind,hem-2,pxThread);
        }
        // Long cord-like torn scarf: the blade and scarf point in opposite directions.
        int endX=x-18-stretch-drift,endY=y+14-stretch/3;
        p.P(pxInk,x+2,y-3,x-8,y-7,x-15,y-3,x-24,y+2,endX,endY,endX-4,endY-5,
            endX-9,endY-7,endX-4,endY-8,endX-8,endY-11,x-19,y+3,x-11,y+4,x+2,y+3);
        p.P(pxRag,x+1,y-3,x-9,y-5,x-15,y-2,x-23,y+3,endX-1,endY-1,endX-4,endY-6,
            endX-8,endY-7,endX-4,endY-9,endX-6,endY-10,x-18,y+4,x-11,y+3,x+1,y+2);
        p.Line(pxThread,x-1,y-4,x-9,y-5);p.Line(pxRagLight,x-9,y-5,x-20,y+1);
        p.Line(pxRagLight,x-19,y+3,endX-4,endY-7);p.Set(endX-8,endY-9,pxRag);
    }


    static void PixelKnightTorso(WalkerPixels p,int x,int y,int profile,bool rear,int torsoTilt)
    {
        int shoulder=profile==2?7:profile==1||profile==3?9:10;
        int waist=profile==2?4:6, right=rear?1:profile==2?2:0;
        int lower=x-torsoTilt;
        p.P(pxInk,x-shoulder-1,y+1,x-5,y-5,x+5,y-5,x+shoulder+1,y-1,x+shoulder+1,y+7,
            lower+waist+right,y+19,lower+waist+1,y+26,lower+4,y+32,lower-3,y+31,
            lower-waist-1,y+27,lower-waist+right,y+18,x-shoulder-1,y+9);
        p.P(pxSteelDark,x-shoulder,y+2,x-5,y-3,x+5,y-4,x+shoulder,y,x+shoulder,y+7,
            lower+waist-1+right,y+18,lower+waist,y+24,lower-waist,y+24,lower-waist+right,y+18,x-shoulder,y+7);
        p.P(pxSteel,x-shoulder,y+2,x-6,y-2,x+2,y,x+3+right,y+8,lower+right,y+15,
            lower-waist+right,y+13,x-shoulder+1,y+7);
        p.P(pxSteel,x+2,y,x+shoulder-1,y,x+shoulder,y+5,lower+waist+right,y+12,lower+right,y+15,x+3+right,y+8);
        p.Line(pxCool,x-shoulder,y+2,x-5,y-2);p.Line(pxCool,x+2,y+1,x+shoulder-1,y+1);
        p.Line(pxCool,x-4,y+3,x+right,y+7);p.Line(pxCool,x+right,y+7,x+shoulder-2,y+4);
        p.Line(pxShadow,lower-waist,y+13,lower+waist,y+13);
        p.Line(pxCool,lower-waist+1,y+16,lower+waist-1,y+15);
        p.Line(pxSteel,lower-waist+1,y+19,lower+waist-1,y+18);
        p.Line(pxRagLight,lower-waist,y+22,lower+waist,y+21);
        p.Line(pxRag,lower-waist,y+23,lower+waist+1,y+24);
        p.Line(pxBrass,lower+1+right,y+21,lower+2+right,y+22);
        p.P(pxSteelDark,lower-6,y+23,lower-1,y+23,lower-1,y+31,lower-4,y+29);
        p.P(pxSteel,lower+1,y+24,lower+6,y+23,lower+4,y+29,lower+2,y+32);
        p.Line(pxCool,lower+1,y+24,lower+4,y+24);
        p.Set(x-shoulder+2,y+2,pxSilver);p.Set(x+shoulder-2,y+2,pxSilver);
        PaintGearTorsoTrim(p,x,y,waist,shoulder,lower,rear);
    }


    static void PixelKnightHead(WalkerPixels p,int x,int y,int d)
    {
        bool rear=d>=3,side=d==2;
        int f=side?3:d==1?1:d==3?-1:0;
        // Narrow dark visor beneath the reference's high swept single spike.
        p.P(pxInk,x-4,y-14,x-1,y-9,x+1,y-5,x+5,y-3,x+6+f,y+3,x+6+f,y+10,
            x+3+f,y+15,x-5,y+15,x-7,y+9,x-6,y-1,x-5,y-5);
        p.P(pxSteelDark,x-4,y-13,x-1,y-8,x+1,y-4,x+4,y-2,x+5+f,y+3,x+5+f,y+10,
            x+3+f,y+13,x-4,y+13,x-6,y+8,x-5,y,x-5,y-4);
        p.P(pxSteel,x-3,y-11,x,y-6,x+3,y-2,x+5+f,y+3,x+3+f,y+6,x-1,y+4,x-4,y-2);
        p.Line(pxCool,x-4,y-13,x-2,y-6);p.Line(pxCool,x-1,y-5,x+3,y-2);
        p.Set(x-3,y-10,pxSilver);p.Set(x+2,y-3,pxSilver);
        if(!rear){
            p.P(pxShadow,x-4,y+4,x+6+f,y+5,x+5+f,y+10,x+2+f,y+11,x-2,y+10);
            if(!side){p.Set(x-3,y+6,pxTan);p.Set(x-2,y+6,pxSilver);}
            p.Line(pxSilver,x+f+1,y+6,x+f+3,y+6);
            p.P(pxSteel,x-1,y+9,x+5+f,y+7,x+4+f,y+11,x+1,y+13,x-3,y+12);
            p.Set(x+f+3,y+7,pxCool);
        }else{
            p.Line(pxSteel,x-5,y+4,x-4,y+9);p.Line(pxCool,x-5,y+4,x-4,y+6);
            p.Line(pxShadow,x+1,y+1,x+2+f,y+9);p.Set(x+1,y+9,pxSteel);
        }
        p.P(pxRagDark,x-5,y+11,x+3+f,y+12,x+6+f,y+16,x+2+f,y+18,x-5,y+16,x-7,y+13);
        p.Line(pxRagLight,x-6,y+13,x-1,y+13);p.Line(pxRag,x-1,y+14,x+3+f,y+16);
    }


    // Locomotion uses planted contact marks and explicit articulated knees/elbows.
    // Positions are authored in side-view pixels, then projected for each of the five sprite angles.
    static readonly int[] pxFastStep={17,10,3,-4,-11,-17,-20,-17,-9,1,10,16},
        pxFastLift={0,0,0,0,0,2,8,13,15,11,6,2},
        pxFastPitch={-2,0,0,1,5,9,10,7,3,0,-3,-4},
        pxFastBob={1,2,2,1,0,-1,1,2,2,1,0,-1},
        pxFastLeadArm={-9,-9,-6,-2,3,6,8,8,5,1,-4,-8},
        pxFastShoulder={1,2,2,1,0,-1,-1,-2,-2,-1,0,1};
    static readonly int[] pxDashBody={-2,2,8,10,9,6,3,0},pxDashBob={7,8,6,6,7,9,5,2},
        pxDashNearStep={5,9,12,13,18,18,12,6},pxDashFarStep={-5,-10,-18,-21,-15,-12,-8,-4},
        pxDashNearLift={0,3,9,12,6,0,0,0},pxDashFarLift={0,1,4,7,4,2,0,0},
        pxDashTrail={8,15,26,30,28,21,14,9},pxDashTailWave={-1,-3,-5,-4,-2,0,3,3},
        pxDashBlade={24,-19,-66,-81,-75,-54,-23,20};
    static readonly float[] pxDashBeats={.085f,.165f,.285f,.44f,.62f,.77f,.91f};

    static int PixelDashCel(float progress)
    {
        int index=0;
        while(index<pxDashBeats.Length&&progress>=pxDashBeats[index])index++;
        return index;
    }

    readonly struct PxJoint
    {
        public readonly int x,y;
        public PxJoint(int x,int y){this.x=x;this.y=y;}
    }

    static PxJoint PixelProjectJoint(int x,float h,float forward,float xView,float yView,int lane)
    {
        return new PxJoint(x+lane+Mathf.RoundToInt(forward*xView),Mathf.RoundToInt(h+forward*yView));
    }

    static void PixelJointBar(WalkerPixels p,PxJoint start,PxJoint end,int rootWidth,int endWidth,bool light,bool leather=false)
    {
        float dx=end.x-start.x,dy=end.y-start.y;
        float inv=1f/Mathf.Max(1f,Mathf.Sqrt(dx*dx+dy*dy));
        float nx=-dy*inv,ny=dx*inv;
        int X(PxJoint j,int w){return Mathf.RoundToInt(j.x+nx*w);}
        int Y(PxJoint j,int w){return Mathf.RoundToInt(j.y+ny*w);}
        p.P(pxInk,X(start,-rootWidth),Y(start,-rootWidth),X(start,rootWidth),Y(start,rootWidth),
            X(end,endWidth),Y(end,endWidth),X(end,-endWidth),Y(end,-endWidth));
        p.P(leather?pxHide:light?pxSteel:pxSteelDark,
            X(start,1-rootWidth),Y(start,1-rootWidth),X(start,rootWidth-1),Y(start,rootWidth-1),
            X(end,endWidth-1),Y(end,endWidth-1),X(end,1-endWidth),Y(end,1-endWidth));
        p.Line(light?pxCool:pxSteel,X(start,rootWidth-1),Y(start,rootWidth-1),X(end,endWidth-1),Y(end,endWidth-1));
    }

    static void PixelMoveFoot(WalkerPixels p,int x,int lane,int hipY,float hipLead,float step,int lift,
        int toeCurl,float xView,float yView,bool near,bool dash)
    {
        float ground=pixelBaseline-lift,ankle=ground-5f;
        float dz=step-hipLead,dy=ankle-hipY;
        float dist=Mathf.Max(1,Mathf.Sqrt(dz*dz+dy*dy));
        float along=Mathf.Min(dist,31f)*.51f;
        float bend=Mathf.Sqrt(Mathf.Max(1,16f*16f-along*along));
        // A running knee folds forward while the heel recovers behind it.
        // Keep the established dash silhouette; it deliberately uses the opposite fold.
        float fold=dash?1f:-1f;
        float kneeZ=hipLead+dz/dist*along+dy/dist*bend*fold;
        float kneeY=hipY+dy/dist*along-dz/dist*bend*fold;
        PxJoint hip=PixelProjectJoint(x,hipY,hipLead,xView,yView,lane);
        PxJoint knee=PixelProjectJoint(x,kneeY,kneeZ,xView,yView,lane);
        PxJoint foot=PixelProjectJoint(x,ankle,step,xView,yView,lane);
        PixelJointBar(p,hip,knee,near?4:3,3,near,true);
        PixelJointBar(p,knee,foot,3,2,near);
        int fwd=Mathf.RoundToInt(6*xView);
        int pitch=Mathf.RoundToInt(toeCurl*(.3f+.7f*xView)*.53f);
        // During stance only the toe rolls; the support point stays on the authored ground line.
        int sole=Mathf.RoundToInt(ground+step*yView);
        int toe=sole+(lift==0?Mathf.Min(0,pitch):pitch);
        p.P(pxInk,foot.x-3,foot.y-2,foot.x+2,foot.y-2,foot.x+2+fwd,toe-3,foot.x+2+fwd,toe,
            foot.x-2,sole,foot.x-4,sole-2);
        p.P(near?pxSteel:pxSteelDark,foot.x-2,foot.y-1,foot.x+1,foot.y-1,foot.x+1+fwd,toe-3,
            foot.x+1+fwd,toe-1,foot.x-2,sole-1,foot.x-3,sole-2);
        p.Line(near?pxCool:pxSteel,knee.x-2,knee.y,knee.x+1,knee.y);
        p.Set(foot.x+fwd,toe-3,near?pxSilver:pxCool);
    }

    static void PixelSetArm(WalkerPixels p,PxJoint shoulder,PxJoint elbow,PxJoint grip,bool near)
    {
        PixelJointBar(p,shoulder,elbow,4,3,near,true);
        PixelJointBar(p,elbow,grip,3,2,near);
        int x=shoulder.x,y=shoulder.y;
        p.P(pxInk,x-5,y,x-2,y-3,x+3,y-3,x+5,y+2,x+3,y+6,x-5,y+5);
        p.P(near?pxSteel:pxSteelDark,x-4,y,x-2,y-2,x+2,y-2,x+4,y+2,x+2,y+5,x-4,y+4);
        p.Line(near?pxCool:pxSteel,x-3,y,x+2,y-2);
        p.Line(near?pxSteelDark:pxShadow,x-4,y+3,x+3,y+2);
        if(near)p.Set(x-2,y,pxSilver);
        p.P(pxHide,grip.x-2,grip.y-2,grip.x+2,grip.y-2,grip.x+2,grip.y+2,grip.x-2,grip.y+3);
        if(near)p.Set(grip.x+1,grip.y-1,pxCool);
    }

    static void PixelMotionMantle(WalkerPixels p,int x,int y,int speed,int wave,int direction,bool dash)
    {
        bool side=direction>0&&direction<4;
        int trail=Mathf.RoundToInt(speed*(side?1f:.53f));
        int tailX=x-18-trail,tailY=y+29-trail/3+wave;
        // The broad cloth has weight; the torn cord keeps moving one pose after the shoulders.
        p.P(pxInk,x+4,y-3,x-6,y-4,x-14,y+2,x-22-trail/3,y+9,tailX,tailY-5,tailX+5,tailY-5,
            tailX+1,tailY+1,tailX+8,tailY-2,tailX+7,tailY+6,tailX+12,tailY+4,x-11,y+29,x-5,y+15,x+4,y+7);
        p.P(pxRagDark,x+3,y-2,x-7,y-3,x-14,y+3,x-21-trail/3,y+10,tailX+1,tailY-4,tailX+6,tailY-4,
            tailX+3,tailY,tailX+9,tailY-1,tailX+8,tailY+5,tailX+13,tailY+3,x-11,y+28,x-6,y+14,x+3,y+7);
        p.P(pxRag,x-8,y-1,x-14,y+3,x-20-trail/3,y+9,tailX+3,tailY-4,tailX+8,tailY-4,tailX+6,tailY,
            x-18-trail/3,y+13,x-8,y+9);
        p.P(pxRag,x-9,y+7,x-12,y+13,tailX+11,tailY+2,tailX+9,tailY+5,x-11,y+27,x-5,y+10);
        p.Line(pxRagLight,x-3,y-2,x-13,y+3);p.Line(pxRagLight,x-13,y+3,x-21-trail/3,y+9);
        p.Line(pxRagLight,x-18-trail/3,y+11,tailX+6,tailY-2);
        int stringX=tailX+3-Mathf.Min(trail/5,5),stringY=tailY-9+wave-(dash?2:0);
        p.Line(pxRagDark,x-6,y-4,x-17,y-2);
        p.Line(pxThread,x-17,y-2,x-22-trail/3,stringY-2);
        p.Line(pxRagLight,x-22-trail/3,stringY-2,stringX,stringY);
        p.Set(stringX+1,stringY-1,pxThread);
    }

    static void PixelRunMantle(WalkerPixels p,int x,int y,int d,int wave,bool ease)
    {
        int spread=d==2?27:d==1||d==3?20:7;
        int tail=x-spread+wave/2,hem=y+(d==2?24:34)+wave+(ease?4:0);
        p.P(pxInk,x-8,y-3,x+6,y-4,x+8,y+5,x+4,y+16,tail+8,hem-4,
            tail+6,hem+1,tail+3,hem-2,tail,hem+4,tail-3,hem-2,tail-7,hem-1,
            tail-4,hem-7,x-10,y+9);
        p.P(pxRagDark,x-7,y-2,x+5,y-3,x+7,y+5,x+3,y+15,tail+6,hem-4,
            tail+5,hem-1,tail+3,hem-3,tail,hem+2,tail-2,hem-4,tail-5,hem-3,
            tail-3,hem-8,x-9,y+9);
        p.P(pxRag,x-6,y,x-2,y-1,x-2,y+8,tail+3,hem-7,tail,hem-1,tail-2,hem-7,x-7,y+9);
        p.Line(pxRagLight,x-6,y+1,x-7,y+8);
        p.Line(pxRagLight,x-7,y+8,tail-2,hem-8);
        p.Set(tail,hem-1,pxThread);
    }

    static void DrawPixelDrive(WalkerPixels p,int direction,int frame,bool dash,bool easer)
    {
        bool rear=direction>=3,side=direction==2;
        float xView=side?1f:direction==1||direction==3?.75f:dash?.20f:.07f;
        float yView=direction==0?.32f:direction==1?.22f:direction==3?-.22f:direction==4?-.30f:0f;
        float stretch=easer?.63f:1f;
        int other=(frame+6)%12;
        int origin=pixelW/2-3, lane=side?3:5;
        int bob=dash?pxDashBob[frame]:pxFastBob[frame];
        int drive=dash?pxDashBody[frame]:Mathf.RoundToInt((7+pxFastShoulder[frame])*stretch);
        int center=origin+Mathf.RoundToInt(drive*xView);
        int visualHipY=(dash?57:54)+bob;
        int shouldersY=(dash?30:31)+bob;
        float leadingHip=dash?drive*.33f:drive*.20f;
        float stepNear=dash?pxDashNearStep[frame]:pxFastStep[frame]*stretch;
        float stepFar=dash?pxDashFarStep[frame]:pxFastStep[other]*stretch;
        int liftNear=dash?pxDashNearLift[frame]:Mathf.RoundToInt(pxFastLift[frame]*stretch);
        int liftFar=dash?pxDashFarLift[frame]:Mathf.RoundToInt(pxFastLift[other]*stretch);
        int toeNear=dash?(frame>=4&&frame<=6?-3:5):pxFastPitch[frame];
        int toeFar=dash?(frame>=2&&frame<=4?7:2):pxFastPitch[other];
        int sash=dash?pxDashTrail[frame]:Mathf.RoundToInt(22*stretch);
        int wave=dash?pxDashTailWave[frame]:
            Mathf.RoundToInt(Mathf.Sin((frame-1)*Mathf.PI/6f)*4*stretch);
        // Preserve the wide stride profile without turning the chest/pauldrons into a wider silhouette.
        int armSpread=side?4:dash?8:6;
        int pump=dash?0:Mathf.RoundToInt(pxFastLeadArm[frame]*stretch*xView);
        var nearShoulder=new PxJoint(center+armSpread,shouldersY+2);
        var farShoulder=new PxJoint(center-armSpread,shouldersY+1);
        var nearElbow=new PxJoint(nearShoulder.x-5+pump/2,shouldersY+(dash?13:12));
        var farElbow=new PxJoint(farShoulder.x-3-pump/2,shouldersY+(dash?9:12));
        var nearGrip=new PxJoint(nearShoulder.x-1+pump,shouldersY+(dash?16:18)-Mathf.Abs(pump)/4);
        var farGrip=new PxJoint(farShoulder.x+4-pump,shouldersY+(dash?10:15)-Mathf.Abs(pump)/4);
        if(dash){
            nearElbow=new PxJoint(nearShoulder.x-Mathf.RoundToInt((frame>=2&&frame<=5?9:4)*xView),shouldersY+11);
            nearGrip=new PxJoint(nearShoulder.x-Mathf.RoundToInt((frame>=2&&frame<=5?13:4)*xView),shouldersY+16);
            farGrip=new PxJoint(farShoulder.x+Mathf.RoundToInt((frame>=2&&frame<=5?12:5)*xView),shouldersY+10);
        }
        if(!rear){
            if(dash)PixelMotionMantle(p,center-3,shouldersY+1,sash,wave,direction,true);
            else PixelRunMantle(p,center-2,shouldersY+1,direction,wave,easer);
        }
        if(rear)PixelKnightBlade(p,nearGrip.x,nearGrip.y,dash?4:6,frame,direction);
        PixelMoveFoot(p,origin,-lane,visualHipY,leadingHip,stepFar,liftFar,toeFar,xView,yView,false,dash);
        PixelMoveFoot(p,origin,lane,visualHipY,leadingHip,stepNear,liftNear,toeNear,xView,yView,true,dash);
        PixelSetArm(p,farShoulder,farElbow,farGrip,false);
        PixelKnightTorso(p,center,shouldersY,direction,rear,Mathf.RoundToInt((drive-leadingHip)*xView));
        if(rear){
            if(dash)PixelMotionMantle(p,center+1,shouldersY+1,sash,wave,direction,true);
            else PixelRunMantle(p,center,shouldersY+1,direction,wave,easer);
        }
        PixelKnightHead(p,center+(side?2:1)+Mathf.RoundToInt((dash?4:3)*xView),shouldersY-12+(dash?2:0),direction);
        if(!rear)PixelKnightBlade(p,nearGrip.x,nearGrip.y,dash?4:6,frame,direction);
        PixelSetArm(p,nearShoulder,nearElbow,nearGrip,true);
    }

    static void DrawPixelDefense(WalkerPixels p,int direction,int frame,bool parry)
    {
        bool rear=direction>=3,side=direction==2;
        int x=pixelW/2-4,y=33+(frame==2?1:0),s=side?5:9;
        int handX=x+(parry&&frame==1?11:4),handY=y+(parry&&frame==1?8:frame==0?12:8);
        PixelKnightCloth(p,x-2,y+1,parry?6:3,-3,frame,!rear);
        PixelKnightLeg(p,x-4,y+24,x-7,pixelBaseline,false,side?1:0,false);
        PixelKnightLeg(p,x+4,y+24,x+8,pixelBaseline,true,side?1:0,false);
        if(rear)PixelKnightBlade(p,handX,handY,parry?8:7,frame,direction);
        PixelSetArm(p,new PxJoint(x-s,y+2),new PxJoint(x-s-2,y+12),new PxJoint(handX-4,handY+4),false);
        PixelKnightTorso(p,x,y,direction,rear,1);
        if(rear)PixelKnightCloth(p,x+1,y+1,parry?5:2,-4,frame,true);
        PixelKnightHead(p,x+(side?2:0),y-12,direction);
        if(!rear)PixelKnightBlade(p,handX,handY,parry?8:7,frame,direction);
        PixelSetArm(p,new PxJoint(x+s,y+1),new PxJoint(x+s+3,y+11),new PxJoint(handX,handY),true);
    }

    static void DrawPixelWalker(WalkerPixels p,int d,int k)
    {
        if(k>=pxSwimStart){DrawAeloriaSwimCel(p,d,k-pxSwimStart);return;}
        if(k>=pxGuardStart&&k<pxBackhandStart){
            DrawPixelDefense(p,d,k>=pxParryStart?k-pxParryStart:k-pxGuardStart,k>=pxParryStart);return;
        }
        if(k>=pxRunStart&&k<pxGuardStart){
            bool ease=k>=pxRunBlendStart;
            DrawPixelDrive(p,d,k-(ease?pxRunBlendStart:pxRunStart),false,ease);return;
        }
        if(k>=pxDodgeStart&&k<pxHurt){DrawDashMotion(p,d,k-pxDodgeStart);return;}
        int type,frame,pattern=0;
        if(k>=pxBackhandStart){
            pattern=k>=pxChopStart?2:1;
            type=2;frame=k-(pattern==2?pxChopStart:pxBackhandStart);
        }
        else if(k==pxHurt){type=5;frame=0;}
        else if(k>=pxCastStart){type=3;frame=k-pxCastStart;}
        else if(k>=pxSlashStart){type=2;frame=k-pxSlashStart;}
        else if(k>=pxWalkStart){type=1;frame=k-pxWalkStart;}
        else {type=0;frame=k-pxIdleStart;}
        bool rear=d>=3,side=d==2,slash=type==2;
        float horizontal=side?1f:(d==1||d==3)?.79f:.23f;
        int x=pixelW/2-4,y=30;
        int bob=type==1?pxWalkBob[frame]:slash?pxSlashBob[frame]:type==5?-2:frame==1?1:0;
        int lean=slash?(pattern==1?-pxSlashLean[frame]:pattern==2?Mathf.Max(0,pxSlashLean[frame]):pxSlashLean[frame]):0;
        int hipShift=slash?Mathf.Max(lean-2,0):lean;
        int nearStep=type==1?pxWalkFoot[frame]:slash?pxSlashBrace[frame]:0;
        int farStep=type==1?pxWalkFoot[(frame+3)%6]:slash?-3:-nearStep/2;
        int nearLift=type==1?pxWalkLift[frame]:slash?pxSlashLift[frame]:0;
        int farLift=type==1?pxWalkLift[(frame+3)%6]:0;
        int flutter=type==1?6:slash?frame>=6?8:3:type==3?4+frame:2+frame;
        int drift=frame%3,cx=x+lean,cy=y+bob;
        int armSpread=side?5:9;
        int nearX=cx+armSpread+2,nearY=cy+23,farX=cx-armSpread,farY=cy+23;
        if(type==1){
            nearX+=Mathf.RoundToInt(pxWalkArm[frame]*horizontal);farX-=Mathf.RoundToInt(pxWalkArm[frame]*horizontal);
            nearY-=Mathf.Abs(pxWalkArm[frame])/2;farY-=Mathf.Abs(pxWalkArm[frame])/2;
        }else if(slash){
            nearX+=(pattern==1?pxBackHandX[frame]:pattern==2?pxChopHandX[frame]:pxSlashHandX[frame]);
            nearY+=(pattern==1?pxBackHandY[frame]:pattern==2?pxChopHandY[frame]:pxSlashHandY[frame]);
            farX=nearX-(side?6:7);farY=nearY+3;
            if(frame==0||frame>=9){farX=cx-armSpread+2;farY=cy+21;}
        }else if(type==3){
            nearX+=pxCastArm[frame];nearY+=pxCastHand[frame];farX-=frame+2;farY-=6;
        }
        int width=side?3:6, forward=side||d==1||d==3?1:0;
        bool bladeFar=rear&&(slash?frame<5:type!=3);
        if(bladeFar)PixelKnightBlade(p,nearX,nearY,type,frame,d,pattern);
        PixelKnightCloth(p,cx-2,cy+1,flutter,-3-drift,drift,!rear||d==3);
        PixelKnightLeg(p,x+hipShift-width,cy+26,x-width+Mathf.RoundToInt(farStep*horizontal),
            pixelBaseline-farLift,false,forward,false);
        PixelKnightLeg(p,x+hipShift+width,cy+26,x+width+Mathf.RoundToInt(nearStep*horizontal),
            pixelBaseline-nearLift,true,forward,false);
        PixelKnightArm(p,cx-armSpread,cy+2,farX,farY,false,forward);
        PixelKnightTorso(p,cx,cy,d,rear,lean-hipShift);
        if(rear)PixelKnightCloth(p,cx+1,cy+1,flutter,-4-drift,drift,true);
        PixelKnightHead(p,cx+(side?2:0),cy-13,d);
        if(!bladeFar)PixelKnightBlade(p,nearX,nearY,type,frame,d,pattern);
        PixelKnightArm(p,cx+armSpread,cy+1,nearX,nearY,true,forward);
        if(type==3&&frame>=2){
            p.Set(nearX+5,nearY-8,pxGlass);p.Set(nearX+3,nearY-12,pxSteel);
            p.Set(nearX-2,nearY-8,pxGleam);p.Set(nearX+9,nearY-3,pxGlass);
        }
    }

    void BuildAeloriaPlayer(Transform root)
    {
        var shader=Resources.Load<Shader>("AeloriaPixelPlayer");
        if(!shader||!shader.isSupported){BuildAeloriaPlayer3D(root);return;}
        int width=pixelW*pixelAtlasColumns,height=pixelH*pixelAngles*pixelAtlasRows;
        var colors=PaintGearPixelAtlas();
        walkerPixelAtlas=new Texture2D(width,height,TextureFormat.RGBA32,false){
            name="Aeloria / hand-drawn direction and motion atlas",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
            anisoLevel=0
        };
        walkerPixelAtlas.SetPixels32(colors);walkerPixelAtlas.Apply(false,false);
        walkerPixelFrames=new Sprite[pixelFrames*pixelAngles];
        for(int d=0;d<pixelAngles;d++)for(int f=0;f<pixelFrames;f++){
            var sprite=Sprite.Create(walkerPixelAtlas,new Rect(pixelW*(f%pixelAtlasColumns),pixelH*(d*pixelAtlasRows+f/pixelAtlasColumns),pixelW,pixelH),
                new Vector2(.5f,1-pixelBaseline/(float)pixelH),37f,0,SpriteMeshType.FullRect);
            sprite.name="Tether-Walker ink cel "+d+"/"+f;walkerPixelFrames[d*pixelFrames+f]=sprite;
        }
        var holder=WalkerJoint(root,"Hand-drawn Tether-Walker cels",new Vector3(0,.012f,0));
        walkerPixelMaterial=new Material(shader){name="Point-sampled character cels"};
        walkerPixelRenderer=holder.gameObject.AddComponent<SpriteRenderer>();
        walkerPixelRenderer.sharedMaterial=walkerPixelMaterial;walkerPixelRenderer.sprite=walkerPixelFrames[4*pixelFrames];
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=FacePixelWalkerForRender;
        UpdateAeloriaPixelFacing();
    }



    // Repaint the live atlas in place when gear changes. Existing directional and
    // animated Sprite objects stay bound to that very same texture; the inventory
    // samples its idle cel instead of creating a second character model.
    int gearArtSignature=-1;
    int GearArtSignature()=>GearWeaponStyle|GearArmorStyle<<4|GearBookStyle<<8;
    Color32[] PaintGearPixelAtlas(){
        var colors=new Color32[pixelW*pixelAtlasColumns*pixelH*pixelAngles*pixelAtlasRows];
        int weapon=GearWeaponStyle,armor=GearArmorStyle,book=GearBookStyle;
        for(int d=0;d<pixelAngles;d++)for(int f=0;f<pixelFrames;f++)
            DrawPixelWalker(new WalkerPixels(colors,d,f,weapon,armor,book),d,f);
        gearArtSignature=GearArtSignature();return colors;
    }
    void RefreshGearPixelArt(){
        if(!walkerPixelAtlas||gearArtSignature==GearArtSignature())return;
        walkerPixelAtlas.SetPixels32(PaintGearPixelAtlas());walkerPixelAtlas.Apply(false,false);
    }

    static Color32 GearClothColor(Color32 c,int style){
        if(style==0)return c;
        int band=c.Equals(pxRagDark)?0:c.Equals(pxRag)?1:c.Equals(pxRagLight)?2:c.Equals(pxThread)?3:-1;
        if(band<0)return c;
        if(style==1)return band switch {
            0=>new Color32(49,35,24,255),1=>new Color32(95,64,37,255),
            2=>new Color32(143,103,57,255),_=>new Color32(192,148,80,255)
        };
        if(style==2)return band switch {
            0=>new Color32(22,38,57,255),1=>new Color32(34,64,94,255),
            2=>new Color32(64,104,132,255),_=>new Color32(89,139,157,255)
        };
        return band switch {
            0=>new Color32(30,43,34,255),1=>new Color32(50,74,50,255),
            2=>new Color32(79,106,62,255),_=>new Color32(122,139,77,255)
        };
    }
    static void PaintGearTorsoTrim(WalkerPixels p,int x,int y,int waist,int shoulder,int lower,bool rear){
        int style=p.ArmorStyle;
        if(style!=0){
            Color32 rim=style==1?new(181,131,68,255):style==2?new(110,154,178,255):new(131,154,93,255);
            Color32 plate=style==1?new(91,72,53,255):style==2?new(49,74,98,255):new(62,86,57,255);
            p.P(plate,x-shoulder+1,y+1,x-4,y-2,x,y+8,x-4,y+10,x-shoulder+2,y+7);
            p.P(plate,x+1,y+7,x+6,y-1,x+shoulder-1,y+1,x+shoulder-2,y+7,x+3,y+10);
            p.Line(rim,x-shoulder+1,y+1,x-4,y-2);p.Line(rim,x+6,y-1,x+shoulder-1,y+1);
            p.Line(rim,lower-waist+1,y+18,lower+waist-1,y+17);
            if(style==3)for(int i=-1;i<=1;i++)p.Set(lower+2*i,y+12+Mathf.Abs(i),rim);
        }
        if(p.BookStyle==0||rear)return;
        int ox=lower+waist+1,oy=y+20;
        Color32 cover=p.BookStyle switch {
            1=>new(119,66,40,255),2=>new(38,77,101,255),3=>new(100,83,49,255),
            4=>new(110,87,112,255),_=>new(49,104,66,255)
        };
        p.P(pxInk,ox-4,oy,ox+4,oy-1,ox+5,oy+8,ox-3,oy+9);
        p.P(cover,ox-3,oy+1,ox+3,oy,ox+4,oy+7,ox-2,oy+8);
        p.Line(pxGleam,ox+1,oy+7,ox+3,oy+7);p.Set(ox,oy+3,pxBrass);
    }

    void AnimateAeloriaPlayer(float dt,float speed,bool grounded)
    {
        if(!walkerPixelRenderer){AnimateAeloriaPlayer3D(dt,speed,grounded);return;}
        walkerPixelClock+=dt;walkerStrideLive=false;
        bool cast=pendingMagic!=AeloriaEcho.Magic.Unmarked;
        bool dashing=dodge>0f;
        if(walkerPixelWasDashing&&!dashing)walkerPixelStep=.015f; // match the recovery cel's planted leading boot
        walkerPixelWasDashing=dashing;
        if(dashing)walkerPixelFrame=pxDodgeStart+PixelDashCel(Mathf.Clamp01(1-dodge/DashDuration));
        else if(aeloriaSwimming&&!HorseMounted){
            walkerPixelSprinting=false;walkerPixelRunBlend=0;
            walkerPixelFrame=AeloriaSwimAnimationCel(dt,speed);
        }
        else if(parryFlash>0f){
            float phase=Mathf.Clamp01(1f-parryFlash/.19f);
            walkerPixelFrame=pxParryStart+(phase<.21f?0:phase<.64f?1:2);
        }else if(blink>.28f)walkerPixelFrame=pxHurt;
        else if(attack>0f){
            float progress=Mathf.Clamp01(1-attack/(cast?.62f:MeleeSwingDuration));
            walkerPixelFrame=cast?pxCastStart+Mathf.Clamp(Mathf.FloorToInt(progress*4),0,3):(bladePattern==1?pxBackhandStart:bladePattern==2?pxChopStart:pxSlashStart)+PixelSlashCel(progress);
        }else if(guardHeld){
            walkerPixelFrame=pxGuardStart+(guardParryLeft>.10f?0:1+(Mathf.FloorToInt(walkerPixelClock*1.9f)%2));
        }else if(speed>.20f&&grounded){
            walkerPixelSprinting=walkerPixelSprinting?speed>4.35f:speed>=4.65f;
            walkerPixelRunBlend=Mathf.MoveTowards(walkerPixelRunBlend,walkerPixelSprinting?1f:0f,dt*5f);
            // Phase is driven by ground distance; walk, transition and run share their contact marks.
            walkerStrideLive=!HorseMounted;
            float cyclesPerMetre=walkerStrideLive?PixelStrideCyclesPerMetre(Mathf.SmoothStep(0,1,walkerPixelRunBlend)):Mathf.Lerp(.354f,.46f,walkerPixelRunBlend);
            walkerPixelStep=Mathf.Repeat(walkerPixelStep+dt*speed*cyclesPerMetre,1f);
            int phase=Mathf.Min(11,Mathf.FloorToInt(walkerPixelStep*12));
            if(walkerPixelRunBlend>=.72f)walkerPixelFrame=pxRunStart+phase;
            else if(walkerPixelRunBlend>.19f)walkerPixelFrame=pxRunBlendStart+phase;
            else walkerPixelFrame=pxWalkStart+phase/2;
        }else{
            walkerPixelSprinting=false;
            walkerPixelRunBlend=Mathf.MoveTowards(walkerPixelRunBlend,0f,dt*6f);
            walkerPixelFrame=pxIdleStart+Mathf.FloorToInt(Mathf.Repeat(walkerPixelClock*2.4f,3f));
        }
        UpdateAeloriaPixelFacing();
    }

    void FacePixelWalkerForRender(UnityEngine.Rendering.ScriptableRenderContext context,Camera camera)
    {
        if(camera==storyCamera)UpdateAeloriaPixelFacing();
    }

    void UpdateAeloriaPixelFacing()
    {
        if(!storyCamera||!walkerPixelRenderer||!walkerArt)return;
        var cameraTransform=storyCamera.transform;
        Vector3 planar=Vector3.ProjectOnPlane(cameraTransform.position-walkerArt.position,Vector3.up);
        Vector3 facing=dodge>0f&&dashDirection.sqrMagnitude>.01f?dashDirection:walkerArt.forward;
        float direction=Vector3.SignedAngle(facing,planar,Vector3.up);
        int side=Mathf.Clamp(Mathf.FloorToInt((Mathf.Abs(direction)+22.5f)/45f),0,4);
        int art=side*pixelFrames+walkerPixelFrame;
        var holder=walkerPixelRenderer.transform;
        holder.rotation=cameraTransform.rotation;
        bool flipped=direction<0&&side>0&&side<4;
        if(PresentSwordChoreography(side)){
            walkerPixelRenderer.flipX=false;holder.localScale=new Vector3(flipped?-1:1,1,1);
        }else if(walkerStrideLive&&!HorseMounted){
            PresentPlayableStride(side,Mathf.Abs(direction));
            // This custom shader ignores SpriteRenderer.flipX; mirror the rendered mesh.
            walkerPixelRenderer.flipX=false;holder.localScale=new Vector3(flipped?-1:1,1,1);
        }else{
            if(art!=walkerPixelLast){walkerPixelRenderer.sprite=walkerPixelFrames[art];walkerPixelLast=art;}
            walkerPixelRenderer.flipX=false;holder.localScale=new Vector3(flipped?-1:1,1,1);
        }
    }

    void DisposeAeloriaPlayerArt()
    {
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=FacePixelWalkerForRender;
        DisposeAeloriaPlayerArt3D();DisposePlayableStride();DisposeSwordChoreography();
        if(walkerPixelFrames!=null)foreach(var sprite in walkerPixelFrames)if(sprite)Destroy(sprite);
        if(walkerPixelAtlas)Destroy(walkerPixelAtlas);
        if(walkerPixelMaterial)Destroy(walkerPixelMaterial);
    }
 }
}
