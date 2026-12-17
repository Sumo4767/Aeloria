using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        enum BloomKind { Ember, Root, Frost, Storm, Sunfall }
        struct CombatBloom
        {
            public BloomKind kind;
            public Vector3 center;
            public float radius,age,life;
        }
        readonly CombatBloom[] combatBlooms=new CombatBloom[8];
        readonly List<Vector3> bloomVerts=new(2400);
        readonly List<int> bloomTriangles=new(3600);
        readonly List<Color32> bloomPigment=new(2400);
        Mesh bloomMesh;
        MeshRenderer bloomRenderer;
        int combatBloomCursor;

        static readonly Color32[] bloomEdge={
            new(255,122,49,255),new(132,214,143,255),new(100,204,245,255),
            new(143,177,255,255),new(255,194,104,255)
        };
        static readonly Color32[] bloomCore={
            new(255,230,157,255),new(206,245,164,255),new(205,249,255,255),
            new(218,232,255,255),new(255,243,193,255)
        };

        void InitCombatBlooms()
        {
            if(!schoolInk)return;
            var go=new GameObject("Tether and rune / original impact cels");
            go.transform.SetParent(transform,false);
            bloomMesh=new Mesh{name="Depth tested combat impact cels"};bloomMesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=bloomMesh;
            bloomRenderer=go.AddComponent<MeshRenderer>();bloomRenderer.sharedMaterial=schoolInk;
            bloomRenderer.shadowCastingMode=ShadowCastingMode.Off;
            bloomRenderer.receiveShadows=false;bloomRenderer.enabled=false;
        }
        void DisposeCombatBlooms()
        {
            ClearCombatBlooms();
            if(bloomMesh)Destroy(bloomMesh);
        }

        void SpawnCombatBloom(BloomKind kind,Vector3 center,float radius)
        {
            combatBlooms[combatBloomCursor]=new CombatBloom{kind=kind,center=center,radius=radius,
                life=kind==BloomKind.Sunfall?1.06f:kind==BloomKind.Ember?.94f:kind==BloomKind.Storm?.55f:.40f};
            combatBloomCursor=(combatBloomCursor+1)%combatBlooms.Length;
        }
        void ClearCombatBlooms()
        {
            System.Array.Clear(combatBlooms,0,combatBlooms.Length);
            combatBloomCursor=0;HideCombatBlooms();
        }
        void HideCombatBlooms()
        {
            if(bloomRenderer)bloomRenderer.enabled=false;
        }

        // This mesh paints geometry at real world depth. It never alters camera, exposure, lighting or damage.
        void TickCombatBlooms(float dt)
        {
            if(!bloomMesh||!bloomRenderer||!storyCamera)return;
            bloomVerts.Clear();bloomTriangles.Clear();bloomPigment.Clear();
            var viewRight=storyCamera.transform.right;var viewUp=storyCamera.transform.up;
            for(int i=0;i<combatBlooms.Length;i++)
            {
                var b=combatBlooms[i];
                if(b.age>=b.life)continue;
                DrawCombatBloom(b,viewRight,viewUp);
                combatBlooms[i].age=Mathf.Min(b.life,b.age+dt);
            }
            if(schoolSunWait>0)
                DrawSunfallAim(schoolSunPoint,Mathf.Clamp01(1-schoolSunWait/SchoolSunWind));
            bloomRenderer.enabled=bloomVerts.Count>0;
            if(!bloomRenderer.enabled)return;
            bloomMesh.Clear();bloomMesh.SetVertices(bloomVerts);bloomMesh.SetColors(bloomPigment);
            bloomMesh.SetTriangles(bloomTriangles,0,true);
        }

        void DrawSunfallAim(Vector3 center,float progress)
        {
            Color32 edge=bloomEdge[(int)BloomKind.Sunfall];
            // Keep the true radius fixed. Only inward dashes converge; the edge never misstates reach.
            DrawBloomBorder(center+Vector3.up*.033f,SchoolSunRadius,0,.050f,InkAlpha(edge,.53f+.30f*progress),16);
            DrawBloomBorder(center+Vector3.up*.027f,SchoolSunRadius*.79f,Mathf.PI*.125f,.031f,InkAlpha(edge,.32f+.13f*progress),8);
            float r=SchoolSunRadius*Mathf.Lerp(.84f,.19f,progress*progress);
            for(int i=0;i<8;i++)
            {
                var dir=BloomRadial(i*Mathf.PI*.25f);var side=new Vector3(-dir.z,0,dir.x);
                var p=center+dir*r+Vector3.up*.037f;
                BloomQuad(p-dir*.15f,p+side*.076f,p+dir*.15f,p-side*.076f,InkAlpha(edge,.52f));
            }
        }

        void DrawCombatBloom(CombatBloom b,Vector3 right,Vector3 up)
        {
            float phase=Mathf.Floor(b.age*27)/27f/b.life;
            float swell=Mathf.Clamp01(phase*4.6f);
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,1f,phase));
            int tone=(int)b.kind;
            Color32 edge=bloomEdge[tone],core=bloomCore[tone];
            var center=b.center;
            bool solar=b.kind==BloomKind.Sunfall,ember=b.kind==BloomKind.Ember;
            if(ember)DrawCinderShock(center,b.radius,phase,fade,edge,core,right,up);
            if(solar)DrawSolarLance(center,b.radius,phase,fade,edge,core,right);
            if(b.kind==BloomKind.Storm)DrawStormScars(center,b.radius,phase,edge,core,right,up);
            int count=ActiveGraphicsPreset<=GraphicsPreset.Medium?(solar?18:ember?13:8):solar?33:ember?28:14;
            for(int i=0;i<count;i++)
            {
                float seed=Mathf.Repeat(.21f+i*.6180339f,1f),weight=Mathf.Repeat(.67f+i*.4142135f,1f);
                var dir=BloomRadial(i*2.399963f+(solar?0:.44f));
                float r=b.radius*(.16f+(solar||ember?.88f:.49f)*Mathf.Sin(swell*Mathf.PI*.5f))*(.32f+seed*.65f);
                float rise=solar?1.22f+3.1f*seed:ember?.43f+2.31f*seed:
                    b.kind==BloomKind.Frost?.16f+.91f*seed:b.kind==BloomKind.Storm?.82f+.72f*seed:.52f+.76f*seed;
                var p=center+dir*r+Vector3.up*(.10f+rise*Mathf.Sin(Mathf.Min(1,phase)*Mathf.PI*.85f));
                var c=InkAlpha(weight>.38f?core:edge,fade*(.64f+.26f*weight));
                if(b.kind==BloomKind.Root)
                {
                    // Ragged leaf tips and forked thorns grow vertically from the seed point.
                    var side=new Vector3(-dir.z,0,dir.x)*(.035f+.045f*seed);
                    BloomQuad(p-Vector3.up*.13f,p+side,p+Vector3.up*(.09f+.13f*weight),p-side,c);
                }
                else if(b.kind==BloomKind.Storm)
                {
                    var lean=right*((seed-.5f)*.35f);var w=up*.013f;
                    BloomQuad(p-lean-up*.075f,p-w,p+lean+up*.052f,p+w,c);
                }
                else
                {
                    float half=(.04f+.073f*seed)*fade;
                    float length=b.kind==BloomKind.Frost?2.8f:solar?2.07f:1.22f;
                    BladedSpark(p,right,up,half,half*length,c);
                }
            }
        }

        void DrawCinderShock(Vector3 center,float radius,float phase,float fade,Color32 edge,Color32 core,Vector3 right,Vector3 up)
        {
            float push=Mathf.Clamp01(phase*4.3f);
            float lead=radius*Mathf.Lerp(.25f,1,Mathf.Sin(push*Mathf.PI*.5f));
            float second=radius*Mathf.Lerp(.15f,.86f,Mathf.Clamp01((phase-.07f)*3.9f));
            DrawBloomBorder(center,lead,.113f,.093f,InkAlpha(edge,fade*.90f),16);
            DrawBloomBorder(center+Vector3.up*.033f,second,.29f-.07f*phase,.071f,InkAlpha(core,fade*.66f),12);
            Color32 coal=new(193,59,27,255);
            DrawBloomBorder(center-Vector3.up*.028f,Mathf.Max(.19f,second*.69f),.48f,.091f,InkAlpha(coal,fade*.76f),10);
            float flash=Mathf.Clamp01(1-phase*3.7f);
            if(flash<=0)return;
            int rays=ActiveGraphicsPreset==GraphicsPreset.Low?6:10;
            for(int i=0;i<rays;i++)
            {
                var v=BloomRadial(i*2*Mathf.PI/rays);var side=Vector3.Cross(Vector3.up,v);
                float jump=.54f+Mathf.Repeat(i*.389f,.9f);
                var origin=center+v*(lead*.22f);
                var knee=center+v*(lead*.57f)+Vector3.up*(jump*.35f);
                var tip=center+v*(lead*.88f)+Vector3.up*(jump+.4f*phase);
                BloomQuad(origin,knee+side*.13f,tip,knee-side*.082f,InkAlpha(edge,flash*.74f));
            }
            BladedSpark(center+up*.20f,right,up,.50f,.72f,InkAlpha(edge,flash*.70f));
            BladedSpark(center+up*.20f,right,up,.21f,.46f,InkAlpha(core,flash*.91f));
        }

        void DrawSolarLance(Vector3 center,float radius,float phase,float fade,Color32 edge,Color32 core,Vector3 right)
        {
            Vector3 up=Vector3.up;
            float brace=Mathf.Clamp01(phase*4.2f);
            float edgeRadius=radius*Mathf.Lerp(.34f,1,Mathf.Sin(brace*Mathf.PI*.5f));
            DrawBloomBorder(center,edgeRadius,0,.095f,InkAlpha(edge,fade*.94f),16);
            DrawBloomBorder(center+up*.04f,edgeRadius*.66f,.19f,.057f,InkAlpha(core,fade*.61f),12);
            // Explicit, short-lived spear from above. The strike lifts back into the broken shaft;
            // there is no camera flash or bright fill across the area.
            float lance=Mathf.Clamp01(1-phase*2.7f);
            if(lance<=0)return;
            float tip=4.9f+(1-lance)*.95f,shardLift=(1-lance)*.75f;
            var basePoint=center+up*shardLift;
            var high=basePoint+up*tip;
            var centerRidge=basePoint+up*(tip*.64f);
            float w=.27f*lance;
            BloomQuad(basePoint-right*.12f,centerRidge-right*w,high,centerRidge+right*w,InkAlpha(edge,lance*.80f));
            BloomQuad(basePoint-right*.05f,centerRidge-right*(w*.30f),high,centerRidge+right*(w*.35f),InkAlpha(core,lance*.91f));
            BladedSpark(basePoint+up*.21f,right,up,.66f*lance,.64f*lance,InkAlpha(core,lance*.78f));
            for(int i=0;i<6;i++)
            {
                var dir=BloomRadial(i*Mathf.PI/3f+.11f);var side=new Vector3(-dir.z,0,dir.x);
                var heel=center+dir*(edgeRadius*.46f);
                var point=center+dir*(edgeRadius*.70f)+up*(1.5f+i%2*.34f);
                BloomQuad(heel-side*.08f,heel+side*.13f,point,heel+up*.16f,InkAlpha(edge,lance*.64f));
            }
        }

        void DrawStormScars(Vector3 center,float radius,float phase,Color32 edge,Color32 core,Vector3 right,Vector3 up)
        {
            float fade=Mathf.Clamp01(1-phase*2.7f);
            if(fade<=0)return;
            for(int j=0;j<6;j++)
            {
                var dir=BloomRadial(j*Mathf.PI/3f+.24f);
                var turn=new Vector3(-dir.z,0,dir.x);
                var corner=center+dir*(radius*.31f)+up*(.25f*Mathf.Sin(j*5));
                var elbow=center+dir*(radius*.62f)+turn*.21f;
                var tip=center+dir*radius+up*(j%2==0?.34f:-.27f);
                BloomQuad(corner,elbow+up*.052f,tip,elbow-up*.043f,InkAlpha(edge,fade*.86f));
            }
            BladedSpark(center,right,up,.26f*fade,.52f*fade,InkAlpha(core,fade*.93f));
        }

        static Vector3 BloomRadial(float a)=>new(Mathf.Cos(a),0,Mathf.Sin(a));
        static Color32 InkAlpha(Color32 c,float opacity){c.a=(byte)(255*Mathf.Clamp01(opacity));return c;}
        void DrawBloomBorder(Vector3 center,float radius,float spin,float width,Color32 color,int segments)
        {
            if(color.a==0)return;
            for(int i=0;i<segments;i++)
            {
                float a=spin+i*2*Mathf.PI/segments,part=2*Mathf.PI/segments;
                Vector3 from=BloomRadial(a+part*.13f),mid=BloomRadial(a+part*.49f),to=BloomRadial(a+part*.87f);
                BloomQuad(center+from*(radius-width),center+from*radius,center+mid*radius,center+mid*(radius-width),color);
                BloomQuad(center+mid*(radius-width),center+mid*radius,center+to*radius,center+to*(radius-width),color);
            }
        }
        void BladedSpark(Vector3 p,Vector3 right,Vector3 up,float w,float h,Color32 c)
        {
            BloomQuad(p-right*w,p+up*h,p+right*w,p-up*h,c);
        }
        void BloomQuad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 ink)
        {
            int n=bloomVerts.Count;
            bloomVerts.Add(a);bloomVerts.Add(b);bloomVerts.Add(c);bloomVerts.Add(d);
            for(int i=0;i<4;i++)bloomPigment.Add(ink);
            bloomTriangles.Add(n);bloomTriangles.Add(n+1);bloomTriangles.Add(n+2);
            bloomTriangles.Add(n);bloomTriangles.Add(n+2);bloomTriangles.Add(n+3);
        }
    }
}
