using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        enum PixelWaterKind { Reedwater, Falls, Splash, Hollowglass, AlderMere }
        const int PixelWaterSide=128;
        static readonly int WaterInkId=Shader.PropertyToID("_CurrentInk");
        static readonly int WaterClockId=Shader.PropertyToID("_WaterClock");
        static readonly int WaterQualityId=Shader.PropertyToID("_WaterQuality");
        static readonly int WaterModeId=Shader.PropertyToID("_WaterMode");
        static readonly int WaterMotionId=Shader.PropertyToID("_WaterMotion");
        static readonly int WaterAirId=Shader.PropertyToID("_WaterAir");
        static readonly int WaterDeepId=Shader.PropertyToID("_DeepInk");
        static readonly int WaterRillId=Shader.PropertyToID("_RillInk");
        static readonly int WaterCrestId=Shader.PropertyToID("_CrestInk");
        static readonly int WaterPearlId=Shader.PropertyToID("_PearlInk");
        readonly Material[] pixelWaterMaterials=new Material[5];
        Texture2D pixelWaterInk;
        Shader pixelWaterShader;
        bool searchedWaterShader;
        int waterPreviousFrame=int.MinValue,waterPreviousQuality=-1;

        static int PixelWaterFps(int quality)=>quality switch{0=>7,1=>9,3=>15,_=>12};
        void TickAeloriaPixelWater(float seconds)
        {
            if(!pixelWaterInk)return;
            int quality=(int)ActiveGraphicsPreset,fps=PixelWaterFps(quality);
            int frame=Mathf.FloorToInt(seconds*fps);
            if(frame==waterPreviousFrame&&quality==waterPreviousQuality)return;
            float time=frame/(float)fps;
            for(int i=0;i<pixelWaterMaterials.Length;i++)
            {
                var m=pixelWaterMaterials[i];if(!m)continue;
                m.SetFloat(WaterClockId,time);
                if(quality!=waterPreviousQuality)m.SetFloat(WaterQualityId,quality);
            }
            waterPreviousFrame=frame;waterPreviousQuality=quality;
        }

        Material PixelWaterPaint(PixelWaterKind kind)
        {
            int idx=(int)kind;
            if(pixelWaterMaterials[idx])return pixelWaterMaterials[idx];
            if(!searchedWaterShader)
            {
                searchedWaterShader=true;
                pixelWaterShader=Resources.Load<Shader>("AeloriaPixelRunningWater");
            }
            if(!pixelWaterShader||!pixelWaterShader.isSupported)return null;
            if(!pixelWaterInk)
            {
                pixelWaterInk=new Texture2D(PixelWaterSide,PixelWaterSide,TextureFormat.RGBA32,false,true){
                    name="Reedwater / original stepped current ink",filterMode=FilterMode.Point,
                    wrapMode=TextureWrapMode.Repeat,anisoLevel=0
                };
                pixelWaterInk.SetPixels32(MakePixelWaterInk());
                pixelWaterInk.Apply(false,true);
                solvathResources.Add(pixelWaterInk);
            }
            var m=new Material(pixelWaterShader){name="Aeloria native pixel water / "+kind};
            m.SetTexture(WaterInkId,pixelWaterInk);
            m.SetFloat(WaterModeId,idx);m.SetFloat(WaterQualityId,(int)ActiveGraphicsPreset);
            void Pigments(int dark,int body,int crest,int foam)
            {
                m.SetVector(WaterDeepId,LinearWaterInk(dark));
                m.SetVector(WaterRillId,LinearWaterInk(body));
                m.SetVector(WaterCrestId,LinearWaterInk(crest));
                m.SetVector(WaterPearlId,LinearWaterInk(foam));
            }
            switch(kind)
            {
                case PixelWaterKind.Reedwater:
                    Pigments(0x284856,0x426F75,0x91BFB6,0xCCE0C8);
                    m.SetVector(WaterMotionId,new Vector4(.064f,.065f,1.24f,.026f));
                    m.SetVector(WaterAirId,new Vector4(36,286,1,.071f));
                    break;
                case PixelWaterKind.Falls:
                    Pigments(0x3B6269,0x779D98,0x9ECEC5,0xD7E8CF);
                    m.SetVector(WaterMotionId,new Vector4(.105f,.141f,5.42f,.05f));
                    m.SetVector(WaterAirId,new Vector4(36,285,1,.31f));
                    break;
                case PixelWaterKind.Splash:
                    Pigments(0x36545E,0x67918A,0xA0C9B5,0xD0E6CC);
                    m.SetVector(WaterMotionId,new Vector4(.23f,.41f,2.12f,.190f));
                    m.SetVector(WaterAirId,new Vector4(36,285,1,.61f));
                    break;
                case PixelWaterKind.Hollowglass:
                    Pigments(0x283849,0x425C6D,0x819F9F,0xADBDB8);
                    m.SetVector(WaterMotionId,new Vector4(.074f,.068f,1.47f,-.049f));
                    m.SetVector(WaterAirId,new Vector4(29,151,0,.44f));
                    break;
                default:
                    Pigments(0x30465A,0x506D78,0x9FB7AF,0xC6D3BE);
                    m.SetVector(WaterMotionId,new Vector4(.061f,.060f,.32f,.072f));
                    m.SetVector(WaterAirId,new Vector4(34,280,1,.86f));
                    break;
            }
            solvathResources.Add(m);
            pixelWaterMaterials[idx]=m;
            return m;
        }

        static Vector4 LinearWaterInk(int rgb)
        {
            var col=((Color)new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255)).linear;
            return new Vector4(col.r,col.g,col.b,1);
        }

        // Keep every source vertex, triangle winding and surface height. Unlike the
        // original decorative swatches, the finished current needs just one draw.
        Transform RenderAeloriaPixelWater(string label,SolvathMesh batch,PixelWaterKind kind)
        {
            var material=PixelWaterPaint(kind);
            if(!material)return SolRender(label,batch);
            var go=SolObject(label);
            var mesh=new Mesh{
                name=label,
                indexFormat=batch.vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16
            };
            var triangles=new List<int>(batch.vertices.Count);
            foreach(var pair in batch.faces)triangles.AddRange(pair.Value);
            var inkUv=new List<Vector4>(batch.vertices.Count);
            var coordinates=new Dictionary<Vector3,Vector4>();
            foreach(var p in batch.vertices)
            {
                if(!coordinates.TryGetValue(p,out var drawing))
                    coordinates.Add(p,drawing=PixelWaterDrawing(kind,p));
                inkUv.Add(drawing);
            }
            mesh.SetVertices(batch.vertices);mesh.SetTriangles(triangles,0,false);
            mesh.SetUVs(0,inkUv);mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;
            solvathResources.Add(mesh);
            return go.transform;
        }

        static Vector4 PixelWaterDrawing(PixelWaterKind kind,Vector3 p)
        {
            switch(kind)
            {
                case PixelWaterKind.Reedwater:
                {
                    float depth=p.y-SamplePixelWaterBed(p.x,p.z,false);
                    float turbulence=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,8,
                        Vector2.Distance(new Vector2(p.x,p.z),new Vector2(48,549.8f))));
                    return new Vector4(p.x-47.8f,p.z-ReedwaterAxis(p.x),Mathf.Clamp(depth,-1.4f,.48f),turbulence);
                }
                case PixelWaterKind.Falls:
                    // At low altitude the positive coordinate follows gravity.
                    return new Vector4(1.44f-p.y+(p.x-47.8f)*.12f,p.x-45.1f,1,0);
                case PixelWaterKind.Splash:
                {
                    float x=(p.x-47.85f)/4.63f,z=(p.z-549.57f)/1.34f;
                    return new Vector4(p.x-47.8f,p.z-549.57f,1,Mathf.Sqrt(x*x+z*z));
                }
                case PixelWaterKind.Hollowglass:
                    return new Vector4(95-p.x,p.z-229.5f,1,0);
                default:
                {
                    float dx=p.x+190,dz=p.z-535;
                    float depth=p.y-SamplePixelWaterBed(p.x,p.z,true);
                    return new Vector4(dx*.948f+dz*.318f,dz*.948f-dx*.318f,Mathf.Clamp(depth,-1.6f,4.4f),0);
                }
            }
        }

        static float SamplePixelWaterBed(float x,float z,bool mere)
        {
            // These waters overlay the same two-metre triangular collision lattice.
            // Measure depth against its actual planar faces, not a shader-depth hack.
            float a=Mathf.Floor(x*.5f)*2,b=Mathf.Floor(z*.5f)*2;
            float X=(x-a)*.5f,Z=(z-b)*.5f;
            float Bed(float i,float j)=>mere?WildlandsTerrain(i,j):SolvathWildlandsGrade(i,j,SolvathDescentTerrain(i,j));
            float p=Bed(a,b),q=Bed(a+2,b+2);
            return X<=Z?p+(q-p)*X+(Bed(a,b+2)-p)*(Z-X):
                p+(q-p)*Z+(Bed(a+2,b)-p)*(X-Z);
        }

        static Color32[] MakePixelWaterInk()
        {
            var data=new Color32[PixelWaterSide*PixelWaterSide];
            var random=new System.Random(1230425);
            const float Tau=Mathf.PI*2;
            for(int y=0;y<PixelWaterSide;y++)
            for(int x=0;x<PixelWaterSide;x++)
            {
                float a=Tau*x/PixelWaterSide,b=Tau*y/PixelWaterSide;
                float pool=Mathf.Sin(a*2+b*3+1.45f)*.23f+Mathf.Sin(a*3-b*5+.61f)*.12f+
                    Mathf.Sin(a*1.0f+b*9.0f)*.14f+.5f;
                float deep=Mathf.Sin(a+3*b)*.22f+Mathf.Sin(4*a-b+.26f)*.20f+.47f;
                data[y*PixelWaterSide+x]=new Color32(0,(byte)(Mathf.Floor(Mathf.Clamp01(pool)*7)*36),0,
                    (byte)(Mathf.Floor(Mathf.Clamp01(deep)*6)*42));
            }
            void Mark(int x,int y,byte r,byte b)
            {
                int index=(y&(PixelWaterSide-1))*PixelWaterSide+(x&(PixelWaterSide-1));
                Color32 p=data[index];p.r=System.Math.Max(p.r,r);p.b=System.Math.Max(p.b,b);data[index]=p;
            }
            for(int i=0;i<120;i++)
            {
                int x=random.Next(PixelWaterSide),y=random.Next(PixelWaterSide);
                int length=i%6==0?random.Next(16,27):random.Next(5,17);
                int dip=random.Next(4,9),bend=i%3==0?-1:1;
                int peak=random.Next(155,238);
                for(int j=0;j<length;j++)
                {
                    if(j>2&&j<length-3&&i%6==0&&(j+2)%11<2)continue;
                    int dy=(j>length*.76f?1:j<dip*.43f?-1:0)*bend;
                    float strength=.41f+.59f*Mathf.Sin(Mathf.PI*(j+.5f)/length);
                    byte ink=(byte)(peak*strength);
                    Mark(x+j,y+dy,ink,0);
                    if(i%3!=1&&j>2&&j<length-2)
                        Mark(x+j,y+dy+bend,(byte)(ink*.59f),0);
                    if(i%11==0&&j<4)Mark(x+j,y+dy-bend,(byte)(ink*.66f),0);
                    if(i%10==0&&j>=3&&j<7)Mark(x+j-3,y+dy+5,(byte)(ink*.57f),0);
                }
            }
            for(int i=0;i<102;i++)
            {
                int x=random.Next(PixelWaterSide),y=random.Next(PixelWaterSide),len=random.Next(2,9);
                for(int j=0;j<len;j++)
                {
                    byte froth=(byte)(j==0||j==len-1?124:random.Next(182,255));
                    Mark(x+j,y+((j>len*.66f&&i%2==0)?1:0),0,froth);
                    if(j==2&&i%4==0)Mark(x+j,y-1,0,148);
                }
            }
            return data;
        }

        void ClearAeloriaPixelWaterState()
        {
            // The shared world resource list owns the native texture and materials.
            System.Array.Clear(pixelWaterMaterials,0,pixelWaterMaterials.Length);
            pixelWaterInk=null;pixelWaterShader=null;searchedWaterShader=false;
            waterPreviousFrame=int.MinValue;waterPreviousQuality=-1;
        }
    }
}
