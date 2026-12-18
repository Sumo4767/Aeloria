using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // Original linework drawn in virtual GUI coordinates. No texture assets or system fonts required.
    static readonly Color gothicInk=new(.049f,.045f,.061f,.995f), gothicCard=new(.074f,.068f,.092f,.99f);
    static readonly Color gothicSteel=new(.48f,.40f,.34f), gothicDim=new(.24f,.20f,.25f);
    static readonly Color gothicGold=new(.89f,.69f,.46f), gothicRed=new(.79f,.34f,.34f);
    static readonly Color gothicViolet=new(.65f,.54f,.88f), gothicText=new(.93f,.88f,.81f);
    static readonly Color[] gothicPaths={new(.91f,.69f,.42f),new(.72f,.68f,.92f),new(.83f,.49f,.55f),new(.65f,.74f,.90f)};
    static bool GothicPaint=>Event.current.type==EventType.Repaint;
    static Color GothicFade(Color ink,float alpha){ink.a*=alpha;return ink;}

    void GothicStroke(float x,float y,float xx,float yy,Color ink,float width=1f){
        var diff=new Vector2(xx-x,yy-y);
        var matrix=GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(diff.y,diff.x)*Mathf.Rad2Deg,new Vector2(x,y));
        AelFill(x,y-width*.5f,diff.magnitude,width,ink);
        GUI.matrix=matrix;
    }
    void GothicDiamond(float x,float y,float radius,Color ink,bool center=false){
        GothicStroke(x-radius,y,x,y-radius,ink);GothicStroke(x,y-radius,x+radius,y,ink);
        GothicStroke(x+radius,y,x,y+radius,ink);GothicStroke(x,y+radius,x-radius,y,ink);
        if(center)AelFill(x-1,y-1,2,2,ink);
    }
    void GothicCorner(float x,float y,int sx,int sy,Color ink){
        GothicStroke(x,y+23*sy,x,y+7*sy,ink);
        GothicStroke(x,y+7*sy,x+7*sx,y,ink);
        GothicStroke(x+7*sx,y,x+23*sx,y,ink);
        GothicStroke(x+4*sx,y+21*sy,x+4*sx,y+12*sy,GothicFade(ink,.5f));
        GothicStroke(x+4*sx,y+12*sy,x+12*sx,y+4*sy,GothicFade(ink,.5f));
        GothicStroke(x+12*sx,y+4*sy,x+21*sx,y+4*sy,GothicFade(ink,.5f));
        GothicDiamond(x+9*sx,y+9*sy,2.6f,ink,true);
    }
    void GothicDivider(float x,float y,float w,Color ink){
        if(!GothicPaint)return;
        GothicStroke(x+2,y,x+w*.5f-10,y,GothicFade(ink,.47f));
        GothicStroke(x+w*.5f+10,y,x+w-2,y,GothicFade(ink,.47f));
        GothicDiamond(x+w*.5f,y,4.2f,ink,true);
        GothicDiamond(x+w*.5f-14,y,1.9f,GothicFade(ink,.8f));
        GothicDiamond(x+w*.5f+14,y,1.9f,GothicFade(ink,.8f));
    }
    void GothicSeal(float x,float y,float radius,Color ink,int sigil=0){
        if(!GothicPaint)return;
        const int points=16;
        for(int i=0;i<points;i++){
            float a=i*(Mathf.PI*2/points),b=(i+1)*(Mathf.PI*2/points);
            float ax=Mathf.Sin(a),ay=Mathf.Cos(a),bx=Mathf.Sin(b),by=Mathf.Cos(b);
            GothicStroke(x+ax*radius,y+ay*radius,x+bx*radius,y+by*radius,ink);
            GothicStroke(x+ax*radius*.78f,y+ay*radius*.78f,x+bx*radius*.78f,y+by*radius*.78f,GothicFade(ink,.58f));
            if(i%4==0)GothicDiamond(x+ax*radius,y+ay*radius,radius*.12f,ink);
            if(i%4==(sigil%2)*2)GothicStroke(x+ax*radius*.52f,y+ay*radius*.52f,x-bx*radius*.54f,y-by*radius*.54f,ink);
        }
        GothicDiamond(x,y,radius*(sigil%2==0?.35f:.29f),ink,true);
    }
    void GothicDialog(float w,float h,out float x,out float y){
        x=(aelW-w)*.5f;y=(aelH-h)*.5f;
        if(!GothicPaint)return;
        AelFill(0,0,aelW,aelH,new Color(.022f,.016f,.029f,.83f));
        AelFill(x-7,y+5,w+14,h+8,new Color(.012f,.009f,.015f,.78f));
        AelFill(x,y,w,h,gothicInk);
        for(int i=0;i<18;i++){
            float t=i/17f;
            var shade=Color.Lerp(new Color(.113f,.068f,.092f),gothicInk,Mathf.SmoothStep(0,1,t));
            AelFill(x+2,y+2+i*7,w-4,7,shade);
        }
        GothicFrameLines(x+3,y+3,w-6,h-6,gothicSteel);
        GothicFrameLines(x+9,y+9,w-18,h-18,GothicFade(gothicSteel,.36f));
        GothicCorner(x+6,y+6,1,1,gothicGold);GothicCorner(x+w-6,y+6,-1,1,gothicGold);
        GothicCorner(x+6,y+h-6,1,-1,gothicGold);GothicCorner(x+w-6,y+h-6,-1,-1,gothicGold);
    }
    void GothicFrameLines(float x,float y,float w,float h,Color line){
        AelFill(x,y,w,1,line);AelFill(x,y+h-1,w,1,line);
        AelFill(x,y,1,h,line);AelFill(x+w-1,y,1,h,line);
    }
    void GothicCard(float x,float y,float w,float h,bool selected=false){
        if(!GothicPaint)return;
        AelFill(x,y,w,h,selected?new Color(.137f,.061f,.081f):gothicCard);
        GothicFrameLines(x,y,w,h,selected?GothicFade(gothicRed,.72f):gothicDim);
        AelFill(x+5,y+5,w-10,1,GothicFade(gothicSteel,.4f));
        GothicDiamond(x+5,y+h-5,2.6f,selected?gothicRed:gothicSteel);
        GothicDiamond(x+w-5,y+5,2.6f,selected?gothicRed:gothicSteel);
    }
    bool GothicAction(float x,float y,float w,float h,string value,bool primary=false,bool available=true){
        var rect=new Rect(x,y,w,h);
        if(GothicPaint){
            bool hot=available&&rect.Contains(Event.current.mousePosition);
            var body=!available?new Color(.06f,.055f,.074f):hot?new Color(.20f,.127f,.142f):
                primary?new Color(.18f,.066f,.092f):new Color(.091f,.081f,.105f);
            var edge=!available?gothicDim:hot?gothicGold:primary?gothicRed:gothicSteel;
            AelFill(x+1,y+1,w-2,h-2,body);
            GothicFrameLines(x,y,w,h,GothicFade(edge,hot||primary?.96f:.65f));
            AelFill(x+6,y+3,w-12,1,GothicFade(edge,.24f));
            GothicDiamond(x+8,y+h*.5f,primary?3.4f:2.4f,edge,primary);
        }
        AelLabel(x+16,y,w-31,h,value,h<35?13:16,available?gothicText:aelDull,true);
        return available&&GUI.Button(rect,GUIContent.none,aelButton);
    }
 }
}
