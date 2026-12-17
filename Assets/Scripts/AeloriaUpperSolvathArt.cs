using System;
using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign
 {
    static readonly Vector2 UpperRefugeTie=new(-23.5f,306.8f);
    static readonly Vector3 UpperLedgeForward=new(.7071068f,0,.7071068f),UpperLedgeRight=new(.7071068f,0,-.7071068f);
    Light upperSun;
    Color upperOldAmbient,upperOldFog,upperOldColor,upperOldCamera;
    Quaternion upperOldTurn;
    float upperOldPower,upperLightAmount;
    bool upperLightCaptured;

    void TickUpperSolvathLight()
    {
        if(!storyCamera||!walker)return;
        if(!upperLightCaptured)
        {
            var key=transform.Find("Violet twilight key");
            if(!key||!(upperSun=key.GetComponent<Light>()))return;
            upperOldTurn=key.rotation;upperOldPower=upperSun.intensity;upperOldColor=upperSun.color;
            upperOldAmbient=RenderSettings.ambientLight;upperOldFog=RenderSettings.fogColor;
            upperOldCamera=storyCamera.backgroundColor;
            upperLightCaptured=true;
        }
        float zone=screen==Screen.Title||screen==Screen.Intro?0:
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(284,353,walker.position.z));
        float last=upperLightAmount;
        upperLightAmount=Mathf.MoveTowards(last,zone,Mathf.Max(.001f,Time.unscaledDeltaTime)*1.6f);
        if(Mathf.Approximately(last,upperLightAmount))return;
        var sunTurn=Quaternion.LookRotation(new Vector3(.62f,-.51f,-.63f),Vector3.up);
        float t=upperLightAmount;
        upperSun.transform.rotation=Quaternion.Slerp(upperOldTurn,sunTurn,t);
        upperSun.color=Color.Lerp(upperOldColor,new Color(1f,.72f,.43f),t);
        upperSun.intensity=Mathf.Lerp(upperOldPower,1.58f,t);
        RenderSettings.ambientLight=Color.Lerp(upperOldAmbient,new Color(.38f,.46f,.47f),t);
        RenderSettings.fogColor=Color.Lerp(upperOldFog,new Color(.31f,.43f,.46f),t);
        storyCamera.backgroundColor=Color.Lerp(upperOldCamera,new Color(.37f,.43f,.46f),t);
    }

    void ResetUpperSolvathLight()
    {
        if(!upperLightCaptured)return;
        if(upperSun){upperSun.transform.rotation=upperOldTurn;upperSun.color=upperOldColor;upperSun.intensity=upperOldPower;}
        RenderSettings.ambientLight=upperOldAmbient;RenderSettings.fogColor=upperOldFog;
        if(storyCamera)storyCamera.backgroundColor=upperOldCamera;
        upperLightCaptured=false;upperLightAmount=0;
    }

    void BuildUpperSolvathFinish()
    {
        var terrain=new SolvathMesh();
        var local=new System.Random(170641);
        float R(float lo,float hi)=>(float)(lo+(hi-lo)*local.NextDouble());
        // Plant the new canopies and fractured stone off the walkable paths; don't add collision
        // to the vista framing, the horse pocket, or the established doorway and skiff routes.
        for(int mile=0;mile<5;mile++)
        for(int bank=-1;bank<=1;bank+=2)
        for(int i=0;i<12;i++)
        {
            float z=298+mile*26.5f+R(1,25),x=R(6.1f,40.1f)*bank;
            var q=new Vector2(x,z);
            if((q-UpperRefugeTie).sqrMagnitude<30.5f||
                SolvathRoadDistanceSquared(q,SolvathNorthRoad)<20||
                SolvathRoadDistanceSquared(q,SolvathRefugeTrail)<17||
                SolvathRoadDistanceSquared(q,SolvathOverlookTrail)<31||
                (q-new Vector2(RootCourt.x,RootCourt.z)).sqrMagnitude<208||
                (q-new Vector2(SolvathReturnArena.x,SolvathReturnArena.z)).sqrMagnitude<167||
                (q-new Vector2(Dock.x,Dock.z)).sqrMagnitude<150||
                (q-new Vector2(SolvathRefuge.x,SolvathRefuge.z)).sqrMagnitude<98)continue;
            var p=new Vector3(x,SolHeight(x,z),z);
            if(i%5==0)
            {
                float tall=R(6.2f,13.1f);
                SolAddSprite(p,tall*.84f,tall,i%2==0?16:17);
                UpperSolvathStrata(terrain,p+new Vector3(R(-1.3f,1.3f),-.13f,R(-1.8f,1.3f)),R(.76f,1.66f),
                    R(.38f,.82f),R(-1.4f,-.8f),i+mile);
            }
            else
            {
                float r=R(.35f,1.12f);
                UpperSolvathStrata(terrain,p-Vector3.up*.12f,r,R(.25f,.71f),R(0,6.24f),i);
                SolAddSprite(p+new Vector3(R(-.85f,.87f),.04f,R(-.83f,.84f)),r*1.76f,r*1.26f,i%4==0?18:7);
                if(i%3==0)SolAddSprite(p+new Vector3(.69f,.05f,.11f),r*.88f,r*.76f,8);
            }
        }

        // Meandering ruin flags connect the refuge, spire and overlook without a clean concrete ribbon.
        var track=SolvathDensifyPath(SolvathNorthRoad,2.3f);
        for(int i=1;i<track.Length-1;i++)
        {
            var q=track[i];
            if(q.y<306||q.y>416||(q-UpperRefugeTie).sqrMagnitude<21)continue;
            if(Mathf.Abs(q.y-SolvathReturnArena.z)<8||Mathf.Abs(q.y-RootCourt.z)<7)continue;
            var tangent=(track[i+1]-track[i-1]).normalized;
            var cross=new Vector2(tangent.y,-tangent.x);
            var s=q+cross*R(-2.18f,2.18f);
            var p=new Vector3(s.x,SolHeight(s.x,s.y)+.039f,s.y);
            SolFlagstone(terrain,p,R(.64f,1.78f),R(.39f,1.08f),R(-17,18)+Mathf.Atan2(tangent.x,tangent.y)*Mathf.Rad2Deg,i);
            if(i%3==0){
                s=q+cross*(i%2==0?R(-5.4f,-3.3f):R(3.3f,5.4f));
                if((s-UpperRefugeTie).sqrMagnitude>26){
                    float yy=SolHeight(s.x,s.y);
                    SolAddSprite(new Vector3(s.x,yy,s.y),R(.90f,1.44f),R(.61f,.91f),18);
                }
            }
        }

        // A hitch-rail well outside the open pocket, aligned through the dirt clearing.
        float hitX=-27.55f,hitZ=304.50f;
        var post=new Vector3(hitX,SolHeight(hitX,hitZ),hitZ);
        terrain.Tube(6,24,post,post+Vector3.up*1.06f,.077f,.056f,6);
        terrain.Tube(24,25,post+new Vector3(-.64f,.92f,0),post+new Vector3(.56f,.92f,0),.047f,.044f,6);
        terrain.Tube(6,24,post+new Vector3(-.49f,.01f,0),post+new Vector3(-.49f,.96f,0),.067f,.061f,5);
        SolRender("Upper Solvath / sunken slate, autumn growth and the empty hitch pocket",terrain);
        BuildUpperLanternLedge(local);
    }

    void BuildUpperLanternLedge(System.Random rng)
    {
        var ledge=new SolvathMesh();
        var lookout=SolvathHighLantern;
        float R(float lo,float hi)=>(float)(lo+(hi-lo)*rng.NextDouble());
        // Shingled stone and root clumps frame a small uneven lip, not a single bare flat platform.
        for(int side=-1;side<=1;side+=2)
        for(int i=0;i<17;i++)
        {
            float advance=R(-9.6f,7.3f);
            float lean=side*R(2.24f,6.57f);
            var p=lookout+UpperLedgeForward*advance+UpperLedgeRight*lean;
            if(advance>3&&Mathf.Abs(lean)<3.3f)continue;
            p.y=SolHeight(p.x,p.z);
            float near=i%5==0?R(1.34f,2.37f):R(.29f,1.16f);
            float rising=i%5==0?R(.23f,.62f):R(.12f,.37f);
            UpperSolvathStrata(ledge,p-Vector3.up*.24f,near,rising,R(0,6.28f),i);
            if(i%3<2)
                SolAddSprite(p+new Vector3(R(-.62f,.63f),.035f,R(-.44f,.41f)),near*1.92f,near*.91f,i%5==0?7:18);
            if(i%4==0){
                var leaf=p+Vector3.up*.048f;
                ledge.Disc(37,leaf,near*.41f,near*.26f,7);
            }
        }
        for(int i=0;i<14;i++)
        {
            var p=lookout+UpperLedgeForward*R(-5,2.4f)+UpperLedgeRight*R(-1.42f,1.45f);
            p.y=SolHeight(p.x,p.z)+.031f;
            SolFlagstone(ledge,p,R(.5f,1.26f),R(.37f,.83f),R(36,64),i);
        }
        // They are original 2D clusters on depth-tested cards, not painted on top of the camera.
        var left=lookout+UpperLedgeForward*9.4f-UpperLedgeRight*9.3f;
        var right=lookout+UpperLedgeForward*6.3f+UpperLedgeRight*10.6f;
        left.y=SolHeight(left.x,left.z)-.68f;right.y=SolHeight(right.x,right.z)-.35f;
        SolAddSprite(left,9.9f,12.1f,16);SolAddSprite(right,12.0f,13.3f,17);
        UpperSolvathStrata(ledge,left+Vector3.down*.32f,2.77f,.93f,-1.45f,18);
        UpperSolvathStrata(ledge,right+Vector3.down*.29f,3.17f,1.02f,-.37f,19);
        // Descending fractured aprons cast the silhouette of the ledge against the gorge; no climb/collider affordance.
        for(int i=0;i<9;i++)
        {
            var p=lookout+UpperLedgeForward*(5.8f+i*.32f)+UpperLedgeRight*(i-4)*1.29f;
            p.y=SolHeight(p.x,p.z)-R(.81f,1.95f);
            UpperSolvathStrata(ledge,p,R(1.56f,2.83f),R(.29f,.66f),R(0,6),43+i);
        }
        SolRender("High Lantern / broken slate lip, moss pillows and amber crowns",ledge);
    }

    static void UpperSolvathStrata(SolvathMesh b,Vector3 p,float r,float rise,float angle,int seed)
    {
        const int corners=8;
        var ring=new Vector3[corners*3];
        for(int j=0;j<corners;j++)
        {
            float t=angle+(j/(float)corners)*Mathf.PI*2;
            float crush=.78f+.20f*Mathf.Sin(seed*1.1f+j*2.62f);
            var arm=new Vector3(Mathf.Cos(t)*r*crush,0,Mathf.Sin(t)*r*.69f*crush);
            ring[j]=p+arm*1.13f-Vector3.up*(rise*.88f+.18f);
            ring[j+corners]=p+arm+new Vector3(-.081f*r,rise*.09f+.076f*Mathf.Sin(t*2+seed),.04f*r);
            ring[j+corners*2]=p+arm*.82f+new Vector3(-.096f*r,rise*(.68f+.24f*Mathf.Cos(t*1.43f+seed)),.03f*r);
        }
        for(int j=0;j<corners;j++)
        {
            int k=(j+1)%corners;
            b.Quad(j%2==0?30:42,ring[j],ring[k],ring[k+corners],ring[j+corners]);
            b.Quad((j+seed)%3==0?44:43,ring[j+corners],ring[k+corners],ring[k+corners*2],ring[j+corners*2]);
            b.Face((j+seed)%4==0?46:45,ring[j+corners*2],ring[k+corners*2],p+new Vector3(-.08f*r,rise*.89f,.10f*r));
            if((j+seed)%3==0)
            {
                var a=ring[j+corners*2]+Vector3.up*.014f;
                var c=ring[k+corners*2]+Vector3.up*.014f;
                b.Face(j%2==0?19:35,a,c,Vector3.Lerp((a+c)*.5f,p,.40f)+Vector3.up*(rise*.44f));
            }
        }
    }

 }
}
