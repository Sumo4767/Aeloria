using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        struct RuneBurst
        {
            public Vector3 a,b;
            public float t,life;
            public int tone;
            public bool impact,trail;
        }
        readonly RuneBurst[] runeBursts=new RuneBurst[10];
        readonly List<Vector3> runeVerts=new(760);
        readonly List<Color32> runePigment=new(760);
        readonly List<int> runeTriangles=new(1200);
        readonly LineRenderer[] schoolOrnament=new LineRenderer[11];
        Mesh schoolSparkMesh;
        MeshRenderer schoolSparkRenderer;
        Light schoolLamp;
        int schoolBurstCursor;

        void InitSchoolExtendedArt()
        {
            var light=new GameObject("Echo Lantern / warm local light");light.transform.SetParent(transform,false);
            schoolLamp=light.AddComponent<Light>();schoolLamp.type=LightType.Point;
            schoolLamp.range=7f;schoolLamp.color=new Color(1,.71f,.36f);
            schoolLamp.shadows=LightShadows.None;schoolLamp.enabled=false;
            if(!schoolInk)return;
            int[] length={25,13,22,25,9,25,7,7,7,15,9};
            string[] name={"Frost lattice","Frost snowflake","Chain arc","Moonwell seal","Lantern prism","Solar target",
                "Briar needle 1","Briar needle 2","Briar needle 3","Ward filigree","Iron return"};
            for(int i=0;i<length.Length;i++)schoolOrnament[i]=MakeSchoolLine(name[i],length[i]);
            var obj=new GameObject("Spellbook / original mote clusters");obj.transform.SetParent(transform,false);
            schoolSparkMesh=new Mesh{name="Shared spellbook-mote billboards"};schoolSparkMesh.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh=schoolSparkMesh;
            schoolSparkRenderer=obj.AddComponent<MeshRenderer>();schoolSparkRenderer.sharedMaterial=schoolInk;
            schoolSparkRenderer.shadowCastingMode=ShadowCastingMode.Off;schoolSparkRenderer.receiveShadows=false;
            schoolSparkRenderer.enabled=false;
        }
        void DisposeSchoolExtendedArt()
        {
            ResetSchoolAdvanced();
            if(schoolSparkMesh)Destroy(schoolSparkMesh);
        }
        void QueueSchoolRune(int tone,Vector3 a,bool impact,bool trail=false,Vector3 b=default)
        {
            float life=tone==11&&impact?.94f:tone==SchoolLearningCue?.94f:trail?.43f:impact?.56f:.48f;
            runeBursts[schoolBurstCursor++%runeBursts.Length]=new RuneBurst{a=a,b=b,life=life,tone=tone,impact=impact,trail=trail};
        }
        void SchoolTrace(Vector3 a,Vector3 b,int tone)=>QueueSchoolRune(tone,a,false,true,b);
        void SchoolImpact(int tone,Vector3 p,bool loud)
        {
            QueueSchoolRune(tone,p,true);
            if(loud)PlaySchoolCue(tone,p,.42f);
        }
        void ResetSchoolInkBursts()
        {
            System.Array.Clear(runeBursts,0,runeBursts.Length);schoolBurstCursor=0;
            if(schoolSparkRenderer)schoolSparkRenderer.enabled=false;
            if(schoolLamp)schoolLamp.enabled=false;
        }
        void TickSchoolInkBursts(float dt)
        {
            for(int i=0;i<runeBursts.Length;i++)
                if(runeBursts[i].life>0)runeBursts[i].t+=dt;
        }

        void DrawSchoolOrnament()
        {
            float t=combatClock;
            Vector3 p=walker.position;
            if(SchoolLineActive(schoolOrnament[0],schoolSealLeft>0))
            {
                ShapeSchoolCircle(schoolOrnament[0],schoolSealPoint+Vector3.up*.035f,2.55f,t*.19f,.058f,SchoolSpellPigments[3],.78f,4,.12f);
                SchoolLineActive(schoolOrnament[1],true);
                ShapeSchoolCircle(schoolOrnament[1],schoolSealPoint+Vector3.up*.068f,1.75f,-t*.24f,.072f,SchoolSpellPigments[3],.59f,6,.72f);
            }else SchoolLineActive(schoolOrnament[1],false);
            if(SchoolLineActive(schoolOrnament[2],schoolChainLeft>0&&schoolChainCount>1))
            {
                var line=schoolOrnament[2];
                SetSchoolLine(line,Color.Lerp(SchoolSpellPigments[6],Color.white,.49f),.096f,Mathf.Clamp01(schoolChainLeft*5f));
                for(int i=0;i<line.positionCount;i++)
                {
                    float f=i/(float)(line.positionCount-1)*(schoolChainCount-1);
                    int segment=Mathf.Min(Mathf.FloorToInt(f),schoolChainCount-2);
                    float z=f-segment;
                    var a=schoolChain[segment];var b=schoolChain[segment+1];
                    float s=Mathf.Sin(Mathf.PI*z)*.55f*(i%2==0?1:-1);
                    line.SetPosition(i,Vector3.Lerp(a,b,z)+new Vector3(Mathf.Sin(i*4.3f)*s,Mathf.Cos(i*2.1f+t*34)*s,s*.24f));
                }
            }
            if(SchoolLineActive(schoolOrnament[3],schoolWellLeft>0))
                ShapeSchoolCircle(schoolOrnament[3],schoolWellPoint+Vector3.up*.12f,2.27f,t*.44f,.051f,SchoolSpellPigments[10],.75f,8,.21f);
            if(SchoolLineActive(schoolOrnament[4],schoolLanternLeft>0))
            {
                var line=schoolOrnament[4];SetSchoolLine(line,SchoolSpellPigments[8],.079f,.9f);
                Vector3 gaze=storyCamera?storyCamera.transform.right:Vector3.right;
                for(int i=0;i<9;i++)
                {
                    float a=i*Mathf.PI/4;
                    float r=i%2==0?.37f:.23f;
                    line.SetPosition(i,schoolLanternPoint+gaze*(Mathf.Sin(a)*r)+Vector3.up*(Mathf.Cos(a)*r));
                }
            }
            if(schoolLamp)
            {
                schoolLamp.enabled=schoolLanternLeft>0;
                schoolLamp.transform.position=schoolLanternPoint;
                schoolLamp.intensity=Mathf.Clamp01(schoolLanternLeft*2)*1.1f;
            }
            if(SchoolLineActive(schoolOrnament[5],schoolSunWait>0))
            {
                float wait=Mathf.Clamp01(schoolSunWait/.88f);
                ShapeSchoolCircle(schoolOrnament[5],schoolSunPoint,3.08f*wait+.27f*(1-wait),t*1.8f,.078f,
                    SchoolSpellPigments[11],.92f,6,.29f);
            }
            for(int i=0;i<3;i++)
            {
                var shot=schoolThorns[i];var line=schoolOrnament[6+i];
                if(!SchoolLineActive(line,shot.left>0))continue;
                SetSchoolLine(line,Color.Lerp(SchoolSpellPigments[9],Color.white,.25f),.107f,.92f);
                var side=Vector3.Cross(shot.dir,Vector3.up).normalized;
                for(int j=0;j<7;j++)
                {
                    float w=j/6f;
                    line.SetPosition(j,shot.p-shot.dir*(Mathf.Min(1.44f,9.8f-shot.left)*w)+side*Mathf.Sin(j*1.81f)*.11f*w);
                }
            }
            if(SchoolLineActive(schoolOrnament[9],schoolWardLeft>0))
            {
                Color c=Color.Lerp(SchoolSpellPigments[1],Color.white,Mathf.Clamp01(schoolWardPulse*2.1f));
                ShapeSchoolCircle(schoolOrnament[9],p+Vector3.up*.86f,1.17f,-t*.88f,.067f,c,.7f,5,.32f);
            }
            if(SchoolLineActive(schoolOrnament[10],schoolIronLeft>0))
                ShapeSchoolCircle(schoolOrnament[10],p+Vector3.up*(.82f+(1-schoolIronLeft/.78f)*.66f),.94f,t*.57f,.079f,
                    SchoolSpellPigments[5],schoolIronLeft,4,.16f);
            DrawSchoolMotes();
        }

        static void ShapeSchoolCircle(LineRenderer r,Vector3 c,float radius,float swivel,float width,Color color,float alpha,int facets,float notch)
        {
            SetSchoolLine(r,color,width,alpha);
            for(int i=0;i<r.positionCount;i++)
            {
                float a=i*2*Mathf.PI/(r.positionCount-1);
                float teeth=1-notch*(.5f+.5f*Mathf.Cos(a*facets));
                a+=swivel;float ring=radius*teeth;
                r.SetPosition(i,c+new Vector3(Mathf.Cos(a)*ring,Mathf.Sin(a*2)*notch*.071f,Mathf.Sin(a)*ring));
            }
        }
        static float SchoolHash(int i,int j)=>Mathf.Repeat(Mathf.Sin(i*43.917f+j*57.731f)*14165.164f,1);
        void PutRuneSpark(Vector3 p,Vector3 right,Vector3 up,float s,Color color,bool tilted)
        {
            int n=runeVerts.Count;
            right*=s;up*=s;
            if(tilted){runeVerts.Add(p-right);runeVerts.Add(p+up);runeVerts.Add(p+right);runeVerts.Add(p-up);}
            else{runeVerts.Add(p-right-up);runeVerts.Add(p-right+up);runeVerts.Add(p+right+up);runeVerts.Add(p+right-up);}
            Color32 pigment=color;for(int i=0;i<4;i++)runePigment.Add(pigment);
            runeTriangles.Add(n);runeTriangles.Add(n+1);runeTriangles.Add(n+2);
            runeTriangles.Add(n);runeTriangles.Add(n+2);runeTriangles.Add(n+3);
        }
        void DrawSchoolMotes()
        {
            if(!schoolSparkMesh||!schoolSparkRenderer||!storyCamera)return;
            runeVerts.Clear();runePigment.Clear();runeTriangles.Clear();
            var right=storyCamera.transform.right;var up=storyCamera.transform.up;
            for(int eventId=0;eventId<runeBursts.Length;eventId++)
            {
                var e=runeBursts[eventId];
                if(e.life<=0||e.t>=e.life)continue;
                float f=e.t/e.life;
                var pigment=e.tone==SchoolLearningCue?new Color(1f,.85f,.45f):SchoolSpellPigments[e.tone];
                int n=e.tone==11&&e.impact?22:e.trail?20:e.impact?12:10;
                for(int j=0;j<n;j++)
                {
                    float a=SchoolHash(j+eventId*8,j+e.tone)*Mathf.PI*2;
                    float r=SchoolHash(j+e.tone*5,eventId+j);
                    float spread=e.tone==11&&e.impact?2.8f:e.tone==7?1.36f:e.impact?1.1f:.85f;
                    Vector3 off=new(Mathf.Cos(a),0,Mathf.Sin(a));
                    var p=e.trail?Vector3.Lerp(e.a,e.b,j/(float)(n-1)):e.a;
                    p+=off*((e.trail?.35f:spread)*(.17f+f*.83f)*r);
                    p.y+=.12f+(e.tone==11&&e.impact?3.75f:1.33f)*f*(1-f)*r+
                        (e.tone==2||e.tone==10?.88f*f:.23f*f);
                    float size=(.025f+.078f*r)*(1-f*.51f);
                    Color c=Color.Lerp(pigment,Color.white,r*.53f);c.a=(1-f)*(.48f+.44f*r);
                    PutRuneSpark(p,right,up,size,c,(j%3)==1);
                }
            }
            schoolSparkRenderer.enabled=runeVerts.Count>0;
            if(runeVerts.Count==0)return;
            schoolSparkMesh.Clear();
            schoolSparkMesh.SetVertices(runeVerts);schoolSparkMesh.SetColors(runePigment);
            schoolSparkMesh.SetTriangles(runeTriangles,0,true);
        }
    }
}
