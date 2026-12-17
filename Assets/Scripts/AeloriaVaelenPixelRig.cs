using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign
 {
    const int VaelenCelWidth=180,VaelenCelHeight=160,VaelenCelGround=133;
    const float VaelenCelPixels=44;
    readonly ConditionalWeakTable<Adversary,VaelenCel> vaelenInk=new();
    Material vaelenCelMaterial;

    sealed class VaelenCel {
        public SpriteRenderer renderer;
        public Texture2D texture;
        public readonly VaelenInkwell ink=new();
        public float next,wind,release,heading;
        public bool pending,yield,ally,guard,stagger,fresh=true;
    }

    VaelenCel OpenVaelenCel(Adversary e)
    {
        var v=new VaelenCel();
        if(!vaelenCelMaterial){
            var shader=Resources.Load<Shader>("AeloriaPixelPlayer");
            if(!shader||!shader.isSupported)shader=Shader.Find("Sprites/Default");
            vaelenCelMaterial=new Material(shader){name="Vaelen / point-sampled painted pilgrim"};
            solvathResources.Add(vaelenCelMaterial);
        }
        var root=EchoArtPivot(e.root,"Vaelen / original articulated pixel cel",Vector3.zero);
        v.renderer=root.gameObject.AddComponent<SpriteRenderer>();
        v.renderer.sharedMaterial=vaelenCelMaterial;
        v.texture=new Texture2D(VaelenCelWidth,VaelenCelHeight,TextureFormat.RGBA32,false){
            name="Vaelen / dynamic original hand-painted cels",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,anisoLevel=0};
        var sprite=Sprite.Create(v.texture,new Rect(0,0,VaelenCelWidth,VaelenCelHeight),
          new Vector2(.5f,1-VaelenCelGround/(float)VaelenCelHeight),VaelenCelPixels,0,SpriteMeshType.FullRect);
        sprite.name="Vaelen / headless oxblood cross-bearer";
        v.renderer.sprite=sprite;
        solvathResources.Add(v.texture);solvathResources.Add(sprite);
        return v;
    }

    void DrawVaelenPixelRig(Adversary e,VaelenMotionState m,float wind,float release)
    {
        if(!m.staff||!m.head||!storyCamera)return;
        if(!vaelenInk.TryGetValue(e,out var v)){v=OpenVaelenCel(e);vaelenInk.Add(e,v);}
        var lens=storyCamera.transform;
        v.renderer.transform.SetPositionAndRotation(e.root.position,lens.rotation);
        float now=Time.unscaledTime,heading=Vector3.SignedAngle(e.root.forward,-lens.forward,Vector3.up);
        bool guard=m.guarded>.2f,stagger=e.guardStagger>0;
        bool change=e.pending!=v.pending||e.down!=v.yield||e.ally!=v.ally||guard!=v.guard||stagger!=v.stagger
            ||Mathf.Abs(wind-v.wind)>.108f||Mathf.Abs(release-v.release)>.115f||Mathf.Abs(Mathf.DeltaAngle(v.heading,heading))>8f;
        if(!v.fresh&&!change&&now<v.next)return;
        v.fresh=false;v.pending=e.pending;v.yield=e.down;v.ally=e.ally;v.guard=guard;v.stagger=stagger;
        v.wind=wind;v.release=release;v.heading=heading;
        float distance=(e.root.position-lens.position).sqrMagnitude;
        v.next=now+(distance<81?.042f:distance<625?.065f:.14f);
        float charge=e.pending?VaelenEase((wind-.38f)/.62f):
            release>0?1-VaelenEase(release):.17f;
        v.ink.Begin(e.root.position,lens);
        float slice=!e.pending&&!e.down&&!e.ally&&!e.manaWind&&e.guardStagger<=0&&release>0&&release<.27f&&
            VaelenMotionSpecial(e)==VaelenSpecial.None?1-VaelenEase((release-.045f)/.225f):0;
        PaintVaelenPilgrim(v.ink,e,m,charge,slice);
        v.texture.SetPixels32(v.ink.Finish());v.texture.Apply(false,false);
    }

    sealed class VaelenInkwell {
        const int Segments=8,Rings=6;
        static readonly float[] swingCos=Wave(Segments,false,false),swingSin=Wave(Segments,true,false),
            loopCos=Wave(Rings,false,true),loopSin=Wave(Rings,true,true);
        static readonly float[] shade={.55f,.69f,.82f,.94f,1.075f,1.17f};
        static readonly Color32 Pen=new(21,24,27,255);
        readonly Color32[] ink=new Color32[VaelenCelWidth*VaelenCelHeight];
        readonly Color32[] pixels=new Color32[VaelenCelWidth*VaelenCelHeight];
        readonly float[] depth=new float[VaelenCelWidth*VaelenCelHeight];
        readonly Knot[] points=new Knot[(Rings+1)*Segments];
        readonly Color32[] band=new Color32[shade.Length];
        Vector3 right,up,near,origin,light;
        public Vector3 ViewRight=>right;
        public Vector3 ViewUp=>up;
        bool textured;
        readonly struct Knot {
            public readonly float x,y,z,light;
            public Knot(float x,float y,float z,float light){this.x=x;this.y=y;this.z=z;this.light=light;}
        }
        static float[] Wave(int n,bool sin,bool half){
            var a=new float[n+(half?1:0)];
            for(int i=0;i<a.Length;i++){
                double angle=Math.PI*i*(half?1:2)/n;
                a[i]=(float)(sin?Math.Sin(angle):Math.Cos(angle));
            }
            return a;
        }
        public void Begin(Vector3 baseAt,Transform camera){
            origin=baseAt;right=camera.right;up=camera.up;near=-camera.forward;
            light=(-right*.51f+up*.73f+near*.47f).normalized;
            Array.Clear(ink,0,ink.Length);
            for(int i=0;i<depth.Length;i++)depth[i]=float.NegativeInfinity;
        }
        Knot Project(Vector3 p,Vector3 normal){
            Vector3 q=p-origin;
            return new Knot(VaelenCelWidth*.5f+Vector3.Dot(right,q)*VaelenCelPixels,
                VaelenCelGround-Vector3.Dot(up,q)*VaelenCelPixels,
                Vector3.Dot(near,q),Vector3.Dot(light,normal));
        }
        void Pigment(Color32 color,bool weather){
            textured=weather;
            for(int i=0;i<band.Length;i++){
                float gain=shade[i];
                band[i]=new Color32((byte)Mathf.Min(255,color.r*gain+.5f),(byte)Mathf.Min(255,color.g*gain+.5f),
                    (byte)Mathf.Min(255,color.b*gain+1.4f),255);
            }
        }
        static float Edge(Knot a,Knot b,float x,float y)=>(x-a.x)*(b.y-a.y)-(y-a.y)*(b.x-a.x);
        void Triangle(Knot a,Knot b,Knot c){
            float area=Edge(a,b,c.x,c.y);
            if(Mathf.Abs(area)<.02f)return;
            float inv=1/area;
            int x0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x)))),
                x1=Mathf.Min(VaelenCelWidth-1,Mathf.CeilToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x)))),
                y0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.y,Mathf.Min(b.y,c.y)))),
                y1=Mathf.Min(VaelenCelHeight-1,Mathf.CeilToInt(Mathf.Max(a.y,Mathf.Max(b.y,c.y))));
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                float fa=Edge(b,c,x+.5f,y+.5f)*inv,fb=Edge(c,a,x+.5f,y+.5f)*inv,fc=1-fa-fb;
                if(fa<-.002f||fb<-.002f||fc<-.002f)continue;
                int at=y*VaelenCelWidth+x;float z=fa*a.z+fb*b.z+fc*c.z;
                if(z<depth[at])continue;
                float lit=fa*a.light+fb*b.light+fc*c.light;
                if(textured){
                    // Indexed clusters, never smoothly airbrushed or independently flickering pixels.
                    uint seed=unchecked((uint)((x/3)*8450231+(y/2)*263167));
                    seed^=seed>>13;seed*=1274126177u;seed^=seed>>16;
                    if((seed&31u)==4u)lit+=.22f;
                    else if((seed&31u)<3u)lit-=.20f;
                }
                int k=lit<-.50f?0:lit<-.23f?1:lit<.12f?2:lit<.48f?3:lit<.78f?4:5;
                depth[at]=z;ink[at]=band[k];
            }
        }
        void Bands(int rows){
            for(int r=0;r<rows;r++)for(int i=0;i<Segments;i++){
                int j=(i+1)%Segments,a=r*Segments+i,b=r*Segments+j,c=a+Segments,d=b+Segments;
                Triangle(points[a],points[b],points[c]);Triangle(points[c],points[b],points[d]);
            }
        }
        public void Egg(Transform frame,Vector3 p,Vector3 radius,Color32 col,bool weather=false){
            Pigment(col,weather);
            var center=frame.TransformPoint(p);var r=frame.right;var u=frame.up;var f=frame.forward;
            float scale=frame.lossyScale.y;
            for(int row=0;row<=Rings;row++)for(int i=0;i<Segments;i++){
                float x=swingCos[i]*loopSin[row],y=loopCos[row],z=swingSin[i]*loopSin[row];
                var n=(r*(x/radius.x)+u*(y/radius.y)+f*(z/radius.z)).normalized;
                points[row*Segments+i]=Project(center+(r*(x*radius.x)+u*(y*radius.y)+f*(z*radius.z))*scale,n);
            }
            Bands(Rings);
        }
        public void Tube(Vector3 start,Vector3 end,Vector3 side,float w0,float d0,float w1,float d1,Color32 col,bool weather=false){
            Pigment(col,weather);
            var axis=(end-start).normalized;
            var r=Vector3.ProjectOnPlane(side,axis).normalized;
            if(r.sqrMagnitude<.01f)r=Vector3.ProjectOnPlane(Vector3.forward,axis).normalized;
            if(r.sqrMagnitude<.01f)r=Vector3.ProjectOnPlane(Vector3.up,axis).normalized;
            var f=Vector3.Cross(axis,r).normalized;
            for(int i=0;i<Segments;i++){
                float u=swingCos[i],v=swingSin[i];
                points[i]=Project(start+r*(u*w0)+f*(v*d0),(r*(u/w0)+f*(v/d0)).normalized);
                points[i+Segments]=Project(end+r*(u*w1)+f*(v*d1),(r*(u/w1)+f*(v/d1)).normalized);
            }
            Bands(1);
            Knot a=Project(start,-axis),b=Project(end,axis);
            for(int i=0;i<Segments;i++){
                int j=(i+1)%Segments;
                Triangle(a,points[i],points[j]);Triangle(b,points[i+Segments],points[j+Segments]);
            }
        }
        public void Cloth(Vector3 a,Vector3 b,Vector3 c,Color32 color){
            Pigment(color,true);
            var normal=Vector3.Cross(b-a,c-a).normalized;
            if(Vector3.Dot(normal,near)<0)normal=-normal;
            Triangle(Project(a,normal),Project(b,normal),Project(c,normal));
        }
        public void Band(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 color){
            Cloth(a,b,c,color);Cloth(a,c,d,color);
        }
        public void Line(Vector3 start,Vector3 end,Color32 color,float rise=.009f,int pixelWidth=1){
            Knot a=Project(start,up),b=Project(end,up);
            int n=Mathf.Max(1,Mathf.CeilToInt(Mathf.Max(Mathf.Abs(b.x-a.x),Mathf.Abs(b.y-a.y))));
            bool xDominant=Mathf.Abs(b.x-a.x)>Mathf.Abs(b.y-a.y);
            for(int j=0;j<=n;j++){
                float t=j/(float)n;
                int x=Mathf.FloorToInt(Mathf.Lerp(a.x,b.x,t)),y=Mathf.FloorToInt(Mathf.Lerp(a.y,b.y,t));
                float z=Mathf.Lerp(a.z,b.z,t)+rise;
                for(int k=0;k<pixelWidth;k++){
                    int i0=x+(xDominant?0:k),i1=y+(xDominant?k:0);
                    if((uint)i0>=VaelenCelWidth||(uint)i1>=VaelenCelHeight)continue;
                    int at=i1*VaelenCelWidth+i0;
                    if(z<depth[at])continue;
                    depth[at]=z;ink[at]=color;
                }
            }
        }
        public Color32[] Finish(){
            for(int y=1;y<VaelenCelHeight-1;y++)for(int x=1;x<VaelenCelWidth-1;x++){
                int i=y*VaelenCelWidth+x;
                var swatch=ink[i];
                if(swatch.a==0&&(ink[i-1].a!=0||ink[i+1].a!=0||ink[i-VaelenCelWidth].a!=0||ink[i+VaelenCelWidth].a!=0))
                    swatch=Pen;
                pixels[(VaelenCelHeight-1-y)*VaelenCelWidth+x]=swatch;
            }
            return pixels;
        }
    }
 }
}
