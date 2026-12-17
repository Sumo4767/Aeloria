using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const float PrologueBeatSeconds=6.2f;
    int introLensBeat=-1;
    SpriteRenderer prologueWalker;
    Texture2D aelTitleInk;
    float IntroBeatAge=>Mathf.Clamp(Time.unscaledTime-introAt-IntroCard*PrologueBeatSeconds,0,PrologueBeatSeconds);
    void GetIntroShot(out Vector3 eye,out Vector3 aim,out float fov){
        float time=Mathf.SmoothStep(0,1,IntroBeatAge/PrologueBeatSeconds);
        Vector3 start,end,target,last;
        switch(IntroCard){
            case 0: // basin silhouette beneath the red moon
                start=new Vector3(-10.8f,8.6f,-37.5f);end=new Vector3(-6.0f,7.2f,-34.0f);
                target=new Vector3(5.0f,12.0f,33f);last=new Vector3(8.2f,13.6f,43f);fov=58;
                break;
            case 1: // the sleeper beneath the old arch
                start=new Vector3(-4.7f,2.5f,-8.4f);end=new Vector3(-3.25f,2.55f,-6.9f);
                target=new Vector3(.2f,3.15f,1.6f);last=new Vector3(.1f,3.45f,1.7f);fov=48;
                break;
            case 2: // traced across the ruined gate of the Sundered Choir
                start=new Vector3(8.2f,3.0f,22f);end=new Vector3(10.4f,4.7f,26.6f);
                target=new Vector3(-2f,7.25f,45);last=new Vector3(-2f,8.45f,54);fov=55;
                break;
            default: // the knight physically crosses the real start of the playable route
                start=new Vector3(3.1f,1.78f,-30f);end=new Vector3(2.21f,1.92f,-24.6f);
                target=new Vector3(-.25f,1.50f,-22f);last=new Vector3(-.25f,1.82f,-15f);fov=49;
                break;
        }
        eye=Vector3.Lerp(start,end,time);
        aim=Vector3.Lerp(target,last,time);
    }
    void UpdatePrologueWalker(){
        bool show=screen==Screen.Intro&&IntroCard==3&&walkerPixelFrames!=null&&walkerPixelMaterial;
        if(walkerPixelRenderer)walkerPixelRenderer.enabled=!show;
        if(!show){
            if(prologueWalker)prologueWalker.enabled=false;
            return;
        }
        if(!prologueWalker){
            var puppet=new GameObject("Prologue / painted marcher");
            puppet.transform.SetParent(transform,false);
            prologueWalker=puppet.AddComponent<SpriteRenderer>();
            prologueWalker.sharedMaterial=walkerPixelMaterial;
        }
        float t=IntroBeatAge;
        float travel=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.38f)/5.0f));
        // Separate cinematic actor; this never moves or writes the saved player.
        Vector3 position=new Vector3(-.65f+travel*.45f,.106f,-25.0f+travel*7f);
        Vector3 planar=Vector3.ProjectOnPlane(storyCamera.transform.position-position,Vector3.up);
        float direction=Vector3.SignedAngle(Vector3.forward,planar,Vector3.up);
        int side=Mathf.Clamp(Mathf.FloorToInt((Mathf.Abs(direction)+22.5f)/45f),0,4);
        int frame=t<.48f||t>5.38f?pxIdleStart+(int)(t*2)%3:pxWalkStart+(int)(t*7)%6;
        prologueWalker.sprite=walkerPixelFrames[side*pixelFrames+frame];
        prologueWalker.enabled=true;
        prologueWalker.transform.SetPositionAndRotation(position,storyCamera.transform.rotation);
        prologueWalker.flipX=direction<0&&side>0&&side<4;
    }
    void AeloriaTitleMark(float x,float y,float cell){
        if(!aelTitleInk){
            string[] patterns={
                "0011100/0111110/1100011/1100011/1111111/1100011/1100011/1100011/1100011/1000001",
                "1111111/1111111/1100011/1100000/1111100/1111100/1100000/1100011/1111111/1111111",
                "1110000/1110000/1100000/1100000/1100000/1100000/1100000/1100011/1111111/1111111",
                "0111110/1111111/1100011/1100011/1100011/1100011/1100011/1100011/1111111/0111110",
                "1111110/1111111/1100011/1100011/1111110/1111100/1101100/1100110/1100011/1100001",
                "0111110/0111110/0011100/0011100/0011100/0011100/0011100/0011100/0111110/0111110",
                "0011100/0111110/1100011/1100011/1111111/1100011/1100011/1100011/1100011/1000001"
            };
            const int w=64,h=16;
            var px=new Color32[w*h];
            for(int g=0;g<patterns.Length;g++){
                string[] glyph=patterns[g].Split('/');
                for(int row=0;row<10;row++)for(int c=0;c<7;c++){
                    if(glyph[row][c]!='1')continue;
                    int i=c+g*9+1,j=h-4-row;
                    px[i+1+(j-2)*w]=new Color32(37,18,32,230);
                }
            }
            for(int g=0;g<patterns.Length;g++){
                string[] glyph=patterns[g].Split('/');
                for(int row=0;row<10;row++)for(int c=0;c<7;c++){
                    if(glyph[row][c]!='1')continue;
                    int i=c+g*9+1,j=h-4-row;
                    bool top=row==0||glyph[row-1][c]=='0';
                    px[i+j*w]=top?new Color32(249,227,180,255):
                         (i*37+j*19)%13<3?new Color32(151,99,75,255):new Color32(212,166,113,255);
                }
            }
            aelTitleInk=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name="Aeloria / engraved title cels"};
            aelTitleInk.SetPixels32(px);aelTitleInk.Apply(false,true);
        }
        GUI.DrawTexture(new Rect(x,y,64*cell,16*cell),aelTitleInk,ScaleMode.StretchToFill);
    }
    void AelIntroCurtain(){
        float age=IntroBeatAge;
        float alpha=Mathf.Max(1-Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.45f)),
              Mathf.SmoothStep(0,1,Mathf.Clamp01((age-(PrologueBeatSeconds-.34f))/.34f)));
        if(alpha>.005f)AelFill(0,0,aelW,aelH,new Color(.018f,.015f,.023f,alpha*.94f));
    }
 }
}