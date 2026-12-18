using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        sealed class ThreadwidowArt
        {
            public Transform root,breast,palps,abdomen,silkMouth;
            public readonly Transform[] thighs=new Transform[8], stilt=new Transform[8], hooks=new Transform[8],
                veins=new Transform[8], knees=new Transform[8], silk=new Transform[3];
            public readonly Vector3[] hips=new Vector3[8], ankles=new Vector3[8];
        }

        void ArcOneSpiderWall(string name,Vector3 position,Vector3 size)
        {
            EchoArtPivot(arcOneSpiderArena,name,position).gameObject.AddComponent<BoxCollider>().size=size;
        }

        void BuildArcOneSpiderMasonry()
        {
            var m=new SolvathMesh();
            Vector3 P(float x,float y,float z)=>SpiderFloorAt(x,z,y);
            m.Box(37,P(0,-.34f,1),new Vector3(42,.668f,42),Quaternion.identity);
            ArcOneSpiderWall("Underkeep / continuous collision floor",P(0,-.37f,1),new Vector3(42,.74f,42));
            for(int row=0;row<15;row++)
            for(int col=0;col<13;col++)
            {
                float x=-19.57f+col*3.23f+(row%2)*.19f,z=-18.44f+row*2.77f;
                int hash=(col*101+row*347)%23;
                int tone=hash is 1 or 9?30:hash<6?36:hash<17?37:44;
                m.Box(tone,P(x,-.025f,z),new Vector3(3.18f,.07f,2.72f),Quaternion.identity);
                if(hash%4==0)
                {
                    Vector3 a=P(x-1.48f,.014f,z+.13f),b=P(x-.27f,.014f,z+.59f),c=P(x+.55f,.014f,z+.36f);
                    m.Tube(6,37,a,b,.018f,.024f,4);m.Tube(6,37,b,c,.024f,.011f,4);
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*20.15f;
                var wall=new Vector3(1.45f,12f,42f);
                m.Box(30,P(x,5.88f,1),wall,Quaternion.identity);
                ArcOneSpiderWall("Nave side wall",P(x,5.88f,1),wall);
                for(int n=0;n<7;n++)
                {
                    float z=-16.4f+n*5.6f;
                    var buttress=new Vector3(2.8f,10.4f,1.08f);
                    m.Box(n%2==0?32:31,P(side*19.16f,5.2f,z),buttress,Quaternion.identity);
                    ArcOneSpiderWall("Nave buttress",P(side*19.16f,5.2f,z),buttress);
                    m.Box(33,P(side*18.96f,.30f,z),new Vector3(3.25f,.60f,1.41f),Quaternion.identity);
                    m.Tube(31,34,P(side*18.1f,6.7f,z),P(side*10.5f,12.1f,z),.42f,.28f,5);
                    if(n%2==1)
                    {
                        m.Gem(25,26,P(side*17.9f,2.13f,z-.13f),new Vector3(.12f,.33f,.17f),0);
                        m.Box(44,P(side*18.1f,1.68f,z),new Vector3(.55f,.24f,.56f),Quaternion.identity);
                    }
                }

                for(int end=-1;end<=1;end+=2)
                {
                    float z=end<0?-20.05f:21.25f;
                    var size=new Vector3(16.9f,12f,1.7f);
                    m.Box(31,P(side*11.95f,5.95f,z),size,Quaternion.identity);
                    ArcOneSpiderWall("Nave wall / open central arch",P(side*11.95f,5.95f,z),size);
                    m.Box(33,P(side*3.64f,2,z),new Vector3(.85f,4f,1.71f),Quaternion.identity);
                    m.Tube(31,33,P(side*3.51f,3.8f,z),P(side*1.75f,7.42f,z),.49f,.39f,6);
                    m.Tube(33,31,P(side*1.75f,7.42f,z),P(0,8.9f,z),.39f,.29f,6);
                }
                // Tattered pale webs all sit beyond the central combat lanes.
                for(int bay=0;bay<3;bay++)
                {
                    float z=-9.6f+bay*10.3f;
                    Vector3 web=P(side*18.4f,3.02f,z);
                    for(int arm=0;arm<7;arm++){
                        float a=arm*Mathf.PI/3.5f;
                        var end=P(side*(18f+Mathf.Cos(a)*.59f),3.6f+Mathf.Sin(a)*2.5f,z+Mathf.Cos(a)*2.6f);
                        m.Tube(12,14,web,end,.014f,.022f,4);
                        float next=a+Mathf.PI/3.5f;
                        var edge=P(side*(18f+Mathf.Cos(next)*.59f),3.6f+Mathf.Sin(next)*2.5f,z+Mathf.Cos(next)*2.6f);
                        for(int stitch=1;stitch<=3;stitch++){
                            float r=.23f*stitch;
                            m.Tube(12,15,Vector3.Lerp(web,end,r),Vector3.Lerp(web,edge,r),.015f,.013f,4);
                        }
                    }
                }
            }
            m.Box(31,P(0,.22f,13.8f),new Vector3(2.55f,.42f,1.56f),Quaternion.identity);
            m.Box(43,P(0,.47f,13.8f),new Vector3(1.72f,.14f,1.14f),Quaternion.identity);
            // Low altar is visible but not a surprise invisible blocker to melee.
            SolRender("Underkeep nave / chipped basalt and spindled silk",m).SetParent(arcOneSpiderArena,true);
            SolLight("Rosin fire / nave entrance",P(-3.4f,3.2f,-15.4f),new Color(.97f,.66f,.48f),3.2f,12f,decorative:true);
            SolLight("Rosin fire / nave altar",P(3.4f,4.2f,15.9f),new Color(.98f,.54f,.42f),4.0f,14f,decorative:true);
            SolLight("Underkeep blue skylight",P(0,8.6f,3.7f),new Color(.40f,.47f,.90f),4.0f,18f,decorative:true);
            var book=EchoArtPivot(arcOneSpiderArena,"Nightweft Grimoire",P(0,.94f,13.8f));
            var dark=EchoArtMaterial("Nightweft / lignin and indigo",new Color32(39,25,61,255));
            var foil=EchoArtMaterial("Nightweft / silver knot",new Color32(180,169,198,255),true);
            var sheets=EchoArtMaterial("Nightweft / soot-edged parchment",new Color32(153,116,91,255));
            EchoArtPiece(book,"Stitched tome binding",Vector3.zero,new Vector3(.61f,.155f,.84f),dark);
            EchoArtPiece(book,"Clotted pages",new Vector3(.04f,0,.025f),new Vector3(.50f,.105f,.74f),sheets);
            EchoArtPiece(book,"Top cover",new Vector3(0,.066f,0),new Vector3(.61f,.045f,.84f),dark);
            EchoArtPiece(book,"Lower cover",new Vector3(0,-.066f,0),new Vector3(.61f,.045f,.84f),dark);
            var seal=EchoArtPiece(book,"Grimoire clasp",new Vector3(.015f,.092f,0),new Vector3(.195f,.026f,.195f),foil,true);
            seal.localRotation=Quaternion.Euler(0,45,0);
            arcOneSpiderBook=book;
        }

        LineRenderer SpiderSilkLine(string label,float width,int nodes,Color tint)
        {
            var go=EchoArtPivot(arcOneSpiderArena,label,Vector3.zero);
            var line=go.gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial=EchoArtMaterial("Underkeep / lilac live silk",new Color32(177,146,219,255),true);
            line.useWorldSpace=true;line.widthMultiplier=width;line.positionCount=nodes;
            line.startColor=tint;line.endColor=tint;line.numCapVertices=2;line.enabled=false;
            return line;
        }

        ThreadwidowArt BuildArcOneSpiderArt(Transform boss)
        {
            var a=new ThreadwidowArt{root=EchoArtPivot(boss,"Threadwidow / eight long joints",Vector3.zero)};
            var ink=EchoArtMaterial("Threadwidow night shell",new Color32(18,18,32,255));
            var cold=EchoArtMaterial("Threadwidow basalt facets",new Color32(55,46,71,255));
            var red=EchoArtMaterial("Threadwidow candleblood shell",new Color32(26,31,39,255));
            var glint=EchoArtMaterial("Threadwidow strip of rust light",new Color32(66,83,94,255),true);
            var eye=EchoArtMaterial("Threadwidow eyes in old gold",new Color32(255,157,101,255),true);
            var thread=EchoArtMaterial("Threadwidow thin veil",new Color32(82,67,111,255),true);
            a.breast=EchoArtPivot(a.root,"Bleak hanging abdomen and brow",new Vector3(0,4.67f,0));
            a.abdomen=EchoArtPivot(a.breast,"Banded abdomen",new Vector3(0,.02f,-1.29f));
            EchoArtPiece(a.abdomen,"Pitted black carapace",Vector3.zero,new Vector3(2.62f,1.77f,3.37f),ink);
            EchoArtPiece(a.breast,"Low forked faceplate",new Vector3(0,-.19f,.77f),new Vector3(1.89f,1.05f,1.73f),cold,true);
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<5;i++)
                {
                    float taper=1-i*.075f,z=.78f-i*.43f;
                    var plate=EchoArtPiece(a.abdomen,"Scarlet offset shell plate",new Vector3(side*(.58f+i*.02f),.55f-i*.07f,z),
                        new Vector3(1.17f*taper,.32f,.89f*taper),i%2==0?red:cold,true);
                    plate.localRotation=Quaternion.Euler(9+i*9,-side*26,-side*27);
                    var seam=EchoArtPiece(a.abdomen,"Cinder joint inlay",plate.localPosition+new Vector3(side*.25f,.095f,.037f),
                        new Vector3(.30f*taper,.048f,.39f*taper),glint,true);
                    seam.localRotation=plate.localRotation;
                }
                for(int i=0;i<3;i++)
                {
                    var p=new Vector3(side*(.18f+i*.255f),-.10f+i*.085f,1.48f-i*.061f);
                    EchoArtPiece(a.breast,"Obsidian eyelid",p,new Vector3(.265f,.222f,.192f),ink);
                    EchoArtPiece(a.breast,"Wakepoint",p+Vector3.forward*.075f,new Vector3(.133f-i*.017f,.094f-i*.005f,.08f),eye);
                }
                for(int i=0;i<3;i++)
                {
                    var fang=EchoArtPiece(a.breast,"Broken fang",new Vector3(side*(.27f+i*.19f),-.61f+i*.086f,1.18f-i*.075f),
                        new Vector3(.16f,.43f-i*.045f,.19f),i==0?red:cold,true);
                    fang.localRotation=Quaternion.Euler(11,0,-side*(13+i*5));
                }
            }
            WardRelicPiece(a.breast,"Threadwidow / ebony scythes",m=>{
                Plate(m,new(0,.15f,.7f),new(1.14f,.88f,1.01f),WCoal,WChar);
                for(int s=-1;s<=1;s+=2){
                    WardJoined(m,WChar,WEdge,.138f,.005f,new(s*.71f,.43f,.85f),new(s*.97f,1.08f,1.07f),
                        new(s*.91f,1.67f,1.15f),new(s*.66f,2.15f,1.27f));
                    for(int j=0;j<2;j++){
                        float x=.38f+j*.38f;
                        WardJoined(m,WEdge,WMarrow,.198f,.004f,new(s*x,-.38f,1.51f),new(s*(x+.125f),-.71f,1.88f),
                            new(s*x,-1.02f,2.02f),new(s*(x-.27f),-1.35f+j*.25f,1.91f));
                    }
                    for(int j=0;j<5;j++){
                        var pos=new Vector3(s*(.19f+.245f*(j%3)),j>=3?.29f:-.003f,1.733f-.048f*(j%3));
                        Plate(m,pos,Vector3.one*.145f,WCoal,WBasalt);
                        Plate(m,pos+Vector3.forward*.097f,Vector3.one*(j==0?.126f:.09f),WHem,WAmber);
                    }
                }
            });
            WardRelicPiece(a.abdomen,"Threadwidow / serrated mantle",m=>{
                for(int j=0;j<9;j++){
                    float z=-1.47f+j*.33f;
                    float r=Mathf.Sqrt(1-z*z/3.3f);
                    Plate(m,new(0,.14f,z),new(1.51f*r,1.22f*r,.46f),WCoal,j%2==0?WBasalt:WChar);
                    for(int k=-4;k<=4;k++)m.Tube(WChar,WEdge,new(k*.27f*r,.77f*r,z),new(k*.42f*r,1.51f*r-Mathf.Abs(k)*.12f,z-.49f),.142f,.002f,5);
                }
            });
            a.silkMouth=EchoArtPivot(a.breast,"Web spinneret",new Vector3(0,-.52f,1.58f));
            for(int i=0;i<3;i++)a.silk[i]=EchoArtPiece(a.root,"Hanging dragline",Vector3.zero,Vector3.one,thread,true);
            for(int i=0;i<8;i++)
            {
                a.thighs[i]=WardPivot(a.root,"Scarred iron femur",Vector3.zero);
                WardRelicPiece(a.thighs[i],"Threadwidow / hooked femur",m=>{
                    Curve(m,WChar,new(0,-.5f,0),new(.24f,.13f,0),new(0,.5f,0),.32f,.68f,.42f,14);
                    for(int k=0;k<24;k++){
                        float y=(k-12)/26f;var d=Wheel(k*2.31f);
                        m.Tube(WCoal,WSlate,d*.34f+Vector3.up*y,d*.91f+Vector3.up*(y+.067f),.047f,.003f,4);
                    }
                });
                a.stilt[i]=WardPivot(a.root,"Long obsidian shank",Vector3.zero);
                WardRelicPiece(a.stilt[i],"Threadwidow / barbed leg",m=>{
                    Curve(m,WCoal,new(0,-.515f,0),new(.4f,.24f,.14f),new(0,.51f,0),.16f,.46f,.59f,12);
                    for(int k=0;k<13;k++){
                        var r=Wheel(k*2.4f);float y=.47f-k*.068f;
                        m.Tube(WChar,WEdge,r*.22f+Vector3.up*y,r*(1.05f+.41f*Mathf.Cos(k))+Vector3.up*(y-.083f),.065f,0,4);
                    }
                });
                a.knees[i]=EchoArtPiece(a.root,"Red articulated knee",Vector3.zero,new Vector3(.40f,.42f,.37f),red);
                a.hooks[i]=EchoArtPiece(a.root,"Broken rust talon",Vector3.zero,Vector3.one,red,true);
                a.veins[i]=EchoArtPiece(a.root,"Blade-thin vein catches the light",Vector3.zero,Vector3.one,glint,true);
            }
            return a;
        }

        void PoseArcOneSpider(float motion,float wind,float land,float collapse)
        {
            var a=arcOneSpiderArt;if(a==null||!a.root)return;
            float pulse=Mathf.Sin(arcOneSpiderAge*3.4f),raise=Mathf.SmoothStep(0,1,wind);
            bool sheer=arcOneSpiderMove==ThreadwidowAttack.Shear,web=ArcOneSpiderUsesSilk(arcOneSpiderMove);
            bool lunge=arcOneSpiderMove==ThreadwidowAttack.SkitterLunge,
                vault=(arcOneSpiderMove is ThreadwidowAttack.Loomfall or ThreadwidowAttack.ReaperDrop) || arcOneSpiderSidestep>0;
            float strike=web?0:land;
            float slump=Mathf.SmoothStep(0,1,collapse);
            float coil=raise*(lunge?1:vault?1.26f:0);
            float fold=vault?Mathf.Clamp01(coil*.76f+arcOneSpiderHop*.21f):0;
            a.root.localPosition=Vector3.up*(arcOneSpiderHop*(1-slump));
            float injury=(1-slump)*Mathf.Min(3.22f,arcOneSpiderSeveredCount*1.02f);
            float limp=(1-slump)*ThreadwidowLegLean();
            a.breast.localPosition=new Vector3((sheer?-raise*.35f:0)+limp*.26f,
                Mathf.Lerp(4.67f+pulse*.10f+(web?1.02f:.43f)*raise-.90f*strike-coil*.96f,1.08f,slump)-injury,
                (sheer?-.30f:lunge?-.92f:.55f)*raise);
            a.breast.localRotation=Quaternion.Euler((web?-18f:-8f)*raise+14f*strike+27f*slump,0,
                raise*(sheer?-12:2)+slump*30f+limp*17f);
            a.abdomen.localRotation=Quaternion.Euler(raise*(web?16:3)+pulse*2f,0,slump*16f);
            for(int s=0;s<a.silk.Length;s++)
            {
                var from=a.breast.localPosition+new Vector3((s-1)*.35f,-.65f,-1.4f-.19f*s);
                var end=from+new Vector3(pulse*.11f+(s-1)*.16f,-Mathf.Lerp(.91f+.42f*s,.38f,slump),-.11f-(s*.20f));
                EchoArtLink(a.silk[s],from,end,.044f,.035f,true);
            }
            for(int i=0;i<8;i++)
            {
                int j=i%4,side=i<4?-1:1;
                float lane=1.5f-j;
                float phase=arcOneSpiderAge*7.05f+((i+i/4)%2)*Mathf.PI+j*.24f;
                float swing=Mathf.Cos(phase)*motion,lift=Mathf.Max(0,Mathf.Sin(phase))*motion;
                float lead=j==0?1:j==1?.56f:0;
                float cue=lead*raise*(web?.46f:sheer?(side<0?.95f:.26f):vault?.18f:lunge?.76f:1);
                var hip=a.breast.localPosition+new Vector3(side*.80f,-.12f,lane*.60f-.25f);
                var knee=new Vector3(side*(2.32f+.53f*(1.5f-Mathf.Abs(lane))+.52f*cue),
                    Mathf.Lerp(6.38f+.39f*lift+pulse*.085f+cue*.79f,1.47f-.18f*j,slump)-injury*.71f,
                    lane*1.33f+.38f*swing+cue*.38f);
                var foot=new Vector3(side*(4.47f+.55f*(1.5f-Mathf.Abs(lane))-.94f*cue+.41f*slump-1.46f*fold),
                    .055f+(.56f*lift+cue*2.48f+fold*.60f)*(1-slump),
                    lane*2.11f+.77f*swing+cue*(sheer?-.39f:lunge?-.82f:1.48f)+lead*.91f*strike-lane*fold*.41f);
                a.hips[i]=hip;
                var ankle=foot+new Vector3(-side*.17f,.48f,-.10f);
                a.ankles[i]=ankle;
                var tip=foot+new Vector3(side*.28f,-.035f,.15f);
                a.knees[i].localPosition=knee;
                var distal=ThreadwidowLimbSevered(i)?Vector3.Lerp(hip,knee,.16f):knee;
                EchoArtLink(a.thighs[i],hip,distal,.55f,.51f,true);
                EchoArtLink(a.stilt[i],knee,ankle,.41f,.45f,true);
                EchoArtLink(a.hooks[i],ankle,tip,.195f,.222f,true);
                EchoArtLink(a.veins[i],knee+new Vector3(side*.099f,.021f,.051f),
                    Vector3.Lerp(knee,ankle,.78f)+new Vector3(side*.079f,.013f,.068f),.069f,.064f,true);
            }
        }
    }
}