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
                life=kind==BloomKind.Sunfall?.72f:kind==BloomKind.Ember?.55f:.40f};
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
            DrawBloomBorder(center+Vector3.up*.033f,SchoolSunRadius,0,.035f,InkAlpha(edge,.46f+.26f*progress),8);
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
            if(ember||solar)
            {
                float r=b.radius*Mathf.Lerp(.30f,1f,Mathf.Sin(swell*Mathf.PI*.5f));
                DrawBloomBorder(center,r,solar?0:.13f,.057f,InkAlpha(edge,fade*.84f),12);
                if(swell<.81f)DrawBloomBorder(center,r*.74f,.27f,.030f,InkAlpha(core,fade*.48f),8);
                float flare=Mathf.Clamp01(1-phase*(solar?3.1f:4.8f));
                if(flare>0)
                {
                    // An unfilled burst with a narrow cut-paper spine instead of a full-screen flash.
                    BladedSpark(center+up*.19f,right,up,solar?.34f:.29f,solar?1.92f:.60f,InkAlpha(edge,flare*.61f));
                    BladedSpark(center+up*.17f,right,up,solar?.15f:.16f,solar?1.26f:.32f,InkAlpha(core,flare*.87f));
                }
            }
            int count=ActiveGraphicsPreset<=GraphicsPreset.Medium?(solar?14:8):solar?26:ember?20:12;
            for(int i=0;i<count;i++)
            {
                float seed=Mathf.Repeat(.21f+i*.6180339f,1f),weight=Mathf.Repeat(.67f+i*.4142135f,1f);
                var dir=BloomRadial(i*2.399963f+(solar?0:.44f));
                float r=b.radius*(.16f+(solar||ember?.88f:.49f)*Mathf.Sin(swell*Mathf.PI*.5f))*(.32f+seed*.65f);
                float rise=solar?.63f+2.1f*seed:ember?.23f+1.34f*seed:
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
