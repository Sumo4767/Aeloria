using System;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const int HorseWidth=156,HorseHeight=166,HorseGroundPixel=138;
    const float HorsePixelsPerMetre=40;
    static readonly Color32 BrackenCoat=new(145,91,63,255),BrackenShoulder=new(155,98,67,255),
        BrackenRump=new(139,83,59,255),BrackenLeg=new(113,69,56,255),BrackenSock=new(84,54,48,255),
        BrackenHoof=new(64,50,53,255),BrackenMuzzle=new(143,114,100,255),
        BrackenEar=new(133,80,68,255),BrackenMane=new(55,41,49,255),BrackenHair=new(79,51,50,255),
        BrackenEye=new(25,22,28,255),BrackenGlint=new(201,160,106,255),
        BrackenLeather=new(84,58,49,255),BrackenStrap=new(110,76,56,255),
        BrackenBrass=new(173,126,71,255),BrackenPad=new(71,83,88,255),BrackenBinding=new(108,124,121,255),
        RiderSteel=new(78,95,112,255),RiderCloth=new(62,73,89,255),RiderHood=new(68,81,96,255),
        RiderBoot=new(49,43,48,255),RiderScarf=new(138,55,60,255),RiderFace=new(145,107,83,255);
    static readonly float[] HorseBand={.54f,.67f,.81f,.94f,1.09f,1.24f};

    // Each cel is an original inked projection of the same articulated silhouette.
    // A shared depth buffer gives the five directions real overlap, rather than
    // rearranging flat pieces across a shifting ground line.
    void BuildAeloriaHorseCels(){
        const int columns=16;
        int count=5*(HorseIdleCels+HorseMountedCels),rows=(count+columns-1)/columns;
        int width=HorseWidth*columns,height=HorseHeight*rows;
        var pixels=new Color32[width*height];
        var cel=new BrackenRaster();
        horseCels=new Sprite[count];
        void Render(int direction,bool mounted,HorseGait gait){
            for(int frame=0;frame<HorseGaitCels(gait);frame++){
                int index=BrackenSpriteIndex(direction,mounted,HorseGaitBase(gait)+frame);
                cel.Begin(direction);
                PaintHorseCel(cel,gait,frame,mounted);
                cel.CopyTo(pixels,(index%columns)*HorseWidth,(index/columns)*HorseHeight,width);
            }
        }
        for(int direction=0;direction<5;direction++){
            Render(direction,false,HorseGait.Idle);
            Render(direction,true,HorseGait.Idle);
            Render(direction,true,HorseGait.Walk);
            Render(direction,true,HorseGait.Trot);
            Render(direction,true,HorseGait.Canter);
        }
        horseTexture=new Texture2D(width,height,TextureFormat.RGBA32,false){
            name="Bracken / original planted hoof ink cels",filterMode=FilterMode.Point,
            wrapMode=TextureWrapMode.Clamp,anisoLevel=0
        };
        horseTexture.SetPixels32(pixels);horseTexture.Apply(false,true);
        for(int i=0;i<count;i++){
            var sprite=Sprite.Create(horseTexture,new Rect(i%columns*HorseWidth,i/columns*HorseHeight,HorseWidth,HorseHeight),
                new Vector2(.5f,1f-HorseGroundPixel/(float)HorseHeight),HorsePixelsPerMetre,0,SpriteMeshType.FullRect);
            sprite.name="Bracken gait cel "+i;
            horseCels[i]=sprite;
        }
    }

    readonly struct HorsePoint {
        public readonly float x,y,z;
        public HorsePoint(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static HorsePoint operator +(HorsePoint a,HorsePoint b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static HorsePoint operator -(HorsePoint a,HorsePoint b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static HorsePoint operator *(HorsePoint a,float t)=>new(a.x*t,a.y*t,a.z*t);
        public HorsePoint Unit(){
            float n=x*x+y*y+z*z;
            return n>1e-8f?this*(1f/(float)Math.Sqrt(n)):new HorsePoint(0,1,0);
        }
        public static HorsePoint Cross(HorsePoint a,HorsePoint b)=>new(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
        public static float Dot(HorsePoint a,HorsePoint b)=>a.x*b.x+a.y*b.y+a.z*b.z;
    }
    static HorsePoint Hp(float x,float y,float z)=>new(x,y,z);
    static float HorseMix(float a,float b,float t)=>a+(b-a)*t;
    static float HorseRepeat(float v)=>v-(float)Math.Floor(v);

    sealed class BrackenRaster {
        const int Segments=10,Rings=7;
        static readonly float[] circleCos=Angles(Segments,false),circleSin=Angles(Segments,true);
        static readonly float[] crownCos=Angles(Rings,false,true),crownSin=Angles(Rings,true,true);
        static readonly Color32 outline=new(32,29,37,255);
        readonly Color32[] ink=new Color32[HorseWidth*HorseHeight];
        readonly float[] depth=new float[HorseWidth*HorseHeight];
        readonly Knot[] knots=new Knot[(Rings+1)*Segments];
        readonly Color32[] shaded=new Color32[HorseBand.Length];
        HorsePoint right,near,up,light;

        readonly struct Knot {
            public readonly float x,y,z,light;
            public Knot(float x,float y,float z,float light){this.x=x;this.y=y;this.z=z;this.light=light;}
        }
        static float[] Angles(int count,bool sine,bool crown=false){
            var wave=new float[count+(crown?1:0)];
            for(int i=0;i<wave.Length;i++){
                double d=i*Math.PI*(crown?1:2)/count;
                wave[i]=(float)(sine?Math.Sin(d):Math.Cos(d));
            }
            return wave;
        }
        public void Begin(int dir){
            double angle=dir*Math.PI/4,pitch=(dir==2?19:dir==1||dir==3?25:28)*Math.PI/180;
            float sa=(float)Math.Sin(angle),ca=(float)Math.Cos(angle),
                se=(float)Math.Sin(pitch),ce=(float)Math.Cos(pitch);
            right=Hp(ca,0,sa);near=Hp(-sa*ce,se,ca*ce);up=Hp(sa*se,ce,-ca*se);
            light=(right*(-.50f)+up*.76f+near*.42f).Unit();
            Array.Clear(ink,0,ink.Length);
            for(int i=0;i<depth.Length;i++)depth[i]=float.NegativeInfinity;
        }
        Knot Project(HorsePoint p,HorsePoint normal){
            return new Knot(HorseWidth*.5f+HorsePoint.Dot(right,p)*HorsePixelsPerMetre,
                HorseGroundPixel-HorsePoint.Dot(up,p)*HorsePixelsPerMetre,
                HorsePoint.Dot(near,p),HorsePoint.Dot(light,normal));
        }
        void PickPigment(Color32 color){
            for(int i=0;i<shaded.Length;i++){
                float v=HorseBand[i];
                shaded[i]=new Color32((byte)Math.Min(255,color.r*v+.5f),(byte)Math.Min(255,color.g*v+.5f),
                    (byte)Math.Min(255,color.b*v+2.5f),255);
            }
        }
        static float Edge(Knot a,Knot b,float x,float y)=>(x-a.x)*(b.y-a.y)-(y-a.y)*(b.x-a.x);
        void Triangle(Knot a,Knot b,Knot c){
            float area=Edge(a,b,c.x,c.y);
            if(Math.Abs(area)<.01f)return;
            // Orthographic, clockwise back faces can be skipped, but allowing both
            // directions on these small volumes also keeps the tiny tack edges solid.
            float inv=1/area;
            int x0=Math.Max(0,(int)Math.Floor(Math.Min(a.x,Math.Min(b.x,c.x)))),
                x1=Math.Min(HorseWidth-1,(int)Math.Ceiling(Math.Max(a.x,Math.Max(b.x,c.x)))),
                y0=Math.Max(0,(int)Math.Floor(Math.Min(a.y,Math.Min(b.y,c.y)))),
                y1=Math.Min(HorseHeight-1,(int)Math.Ceiling(Math.Max(a.y,Math.Max(b.y,c.y))));
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                float va=Edge(b,c,x+.5f,y+.5f)*inv,vb=Edge(c,a,x+.5f,y+.5f)*inv,vc=1-va-vb;
                if(va<-.002f||vb<-.002f||vc<-.002f)continue;
                int at=y*HorseWidth+x;float z=va*a.z+vb*b.z+vc*c.z;
                if(z<depth[at])continue;
                depth[at]=z;
                float lit=va*a.light+vb*b.light+vc*c.light;
                int band=lit<-.48f?0:lit<-.17f?1:lit<.19f?2:lit<.52f?3:lit<.80f?4:5;
                ink[at]=shaded[band];
            }
        }
        void Bands(int rows){
            for(int r=0;r<rows;r++)for(int i=0;i<Segments;i++){
                int j=(i+1)%Segments,a=r*Segments+i,b=r*Segments+j,c=a+Segments,d=b+Segments;
                Triangle(knots[a],knots[b],knots[c]);Triangle(knots[c],knots[b],knots[d]);
            }
        }
        public void Egg(HorsePoint center,float rx,float ry,float rz,Color32 coat){
            PickPigment(coat);
            for(int r=0;r<=Rings;r++)for(int i=0;i<Segments;i++){
                float x=circleCos[i]*crownSin[r], y=crownCos[r], z=circleSin[i]*crownSin[r];
                knots[r*Segments+i]=Project(center+Hp(x*rx,y*ry,z*rz),Hp(x/rx,y/ry,z/rz).Unit());
            }
            Bands(Rings);
        }
        public void Tube(HorsePoint start,HorsePoint end,float sw,float sd,float ew,float ed,Color32 coat){
            PickPigment(coat);
            var axis=(end-start).Unit();
            var east=Hp(1,0,0)-axis*axis.x;
            if(HorsePoint.Dot(east,east)<.01f)east=Hp(0,0,1)-axis*axis.z;
            east=east.Unit();
            var flank=HorsePoint.Cross(axis,east).Unit();
            for(int i=0;i<Segments;i++){
                float u=circleCos[i],v=circleSin[i];
                HorsePoint na=(east*(u/sw)+flank*(v/sd)).Unit(),nb=(east*(u/ew)+flank*(v/ed)).Unit();
                knots[i]=Project(start+east*(u*sw)+flank*(v*sd),na);
                knots[i+Segments]=Project(end+east*(u*ew)+flank*(v*ed),nb);
            }
            Bands(1);
            Knot a=Project(start,axis*(-1)),b=Project(end,axis);
            for(int i=0;i<Segments;i++){
                int j=(i+1)%Segments;
                Triangle(a,knots[i],knots[j]);Triangle(b,knots[i+Segments],knots[j+Segments]);
            }
        }
        public void TintLine(HorsePoint start,HorsePoint end,Color32 color,float margin=.028f){
            Knot a=Project(start,up),b=Project(end,up);
            int steps=Math.Max(1,(int)Math.Ceiling(Math.Max(Math.Abs(b.x-a.x),Math.Abs(b.y-a.y))));
            for(int i=0;i<=steps;i++){
                float t=i/(float)steps;
                int x=(int)Math.Floor(HorseMix(a.x,b.x,t)),y=(int)Math.Floor(HorseMix(a.y,b.y,t));
                if((uint)x>=HorseWidth||(uint)y>=HorseHeight)continue;
                int index=y*HorseWidth+x;float z=HorseMix(a.z,b.z,t);
                if(z+margin<depth[index])continue;
                depth[index]=Math.Max(depth[index],z);ink[index]=color;
            }
        }
        public void CopyTo(Color32[] atlas,int column,int row,int stride){
            for(int y=1;y<HorseHeight-1;y++)for(int x=1;x<HorseWidth-1;x++){
                int offset=y*HorseWidth+x;
                var shade=ink[offset];
                if(shade.a==0&&(ink[offset-1].a!=0||ink[offset+1].a!=0
                    ||ink[offset-HorseWidth].a!=0||ink[offset+HorseWidth].a!=0))shade=outline;
                atlas[(row+HorseHeight-1-y)*stride+column+x]=shade;
            }
        }
    }

    static void PaintHorseCel(BrackenRaster p,HorseGait gait,int frame,bool mounted){
        bool moving=gait!=HorseGait.Idle,trot=gait==HorseGait.Trot,canter=gait==HorseGait.Canter;
        float cycle=moving?(float)frame/HorseGaitCels(gait):0f;
        float phase=cycle*Mathf.PI*2,twice=phase*2f;
        float breath=moving?0f:frame switch{1=>.014f,2=>.026f,3=>.015f,4=>.007f,5=>.019f,_=>0f};
        float back=canter?-Mathf.Cos(phase-.46f)*.068f:
            trot?-Mathf.Cos(twice)*.046f: moving?Mathf.Cos(twice-.37f)*.031f:breath;
        float front=canter?-Mathf.Cos(phase-2.06f)*.133f:
            trot?-Mathf.Cos(twice-.23f)*.059f:moving?-Mathf.Cos(twice-.14f)*.037f:breath*.68f;
        float bob=(back+front)*.47f;
        float nod=canter?Mathf.Sin(phase-1.10f)*.118f:
            trot?Mathf.Sin(twice-.78f)*.046f:moving?Mathf.Sin(twice-.72f)*.068f:frame switch{3=>-.037f,4=>-.056f,5=>-.027f,_=>0f};
        float tail=moving?Mathf.Sin(phase-.91f)*(canter?.165f:trot?.115f:.077f):
            frame switch{3=>-.055f,4=>-.16f,5=>-.085f,_=>.015f};
        float forward=canter?.09f+.115f*Mathf.Sin(phase+1.04f):trot?.036f:moving?.012f:0;
        float hy=front+nod,hz=forward-nod*.62f;
        float yawHead=!moving&&frame>=3?((frame==4)?-.07f:-.035f):0f;
        var top=Hp(yawHead*.36f,1.92f+hy*.83f,.87f+hz*.74f);
        var poll=Hp(yawHead,2.12f+hy,1.03f+hz);
        var cheek=Hp(yawHead,2.00f+hy,1.135f+hz);
        var nose=Hp(yawHead*1.23f,1.827f+hy+nod*.53f,1.465f+hz-nod*.22f);
        var root=Hp(0,1.433f+front,.45f);
        var neck=Hp(yawHead*.16f,1.707f+front+nod*.34f,.704f+hz*.34f);

        p.Egg(Hp(0,1.37f+bob,-.08f),.395f,.415f,.82f,BrackenCoat);
        p.Egg(Hp(0,1.435f+back,-.66f),.405f,.410f,.435f,BrackenRump);
        p.Egg(Hp(0,1.41f+front,.465f),.345f,.418f,.420f,BrackenShoulder);
        p.Tube(root,neck,.276f,.327f,.194f,.215f,BrackenShoulder);
        p.Egg(neck,.194f,.202f,.213f,BrackenShoulder);
        p.Tube(neck,top,.19f,.213f,.135f,.147f,BrackenShoulder);
        p.Egg(top,.149f,.165f,.17f,BrackenShoulder);
        p.Tube(top,poll,.145f,.159f,.127f,.120f,BrackenShoulder);

        // The poll and jowl remain small beside the barrel. A tapered nasal plane
        // rather than a round snout gives the head its readable equine profile.
        p.Egg(cheek,.132f,.162f,.202f,BrackenShoulder);
        p.Tube(poll+Hp(0,-.033f,.105f),nose,.101f,.133f,.093f,.082f,BrackenShoulder);
        p.Egg(nose,.104f,.087f,.094f,BrackenMuzzle);
        p.Tube(poll+Hp(0,-.028f,.145f),nose+Hp(0,.031f,.031f),.022f,.025f,.017f,.019f,BrackenMuzzle);
        for(int side=-1;side<=1;side+=2){
            float s=side,tilt=moving?Mathf.Sin(phase+s*.47f)*.009f:frame>=3?.042f*s:0;
            var ear=poll+Hp(.076f*s,.038f,-.008f);
            var tip=ear+Hp((.023f+tilt)*s,.172f,.018f+tilt);
            p.Tube(ear,tip,.028f,.038f,.006f,.008f,BrackenMane);
            p.Tube(ear+Hp(.008f*s,.019f,.019f),tip+Hp(-.003f*s,-.032f,.007f),
                .015f,.020f,.005f,.007f,BrackenEar);
            var eye=cheek+Hp(.124f*s,.065f,.081f);
            p.Egg(eye,.017f,.021f,.027f,BrackenEye);
            p.TintLine(eye+Hp(.008f*s,.010f,.010f),eye+Hp(.008f*s,.010f,.017f),BrackenGlint,.008f);
            var nostril=nose+Hp(.077f*s,.010f,.064f);
            p.Egg(nostril,.011f,.017f,.016f,BrackenHoof);
            var breast=Hp(.270f*s,1.59f+front,.555f);
            var hip=Hp(.287f*s,1.54f+back,-.627f);
            DrawBrackenLeg(p,breast,true,side,gait,cycle);
            DrawBrackenLeg(p,hip,false,side,gait,cycle);
        }

        var hair=poll+Hp(0,.051f,-.056f);
        var mid=Hp(-.045f+yawHead*.33f,1.90f+front+nod*.53f,.563f+hz*.31f);
        var withers=Hp(-.042f,1.76f+front,.31f);
        p.Tube(hair,mid,.074f,.076f,.093f,.068f,BrackenMane);
        p.Tube(mid,withers,.094f,.075f,.036f,.035f,BrackenMane);
        p.Tube(hair+Hp(0,.016f,.026f),poll+Hp(0,-.045f,.188f),.034f,.041f,.012f,.010f,BrackenHair);
        p.Tube(mid+Hp(-.044f,.025f,.036f),mid+Hp(-.142f,-.18f,.003f),.035f,.039f,.009f,.010f,BrackenMane);
        p.Tube(hair+Hp(-.041f,.017f,.002f),mid+Hp(-.073f,.060f,.011f),.018f,.018f,.020f,.018f,BrackenHair);
        var tailRoot=Hp(0,1.62f+back,-1.022f);
        var tailBend=Hp(tail*.38f,1.29f+back,-1.245f-(canter?.08f:0));
        var tailDrop=Hp(tail,.89f+back+(canter?.098f:0),-1.42f-(canter?.25f:trot?.13f:0));
        var tailEnd=Hp(tail*.84f,.53f+(canter?.32f:trot?.13f:0)+back,-1.46f-(canter?.32f:trot?.21f:0));
        p.Tube(tailRoot,tailBend,.073f,.069f,.112f,.087f,BrackenMane);
        p.Egg(tailBend,.108f,.115f,.101f,BrackenMane);
        p.Tube(tailBend,tailDrop,.104f,.082f,.071f,.063f,BrackenMane);
        p.Tube(tailDrop,tailEnd,.069f,.067f,.015f,.016f,BrackenMane);
        p.Tube(tailBend+Hp(-.052f,.029f,-.018f),tailDrop+Hp(-.039f,.014f,-.019f),.018f,.022f,.012f,.009f,BrackenHair);
        DrawBrackenTack(p,bob,poll,cheek,nose,mounted);
        if(mounted)DrawBrackenRider(p,bob,cycle,gait,nose);
    }

    static void DrawBrackenLeg(BrackenRaster p,HorsePoint baseJoint,bool fore,int side,HorseGait gait,float cycle){
        var foot=BrackenFootfall(gait,fore,side,cycle);
        float x=baseJoint.x,z=fore?.622f:-.714f;
        // The proximal hinge follows the weight transfer from the torso. The
        // distal hinge solves to the planted sole rather than stretching to a guessed knee.
        float zDrive=(fore?-.083f:.177f)+foot.z*(fore?.65f:.55f);
        float upperLength=fore?.498f:.539f;
        float along=Mathf.Sqrt(Mathf.Max(.026f,upperLength*upperLength-zDrive*zDrive));
        var elbow=Hp(x,baseJoint.y-along,baseJoint.z+zDrive);
        var ankle=Hp(x,.166f+foot.lift,z+foot.z-(fore?foot.flex*.064f:foot.flex*.037f));
        var knee=BrackenHinge(elbow,ankle,fore?.492f:.504f,fore?.527f:.566f,fore?1f:-1f);
        var toe=Hp(x,.074f+foot.lift,z+.056f+foot.z+foot.flex*.024f);
        p.Tube(baseJoint,elbow,fore?.139f:.173f,fore?.168f:.187f,.093f,fore?.105f:.131f,BrackenLeg);
        p.Egg(elbow,.092f,.096f,.105f,BrackenLeg);
        p.Tube(elbow,knee,.092f,.104f,.056f,.061f,BrackenLeg);
        p.Egg(knee,.057f,.068f,.064f,BrackenLeg);
        p.Tube(knee,ankle,.050f,.053f,.042f,.048f,BrackenSock);
        p.Tube(ankle,toe,.045f,.053f,.078f,.090f,BrackenSock);
        p.Tube(toe+Hp(0,.036f,-.015f),toe+Hp(0,-.065f,.013f-foot.flex*.035f),.077f,.088f,.090f,.111f,BrackenHoof);
    }

    static void DrawBrackenTack(BrackenRaster p,float bob,HorsePoint poll,HorsePoint cheek,HorsePoint nose,bool mounted){
        p.Egg(Hp(0,1.716f+bob,-.087f),.373f,.104f,.392f,BrackenPad);
        p.Egg(Hp(0,1.778f+bob,-.086f),.255f,.094f,.279f,BrackenLeather);
        p.Egg(Hp(0,1.803f+bob,-.299f),.204f,.069f,.096f,BrackenStrap);
        p.Egg(Hp(0,1.795f+bob,.134f),.179f,.059f,.061f,BrackenLeather);
        for(int side=-1;side<=1;side+=2){
            float s=side;
            // Curved saddlecloth drawn as a small, close-fitting fold over the ribs.
            var pad=Hp(.358f*s,1.573f+bob,-.122f);
            p.Egg(pad,.053f,.207f,.310f,BrackenPad);
            p.TintLine(pad+Hp(.014f*s,-.144f,-.219f),pad+Hp(.043f*s,-.158f,.0f),BrackenBinding);
            p.TintLine(pad+Hp(.043f*s,-.158f,.0f),pad+Hp(.013f*s,-.102f,.219f),BrackenBinding);
            var top=Hp(.278f*s,1.748f+bob,.129f);
            var wrap=Hp(.378f*s,1.43f+bob,.111f);
            var bottom=Hp(.295f*s,1.124f+bob,.092f);
            p.Tube(top,wrap,.018f,.029f,.017f,.027f,BrackenLeather);
            p.Tube(wrap,bottom,.016f,.028f,.013f,.024f,BrackenLeather);
            if(!mounted)p.TintLine(Hp(.345f*s,1.63f+bob,-.11f),Hp(.409f*s,1.215f+bob,-.087f),BrackenStrap);
            var bridle=poll+Hp(.108f*s,-.042f,.043f);
            var bit=nose+Hp(.092f*s,-.021f,-.062f);
            p.TintLine(bridle,cheek+Hp(.125f*s,-.011f,.025f),BrackenLeather);
            p.TintLine(cheek+Hp(.125f*s,-.011f,.025f),bit,BrackenLeather);
            p.TintLine(nose+Hp(.084f*s,-.035f,.041f),nose+Hp(.073f*s,.058f,.045f),BrackenStrap);
            p.Egg(bit,.018f,.018f,.018f,BrackenBrass);
            if(!mounted)p.TintLine(bit,Hp(.125f*s,1.78f+bob,.280f),BrackenLeather);
        }
    }

    static void DrawBrackenRider(BrackenRaster p,float bob,float cycle,HorseGait gait,HorsePoint nose){
        bool canter=gait==HorseGait.Canter,trot=gait==HorseGait.Trot,moving=gait!=HorseGait.Idle;
        float phase=cycle*Mathf.PI*2;
        float damp=canter?Mathf.Sin(phase-1.26f)*.074f:trot?Mathf.Sin(phase*2-1.40f)*.043f:
            moving?Mathf.Sin(phase*2-.74f)*.018f:0f;
        float post=trot?Mathf.Max(0,Mathf.Sin(phase-.85f))*.049f:0f;
        float lean=canter?.208f+Mathf.Sin(phase-.33f)*.081f:trot?.158f+Mathf.Sin(phase-1.09f)*.033f:moving?.104f:.077f;
        var seat=Hp(0,1.875f+bob+post,-.115f);
        var ribs=Hp(0,2.174f+bob*.71f+post+damp,seat.z+lean*.58f);
        var crown=Hp(0,2.394f+bob*.62f+post+damp*.76f,seat.z+lean+.038f);
        p.Egg(seat,.164f,.127f,.141f,RiderCloth);
        p.Tube(seat+Hp(0,.055f,0),ribs,.148f,.121f,.197f,.118f,RiderCloth);
        p.Egg(ribs,.198f,.135f,.123f,RiderSteel);
        p.Tube(ribs+Hp(0,.034f,-.074f),seat+Hp(0,-.012f,-.273f),.158f,.062f,.144f,.046f,RiderHood);
        p.Egg(crown,.124f,.153f,.132f,RiderHood);
        p.Egg(crown+Hp(0,-.041f,.081f),.091f,.097f,.079f,RiderFace);
        p.Tube(crown+Hp(0,-.029f,.131f),crown+Hp(0,-.076f,.114f),
            .103f,.044f,.092f,.044f,RiderBoot);
        p.Egg(crown+Hp(0,-.128f,-.005f),.126f,.047f,.119f,RiderScarf);
        var scarf=crown+Hp(-.087f,-.131f,-.066f);
        var scarfMid=scarf+Hp(-.063f,-.045f,-.197f-(canter?.092f:trot?.048f:0));
        var scarfTip=scarfMid+Hp(.028f,-.040f,-.163f-(moving?.053f:0));
        p.Tube(scarf,scarfMid,.050f,.028f,.044f,.022f,RiderScarf);
        p.Tube(scarfMid,scarfTip,.041f,.021f,.010f,.011f,RiderScarf);
        for(int side=-1;side<=1;side+=2){
            float s=side;
            var thigh=seat+Hp(.102f*s,-.012f,.000f);
            var knee=Hp(.396f*s,1.535f+bob,.117f+lean*.22f);
            var ankle=Hp(.421f*s,1.214f+bob,-.027f);
            p.Tube(thigh,knee,.094f,.090f,.073f,.076f,RiderSteel);
            p.Egg(knee,.073f,.081f,.077f,RiderSteel);
            p.Tube(knee,ankle,.069f,.067f,.048f,.059f,RiderCloth);
            p.Egg(ankle+Hp(.008f*s,-.032f,.052f),.070f,.052f,.123f,RiderBoot);
            p.TintLine(seat+Hp(.22f*s,-.122f,.011f),ankle+Hp(.037f*s,-.052f,.027f),BrackenLeather);
            p.TintLine(ankle+Hp(.058f*s,-.072f,.013f),ankle+Hp(.057f*s,-.073f,.136f),BrackenBrass);
            var shoulder=ribs+Hp(.148f*s,.009f,-.002f);
            var elbow=ribs+Hp(.207f*s,-.159f,.071f);
            var hand=ribs+Hp(.111f*s,-.145f-damp*.4f,.344f+(canter?.095f:trot?.06f:0));
            p.Tube(shoulder,elbow,.064f,.068f,.053f,.054f,RiderSteel);
            p.Egg(elbow,.061f,.061f,.062f,RiderSteel);
            p.Tube(elbow,hand,.052f,.053f,.039f,.040f,RiderCloth);
            p.Egg(hand,.043f,.047f,.051f,RiderBoot);
            var rein=nose+Hp(.092f*s,-.021f,-.062f);
            var slack=(hand+rein)*.5f+Hp(.043f*s,-.062f,.023f);
            p.TintLine(hand,slack,BrackenStrap);
            p.TintLine(slack,rein,BrackenLeather);
        }
    }
 }
}
