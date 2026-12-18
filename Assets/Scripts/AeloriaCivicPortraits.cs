using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const int TownTileW=46,TownTileH=68,TownGround=65,TownBodyPixels=61;
    const int TownOutfits=26,TownAngles=5,TownFrames=9,TownColumns=40;
    const int TownAtlasW=TownColumns*TownTileW,TownAtlasH=((TownOutfits*TownAngles*TownFrames+TownColumns-1)/TownColumns)*TownTileH;
    enum TownCut { Work, Doublet, Apron, Cowl, Coat, Shawl, Scholar, Mage, Habit, Youth, Skirt }
    enum TownHair { Short, Tied, Braids, Sweep, Cap, Hood, Wrap, Long }
    readonly struct TownLook {
        public readonly TownCut cut;public readonly TownHair hair;
        public readonly int cloth,accent,skin,locks,weight;
        public readonly bool senior;
        public TownLook(TownCut cut,TownHair hair,int cloth,int accent,int skin,int locks,int weight=0,bool senior=false){
            this.cut=cut;this.hair=hair;this.cloth=cloth;this.accent=accent;this.skin=skin;this.locks=locks;this.weight=weight;this.senior=senior;
        }
    }
    static readonly TownLook[] TownLooks={
        new(TownCut.Scholar,TownHair.Sweep,0x453A5B,0xC69D6C,0xC98F75,0xADA0A0,0,true), // headmaster
        new(TownCut.Scholar,TownHair.Short,0x495068,0xA46765,0x926047,0x34313B,-1),
        new(TownCut.Scholar,TownHair.Braids,0x625678,0xBA8F68,0xA96E56,0x4C3A3A,-1),
        new(TownCut.Coat,TownHair.Tied,0x42585B,0xAA714E,0xDCAD87,0x777178,0,true),
        new(TownCut.Mage,TownHair.Hood,0x534669,0xBF9866,0xAA765D,0x48333D,-1), // spellwise
        new(TownCut.Apron,TownHair.Short,0x626266,0xA77D59,0xB17A5B,0x593E37,1), // smith
        new(TownCut.Apron,TownHair.Cap,0x87665B,0xCEAE82,0xDAAA85,0x69433B,0), // baker
        new(TownCut.Skirt,TownHair.Wrap,0x754C60,0xC18E72,0xC89172,0x382E35,0),
        new(TownCut.Youth,TownHair.Sweep,0x77566B,0xC18B63,0xD19D7A,0x443341,-1),
        new(TownCut.Skirt,TownHair.Long,0x4C6A67,0xAD885C,0x9E6A54,0x3B343D,-1),
        new(TownCut.Youth,TownHair.Braids,0x507370,0xAD8C61,0xA9755C,0x47363F,-1),
        new(TownCut.Shawl,TownHair.Wrap,0x765D50,0xBC9674,0xD09C81,0xAC9997,2,true),
        new(TownCut.Youth,TownHair.Short,0x785A4F,0xBC9867,0xD5A288,0x724A3F,-1),
        new(TownCut.Coat,TownHair.Cap,0x5C5B4E,0xBB8861,0xA5755A,0x443741,0),
        new(TownCut.Coat,TownHair.Sweep,0x596976,0xC28B65,0xC99A79,0x705643,-1),
        new(TownCut.Apron,TownHair.Tied,0x805968,0xD1AB80,0x8B6154,0x423742,2),
        new(TownCut.Work,TownHair.Short,0x5B6B72,0xA3755D,0xCE9975,0x684D49,0),
        new(TownCut.Doublet,TownHair.Long,0x76586B,0xBA896F,0x865C51,0x392F38,-1),
        new(TownCut.Cowl,TownHair.Hood,0x425F58,0xAA8459,0xB47A5F,0x553B40,-1),
        new(TownCut.Coat,TownHair.Cap,0x615B77,0xAF8967,0xD7A47C,0x7B5545,0),
        new(TownCut.Skirt,TownHair.Wrap,0x756651,0xB88266,0xB57D68,0x46363D,1),
        new(TownCut.Habit,TownHair.Hood,0x5D5068,0x9E7760,0x986453,0x4D3940,-1),
        new(TownCut.Work,TownHair.Sweep,0x4E6C6A,0xC08765,0xA86D56,0x382D34,0),
        new(TownCut.Coat,TownHair.Short,0x77604E,0xC09372,0xD6A985,0x66514D,2,true),
        new(TownCut.Youth,TownHair.Short,0x547080,0xBC9572,0xBE8B71,0x5C4243,-1),
        new(TownCut.Youth,TownHair.Tied,0x835C72,0xBE8D73,0xB68569,0x493942,-1)
    };
    static int TownLookFor(int index,CivicJob job)=>index<16?index:
        job==CivicJob.Child?24+index%2:16+(index*7+index/5)%8;

    static int TownView(Vector2 facing,Vector2 eye,out bool flip) {
        if(facing.sqrMagnitude<.001f)facing=Vector2.up;
        if(eye.sqrMagnitude<.001f)eye=facing;
        var unit=eye.normalized;
        float dot=Vector2.Dot(facing,unit);
        flip=facing.y*unit.x-facing.x*unit.y<0;
        return dot>=.92388f?0:dot>=.382683f?1:dot>-.382683f?2:dot>-.92388f?3:4;
    }
    static int TownCell(int look,int view,int frame)=>(look*TownAngles+view)*TownFrames+frame;
    static Rect TownUv(int cell) {
        float x=cell%TownColumns*TownTileW,y=cell/TownColumns*TownTileH;
        return new Rect((x+.03f)/TownAtlasW,(y+.03f)/TownAtlasH,(TownTileW-.06f)/TownAtlasW,(TownTileH-.06f)/TownAtlasH);
    }

    static int TownShade(int rgb,float strength,int target=0x251F31){
        int R(int n)=>(int)Mathf.Clamp(Mathf.Lerp((rgb>>n)&255,(target>>n)&255,strength),0,255);
        return R(16)<<16|R(8)<<8|R(0);
    }
    sealed class TownInk {
        readonly Color32[] pixels;
        readonly int startX,startY;
        public TownInk(Color32[] pixels,int cell){
            this.pixels=pixels;startX=cell%TownColumns*TownTileW;startY=cell/TownColumns*TownTileH;
        }
        public void Dot(int x,int y,int paint){
            if((uint)x>=TownTileW||(uint)y>=TownTileH)return;
            pixels[(startY+TownTileH-1-y)*TownAtlasW+startX+x]=new Color32((byte)(paint>>16),(byte)(paint>>8),(byte)paint,255);
        }
        public void Dot(Vector2 p,int paint)=>Dot(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y),paint);
        public void Line(Vector2 a,Vector2 b,int paint){
            int i=0,n=Mathf.CeilToInt(Mathf.Max(Mathf.Abs(b.x-a.x),Mathf.Abs(b.y-a.y)));
            for(;i<=n;i++)Dot(Vector2.Lerp(a,b,i/(float)Mathf.Max(1,n)),paint);
        }
        public void Fill(int paint,params Vector2[] pts) {
            float minY=100,maxY=-1,minX=100,maxX=-1;
            foreach(var p in pts){minX=Mathf.Min(minX,p.x);maxX=Mathf.Max(maxX,p.x);minY=Mathf.Min(minY,p.y);maxY=Mathf.Max(maxY,p.y);}
            for(int y=Mathf.Max(0,Mathf.FloorToInt(minY));y<=Mathf.Min(TownTileH-1,Mathf.CeilToInt(maxY));y++)
            for(int x=Mathf.Max(0,Mathf.FloorToInt(minX));x<=Mathf.Min(TownTileW-1,Mathf.CeilToInt(maxX));x++){
                const float sample=.36f;
                bool fill=false;
                for(int i=0,j=pts.Length-1;i<pts.Length;j=i++){
                    var a=pts[i];var b=pts[j];
                    if((a.y>y+sample)!=(b.y>y+sample)&&x+sample<(b.x-a.x)*(y+sample-a.y)/(b.y-a.y)+a.x)fill=!fill;
                }
                if(fill)Dot(x,y,paint);
            }
        }
        public void Shape(int paint,int outline,params Vector2[] pts){
            Fill(paint,pts);
            if(outline<0)return;
            for(int i=0;i<pts.Length;i++)Line(pts[i],pts[(i+1)%pts.Length],outline);
        }
        public void Limb(Vector2 a,Vector2 b,float top,float bottom,int cloth,int edge,int sheen){
            var axis=b-a;
            if(axis.sqrMagnitude<.10f)return;
            Vector2 side=new Vector2(-axis.y,axis.x).normalized;
            Shape(cloth,edge,a-side*top,a+side*top,b+side*bottom,b-side*bottom);
            var seam=side.x>0?-side:side;
            Line(a+axis*.14f+seam*top*.52f,b-axis*.22f+seam*bottom*.57f,sheen);
        }
    }

    static Color32[] BuildTownPortraitAtlas() {
        var data=new Color32[TownAtlasW*TownAtlasH];
        for(int look=0;look<TownLooks.Length;look++)for(int view=0;view<TownAngles;view++)
            for(int frame=0;frame<TownFrames;frame++)DrawTownResident(new TownInk(data,TownCell(look,view,frame)),TownLooks[look],view,frame);
        return data;
    }

    static void DrawTownResident(TownInk p,TownLook body,int view,int frame){
        const int ink=0x2A2330,boot=0x3E3540,linen=0xC8A98C;
        bool profile=view==2,back=view>=3,front=view==0;
        float angle=view*Mathf.PI/4f,cos=Mathf.Cos(angle),sin=Mathf.Sin(angle);
        float gait=frame==0?0:(frame-1)*Mathf.PI/4f;
        float stride=frame==0?0:Mathf.Cos(gait);
        float lift=frame==0?0:Mathf.Sin(gait);
        float bob=frame==0?0:(1-Mathf.Abs(stride))*1.35f;
        float ch=body.cut==TownCut.Youth?1:0;
        float chest=8.0f+body.weight*.71f-ch*.20f,waist=4.45f+body.weight*.69f,hip=5.08f+body.weight*.60f;
        float tilt=body.senior?2.5f:.3f;
        int dark=TownShade(body.cloth,.36f),light=TownShade(body.cloth,.20f,0xD2AB97);
        int shadeSkin=TownShade(body.skin,.27f,0x685366),skinLit=TownShade(body.skin,.30f,0xF2D5AA);
        int locksShade=TownShade(body.locks,.30f),locksLight=TownShade(body.locks,.22f,0xDFB494);
        int trousers=body.cut==TownCut.Apron?0x514C56:TownShade(body.cloth,.64f);
        Vector2 Point(float x,float y,float z) {
            float depth=z*cos-x*sin;
            return new Vector2(TownTileW*.5f+x*cos+z*sin,y+depth*.078f);
        }
        Vector2 A(Vector2 c,float x,float y)=>new(c.x+x,c.y+y);
        float BodyWidth(float frontal,float lateral)=>Mathf.Lerp(frontal,lateral,Mathf.Abs(sin));
        void Leg(int side,bool near){
            float spread=hip*.60f;
            float step=side*stride*9.75f*(body.senior?.67f:1),stepLift=Mathf.Max(0,side*lift)*4.05f;
            if(frame==0)step=side*.82f;
            float y=TownGround-stepLift;
            var a=Point(side*spread,35-bob,.30f);
            var b=Point(side*(spread+.24f),49.9f-stepLift*.28f,step*.52f+1.65f+stepLift*.54f);
            var c=Point(side*(spread+.64f),y-3.9f,step);
            int cloth=near?trousers:TownShade(trousers,.23f);
            int lit=TownShade(cloth,.20f,body.accent);
            p.Limb(a,b,2.7f+body.weight*.31f,2.06f,cloth,ink,lit);
            p.Limb(b,c,1.97f,1.69f,cloth,ink,lit);
            var toes=Point(side*(spread+.64f),y-1.3f,step+4.6f);
            var heel=Point(side*(spread+.64f),y,step-.95f);
            p.Shape(near?boot:ink,ink,A(c,-1.65f,-.68f),A(c,1.22f,-.70f),A(toes,1.18f,-.85f),
                A(toes,1.2f,.72f),A(heel,-1.78f,-.03f),A(c,-1.62f,1.06f));
            if(near)p.Line(A(c,-.7f,.78f),A(toes,.28f,-.45f),TownShade(boot,.39f,body.accent));
        }
        void Arm(int side,bool near){
            float swing=-side*stride*(body.senior?5.4f:8.45f);
            if(body.cut==TownCut.Scholar&&side<0)swing*=.62f;
            float handFlex=Mathf.Abs(swing)*.15f;
            var shoulder=Point(side*chest,17.4f-bob,tilt);
            var elbow=Point(side*(waist+2.6f),28.5f-bob,tilt+swing*.43f);
            var wrist=Point(side*(hip+1.8f),39.4f-bob-handFlex,tilt+swing);
            var hand=Point(side*(hip+1.66f),42.2f-bob-handFlex,tilt+swing+.33f);
            int mid=near?body.cloth:dark;
            p.Limb(shoulder,elbow,2.44f+body.weight*.19f,1.78f,mid,ink,near?light:dark);
            p.Limb(elbow,wrist,1.77f,1.24f,mid,ink,near?light:dark);
            Vector2 cuff=Vector2.Lerp(elbow,wrist,.90f);
            p.Line(A(cuff,-1.1f,0),A(cuff,1.13f,0),near?body.accent:dark);
            p.Limb(wrist,hand,1.22f,.95f,near?body.skin:shadeSkin,ink,near?skinLit:shadeSkin);
            if(!near)return;
            if(body.cut==TownCut.Scholar){
                var book=Point(side*(hip+2.52f),37-bob,tilt+swing*.75f+2.6f);
                p.Shape(0x54425B,ink,A(book,-2.5f,-3),A(book,2,-3.7f),A(book,2.9f,2.3f),A(book,-1.3f,4.18f));
                p.Line(A(book,-1.18f,3.02f),A(book,2.55f,1.6f),linen);
            }else if(body.cut==TownCut.Mage){
                var tip=A(hand,profile?3:1,-15.4f);
                p.Line(A(hand,-1,14),tip,0x795C4A);
                p.Line(A(hand,-.5f,14),A(tip,.65f,0),body.accent);
                p.Shape(0xA1B3AD,ink,A(tip,-1.5f,-.7f),A(tip,0,-3.1f),A(tip,1.8f,-1.1f),A(tip,0,.8f));
            }
        }

        int nearSide=sin>.10f?-1:1;
        Leg(-nearSide,false);Leg(nearSide,true);Arm(-nearSide,false);
        bool longCloth=body.cut is TownCut.Scholar or TownCut.Mage or TownCut.Habit or TownCut.Coat;
        float chestW=BodyWidth(chest,5.55f);
        float waistW=BodyWidth(waist,3.55f);
        float hipW=BodyWidth(hip,4.21f);
        var chestAt=Point(0,18-bob,tilt);
        var middle=Point(0,29.1f-bob,tilt*.45f);
        var belt=Point(0,34.5f-bob,0);
        var neck=Point(0,14.6f-bob,tilt+1.02f);
        var hem=Point(0,(longCloth?46.5f:37.7f)-bob,0);
        float flare=hipW+(longCloth?2.05f:.69f);
        if(body.cut==TownCut.Skirt) {
            // Long panels widen gradually from the fitted bodice; stride only moves the hem.
            var lower=Point(0,55.5f-bob,stride*2.65f);
            float sweep=BodyWidth(10.3f+body.weight*.65f,7.35f),wind=stride*1.09f;
            p.Shape(dark,ink,A(middle,-waistW,-.2f),A(middle,waistW,-.16f),A(belt,hipW+1.7f,1.9f),
                A(lower,sweep+wind,-.82f),A(lower,sweep-2.58f+wind,1.31f),A(lower,1.95f+wind,1.4f),
                A(lower,-2.19f+wind,1.09f),A(lower,-sweep+wind,.07f),A(belt,-hipW-1.75f,3.12f));
            p.Fill(body.cloth,A(belt,-hipW+.22f,.62f),A(belt,.53f,.35f),A(lower,1.92f+wind,-.16f),
                A(lower,-sweep+1.25f+wind,-.76f),A(belt,-hipW-1.13f,4.31f));
            p.Line(A(belt,-hipW+1.22f,2.8f),A(lower,-sweep+3.71f+wind,-.74f),light);
            p.Line(A(belt,hipW-.91f,3.48f),A(lower,sweep-2.4f+wind,-1.11f),body.accent);
            p.Line(A(lower,-sweep+1.27f+wind,-1.42f),A(lower,-2.0f+wind,.43f),TownShade(body.accent,.29f));
            p.Line(A(lower,1.63f+wind,.34f),A(lower,sweep-1.71f+wind,-1.16f),TownShade(body.accent,.29f));
        }
        p.Shape(body.cloth,ink,A(neck,-2.8f,-1.55f),A(neck,2.73f,-1.3f),A(chestAt,chestW-.19f,-1.55f),
            A(chestAt,chestW+.38f,2.33f),A(middle,waistW,.55f),A(belt,hipW,1.65f),A(hem,flare,.28f),
            A(hem,1.8f,.88f),A(hem,-1.0f,-.27f),A(hem,-flare,.67f),A(belt,-hipW,.88f),
            A(middle,-waistW,.43f),A(chestAt,-chestW,1.43f),A(chestAt,-chestW+.30f,-1.60f));
        p.Fill(dark,A(chestAt,0,-1),A(chestAt,chestW-1,.3f),A(middle,waistW-1,0),A(hem,flare-.90f,-.23f),
            A(hem,1.2f,-.50f),A(middle,.35f,-.23f));
        p.Line(A(chestAt,-chestW+.45f,-.78f),A(chestAt,-2.35f,-1.35f),light);
        p.Line(A(chestAt,-chestW+.91f,2.08f),A(middle,-waistW+.71f,-1.17f),light);
        if(longCloth){
            p.Line(A(belt,-hipW+1.7f,1.1f),A(hem,-flare+2.15f,-1.12f),light);
            p.Line(A(belt,hipW-1.10f,1.15f),A(hem,flare-1.19f,-1.51f),body.accent);
            p.Line(A(hem,-flare+1.05f,-1.67f),A(hem,-1.78f,-1.69f),TownShade(body.accent,.27f));
            p.Line(A(hem,-.95f,-8.9f),A(hem,-.55f,-1.03f),ink);
        }else{
            p.Line(A(belt,-hipW+.3f,.31f),A(belt,hipW-.51f,.26f),ink);
            if(!back)p.Dot(A(belt,profile?2.25f:.16f,.46f),body.accent);
        }
        if(body.cut==TownCut.Apron&&!back){
            float west=profile?-2.1f:-hipW*.78f,east=profile?3.8f:hipW*.70f;
            p.Shape(TownShade(body.accent,.35f),ink,A(chestAt,profile?.83f:-2.83f,2.5f),
                A(chestAt,profile?3.56f:2.89f,2.55f),A(belt,east,-.45f),A(hem,east+.65f,5.1f),A(hem,west-.81f,5.1f),A(belt,west,-.41f));
            p.Line(A(chestAt,profile?.76f:-2.67f,3.42f),A(hem,west+.09f,4.34f),body.accent);
            p.Line(A(belt,profile?.23f:-hipW*.5f,4.5f),A(belt,hipW*.4f,4.5f),TownShade(body.accent,.24f));
        }else if(body.cut is TownCut.Shawl or TownCut.Cowl or TownCut.Habit){
            p.Shape(TownShade(body.accent,.27f),ink,A(neck,-3.92f,-.12f),A(neck,3.93f,-.09f),
                A(chestAt,chestW-.11f,2.57f),A(chestAt,1.55f,6.4f),A(chestAt,-chestW+.37f,2.72f));
            p.Line(A(chestAt,-chestW+.63f,1.8f),A(chestAt,.92f,4.93f),body.accent);
        }else if(!back) {
            float lapel=profile?1.18f:0;
            p.Line(A(neck,-1.8f,-.41f),A(chestAt,lapel,1.38f),linen);
            p.Line(A(chestAt,lapel,1.38f),A(neck,2.3f,-.14f),body.accent);
            if(body.cut is TownCut.Mage or TownCut.Scholar){
                p.Line(A(chestAt,lapel,2.6f),A(belt,lapel,1.3f),body.accent);
                p.Dot(A(chestAt,lapel,4.02f),linen);
            }
        }else p.Line(A(neck,.66f,1.56f),A(middle,1.38f,-.48f),light);

        // Small occupational props stay anchored to the belt and shoulders on every gait frame.
        int brass=0xDCA354,glint=0xFFE4A5;
        var satchel=A(belt,Mathf.Lerp(-3.4f,2.8f,view/4f),1);
        if(body.cut!=TownCut.Youth){
            p.Line(A(neck,3,2),A(satchel,0,-1),ink);
            p.Line(A(neck,4,2),satchel,0x926349);
            p.Shape(0x694839,ink,A(satchel,-2,-1),A(satchel,2,-1),A(satchel,2,3),A(satchel,-2,3));
            p.Line(A(satchel,-1,0),A(satchel,1,0),brass);p.Dot(A(satchel,0,1),glint);
        }
        if(!back){
            var pin=A(chestAt,profile?2:-2,3);
            if(body.cut is TownCut.Work or TownCut.Apron){
                var grip=A(belt,3,3);
                p.Line(grip,A(grip,1,-8),ink);p.Line(A(grip,1,0),A(grip,2,-8),0xAE7953);
                p.Line(A(grip,0,-8),A(grip,4,-8),ink);p.Line(A(grip,0,-9),A(grip,4,-9),0xACBAC1);
            }else if(body.cut is TownCut.Scholar or TownCut.Mage or TownCut.Habit){
                p.Line(A(neck,-3,1),pin,brass);p.Line(pin,A(neck,3,1),brass);
                p.Shape(0x309FA0,brass,A(pin,0,-1),A(pin,2,1),A(pin,0,4),A(pin,-2,1));
                p.Dot(A(pin,0,1),glint);
            }else{
                for(int i=0;i<3;i++)p.Dot(A(middle,1,-5+i*3),brass);
                p.Line(A(chestAt,-4,1),A(chestAt,3,3),body.accent);
            }
        }
        var head=Point(0,9.0f-bob,tilt+1.5f);
        float headW=profile?3.23f:3.98f;
        float child=ch*.57f;
        p.Shape(shadeSkin,ink,A(neck,-1.55f,-2.16f),A(neck,1.40f,-2.12f),A(neck,1.52f,.86f),A(neck,-1.33f,.78f));
        if(body.hair==TownHair.Hood){
            p.Shape(dark,ink,A(head,-headW-1.35f,2.03f),A(head,-headW-1.01f,-2.62f),A(head,-2.03f,-5.16f-child),
                A(head,1.41f,-5.84f-child),A(head,headW+1.14f,-2.66f),A(head,headW+1.0f,3.58f),A(head,1.92f,5.77f),A(head,-2.6f,5.33f));
            p.Line(A(head,-headW-.13f,-2.17f),A(head,-.66f,-4.57f),light);
        }
        if(back){
            p.Shape(body.locks,ink,A(head,-headW,1.46f),A(head,-headW+.11f,-2.97f),A(head,-2.08f,-4.93f-child),
                A(head,2.13f,-4.88f-child),A(head,headW,-2.78f),A(head,headW,1.68f),A(head,1.76f,4.46f),A(head,-2.24f,4.35f));
            p.Line(A(head,-headW+.77f,-2.21f),A(head,.51f,-3.47f),locksLight);
            if(view==3&&body.hair!=TownHair.Hood)p.Dot(A(head,headW-.30f,1.10f),shadeSkin);
        }else{
            float nose=profile?headW+1.16f:view==1?headW+.52f:1.0f;
            p.Shape(body.skin,ink,A(head,-headW,1.33f),A(head,-headW,-2.63f),A(head,-1.86f,-4.49f-child),
                A(head,1.90f,-4.49f-child),A(head,headW,-2.37f),A(head,headW,-.32f),A(head,nose,.85f),
                A(head,headW,1.57f),A(head,headW-1.08f,3.27f),A(head,.48f,4.25f),A(head,-1.34f,4.31f),A(head,-headW+.47f,2.31f));
            p.Fill(shadeSkin,A(head,-headW+.72f,1.0f),A(head,.24f,2.09f),A(head,headW-.71f,1.58f),A(head,headW-1.15f,3.09f),A(head,-1.15f,3.98f));
            p.Line(A(head,profile?1.5f:.25f,-.30f),A(head,profile?headW-.19f:1.03f,.70f),skinLit);
            if(front)p.Dot(A(head,-1.63f,-.13f),ink);
            p.Dot(A(head,profile?2.17f:1.6f,-.21f),ink);
            p.Dot(A(head,profile?headW-.79f:.22f,2.65f),TownShade(body.skin,.44f,0x653945));
            if(body.senior)p.Line(A(head,-2.59f,2.81f),A(head,-1.25f,3.13f),locksLight);
            p.Fill(body.locks,A(head,-headW,1.67f),A(head,-headW,-2.81f),A(head,-2.14f,-4.92f-child),
                A(head,1.74f,-4.60f-child),A(head,headW,-2.55f),A(head,1.65f,-1.69f),A(head,-1.1f,-1.82f),A(head,-headW+.75f,.62f));
            if(body.hair!=TownHair.Hood)p.Line(A(head,-headW+.76f,-2.64f),A(head,1.09f,-3.6f),locksLight);
        }
        if(body.hair==TownHair.Wrap){
            p.Shape(TownShade(body.accent,.28f),ink,A(head,-headW-.80f,-1.18f),A(head,-headW-.58f,-3.38f),
                A(head,-1.43f,-5.06f),A(head,1.73f,-5.45f),A(head,headW+.74f,-2.63f),A(head,headW+.83f,-1.16f),
                A(head,1.04f,-1.78f),A(head,-1.19f,-.77f),A(head,-headW+.42f,1.91f));
            p.Line(A(head,-headW+.53f,-3.01f),A(head,2.8f,-3.28f),body.accent);
            float tail=profile?-headW:back?2.43f:-3.81f;
            p.Shape(TownShade(body.accent,.37f),ink,A(head,tail-.84f,.33f),A(head,tail+.82f,.90f),
                A(head,tail+1.41f,7.1f),A(head,tail-.55f,9.02f),A(head,tail-.89f,4.3f));
        }else if(body.hair==TownHair.Long){
            float trail=profile?-3.38f:back?-2.71f:3.41f,side=trail>0?1:-1;
            var end=A(head,trail+side*1.88f,10.91f+stride*.53f);
            p.Shape(locksShade,ink,A(head,trail-side*.80f,-.5f),A(head,trail+side*1.08f,1.48f),
                A(head,trail+side*1.68f,5.55f),end,A(end,-side*2.04f,1.55f),
                A(head,trail-side*1.02f,6.21f),A(head,trail-side*.57f,3.4f));
            p.Line(A(head,trail,2),A(end,-side*.61f,-1.34f),locksLight);
            if(back){
                p.Shape(locksShade,ink,A(head,-2.4f,1.70f),A(head,2.27f,1.84f),A(head,3.05f,9.74f),
                    A(head,.71f,11.53f),A(head,-2.44f,9.31f));
                p.Line(A(head,-.96f,3.28f),A(head,-1.31f,9.24f),locksLight);
            }
        }else if(body.hair==TownHair.Tied||body.hair==TownHair.Braids){
            float draw=profile||view==3?-3.68f:3.38f;
            float end=body.hair==TownHair.Braids?8.2f:5.42f;
            p.Shape(locksShade,ink,A(head,draw-1.1f,1.81f),A(head,draw+.9f,2.16f),
                A(head,draw+1.35f,end-1.2f),A(head,draw+.61f,end),A(head,draw-.7f,end-.49f));
            p.Dot(A(head,draw+.22f,4.04f),body.accent);
        }else if(body.hair==TownHair.Cap){
            p.Shape(dark,ink,A(head,-headW-1.04f,-2.51f),A(head,-headW+.04f,-5.11f),
                A(head,.32f,-5.43f),A(head,headW+.41f,-3.88f),A(head,headW+1.03f,-2.47f));
            p.Line(A(head,-headW+.21f,-3.18f),A(head,headW,-3.01f),body.accent);
        }
        if(!back){
            for(int side=front?-1:1;side<=1;side+=2){
                float ex=side*(profile?2.17f:1.6f);
                p.Line(A(head,ex-.5f,-1.1f),A(head,ex+.5f,-1.1f),locksShade);
                p.Dot(A(head,ex,.9f),skinLit);
            }
            p.Dot(A(head,-headW+1,1.8f),brass);
            if(body.senior)p.Line(A(head,-1,3.5f),A(head,1,3.5f),locksLight);
        }
        Arm(nearSide,true);
    }
 }
}
