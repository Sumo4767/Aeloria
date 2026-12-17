using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign : MonoBehaviour
    {
        const int SolTileWidth=64, SolTileHeight=96, SolAtlasWidth=256, SolAtlasHeight=480;
        struct SolSprite
        {
            public Vector3 at;
            public float width,height;
            public int art;
            public bool facesEye;
            public SolSprite(Vector3 p,float w,float h,int a,bool face=true){at=p;width=w;height=h;art=a;facesEye=face;}
        }
        readonly List<SolSprite> solSprites=new();
        Mesh solCampSprite;
        Rect[] solAtlasUv;
        int solCampFrame=-1;

        sealed class PixelCanvas
        {
            readonly Color32[] atlas;
            readonly int left,bottom;
            public readonly int W,H;
            public PixelCanvas(Color32[] a,int id,int w,int h) {
                atlas=a; W=w; H=h; left=(id%4)*SolTileWidth; bottom=(id/4)*SolTileHeight;
            }
            public void Ink(int x,int y,int hex) {
                if(x>=0 && x<W && y>=0 && y<H) atlas[(bottom+y)*SolAtlasWidth+left+x]=new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
            }
            public void Rect(int x,int y,int w,int h,int color) {
                for(int a=x;a<x+w;a++)
                    for(int b=y;b<y+h;b++) Ink(a,b,color);
            }
            public void Line(int x,int y,int x2,int y2,int color,int size=1) {
                int count=Mathf.Max(Mathf.Abs(y2-y),Mathf.Abs(x2-x));
                for(int i=0;i<=count;i++) {
                    float f=i/(float)Mathf.Max(1,count);
                    Rect(Mathf.RoundToInt(Mathf.Lerp(x,x2,f))-(size-1)/2,Mathf.RoundToInt(Mathf.Lerp(y,y2,f))-(size-1)/2,size,size,color);
                }
            }
            public void Fill(int color,params int[] points) {
                for(int y=0;y<H;y++) {
                    var crossings=new List<float>();
                    for(int n=0;n<points.Length;n+=2) {
                        int prev=(n+points.Length-2)%points.Length;
                        int y0=points[prev+1], y1=points[n+1];
                        if((y0>y)!=(y1>y)) crossings.Add(points[prev]+(points[n]-points[prev])*(y+.01f-y0)/(y1-y0));
                    }
                    crossings.Sort();
                    for(int n=0;n<crossings.Count-1;n+=2)
                        for(int x=Mathf.CeilToInt(crossings[n]);x<=Mathf.FloorToInt(crossings[n+1]);x++) Ink(x,y,color);
                }
            }
        }
        static Vector2Int SolPixelSize(int i) {
            if(i<=4||i==16||i==17) return new Vector2Int(64,96);
            if(i==5) return new Vector2Int(28,69);
            if(i==6) return new Vector2Int(52,72);
            if(i==7) return new Vector2Int(45,36);
            if(i==8) return new Vector2Int(36,30);
            if(i==9) return new Vector2Int(48,32);
            if(i<=12) return new Vector2Int(46,51);
            if(i==13) return new Vector2Int(38,76);
            if(i==14) return new Vector2Int(42,46);
            if(i==18) return new Vector2Int(45,36);
            return new Vector2Int(40,34);
        }
        void SolAddSprite(Vector3 p,float width,float height,int art,bool facesEye=true) {
            solSprites.Add(new SolSprite(p,width,height,art,facesEye));
        }
        void BuildSolSpriteArt()
        {
            var pixels=new Color32[SolAtlasWidth*SolAtlasHeight];
            solAtlasUv=new Rect[19];
            for(int i=0;i<19;i++) {
                var size=SolPixelSize(i);
                var canvas=new PixelCanvas(pixels,i,size.x,size.y);
                solAtlasUv[i]=new Rect((i%4*SolTileWidth+.01f)/SolAtlasWidth,(i/4*SolTileHeight+.01f)/SolAtlasHeight,(size.x-.02f)/SolAtlasWidth,(size.y-.02f)/SolAtlasHeight);
                if(i<3) SolPaintPine(canvas,i);
                else if(i<5) SolPaintBoughs(canvas,i==3);
                else if(i==5) SolPaintLantern(canvas);
                else if(i==6) SolPaintVines(canvas);
                else if(i==7 || i==15) SolPaintFern(canvas,i==15);
                else if(i==8) SolPaintFungi(canvas);
                else if(i==9) SolPaintRubble(canvas);
                else if(i<=12) SolPaintFire(canvas,i-10);
                else if(i==13) SolPaintBanner(canvas);
                else if(i==16||i==17) SolPaintCopperBough(canvas,i==17);
                else if(i==18) SolPaintAmberBrush(canvas);
                else SolPaintCandles(canvas);
            }
            var atlas=new Texture2D(SolAtlasWidth,SolAtlasHeight,TextureFormat.RGBA32,false,false) {
                name="Original Aeloria pixel dressing atlas",filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
            };
            atlas.SetPixels32(pixels); atlas.Apply(false,true); solvathResources.Add(atlas);
            Shader shader=Resources.Load<Shader>("AeloriaPixelDressing");
            if (!shader || !shader.isSupported) shader=Shader.Find("Universal Render Pipeline/Unlit");
            var mat=new Material(shader){name="Aeloria pixel dressing / no mipmaps"};
            mat.SetTexture("_BaseMap",atlas);
            mat.SetFloat("_AlphaClip",1);
            mat.EnableKeyword("_ALPHATEST_ON");
            solvathResources.Add(mat);
            var rows=new SortedDictionary<int,List<SolSprite>>();
            var camp=new List<SolSprite>();
            foreach(var sprite in solSprites)
            {
                if(sprite.art==10){camp.Add(sprite);continue;}
                int sector=Mathf.FloorToInt(sprite.at.z/30f);
                if(!rows.TryGetValue(sector,out var row)) rows[sector]=row=new List<SolSprite>();
                row.Add(sprite);
            }
            foreach(var row in rows) SolBuildSpriteMesh("Pixel artwork sector / "+row.Key,row.Value,mat);
            if(camp.Count>0) solCampSprite=SolBuildSpriteMesh("Hand-pixeled campfire / three frames",camp,mat);
            solCampFrame=-1;
        }
        Mesh SolBuildSpriteMesh(string label,List<SolSprite> artwork,Material material)
        {
            var v=new List<Vector3>();
            var uv=new List<Vector2>();
            var anchors=new List<Vector4>();
            var triangles=new List<int>();
            Bounds bounds=new Bounds(artwork[0].at,Vector3.one);
            foreach(var o in artwork)
            {
                float half=o.width*.5f;
                bounds.Encapsulate(o.at+new Vector3(-half,0,-half));
                bounds.Encapsulate(o.at+new Vector3(half,o.height,half));
                int i=v.Count;
                v.Add(o.at-Vector3.right*half); v.Add(o.at+Vector3.right*half);
                v.Add(o.at+new Vector3(half,o.height,0)); v.Add(o.at+new Vector3(-half,o.height,0));
                var anchor=new Vector4(o.at.x,o.at.y,o.at.z,o.facesEye ? 1 : 0);
                for(int k=0;k<4;k++) anchors.Add(anchor);
                SolSpriteUV(uv,solAtlasUv[o.art]);
                triangles.Add(i);triangles.Add(i+2);triangles.Add(i+1);
                triangles.Add(i);triangles.Add(i+3);triangles.Add(i+2);
            }
            var mesh=new Mesh {name=label}; mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetUVs(1,anchors);
            mesh.SetTriangles(triangles,0,false); mesh.bounds=bounds;
            var batch=SolObject(label);
            batch.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=batch.AddComponent<MeshRenderer>();renderer.sharedMaterial=material; renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
            solvathResources.Add(mesh);
            return mesh;
        }
        static void SolSpriteUV(List<Vector2> list,Rect r) {
            list.Add(new Vector2(r.xMin,r.yMin));list.Add(new Vector2(r.xMax,r.yMin));list.Add(new Vector2(r.xMax,r.yMax));list.Add(new Vector2(r.xMin,r.yMax));
        }
        void TickSolSpriteArt(float seconds) {
            if(!solCampSprite)return;
            int frame=(int)(seconds*10)%3;
            if(frame==solCampFrame)return;
            solCampFrame=frame;
            var uv=new List<Vector2>(solCampSprite.vertexCount);
            for(int i=0;i<solCampSprite.vertexCount;i+=4)SolSpriteUV(uv,solAtlasUv[10+frame]);
            solCampSprite.SetUVs(0,uv);
        }
        static void SolPaintPine(PixelCanvas c,int kind)
        {
            var rnd=new System.Random(11777+kind*461);
            int shift=kind==1?5:kind==2?-5:0;
            int root=31-shift/2, tip=33+shift;
            int ink=kind==2?0x242439:0x161a2a, shadow=kind==2?0x2c2a40:0x24293c;
            int pine=kind==2?0x353248:0x303b52, glow=kind==2?0x5a4761:0x444968;
            c.Fill(ink, root-7,1,root-3,21,root-2,72,tip,94,root+4,68,root+3,18,root+9,2,root+4,0,root,2,root-3,0);
            c.Line(root+2,4,tip-1,84,0x45404f,1);
            c.Line(root-5,4,root+1,18,shadow,2);
            for(int k=0;k<8;k++) {
                int y=20+k*9, x=Mathf.RoundToInt(Mathf.Lerp(root,tip,k/8f));
                int left=x-(30-k*3)+rnd.Next(0,4), right=x+(29-k*3)-rnd.Next(0,4);
                c.Fill(ink,left,y-5,left+6,y+3,left+2,y+1,x-6,y+16,
                    x,y+24,x+4,y+13,right-5,y+4,right,y-4,right-7,y-2,right-12,y-7,x+7,y-3,x+1,y-8,x-5,y-4,left+9,y-8,left+7,y-4);
                c.Fill(pine,left+7,y+2,x-8,y+11,x,y+21,x+1,y+9,x-9,y+4,left+12,y);
                c.Fill(shadow,x+2,y+19,right-5,y+1,right-9,y-1,x+11,y+4,x+7,y+1,x+2,y+7);
                c.Line(left+6,y+3,x-9,y+8,glow,1);
                for(int j=0;j<7;j++) {
                    int a=rnd.Next(x-11,x+9), b=y+rnd.Next(2,12);
                    c.Rect(a,b,rnd.Next(1,4),1,j%5==0?glow:shadow);
                }
            }
            c.Line(tip-1,89,tip,94,glow);
            c.Rect(root-6,1,4,2,shadow);c.Rect(root+2,3,4,2,pine);
        }
        static void SolPaintBoughs(PixelCanvas c,bool red)
        {
            var rnd=new System.Random(red?8401:3721);
            int ink=0x261d2a, bark=0x433440, barklit=0x635054;
            int dark=red?0x481d35:0x233f37, medium=red?0x743345:0x395b44, lit=red?0x9d4e58:0x5e7950, trim=red?0xb96b70:0x8a935c;
            c.Fill(ink,17,0,24,10,27,41,33,64,31,80,39,85,38,60,31,36,34,13,43,0,35,3,32,0,28,5,24,0);
            c.Fill(bark,26,4,29,34,36,67,35,80,38,78,37,61,32,42,31,21,34,2,30,3);
            c.Line(29,5,29,37,barklit,2);c.Line(29,38,36,60,barklit,1);
            for(int i=0;i<10;i++) {
                int x=5+rnd.Next(54),y=51+rnd.Next(39);
                int ox=x<31?-1:1;
                c.Line(31,30+i*3,x-ox*4,y-6,ink,3);
                c.Line(32,40+i*2,x,y-5,bark,1);
            }
            for(int i=0;i<18;i++) {
                int x=4+rnd.Next(56), y=51+(int)(Mathf.Sin((x-1)/63f*Mathf.PI)*13)+rnd.Next(24);
                int r=rnd.Next(5,13);
                c.Fill(dark,x-r,y-2,x-r+3,y+1,x-r+1,y+4,x-2,y+5,x+1,y+8,x+5,y+8,x+6,y+5,x+r-1,y+6,x+r,y+2,x+r-3,y-2,x+4,y-3,x+1,y-6,x-6,y-5);
                c.Fill(medium,x-r+3,y+2,x-3,y+4,x+2,y+7,x+6,y+6,x+5,y+4,x+r-4,y+4,x+r-1,y+1,x+1,y-1,x-7,y-2);
                c.Rect(x-4,y+5,6,1,lit);c.Rect(x+1,y+6,4,1,lit);
                for(int j=0;j<4;j++)c.Rect(x+rnd.Next(-4,7),y+rnd.Next(-1,5),rnd.Next(1,4),1,j==0?trim:lit);
            }
            for(int j=0;j<23;j++) c.Ink(rnd.Next(2,62),rnd.Next(16,56),j%5==0?trim:medium);
            c.Line(29,19,33,35,red?0x914756:0x7e8850);
            c.Rect(27,16,3,2,red?0xb9686a:0x8c9a62);
        }
        static void SolPaintCopperBough(PixelCanvas c,bool spread)
        {
            var rnd=new System.Random(spread?211204:317506);
            int ink=0x1d2928,bark=0x3b3028,ring=0x64452c,wood=0x83603c;
            int shade=spread?0x682d26:0x563e28,amber=spread?0x9f5228:0x926530;
            int lit=spread?0xd98639:0xc48a40,edge=spread?0xeeb25a:0xdba357;
            int x=spread?36:29;
            c.Fill(ink,x-13,0,x-6,12,x-7,30,x-4,55,x+1,79,x+4,94,x+10,90,x+7,61,x+1,42,x+6,15,x+18,0,x+10,1,x+5,3,x+1,0,x-5,4);
            c.Fill(bark,x-10,1,x-4,12,x-4,37,x+2,57,x+5,88,x+8,78,x+4,54,x-1,33,x+3,15,x+6,2,x+1,4,x,1,x-3,5);
            c.Line(x-5,2,x-1,21,ring,2);c.Line(x-2,23,x+2,56,ring,2);
            c.Line(x+2,46,x+5,77,wood,1);c.Line(x+6,63,x+7,82,ring,1);
            c.Line(x+4,8,x+10,4,ring,2);c.Line(x-8,4,x-13,0,wood,1);
            for(int i=0;i<9;i++){
                int tip=i<5?3+rnd.Next(26):42+rnd.Next(21);
                int y=54+rnd.Next(39),at=32+i*4;
                int elbow=(tip+x)/2,y0=(y+at)/2-2;
                c.Line(x+1,at,elbow,y0,ink,5);c.Line(elbow,y0,tip,y,ink,3);
                c.Line(x+3,at+2,elbow,y0+2,bark,2);c.Line(elbow+1,y0+2,tip,y-1,ring);
                c.Line(elbow,y0,tip+(i%2==0?-3:3),y-7,bark);
            }
            for(int i=0;i<46;i++){
                int t=rnd.Next(1,63),y=rnd.Next(47,95);
                float cage=1-Mathf.Abs(t-31f)/35f;
                if(y>77+cage*20||y<51&&rnd.NextDouble()>.35)continue;
                int w=rnd.Next(3,11),h=rnd.Next(2,8);
                c.Fill(i%7==0?ink:shade,t-w,y,t-w+2,y+h-1,t-3,y+h,t-4,y+h+2,
                    t+2,y+h+3,t+3,y+h+1,t+w-1,y+h-1,t+w,y+2,t+w-3,y-2,t+1,y-2,t-1,y-4,t-4,y-3);
                c.Fill(amber,t-w+2,y+2,t-w+4,y+h-1,t+1,y+h+2,t+w-3,y+h-1,t+w,y+3,t+6,y+1,t+4,y+2,t-4,y);
                for(int j=0;j<6;j++){
                    int u=t+rnd.Next(-Mathf.Max(2,w-2),Mathf.Max(2,w-2)),v=y+rnd.Next(2,h+3);
                    c.Rect(u,v,j%4==0?3:2,j%3==0?2:1,j%5==0?edge:lit);
                }
                c.Rect(t-3,y+h+1,3,1,edge);c.Ink(t-4,y+h-1,edge);
            }
            for(int i=0;i<24;i++){
                int yy=rnd.Next(12,70),xx=rnd.Next(3,62);
                c.Ink(xx,yy,i%4==0?lit:shade);
            }
        }

        static void SolPaintAmberBrush(PixelCanvas c)
        {
            var r=new System.Random(61765);
            for(int i=0;i<20;i++){
                int root=19+r.Next(-10,12),x=r.Next(2,43),y=r.Next(6,33);
                int edge=i%3==0?0x6a793e:i%2==0?0xb17732:0xb85f32;
                c.Line(root,0,x,y,0x382e29);
                for(int j=4;j<y;j+=3){
                    int t=(int)Mathf.Lerp(root,x,j/(float)y);
                    int d=(y-j)/8+2;
                    c.Line(t,j,t+d,j+2,j%3==0?0x83583b:edge);
                    c.Line(t,j,t-d,j+1,j%2==0?0x5c5940:0x98552f);
                    c.Ink(t+d-1,j+1,0xdb9b49);
                }
                c.Rect(x-1,y,2,1,0xd38f43);
            }
        }
        static void SolPaintLantern(PixelCanvas c)
        {
            c.Line(10,0,8,62,0x231a29,5);c.Line(8,0,7,55,0x52424a,2);c.Line(8,60,19,62,0x362733,3);
            c.Rect(17,54,3,7,0x705050);
            c.Fill(0x402b38,12,48,15,53,22,53,26,47,25,45,13,45);
            c.Rect(13,36,12,9,0x533140);
            c.Rect(15,37,8,10,0xa75a43);
            c.Rect(16,38,6,8,0xeb9a51);
            c.Rect(18,39,3,7,0xffd48b);c.Rect(19,42,2,4,0xffe2a3);
            c.Rect(14,35,10,2,0x692d38);c.Rect(9,1,5,2,0x211c27);c.Rect(19,33,2,2,0xc15330);
        }
        static void SolPaintVines(PixelCanvas c)
        {
            var rnd=new System.Random(7128);
            int green=0x384b3d;
            c.Fill(0x242f32,0,71,51,71,48,63,44,64,38,58,32,61,29,56,22,59,17,54,12,62,3,63);
            for(int i=0;i<11;i++) {
                int x=1+i*4, length=rnd.Next(26,65);
                for(int j=0;j<length;j+=3) {
                    int y=69-j;
                    int t=x+(int)(Mathf.Sin(j*.15f+i)*3f);
                    c.Rect(t,y,2,4,j%5==0?0x535b47:green);
                    c.Rect(t+(j%2==0?-4:1),y,5,rnd.Next(1,4),j%7==0?0x788259:j%6==0?0x516747:0x3e5b45);
                }
            }
        }
        static void SolPaintFern(PixelCanvas c,bool ash)
        {
            var rnd=new System.Random(2172);
            int stem=ash?0x5b4552:0x314a43, deep=ash?0x743b51:0x3b654f, lit=ash?0x98606a:0x7a9560;
            int m=c.W/2;
            for(int j=0;j<13;j++) {
                int x=rnd.Next(1,c.W-1), y=rnd.Next(7,c.H-1);
                int low=m+rnd.Next(-8,9);
                c.Line(low,1,x,y,stem,2);
                for(int k=2;k<y;k+=3) {
                    int a=(int)Mathf.Lerp(low,x,k/(float)y);
                    int d=2+(y-k)/9;
                    c.Line(a,k,a-d,k+1,deep);
                    c.Line(a,k,a+d,k+2,k%2==0?deep:lit);
                }
                c.Ink(x,y,lit);
            }
        }
        static void SolPaintFungi(PixelCanvas c)
        {
            for(int i=0;i<6;i++) {
                int x=4+i*5, y=7+(i*19%19+i*17%13);
                c.Line(x-1,2,x,y,0x3e6957,2);
                c.Fill(0x4e7a63,x-4,y-1,x-3,y+2,x-1,y+4,x+2,y+4,x+5,y+1,x+3,y-1);
                c.Rect(x-2,y+3,5,1,0x9aba75);c.Rect(x-1,y+4,3,2,0xbcdc83);
                if(i%2==0) c.Ink(x+3,y+9,0xa5c477);
            }
        }
        static void SolPaintRubble(PixelCanvas c)
        {
            c.Fill(0x292736,1,0,2,6,7,10,10,18,19,22,24,21,25,14,27,12,33,16,38,10,40,7,46,5,46,0);
            c.Fill(0x4a424f,6,9,10,17,19,21,23,20,23,15,17,13,13,14,12,8);
            c.Fill(0x403a45,26,8,28,13,33,15,36,12,38,9,32,7,30,4);
            c.Line(11,18,20,21,0x686061);c.Line(27,13,33,15,0x515b53);
            c.Rect(7,8,6,2,0x474e42);c.Rect(16,13,4,1,0x546557);c.Rect(35,8,5,2,0x53614e);
        }
        static void SolPaintFire(PixelCanvas c,int frame)
        {
            int gust=frame==1?2:frame==2?-2:0;
            c.Fill(0x302431,3,1,5,9,14,13,18,8,27,8,34,13,40,7,43,3,42,0,7,0);
            c.Fill(0x795042,7,5,34,7,39,5,29,1,17,1);
            c.Line(11,6,34,7,0x985c43,2);c.Line(15,2,34,6,0x51323a);
            c.Fill(0x9e3935,10,8,12,17,10,22,16,18,17,31,22+gust,44,25,36,22,24,28,24,31+gust,36,32,26,36,23,37,15,31,7);
            c.Fill(0xe47543,13,9,16,21,17,16,21,27,24+gust,34,26,28,22,19,27,20,30+gust,26,29,16,34,19,34,13,29,8);
            c.Fill(0xffc066,17,9,21,16,20,20,24+gust,28,24,21,25,16,29,19,29,11,25,9);
            c.Fill(0xffe79a,20,9,24,17,24,14,27,13,27,9);
            c.Rect(24+gust,46,1,2,0xe78449); c.Rect(15-gust,32,1,2,0xd16642);c.Rect(32+gust,40,1,1,0xbf543e);
        }
        static void SolPaintBanner(PixelCanvas c)
        {
            c.Fill(0x362030,1,72,36,74,34,8,29,14,26,4,23,20,18,10,15,24,8,17,5,33);
            c.Fill(0x60283e,4,71,33,73,31,18,29,25,26,12,25,30,20,24,18,35,15,26,13,29,7,27);
            c.Fill(0x7e3646,9,69,28,70,26,54,24,49,24,33,18,39,16,32,13,53);
            c.Line(18,46,18,65,0xae855b,2);c.Line(20,64,23,60,0xcc9c64);c.Line(18,64,13,59,0xcc9c64);c.Line(15,56,22,56,0xbf915f);
            for(int j=0;j<37;j++){int x=6+j*17%24, y=35+j*23%34; c.Ink(x,y,j%2==0?0x55263b:0x8a4953);}
            c.Rect(0,72,38,2,0x53414e);c.Rect(5,73,25,1,0x6e5a52);
        }
        static void SolPaintCandles(PixelCanvas c)
        {
            c.Fill(0x282331,1,0,4,7,39,7,41,1,39,0);
            c.Rect(5,4,32,4,0x665057);
            for(int j=0;j<7;j++){
                int x=6+j*5, y=12+j*13%18;
                c.Rect(x,7,3,y-7,0xad7b5f);c.Rect(x+1,8,2,y-8,0xe6af74);
                c.Fill(0xb85841,x-1,y,x+1,y+8,x+3,y+2,x+2,y);
                c.Rect(x+1,y+1,1,4,0xffbe6b);c.Ink(x+1,y+4,0xffdfa1);
            }
        }
    }
}
