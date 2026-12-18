using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // Original linework drawn in virtual GUI coordinates. No texture assets or system fonts required.
    static readonly Color gothicInk=new(.049f,.045f,.061f,.995f), gothicCard=new(.096f,.122f,.105f,.99f);
    static readonly Color gothicSteel=new(.48f,.40f,.34f), gothicDim=new(.24f,.20f,.25f);
    static readonly Color gothicGold=new(.97f,.75f,.37f), gothicRed=new(.79f,.34f,.34f);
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
        GiltPanel(x,y,w,h,giltSlate,true);
    }
    void GothicFrameLines(float x,float y,float w,float h,Color line){
        AelFill(x,y,w,1,line);AelFill(x,y+h-1,w,1,line);
        AelFill(x,y,1,h,line);AelFill(x+w-1,y,1,h,line);
    }
    void GothicCard(float x,float y,float w,float h,bool selected=false){
        if(!GothicPaint)return;
        GiltPanel(x,y,w,h,selected?new Color(.102f,.22f,.32f):giltCoal,false);
    }
    bool GothicAction(float x,float y,float w,float h,string value,bool primary=false,bool available=true){
        return GiltAction(x,y,w,h,value,primary,available,h<35?13:16);
    }
 }
}
