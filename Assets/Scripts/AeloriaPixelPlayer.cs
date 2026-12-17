using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign : MonoBehaviour
 {
    // Everything in the atlas is drawn by these pixel masks. It is not a rasterized 3D model.
    const int pixelW=112,pixelH=90,pixelFrames=36,pixelAngles=5,pixelBaseline=81;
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
    float walkerPixelStep,walkerPixelClock;
    int walkerPixelFrame,walkerPixelLast=-1;
    bool walkerPixelSprinting;

    sealed class WalkerPixels
    {
        readonly Color32[] atlas;
        readonly int row,col,stride;
        public WalkerPixels(Color32[] data,int direction,int frame)
        { atlas=data;row=direction*pixelH;col=frame*pixelW;stride=pixelW*pixelFrames; }

        public void Set(int x,int y,Color32 c)
        {
            if((uint)x>=pixelW||(uint)y>=pixelH)return;
            atlas[(row+pixelH-1-y)*stride+col+x]=c;
        }

        public void Line(Color32 c,int x0,int y0,int x1,int y1)
        {
            int dx=Mathf.Abs(x1-x0),sx=x0<x1?1:-1,dy=-Mathf.Abs(y1-y0),sy=y0<y1?1:-1,err=dx+dy;
            while(true){
                Set(x0,y0,c);if(x0==x1&&y0==y1)break;
                int e=err*2;if(e>=dy){err+=dy;x0+=sx;}if(e<=dx){err+=dx;y0+=sy;}
            }
        }

        public void P(Color32 c,params int[] q)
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


    const int pxIdleStart=0,pxWalkStart=3,pxSlashStart=9,pxCastStart=19,pxDodgeStart=23,pxHurt=27,pxRunStart=28;
    static readonly int[] pxWalkFoot={7,3,-2,-7,-4,3},pxWalkLift={0,0,0,1,4,3},
        pxWalkArm={-7,-4,0,6,7,0},pxWalkBob={0,1,1,0,-1,-1},
        pxRunFoot={13,7,0,-9,-15,-12,-3,8},pxRunLift={0,0,0,1,7,12,10,5},
        pxRunArm={-11,-7,-1,5,11,7,1,-5},pxRunBob={1,2,3,1,-1,-3,-2,0},
        pxSlashHandX={0,-4,-9,-12,-11,-3,7,11,9,4},pxSlashHandY={-2,-6,-10,-13,-14,-12,-12,-8,-3,-1},
        pxSlashLean={0,-1,-2,-3,-3,0,4,5,4,2},pxSlashBob={0,-1,0,1,2,2,0,2,2,0},
        pxSlashBrace={0,0,0,0,0,5,10,10,10,4},pxSlashLift={0,0,0,0,0,3,0,0,0,1},
        pxSlashAngle={28,2,-33,-70,-91,-30,52,98,128,71},
        pxCastArm={-2,0,8,16},pxCastHand={-4,-11,-16,-13};
    static readonly float[] pxSlashBeats={.08f,.17f,.27f,.38f,.45f,.495f,.555f,.645f,.82f};

    static int PixelSlashCel(float phase)
    {
        int i=0;
        while(i<pxSlashBeats.Length&&phase>=pxSlashBeats[i])i++;
        return i;
    }

    // Build the blade around the actual closed glove. The attack changes angle, not blade length.
    static void PixelKnightBlade(WalkerPixels p,int x,int y,int kind,int frame,int direction)
    {
        float degrees=kind==2?pxSlashAngle[frame]:kind==3?-12+22*frame:kind==4?-62:
            kind==6?-52+9*(frame%4):direction>=3?-22:26;
        float a=degrees*Mathf.Deg2Rad;
        float vx=Mathf.Sin(a),vy=-Mathf.Cos(a),nx=-vy,ny=vx;
        float foreshorten=direction==0||direction==4?.83f:direction==2?1f:.94f;
        bool flat=kind==2&&frame>=5&&frame<=7;
        float len=(flat?31.5f:30f)*foreshorten;
        int X(float f,float w){return Mathf.RoundToInt(x+vx*f+nx*w);}
        int Y(float f,float w){return Mathf.RoundToInt(y+vy*f+ny*w);}
        p.P(pxInk,X(-7,-1),Y(-7,-1),X(-7,1),Y(-7,1),X(4,1),Y(4,1),X(4,6),Y(4,6),
            X(7,6),Y(7,6),X(8,4),Y(8,4),X(len-7,3),Y(len-7,3),X(len,1),Y(len,1),
            X(len-5,-3),Y(len-5,-3),X(8,-4),Y(8,-4),X(7,-6),Y(7,-6),X(4,-6),Y(4,-6),
            X(4,-2),Y(4,-2),X(-7,-2),Y(-7,-2));
        p.P(pxSteel,X(8,-3),Y(8,-3),X(8,3),Y(8,3),X(len-7,2),Y(len-7,2),X(len-1,1),Y(len-1,1),
            X(len-6,-2),Y(len-6,-2));
        p.Line(pxCool,X(8,2),Y(8,2),X(len-2,1),Y(len-2,1));
        p.Line(pxSteelDark,X(8,-2),Y(8,-2),X(len-6,-1),Y(len-6,-1));
        float gleam=flat&&frame==6?.90f:.64f;
        p.Line(flat&&frame==6?pxGleam:pxSilver,X(len*(gleam-.16f),2),Y(len*(gleam-.16f),2),X(len*gleam,2),Y(len*gleam,2));
        p.Line(pxBrass,X(5,-5),Y(5,-5),X(6,5),Y(6,5));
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


    static void PixelKnightRunCloth(WalkerPixels p,int x,int y,int frame,int direction)
    {
        bool broad=direction>0&&direction<4;
        int wave=frame%4,span=broad?25:14, hem=x-span-9-wave;
        int tail=y+13-wave;
        p.P(pxInk,x+5,y-5,x-8,y-5,x-15,y+2,x-22,y+3,hem,tail-4,hem-4,tail+1,hem+2,tail+4,
            hem-1,tail+8,hem+7,tail+7,hem+4,tail+12,x-17,y+22,x-13,y+26,x-7,y+19,x-5,y+9,x+6,y+5);
        p.P(pxRagDark,x+4,y-3,x-8,y-3,x-15,y+3,x-22,y+4,hem,tail-3,hem-3,tail+1,
            hem+3,tail+4,hem,tail+7,hem+8,tail+7,hem+5,tail+11,x-17,y+21,x-13,y+24,x-8,y+18,x-5,y+8);
        p.P(pxRag,x-2,y-2,x-8,y,x-14,y+5,hem+3,tail,hem+1,tail+3,hem+6,tail+4,x-13,y+10,x-6,y+5);
        p.P(pxRag,x-7,y+7,x-13,y+10,hem+7,tail+7,hem+6,tail+10,x-16,y+19,x-12,y+21,x-8,y+15);
        p.Line(pxRagLight,x+3,y-3,x-7,y-3);p.Line(pxThread,x-7,y-3,x-16,y+2);
        p.Line(pxRagLight,x-16,y+2,hem+2,tail-1);p.Line(pxRagLight,hem+4,tail+5,x-13,y+13);
        p.Line(pxRagDark,hem+1,tail+8,hem-4,tail+11);p.Set(hem-2,tail+6,pxThread);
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


    static void DrawPixelWalker(WalkerPixels p,int d,int k)
    {
        int type,frame;
        if(k>=pxRunStart){type=6;frame=k-pxRunStart;}
        else if(k==pxHurt){type=5;frame=0;}
        else if(k>=pxDodgeStart){type=4;frame=k-pxDodgeStart;}
        else if(k>=pxCastStart){type=3;frame=k-pxCastStart;}
        else if(k>=pxSlashStart){type=2;frame=k-pxSlashStart;}
        else if(k>=pxWalkStart){type=1;frame=k-pxWalkStart;}
        else {type=0;frame=k-pxIdleStart;}
        bool rear=d>=3,side=d==2,run=type==6,slash=type==2;
        float horizontal=side?1f:(d==1||d==3)?.79f:.23f;
        int x=pixelW/2-4,y=30;
        int bob=run?pxRunBob[frame]+2:type==1?pxWalkBob[frame]:slash?pxSlashBob[frame]:
            type==4?8+frame%2*2:type==5?-2:frame==1?1:0;
        int lean=run?Mathf.RoundToInt(7*horizontal):slash?pxSlashLean[frame]:type==4?5:0;
        int hipShift=run?Mathf.RoundToInt(2*horizontal):slash?Mathf.Max(lean-2,0):lean;
        int nearStep=run?pxRunFoot[frame]:type==1?pxWalkFoot[frame]:slash?pxSlashBrace[frame]:type==4?10-frame*2:0;
        int farStep=run?pxRunFoot[(frame+4)%8]:type==1?pxWalkFoot[(frame+3)%6]:slash?-3:-nearStep/2;
        int nearLift=run?pxRunLift[frame]:type==1?pxWalkLift[frame]:slash?pxSlashLift[frame]:0;
        int farLift=run?pxRunLift[(frame+4)%8]:type==1?pxWalkLift[(frame+3)%6]:0;
        int flutter=type==1?6:type==4?12:slash?frame>=6?8:3:type==3?4+frame:2+frame;
        int drift=frame%3,cx=x+lean,cy=y+bob;
        int armSpread=side?5:9;
        int nearX=cx+armSpread+2,nearY=cy+23,farX=cx-armSpread,farY=cy+23;
        if(run){
            nearX+=Mathf.RoundToInt(pxRunArm[frame]*horizontal);
            farX-=Mathf.RoundToInt(pxRunArm[frame]*horizontal);
            nearY-=7+Mathf.Abs(pxRunArm[frame])/3;farY-=7+Mathf.Abs(pxRunArm[frame])/3;
        }else if(type==1){
            nearX+=Mathf.RoundToInt(pxWalkArm[frame]*horizontal);farX-=Mathf.RoundToInt(pxWalkArm[frame]*horizontal);
            nearY-=Mathf.Abs(pxWalkArm[frame])/2;farY-=Mathf.Abs(pxWalkArm[frame])/2;
        }else if(slash){
            nearX+=pxSlashHandX[frame];nearY+=pxSlashHandY[frame];
            farX=nearX-(side?6:7);farY=nearY+3;
            if(frame==0||frame>=9){farX=cx-armSpread+2;farY=cy+21;}
        }else if(type==3){
            nearX+=pxCastArm[frame];nearY+=pxCastHand[frame];farX-=frame+2;farY-=6;
        }else if(type==4){nearX-=8;nearY-=7;farX-=5;farY-=8;}
        int width=side?3:6, forward=side||d==1||d==3?1:0;
        bool bladeFar=rear?(slash?frame<5:type!=3):type==4;
        if(bladeFar)PixelKnightBlade(p,nearX,nearY,type,frame,d);
        if(run){if(!rear)PixelKnightRunCloth(p,cx-2,cy+1,frame,d);}
        else PixelKnightCloth(p,cx-2,cy+1,flutter,-3-drift,drift,!rear||d==3);
        PixelKnightLeg(p,x+hipShift-width,cy+26,x-width+Mathf.RoundToInt(farStep*horizontal),
            pixelBaseline-farLift,false,forward,run);
        PixelKnightLeg(p,x+hipShift+width,cy+26,x+width+Mathf.RoundToInt(nearStep*horizontal),
            pixelBaseline-nearLift,true,forward,run);
        PixelKnightArm(p,cx-armSpread,cy+2,farX,farY,false,forward);
        PixelKnightTorso(p,cx,cy,d,rear,lean-hipShift);
        if(rear){
            if(run)PixelKnightRunCloth(p,cx+2,cy+1,frame,d);
            else PixelKnightCloth(p,cx+1,cy+1,flutter,-4-drift,drift,true);
        }
        PixelKnightHead(p,cx+(side?2:0)+(run?2:0),cy-13+(type==4?3:0)+(run?2:0),d);
        if(!bladeFar)PixelKnightBlade(p,nearX,nearY,type,frame,d);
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
        int width=pixelW*pixelFrames,height=pixelH*pixelAngles;
        var colors=new Color32[width*height];
        for(int d=0;d<pixelAngles;d++)for(int f=0;f<pixelFrames;f++)
            DrawPixelWalker(new WalkerPixels(colors,d,f),d,f);
        walkerPixelAtlas=new Texture2D(width,height,TextureFormat.RGBA32,false){
            name="Aeloria / hand-drawn direction and motion atlas",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
            anisoLevel=0
        };
        walkerPixelAtlas.SetPixels32(colors);walkerPixelAtlas.Apply(false,true);
        walkerPixelFrames=new Sprite[pixelFrames*pixelAngles];
        for(int d=0;d<pixelAngles;d++)for(int f=0;f<pixelFrames;f++){
            var sprite=Sprite.Create(walkerPixelAtlas,new Rect(pixelW*f,pixelH*d,pixelW,pixelH),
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


    void AnimateAeloriaPlayer(float dt,float speed,bool grounded)
    {
        if(!walkerPixelRenderer){AnimateAeloriaPlayer3D(dt,speed,grounded);return;}
        walkerPixelClock+=dt;
        bool cast=pendingMagic!=AeloriaEcho.Magic.Unmarked;
        if(dodge>0f)walkerPixelFrame=pxDodgeStart+Mathf.Clamp(Mathf.FloorToInt((1-dodge/.34f)*4),0,3);
        else if(blink>.28f)walkerPixelFrame=pxHurt;
        else if(attack>0f){
            float progress=Mathf.Clamp01(1-attack/(cast?.62f:MeleeSwingDuration));
            walkerPixelFrame=cast?pxCastStart+Mathf.Clamp(Mathf.FloorToInt(progress*4),0,3):pxSlashStart+PixelSlashCel(progress);
        }else if(speed>.20f&&grounded){
            // Keep the same planted foot when the player crosses between the two gait speeds.
            walkerPixelSprinting=walkerPixelSprinting?speed>4.35f:speed>=4.65f;
            int cels=walkerPixelSprinting?8:6;
            float gait=Mathf.Clamp(speed*(walkerPixelSprinting?.405f:.352f),.45f,2.35f);
            walkerPixelStep=Mathf.Repeat(walkerPixelStep+dt*gait,1f);
            walkerPixelFrame=(walkerPixelSprinting?pxRunStart:pxWalkStart)+Mathf.Min(cels-1,Mathf.FloorToInt(walkerPixelStep*cels));
        }else{
            walkerPixelSprinting=false;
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
        float direction=Vector3.SignedAngle(walkerArt.forward,planar,Vector3.up);
        int side=Mathf.Clamp(Mathf.FloorToInt((Mathf.Abs(direction)+22.5f)/45f),0,4);
        int art=side*pixelFrames+walkerPixelFrame;
        if(art!=walkerPixelLast){walkerPixelRenderer.sprite=walkerPixelFrames[art];walkerPixelLast=art;}
        var holder=walkerPixelRenderer.transform;
        holder.rotation=cameraTransform.rotation;
        holder.localScale=new Vector3(direction<0&&side>0&&side<4?-1:1,1,1);
    }

    void DisposeAeloriaPlayerArt()
    {
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=FacePixelWalkerForRender;
        DisposeAeloriaPlayerArt3D();
        if(walkerPixelFrames!=null)foreach(var sprite in walkerPixelFrames)if(sprite)Destroy(sprite);
        if(walkerPixelAtlas)Destroy(walkerPixelAtlas);
        if(walkerPixelMaterial)Destroy(walkerPixelMaterial);
    }
 }
}
