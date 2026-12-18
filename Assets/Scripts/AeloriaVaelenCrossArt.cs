using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign
 {
    static readonly Color32 knightVoid=new(18,17,18,255),knightCloth=new(57,20,32,255),
        knightFold=new(101,32,44,255),knightFoldRim=new(64,59,56,255),
        knightSteel=new(56,56,54,255),knightPlate=new(74,75,74,255),knightRivet=new(96,96,91,255),
        knightSlate=new(122,121,113,255),knightNick=new(183,179,161,255),knightEdge=new(224,218,194,255),
        knightLeather=new(58,45,41,255),knightDullBrass=new(116,92,68,255),
        crossIron=new(64,28,22,255),crossOxide=new(89,33,25,255),crossRed=new(126,49,33,255),
        crossRaw=new(152,74,47,255),crossSilver=new(157,120,86,255),crossBlack=new(38,23,23,255);

    static Vector3 Vp(float x,float y,float z)=>new(x,y,z);

    static void PaintVaelenPilgrim(VaelenInkwell p,Adversary e,VaelenMotionState m,float charge,float slash)
    {
        var body=e.rig;
        VHeadlessTorso(p,body,e.returning);
        VHeadlessCape(p,e.forelimb,body);
        VHeadlessArm(p,e.arm,m.rightElbow,m.rightGrip,body.right,body.lossyScale.y,true);
        VHeadlessArm(p,m.left,m.leftElbow,m.leftPalm,body.right,body.lossyScale.y,false);
        VHeadlessLeg(p,m.rightLeg,body.right,body.lossyScale.y,true);
        VHeadlessLeg(p,m.leftLeg,body.right,body.lossyScale.y,false);
        VOxbloodCross(p,m.staff,charge);
        if(slash>0)VOxbloodCrescent(p,e.root,m.staff,slash);
    }

    static void VHeadlessTorso(VaelenInkwell p,Transform rig,bool returned)
    {
        Vector3 P(float x,float y,float z)=>rig.TransformPoint(Vp(x,y,z));
        // A deep vermilion cowl around a bone death mask. Paint in rig space so the
        // head turns with the duelist, including the yield and companion poses.
        p.Egg(rig,Vp(0,1.72f,-.04f),Vp(.248f,.29f,.213f),crossIron,true);
        p.Egg(rig,Vp(0,1.71f,.084f),Vp(.194f,.228f,.142f),knightVoid);
        p.Egg(rig,Vp(0,1.731f,.179f),Vp(.145f,.147f,.106f),knightNick,true);
        p.Egg(rig,Vp(0,1.61f,.201f),Vp(.092f,.067f,.069f),knightSlate);
        for(int s=-1;s<=1;s+=2){
            p.Egg(rig,Vp(.064f*s,1.733f,.273f),Vp(.047f,.047f,.025f),knightVoid);
            if(returned)p.Egg(rig,Vp(.066f*s,1.733f,.301f),Vp(.018f,.015f,.009f),crossRaw);
            p.Cloth(P(s*.02f,2.012f,.064f),P(s*.21f,1.83f,.163f),P(s*.14f,1.91f,.23f),crossRed);
            p.Cloth(P(s*.18f,1.87f,.17f),P(s*.33f,1.47f,.196f),P(s*.14f,1.55f,.24f),crossOxide);
            p.Cloth(P(s*.29f,1.51f,.16f),P(s*.095f,1.32f,.24f),P(0,1.51f,.205f),crossRed);
            p.Line(P(s*.18f,1.865f,.19f),P(s*.14f,1.56f,.249f),crossRaw);
            for(int i=0;i<3;i++)p.Line(P(s*(.024f+i*.022f),1.636f,.273f),P(s*(.024f+i*.022f),1.591f,.273f),knightEdge);
        }
        p.Egg(rig,Vp(0,1.664f,.28f),Vp(.027f,.034f,.016f),knightVoid);
        p.Egg(rig,Vp(0,1.245f,-.012f),Vp(.213f,.309f,.146f),knightCloth,true);
        p.Egg(rig,Vp(0,1.285f,.045f),Vp(.193f,.247f,.103f),knightSteel,true);
        p.Egg(rig,Vp(0,.979f,-.016f),Vp(.173f,.119f,.129f),knightLeather,true);
        p.Egg(rig,Vp(0,1.490f,-.025f),Vp(.230f,.098f,.158f),knightFold,true);
        var keel=P(0,1.265f,.169f);
        for(int side=-1;side<=1;side+=2){
            float s=side;
            var top=P(s*.165f,1.461f,.091f);
            var rib=P(s*.188f,1.306f,.116f);
            var taper=P(s*.108f,1.125f,.139f);
            p.Cloth(P(0,1.464f,.131f),top,keel,knightPlate);
            p.Cloth(top,rib,keel,knightSteel);
            p.Cloth(rib,taper,keel,knightFold);
            p.Cloth(keel,taper,P(0,1.123f,.152f),knightSteel);
            p.Line(top,P(s*.068f,1.386f,.156f),knightSlate,.014f);
            p.Line(P(s*.065f,1.384f,.159f),P(s*.040f,1.36f,.166f),knightNick,.018f);
            p.Line(P(s*.174f,1.305f,.136f),P(s*.102f,1.253f,.155f),knightRivet,.013f);
            p.Line(P(s*.071f,1.257f,.161f),P(s*.037f,1.237f,.169f),knightNick,.016f);
            for(int k=0;k<5;k++){
                float u=k*.047f;
                var a=P(s*u,1.133f,.211f-Mathf.Abs(u)*.21f);
                var b=P(s*(.07f+u*1.44f),.17f+.067f*Mathf.Sin(3*k),.19f-u);
                p.Band(a,P(s*(u+.053f),1.13f,.20f-u*.21f),b+rig.right*s*.084f,b,k%2==0?knightCloth:knightFold);
                p.Line(a,b,k==2?crossRed:crossIron);
            }
            p.Band(P(0,1.27f,.215f),P(s*.30f,1.52f,.109f),P(s*.31f,1.37f,.139f),P(s*.025f,1.19f,.235f),crossOxide);
            p.Band(P(s*.038f,1.004f,.128f),P(s*.171f,1.036f,.099f),
                   P(s*.203f,.764f,.060f),P(s*.079f,.714f,.081f),knightFold);
            p.Cloth(P(s*.066f,.839f,.105f),P(s*.134f,.817f,.096f),P(s*.104f,.690f,.063f),knightCloth);
            p.Line(P(s*.107f,.95f,.136f),P(s*.130f,.832f,.10f),knightRivet,.009f);
        }
        p.Line(P(-.143f,1.065f,.129f),P(.143f,1.035f,.130f),knightDullBrass);
        p.Egg(rig,Vp(.021f,1.055f,.139f),Vp(.040f,.035f,.026f),knightRivet);
        p.Line(P(-.012f,1.069f,.161f),P(.040f,1.064f,.164f),knightNick);
        // Shadow under the jaw where the cowl meets the collar.
        p.Egg(rig,Vp(0,1.585f,-.009f),Vp(.118f,.044f,.110f),knightPlate);
        p.Egg(rig,Vp(0,1.612f,-.009f),Vp(.078f,.019f,.075f),knightVoid);
        p.Line(P(-.094f,1.598f,.071f),P(-.037f,1.617f,.10f),knightNick,.012f);
        p.Line(P(-.030f,1.614f,.10f),P(.058f,1.603f,.098f),knightSlate,.012f);
        p.Line(P(.074f,1.60f,.082f),P(.106f,1.586f,.048f),knightNick,.009f);
        if(returned)p.Line(P(.106f,1.354f,.143f),P(.121f,1.319f,.127f),knightSlate,.011f);
    }

    static void VHeadlessCape(VaelenInkwell p,Transform cloak,Transform rig)
    {
        if(!cloak)cloak=rig;
        Vector3 P(float x,float y,float z)=>cloak.TransformPoint(Vp(x,y,z));
        Vector3 shoulder=P(-.227f,.016f,-.072f),right=P(.205f,.021f,-.058f),
            hem=P(-.267f,-.623f,-.317f),spine=P(-.042f,-.349f,-.239f);
        p.Band(shoulder,right,P(.213f,-.397f,-.247f),hem,knightCloth);
        p.Cloth(spine,shoulder,P(-.326f,-.221f,-.224f),knightFold);
        p.Cloth(spine,P(-.326f,-.221f,-.224f),P(-.406f,-.464f,-.360f),knightFold);
        p.Cloth(spine,P(-.406f,-.464f,-.360f),P(-.537f,-.836f,-.571f),knightCloth);
        p.Cloth(spine,P(-.537f,-.836f,-.571f),P(-.506f,-.784f,-.541f),knightFold);
        p.Cloth(spine,P(-.506f,-.784f,-.541f),P(-.591f,-1.135f,-.662f),knightCloth);
        p.Cloth(spine,P(-.591f,-1.135f,-.662f),P(-.483f,-.994f,-.603f),knightCloth);
        p.Cloth(spine,P(-.483f,-.994f,-.603f),P(-.489f,-1.186f,-.63f),knightCloth);
        p.Cloth(spine,P(-.489f,-1.186f,-.63f),P(-.355f,-1.094f,-.57f),knightCloth);
        p.Cloth(spine,P(-.355f,-1.094f,-.57f),P(-.311f,-1.219f,-.56f),knightVoid);
        p.Cloth(spine,P(-.311f,-1.219f,-.56f),P(-.196f,-1.098f,-.538f),knightCloth);
        p.Cloth(spine,P(-.196f,-1.098f,-.538f),P(-.084f,-1.145f,-.475f),knightCloth);
        p.Cloth(spine,P(-.084f,-1.145f,-.475f),P(.065f,-.796f,-.392f),knightCloth);
        p.Cloth(spine,P(.065f,-.796f,-.392f),P(.161f,-.913f,-.405f),knightVoid);
        p.Cloth(spine,P(.161f,-.913f,-.405f),P(.213f,-.397f,-.247f),knightFold);
        p.Cloth(P(-.215f,-.072f,-.10f),P(-.393f,-.364f,-.37f),P(-.526f,-.458f,-.47f),knightCloth);
        p.Cloth(P(-.185f,-.19f,-.154f),P(-.43f,-.48f,-.405f),P(-.474f,-.646f,-.488f),knightCloth);
        p.Line(P(-.236f,-.162f,-.181f),P(-.37f,-.466f,-.377f),knightFoldRim,.014f);
        p.Line(P(-.37f,-.466f,-.377f),P(-.499f,-.832f,-.561f),knightFold,.017f);
    }

    static void VHeadlessArm(VaelenInkwell p,Transform shoulder,Transform elbow,Transform hand,
        Vector3 side,float scale,bool nearer)
    {
        if(!shoulder||!elbow||!hand)return;
        var a=shoulder.position;var b=elbow.position;var c=hand.position;
        p.Egg(shoulder,Vp(0,.012f,.003f),Vp(.127f,.091f,.112f),nearer?knightPlate:knightSteel,true);
        p.Egg(shoulder,Vp(.018f,-.018f,.044f),Vp(.106f,.078f,.088f),knightSteel,true);
        p.Tube(a,b,side,.094f*scale,.089f*scale,.064f*scale,.068f*scale,knightFold,true);
        var upper=Vector3.Lerp(a,b,.31f);
        p.Tube(upper,b,side,.075f*scale,.073f*scale,.067f*scale,.068f*scale,knightSteel,true);
        p.Egg(elbow,Vp(0,0,.026f),Vp(.078f,.064f,.079f),knightPlate,true);
        p.Tube(b,c,side,.061f*scale,.066f*scale,.048f*scale,.056f*scale,knightSteel,true);
        for(int j=0;j<3;j++){
            var link=Vector3.Lerp(b,c,.25f+j*.235f);
            p.Tube(link,link+(c-b)*.119f,side,
                (.070f-j*.006f)*scale,(.066f-j*.006f)*scale,(.064f-j*.005f)*scale,(.062f-j*.006f)*scale,
                j%2==0?knightPlate:knightRivet,true);
        }
        p.Egg(hand,Vp(0,.001f,.003f),Vp(.056f,.064f,.057f),knightPlate,true);
        Vector3 S(float x,float y,float z)=>shoulder.TransformPoint(Vp(x,y,z));
        Vector3 L(float x,float y,float z)=>elbow.TransformPoint(Vp(x,y,z));
        p.Line(S(-.037f,.075f,.076f),S(.016f,.075f,.086f),knightEdge,.016f);
        p.Line(S(.026f,.067f,.089f),S(.073f,.049f,.088f),knightNick,.016f);
        p.Line(S(.074f,.036f,.091f),S(.092f,.007f,.079f),knightNick,.013f);
        p.Line(S(-.058f,.045f,.104f),S(-.03f,.026f,.129f),knightSlate,.015f);
        p.Line(S(.033f,.034f,.12f),S(.006f,.012f,.133f),knightNick,.017f);
        p.Line(L(-.037f,.031f,.089f),L(.011f,.012f,.105f),knightEdge,.011f);
        p.Line(L(.029f,.007f,.098f),L(.039f,-.026f,.102f),knightSlate,.010f);
        for(int i=0;i<3;i++){
            float y=-.084f-i*.061f;
            p.Line(L(-.031f+i*.007f,y,.061f),L(.006f+i*.013f,y-.028f,.063f),i%2==0?knightNick:knightEdge,.018f);
        }
        p.Line(hand.TransformPoint(Vp(-.033f,-.014f,.045f)),hand.TransformPoint(Vp(.032f,-.03f,.047f)),knightNick,.018f);
    }

    static void VHeadlessLeg(VaelenInkwell p,VaelenLegMotion leg,Vector3 side,float scale,bool lighter)
    {
        if(leg==null)return;
        var a=leg.hip.position;var b=leg.knee.position;var c=leg.ankle.position;
        p.Tube(a,b,side,.095f*scale,.094f*scale,.068f*scale,.077f*scale,lighter?knightSteel:knightFold,true);
        var midpoint=Vector3.Lerp(a,b,.25f);
        p.Tube(midpoint,b,side,.085f*scale,.087f*scale,.070f*scale,.079f*scale,knightFold,true);
        p.Egg(leg.knee,Vp(0,-.011f,.037f),Vp(.079f,.077f,.077f),knightPlate,true);
        p.Tube(b,c,side,.066f*scale,.072f*scale,.045f*scale,.049f*scale,knightSteel,true);
        for(int j=0;j<4;j++){
            float t=.29f+j*.154f;var f=Vector3.Lerp(b,c,t);
            float w=Mathf.Lerp(.071f,.046f,t)*scale;
            p.Tube(f,f+(c-b)*.056f,side,w,w*1.11f,w*.97f,w*1.04f,j%2==0?knightFold:knightSteel,true);
        }
        p.Egg(leg.ankle,Vp(0,-.068f,.074f),Vp(.072f,.057f,.140f),knightFold,true);
        p.Egg(leg.ankle,Vp(0,-.061f,.109f),Vp(.065f,.045f,.095f),knightPlate,true);
        Vector3 K(float x,float y,float z)=>leg.knee.TransformPoint(Vp(x,y,z));
        Vector3 H(float x,float y,float z)=>leg.ankle.TransformPoint(Vp(x,y,z));
        p.Line(K(-.031f,.035f,.096f),K(.008f,.03f,.108f),knightEdge,.013f);
        p.Line(K(.016f,.024f,.108f),K(.050f,-.008f,.099f),knightNick,.014f);
        p.Line(K(-.037f,-.037f,.105f),K(-.024f,-.074f,.100f),knightSlate,.016f);
        p.Line(K(-.037f,-.164f,.066f),K(-.027f,-.258f,.058f),knightSlate,.014f);
        p.Line(H(-.048f,-.065f,.156f),H(.014f,-.048f,.181f),knightEdge,.009f);
        p.Line(H(.017f,-.054f,.185f),H(.054f,-.076f,.150f),knightNick,.011f);
    }

    static void VOxbloodCross(VaelenInkwell p,Transform cross,float charge)
    {
        Vector3 T(float x,float y,float z)=>cross.TransformPoint(Vp(x,y,z));
        float s=cross.lossyScale.y;
        void Metal(float ax,float ay,float az,float bx,float by,float bz,float w,float d,float ew,float ed,Color32 tint)
          =>p.Tube(T(ax,ay,az),T(bx,by,bz),cross.right,w*s,d*s,ew*s,ed*s,tint,true);
        Metal(0,-.30f,0,0,.17f,0,.037f,.04f,.045f,.044f,knightLeather);
        Metal(-.29f,.14f,0,.29f,.14f,0,.046f,.044f,.046f,.044f,knightDullBrass);
        Metal(0,.17f,0,0,1.17f,0,.079f,.041f,.04f,.022f,knightSlate);
        Metal(0,1.17f,0,0,1.31f,0,.04f,.022f,.001f,.001f,knightNick);
        p.Line(T(.078f,.18f,.043f),T(0,1.31f,.022f),knightEdge,.02f);
        p.Line(T(0,.22f,.049f),T(0,1.3f,.026f),Color32.Lerp(knightPlate,crossRaw,charge));
        p.Egg(cross,Vp(0,-.32f,0),Vp(.061f,.06f,.063f),knightNick,true);
    }

    static void VOxbloodCrescent(VaelenInkwell p,Transform body,Transform cross,float power)
    {
        // A contact-only tapered ink stroke. It is not a warning, collision shape, or second hit.
        const int n=15;
        Vector3 center=body.position+body.up*.87f+body.forward*.46f;
        float swing=Vector3.Dot(cross.up,p.ViewRight);
        float side=(Mathf.Abs(swing)>.07f?swing:Vector3.Dot(body.right,p.ViewRight))<0?-1f:1f;
        Vector3 outward=(p.ViewRight*side*.96f+body.forward*.16f).normalized;
        Vector3 sliceUp=(p.ViewUp*.98f-p.ViewRight*side*.19f).normalized;
        float spin=Mathf.Lerp(.72f,1.29f,power);
        Vector3 At(float t,float r){
            float angle=Mathf.Lerp(-.48f,1.55f,t);
            return center+outward*(Mathf.Cos(angle)*r)+sliceUp*(Mathf.Sin(angle)*r)-body.forward*.19f;
        }
        var ink=Color32.Lerp(new Color32(51,28,26,255),new Color32(119,38,25,255),power);
        var rim=Color32.Lerp(crossIron,crossRed,power);
        for(int i=0;i<n;i++){
            float a=i/(float)n,b=(i+1f)/n;
            float wa=Mathf.Sin(Mathf.PI*a)*.330f*power,wb=Mathf.Sin(Mathf.PI*b)*.330f*power;
            float ra=spin+.43f-.24f*a,rb=spin+.43f-.24f*b;
            var oa=At(a,ra);var ob=At(b,rb);
            p.Band(oa,ob,At(b,rb-wb),At(a,ra-wa),ink);
            if(i>2&&i<11)p.Line(oa,ob,rim,.006f);
        }
    }
 }
}
