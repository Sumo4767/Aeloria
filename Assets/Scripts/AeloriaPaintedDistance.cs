using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    Texture2D ashwardAtlas;
    internal Texture2D PaintAshwardAtlas(){
        if(ashwardAtlas)return ashwardAtlas;
        const int w=1536,h=240;
        var ink=new Color32[w*h];
        var rng=new System.Random(242737);
        Color32 C(int r,int g,int b,int a=255)=>new Color32((byte)r,(byte)g,(byte)b,(byte)a);
        float N(int x,int k)=>.5f+.25f*Mathf.Sin(x*.018f+k*2.1f)+.13f*Mathf.Sin(x*.060f+k)+.08f*Mathf.Sin(x*.132f+k*.73f);
        int X(int x)=>(x%w+w)%w;
        void Dot(int x,int y,Color32 c){if(y>=0&&y<h)ink[X(x)+y*w]=c;}
        void Slab(int x,int from,int width,int height,Color32 c){
            for(int y=Mathf.Max(0,from);y<Mathf.Min(h,from+height);y++)
                 for(int j=x;j<x+width;j++)Dot(j,y,c);
        }
        float Section(int x)=>Mathf.Sin((float)x/w*Mathf.PI*2);
        // Far cliffs: big palette clusters carry the form, with smaller breaks only along the ridges.
        for(int layer=0;layer<3;layer++){
            for(int x=0;x<w;x++){
                float woodland=Mathf.Clamp01(Section(x)*1.8f-.1f);
                float coastal=Mathf.Clamp01(-Section(x)*1.8f-.1f);
                int hp=Mathf.RoundToInt(52-layer*13+N(x,layer+2)*(30-layer*2)+N(x+82,layer+5)*27);
                if(layer==1)hp+=(int)(Mathf.Max(0,Mathf.Cos((x-43)*.014f))*23f);
                var low=C(31-layer*6,42-layer*7+(int)(woodland*6),69-layer*9+(int)(coastal*15),220+layer*12);
                var mid=C(41-layer*6,52-layer*7+(int)(woodland*13),82-layer*12+(int)(coastal*13),220+layer*12);
                var lit=C(54-layer*7,61-layer*6+(int)(woodland*17),91-layer*9+(int)(coastal*18),215+layer*12);
                for(int y=0;y<=hp;y++){
                    float peak=N((x+y/(2+layer))*2+y/5,layer+9);
                    float granite=peak*.61f+N(x*3-y/5,layer+13)*.39f;
                    bool spot=(x/2+y/2)%5==0;
                    Dot(x,y,granite>.60f&&y>hp-8?lit:granite>.47f||y>hp-2&&spot?mid:low);
                }
            }
        }
        // Original distant gatehouse, stair-step towers, tracery, and explicit hand-placed lights.
        var body=C(24,29,51);var face=C(37,44,73);var shade=C(15,20,37);
        var blueSteel=C(52,58,88);var warm=C(181,101,65);var candle=C(248,169,102);
        void Tower(int x,int ground,int height,int width,int roof,int detail,bool warmSide){
            int yTop=ground+height;
            Slab(x,ground,width,height,body);
            Slab(x+1,ground,width/3,height,face);
            Slab(x+width-3,ground,3,height,shade);
            for(int y=ground+3;y<yTop;y+=3){
                for(int j=2+(y%2)*2;j<width-2;j+=4+rng.Next(0,3)){
                    int r=rng.Next(100);
                    if(r<54)Slab(x+j,y,1+rng.Next(1,3),1,r<15?blueSteel:r<34?face:shade);
                }
            }
            for(int y=ground+5;y<yTop-4;y+=10){
                Slab(x-1,y,width+2,2,shade);
                Slab(x,y+2,width,1,face);
            }
            for(int j=4;j<width-4;j+=8){
                for(int y=ground+8;y<yTop-7;y+=17){
                    Slab(x+j-1,y-1,6,8,face);Slab(x+j,y,4,6,shade);
                    Slab(x+j+1,y+6,2,1,shade);
                    if(warmSide&&rng.NextDouble()<.31){
                        Slab(x+j+1,y+1,2,3,warm);Dot(x+j+1,y+2,candle);
                    }
                }
            }
            Slab(x-2,yTop-2,width+4,4,shade);Slab(x-2,yTop+1,width+4,1,blueSteel);
            for(int j=-1;j<width+1;j+=5)Slab(x+j,yTop+2,3,3,body);
            for(int i=0;i<roof;i++){
                int b=Mathf.Max(1,(width/2)*(roof-i)/(roof+1));
                Slab(x+width/2-b,yTop+3+i,b*2+1,1,i%4==0?face:body);
                if(i%3!=0)Dot(x+width/2-b,yTop+3+i,blueSteel);
            }
            if(roof>5)Slab(x+width/2,yTop+roof+3,1,5,shade);
            if(warmSide)for(int y=ground+2;y<ground+height;y+=5)Dot(x+1,y,warm);
        }
        // U wraps at the back of the world. These fortifications face the main approach.
        for(int i=0;i<16;i++){
            int x=-102+i*22+rng.Next(-7,5),width=rng.Next(10,23);
            Tower(x,36+rng.Next(7,24),rng.Next(26,62),width,rng.Next(5,16),i,i%4==0);
        }
        Tower(51,58,111,48,22,0,true);
        Tower(72,87,98,23,27,0,true);
        Tower(25,54,79,22,13,0,true);
        Tower(108,57,67,26,21,0,true);
        Tower(129,48,52,23,10,0,false);
        // Dark forest spires are interrupted by moss, tall empty window sockets and open sky.
        for(int i=0;i<12;i++){
            int x=249+i*34+rng.Next(-9,9),g=50+rng.Next(-8,13),wid=rng.Next(11,23);
            Tower(x,g,18+rng.Next(10,46),wid,rng.Next(1,14),i,i%4==0);
            for(int j=0;j<24;j++){
                int mx=x+rng.Next(-4,wid+4),my=g+rng.Next(6,47);
                Color32 existing=ink[X(mx)+my*w];
                if(existing.r<40&&existing.b<78)Slab(mx,my,rng.Next(1,4),1,C(38,64,56,238));
            }
        }
        var arch=C(22,35,49);
        for(int i=0;i<6;i++){
            int ax=474+i*29;
            Slab(ax,57,6,62,arch);Slab(ax+18,57,6,62,arch);
            for(int y=0;y<15;y++){int inner=(int)(7*(y/15f));Slab(ax+inner,111+y,6,1,arch);Slab(ax+18-inner,111+y,6,1,arch);}
        }
        // Rain-coast cliffs: stacked falling water read as dots and offset runs rather than white lines.
        for(int i=0;i<10;i++){
            int x=865+i*33+rng.Next(0,8);
            Tower(x,59+rng.Next(10,19),32+rng.Next(42),rng.Next(9,19),rng.Next(4,16),i,i%3==0);
        }
        for(int j=0;j<13;j++){
            int x=885+j*24+rng.Next(-5,7),y0=8+rng.Next(6,18),drop=32+rng.Next(40);
            for(int y=y0;y<y0+drop;y++){
                int xd=x+(int)(Mathf.Sin(y*.09f+j)*1.6f);
                if(y%7!=j%7)Slab(xd,y,Mathf.Max(1,3-(y-y0)/18),1,C(62+(y%6)*3,105+(y%7)*3,161+(y%6)*4,215));
                if((y+j)%6==0)Dot(xd+3,y,C(89,144,198,180));
            }
        }
        // Chunks and sparse fog swallow the bases of all three painted regions.
        for(int x=0;x<w;x++)for(int y=0;y<45;y++){
            float t=Mathf.Clamp01((44-y)/65f*(.7f+N(x+y,21)));
            var p=ink[x+y*w];
            if(p.a>0)ink[x+y*w]=new Color32(p.r,p.g,p.b,(byte)Mathf.RoundToInt(p.a*(1-t)));
        }
        ashwardAtlas=new Texture2D(w,h,TextureFormat.RGBA32,false,false){
            name="Aeloria pixel matte: Citadel, Verdant Cloister, Rain Coast",filterMode=FilterMode.Point,
            wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave
        };
        ashwardAtlas.SetPixels32(ink);ashwardAtlas.Apply(false,true);
        return ashwardAtlas;
    }
    void DisposeAshwardAtlas(){if(ashwardAtlas)Destroy(ashwardAtlas);}
 }
}