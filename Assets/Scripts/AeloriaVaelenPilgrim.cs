using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign
 {
    Mesh vaelenPilgrimMantleShade,vaelenPilgrimMantleLight,vaelenPilgrimHalo,vaelenPilgrimCuirass,vaelenPilgrimVisor;
    static readonly int pilgrimFirePosition=Shader.PropertyToID("_AeloriaVaelenPilgrimFire");
    static readonly int pilgrimPigment=Shader.PropertyToID("_VaelenPigment");
    Shader pilgrimPaintShader;
    bool pilgrimShaderChecked;

    Material PilgrimPaint(string name,Color32 color)
    {
        if(!pilgrimShaderChecked){pilgrimPaintShader=Resources.Load<Shader>("AeloriaVaelenPigment");pilgrimShaderChecked=true;}
        if(!pilgrimPaintShader||!pilgrimPaintShader.isSupported)return EchoArtMaterial(name,color);
        if(echoArtPigments.TryGetValue(name,out var previous))return previous;
        var m=new Material(pilgrimPaintShader){name="Aeloria / "+name};
        Color linear=((Color)color).linear;
        m.SetVector(pilgrimPigment,new Vector4(linear.r,linear.g,linear.b,1));
        echoArtPigments.Add(name,m);
        return m;
    }

    // Full adult human proportions, independent boot targets and a hand-bound lantern.
    // The original pose labels are retained for gameplay, bound companion and editor capture.
    void BuildVaelenPilgrim(Adversary e)
    {
        if(e==null||!e.rig)return;
        var rig=e.rig;
        if(FindVaelenJoint(rig,"Pilgrim / Cowl"))return;
        var soot=PilgrimPaint("Pilgrim ash-black seams",new Color32(39,43,51,255));
        var shadow=PilgrimPaint("Pilgrim shadowed field iron",new Color32(55,72,92,255));
        var steel=PilgrimPaint("Pilgrim blue-grey tempered steel",new Color32(88,105,126,255));
        var bright=PilgrimPaint("Pilgrim worn steel bevel",new Color32(146,165,178,255));
        var olive=PilgrimPaint("Pilgrim olive weathered wool",new Color32(91,104,57,255));
        var fold=PilgrimPaint("Pilgrim turned olive fold",new Color32(122,133,76,255));
        var hide=PilgrimPaint("Pilgrim dark saddlehide",new Color32(79,59,46,255));
        var saddle=PilgrimPaint("Pilgrim worn russet bindings",new Color32(129,92,59,255));
        var brass=PilgrimPaint("Pilgrim tarnished bronze",new Color32(164,124,68,255));
        var ash=PilgrimPaint("Pilgrim old ivory shadow",new Color32(173,161,128,255));
        var ivory=PilgrimPaint("Pilgrim worn ivory",new Color32(223,212,179,255));
        var amber=EchoArtMaterial("Pilgrim captive amber",new Color32(248,151,54,255),true);
        var hot=EchoArtMaterial("Pilgrim small lantern heart",new Color32(255,207,115,255),true);
        var returnedInk=PilgrimPaint("Pilgrim root-spire verdigris",new Color32(62,125,96,255));
        var returnedLight=EchoArtMaterial("Pilgrim quiet root light",new Color32(94,166,124,255),true);

        EchoArtPiece(rig,"Fitted quilted gambeson",new Vector3(0,1.252f,-.019f),new Vector3(.516f,.559f,.357f),soot);
        EchoArtPiece(rig,"Tapered torso backplate",new Vector3(0,1.282f,-.084f),new Vector3(.505f,.452f,.247f),shadow);
        if(!vaelenPilgrimCuirass)vaelenPilgrimCuirass=BuildPilgrimCuirass();
        EchoArtAttach(rig,"Forged field cuirass",Vector3.zero,vaelenPilgrimCuirass,steel);
        EchoArtPiece(rig,"Central forged breastplate ridge",new Vector3(0,1.358f,.248f),new Vector3(.037f,.211f,.018f),bright,true)
            .localRotation=Quaternion.Euler(-5,0,0);
        EchoArtPiece(rig,"Waist leather corslet",new Vector3(0,1.002f,-.007f),new Vector3(.404f,.184f,.331f),hide);
        EchoArtPiece(rig,"Crossed utility belt",new Vector3(0,1.019f,.031f),new Vector3(.442f,.073f,.346f),saddle)
            .localRotation=Quaternion.Euler(0,1,-7);
        EchoArtPiece(rig,"Tripoint belt clasp",new Vector3(.064f,1.012f,.209f),new Vector3(.095f,.064f,.042f),brass,true);
        EchoArtPiece(rig,"Standing mail neck",new Vector3(0,1.596f,-.014f),new Vector3(.177f,.193f,.185f),soot);
        EchoArtPiece(rig,"Forged high gorget",new Vector3(0,1.527f,.001f),new Vector3(.259f,.091f,.257f),shadow);
        EchoArtPiece(rig,"Gorget's satin bevel",new Vector3(0,1.552f,.097f),new Vector3(.194f,.027f,.077f),bright);
        for(int side=-1;side<=1;side+=2)
        {
            var bevel=EchoArtPiece(rig,"Raised cuirass shoulder edge",new Vector3(side*.128f,1.461f,.192f),
                new Vector3(.119f,.030f,.028f),bright);
            bevel.localRotation=Quaternion.Euler(0,side*18,side*-21);
            for(int i=0;i<3;i++)
            {
                var lame=EchoArtPiece(rig,"Articulated waist lame",new Vector3(side*(.087f+i*.014f),1.177f-i*.052f,.175f),
                    new Vector3(.151f+i*.015f,.059f,.065f),i==0?steel:shadow);
                lame.localRotation=Quaternion.Euler(0,side*13,side*(13+i*4));
            }
            EchoArtPiece(rig,"Tapered long coat side",new Vector3(side*.173f,.878f,-.079f),new Vector3(.159f,.338f,.251f),olive,true)
                .localRotation=Quaternion.Euler(2,side*5,side*12);
            EchoArtPiece(rig,"Hung field tasset",new Vector3(side*.143f,.924f,.166f),new Vector3(.168f,.210f,.060f),shadow,true)
                .localRotation=Quaternion.Euler(-9,side*16,side*7);
        }
        var chestSigil=EchoArtPiece(rig,"Small brass Choir seal",new Vector3(0,1.360f,.248f),new Vector3(.066f,.084f,.027f),brass,true);
        chestSigil.localRotation=Quaternion.Euler(6,0,0);
        EchoArtPiece(rig,"Pouch and knotted leather wrap",new Vector3(-.212f,1.018f,.014f),new Vector3(.115f,.168f,.172f),hide);
        EchoArtPiece(rig,"Weathered shoulder cord",new Vector3(-.171f,1.420f,.182f),new Vector3(.041f,.249f,.039f),saddle)
            .localRotation=Quaternion.Euler(-4,-8,-20);

        var head=EchoArtPivot(rig,"Pilgrim / Cowl",new Vector3(0,1.669f,-.018f));
        EchoArtPiece(head,"Fitted iron helm under cloth",new Vector3(0,.142f,-.013f),new Vector3(.273f,.314f,.270f),soot);
        EchoArtPiece(head,"Recess of the olive hood",new Vector3(0,.145f,-.040f),new Vector3(.288f,.306f,.263f),olive);
        EchoArtPiece(head,"Pointed close-cut hood crown",new Vector3(-.010f,.262f,-.052f),new Vector3(.205f,.139f,.223f),olive,true)
            .localRotation=Quaternion.Euler(28,0,-10);
        for(int side=-1;side<=1;side+=2)
        {
            var h=EchoArtPiece(head,"Close olive hood cheek",new Vector3(side*.123f,.104f,.033f),new Vector3(.082f,.256f,.240f),olive);
            h.localRotation=Quaternion.Euler(7,side*-9,side*-12);
            EchoArtPiece(head,"Hem at temple, turned to lantern",new Vector3(side*.112f,.168f,.116f),
                new Vector3(.027f,.155f,.045f),side>0?fold:shadow).localRotation=Quaternion.Euler(-8,0,side*-16);
            EchoArtPiece(head,"Helmet hinge pin",new Vector3(side*.127f,.114f,.088f),new Vector3(.025f,.037f,.037f),brass);
        }
        EchoArtPiece(head,"Raked blue steel helmet crest",new Vector3(0,.233f,.068f),new Vector3(.075f,.174f,.116f),steel,true)
            .localRotation=Quaternion.Euler(-18,0,0);
        EchoArtPiece(head,"Brow recess",new Vector3(0,.149f,.104f),new Vector3(.212f,.209f,.105f),soot);
        if(!vaelenPilgrimVisor)vaelenPilgrimVisor=BuildPilgrimVisor();
        EchoArtAttach(head,"Weathered bone faceplate",Vector3.zero,vaelenPilgrimVisor,ivory);
        EchoArtPiece(head,"Sloping ivory brow",new Vector3(0,.189f,.157f),new Vector3(.185f,.042f,.052f),ivory);
        for(int side=-1;side<=1;side+=2)
        {
            EchoArtPiece(head,"Thin shaded eye slit",new Vector3(side*.049f,.153f,.176f),new Vector3(.078f,.020f,.031f),soot)
                .localRotation=Quaternion.Euler(0,side*17,side*8);
            EchoArtPiece(head,"Ivory cheek chip",new Vector3(side*.078f,.102f,.158f),new Vector3(.024f,.073f,.029f),ash,true)
                .localRotation=Quaternion.Euler(0,side*13,side*-13);
        }
        EchoArtPiece(head,"Weathered beak ridge of visor",new Vector3(0,.113f,.182f),new Vector3(.042f,.126f,.034f),ivory,true)
            .localRotation=Quaternion.Euler(10,0,0);
        if(!vaelenPilgrimHalo)
        {
            var coronet=new EchoArtTriangles();
            for(int i=0;i<36;i++)
            {
                if(i==5||i==6||i==15||i==16||i>=22&&i<=27||i==32)continue;
                float a=(i+.06f)*Mathf.PI/18,b=(i+.95f)*Mathf.PI/18;
                float ra=i%4==0?.191f:.179f,rd=i%4==0?.162f:.165f;
                Vector3 q(float t,float r)=>new Vector3(Mathf.Cos(t)*r,Mathf.Sin(t)*r,0);
                coronet.Sheet(q(a,ra),q(b,ra),q(b,rd));coronet.Sheet(q(a,ra),q(b,rd),q(a,rd));
            }
            vaelenPilgrimHalo=EchoArtMesh("Pilgrim's broken brass aureole",coronet);
        }
        EchoArtAttach(head,"Chipped halo",new Vector3(.026f,.273f,-.127f),vaelenPilgrimHalo,brass)
            .localRotation=Quaternion.Euler(-8,0,9);

        e.forelimb=EchoArtPivot(rig,"Pilgrim / Frayed mantle",new Vector3(-.022f,1.495f,-.107f));
        if(!vaelenPilgrimMantleShade||!vaelenPilgrimMantleLight)BuildPilgrimMantle();
        EchoArtAttach(e.forelimb,"Charcoal mantle body",Vector3.zero,vaelenPilgrimMantleShade,olive);
        EchoArtAttach(e.forelimb,"Olive threadbare mantle folds",Vector3.zero,vaelenPilgrimMantleLight,fold);
        var pin=EchoArtPiece(rig,"Bronze cloak fastener",new Vector3(-.206f,1.479f,.114f),new Vector3(.086f,.063f,.086f),brass);
        pin.localRotation=Quaternion.Euler(0,-14,12);
        if(e.returning)
        {
            for(int i=0;i<7;i++)
            {
                float f=i/6f;
                var p=new Vector3(.16f+Mathf.Sin(i*1.96f)*.04f,-.20f-f*.59f,-.152f-f*.13f);
                EchoArtPiece(e.forelimb,"Living mend in returned mantle",p,new Vector3(.062f,.079f,.069f),returnedInk,true);
                if(i%3==0)EchoArtPiece(e.forelimb,"Subtle green scar",p+new Vector3(.004f,.008f,-.037f),
                    new Vector3(.040f,.011f,.016f),returnedLight);
            }
            EchoArtPiece(head,"Returned cowl's moss seam",new Vector3(.146f,.044f,.077f),new Vector3(.046f,.062f,.044f),returnedInk,true);
            EchoArtPiece(head,"A single jade fleck on the seam",new Vector3(.151f,.064f,.104f),new Vector3(.024f,.018f,.023f),returnedLight,true);
        }

        for(int side=-1;side<=1;side+=2)
        {
            var hip=EchoArtPivot(rig,side>0?"Pilgrim / Right hip":"Pilgrim / Left hip",new Vector3(side*.158f,.913f,-.012f));
            var knee=EchoArtPivot(hip,"Pilgrim / Knee",Vector3.down*VaelenThigh);
            var ankle=EchoArtPivot(knee,"Pilgrim / Ankle",Vector3.down*VaelenShin);
            EchoArtPiece(hip,"Olive marcher trousers",new Vector3(0,-.202f,.001f),new Vector3(.170f,.415f,.187f),olive);
            EchoArtPiece(hip,"Forged thigh plate",new Vector3(side*.011f,-.198f,.077f),new Vector3(.133f,.282f,.090f),steel,true);
            EchoArtPiece(hip,"Thigh plate edge mark",new Vector3(side*.043f,-.187f,.122f),new Vector3(.026f,.182f,.018f),bright,true);
            EchoArtPiece(knee,"Tall tapering iron greave",new Vector3(0,-.193f,.013f),new Vector3(.151f,.369f,.172f),shadow);
            EchoArtPiece(knee,"Raised shin face",new Vector3(0,-.178f,.093f),new Vector3(.081f,.309f,.038f),steel,true);
            EchoArtPiece(knee,"Pointed articulated knee cup",new Vector3(0,-.012f,.085f),new Vector3(.167f,.117f,.117f),steel,true);
            EchoArtPiece(knee,"Worn knee rim",new Vector3(0,.025f,.119f),new Vector3(.100f,.026f,.029f),bright);
            EchoArtPiece(ankle,"Laced leather foot",new Vector3(0,-.045f,.057f),new Vector3(.145f,.113f,.267f),hide);
            EchoArtPiece(ankle,"Narrow angled iron sabaton",new Vector3(0,-.066f,.124f),new Vector3(.149f,.079f,.208f),shadow);
            EchoArtPiece(ankle,"Sabaton lames",new Vector3(0,-.037f,.132f),new Vector3(.135f,.029f,.090f),steel);
        }

        for(int side=-1;side<=1;side+=2)
        {
            var shoulder=EchoArtPivot(rig,side>0?"Pilgrim / Right shoulder":"Pilgrim / Left shoulder",new Vector3(side*.257f,1.463f,-.011f));
            var elbow=EchoArtPivot(shoulder,"Pilgrim / Elbow",new Vector3(0,-.289f,.003f));
            var grip=EchoArtPivot(elbow,side>0?"Pilgrim / Grip":"Pilgrim / Palm",new Vector3(0,-.271f,.009f));
            if(side>0)e.arm=shoulder;
            EchoArtPiece(shoulder,"Quilted upper sleeve",new Vector3(side*.017f,-.137f,.001f),new Vector3(.148f,.307f,.174f),olive);
            EchoArtPiece(shoulder,"Angular articulated pauldron",new Vector3(side*.024f,.004f,.004f),
                new Vector3(side<0?.193f:.174f,.155f,.215f),steel).localRotation=Quaternion.Euler(2,0,side*19);
            EchoArtPiece(shoulder,"Raised pauldron shoulder lip",new Vector3(side*.039f,.050f,.016f),new Vector3(.161f,.037f,.162f),bright)
                .localRotation=Quaternion.Euler(2,0,side*19);
            for(int i=0;i<2;i++)
                EchoArtPiece(shoulder,"Overlapped iron arm lame",new Vector3(side*.020f,-.060f-i*.055f,.034f),
                    new Vector3(.162f-i*.017f,.067f,.190f),i==0?shadow:steel).localRotation=Quaternion.Euler(0,0,side*8);
            EchoArtPiece(elbow,"Hinged elbow cop",new Vector3(side*.008f,-.003f,-.012f),new Vector3(.147f,.109f,.171f),shadow);
            EchoArtPiece(elbow,"Tapered plated vambrace",new Vector3(0,-.137f,.009f),new Vector3(.127f,.265f,.150f),steel);
            EchoArtPiece(elbow,"Long vambrace ridge",new Vector3(side*.014f,-.129f,.084f),new Vector3(.040f,.189f,.022f),bright,true);
            EchoArtPiece(grip,"Articulated wrist cuff",new Vector3(0,.002f,.009f),new Vector3(.106f,.064f,.117f),shadow);
            if(side>0)BuildPilgrimLantern(grip,brass,hide,soot,steel,amber,hot);
            else
            {
                EchoArtPiece(grip,"Free spell-hand palm",new Vector3(.001f,-.049f,.017f),new Vector3(.093f,.112f,.078f),saddle);
                EchoArtPiece(grip,"Riveted free gauntlet back",new Vector3(-.003f,-.042f,-.017f),new Vector3(.092f,.085f,.044f),shadow);
                for(int i=0;i<3;i++)
                    EchoArtPiece(grip,"Separated spell fingers",new Vector3(-.025f+i*.026f,-.098f+(i%2)*.011f,.025f),
                        new Vector3(.022f,.052f,.031f),i==1?steel:hide).localRotation=Quaternion.Euler(-22,0,(i-1)*9);
            }
        }
    }

    Mesh BuildPilgrimCuirass()
    {
        var iron=new EchoArtTriangles();
        var ridge=new[]{new Vector3(0,1.514f,.165f),new Vector3(0,1.428f,.237f),
            new Vector3(0,1.329f,.247f),new Vector3(0,1.213f,.216f),new Vector3(0,1.168f,.168f)};
        var sides=new[]{new Vector3(.155f,1.517f,.086f),new Vector3(.241f,1.443f,.107f),
            new Vector3(.248f,1.345f,.086f),new Vector3(.178f,1.234f,.092f),new Vector3(.117f,1.190f,.108f)};
        for(int side=-1;side<=1;side+=2)
            for(int i=0;i<4;i++)
            {
                Vector3 a=sides[i],b=sides[i+1];a.x*=side;b.x*=side;
                iron.Face(ridge[i],a,b,new Vector3(0,1.29f,0));
                iron.Face(ridge[i],b,ridge[i+1],new Vector3(0,1.29f,0));
            }
        return EchoArtMesh("Adult cuirass faceted plates",iron);
    }

    Mesh BuildPilgrimVisor()
    {
        var m=new EchoArtTriangles();
        Vector3 brow=new(0,.198f,.156f),ridge=new(0,.133f,.188f),chin=new(0,.014f,.145f);
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 temple=new(side*.105f,.183f,.128f),cheek=new(side*.103f,.111f,.149f);
            Vector3 jaw=new(side*.052f,.059f,.149f),inside=new(0,.105f,.075f);
            m.Face(brow,temple,ridge,inside);m.Face(ridge,temple,cheek,inside);
            m.Face(ridge,cheek,jaw,inside);m.Face(ridge,jaw,chin,inside);
        }
        return EchoArtMesh("Fitted angular bone warlock visor",m);
    }

    void BuildPilgrimMantle()
    {
        var shade=new EchoArtTriangles();var light=new EchoArtTriangles();
        var edge=new[]{
            new Vector3(-.23f,.037f,-.024f),new Vector3(-.33f,-.122f,-.111f),new Vector3(-.355f,-.379f,-.213f),
            new Vector3(-.288f,-.559f,-.256f),new Vector3(-.254f,-1.065f,-.344f),new Vector3(-.161f,-.840f,-.286f),
            new Vector3(-.100f,-1.187f,-.351f),new Vector3(-.031f,-.901f,-.289f),new Vector3(.076f,-1.103f,-.357f),
            new Vector3(.143f,-.815f,-.292f),new Vector3(.191f,-1.006f,-.321f),new Vector3(.237f,-.691f,-.243f),
            new Vector3(.290f,-.425f,-.171f),new Vector3(.247f,-.163f,-.068f),new Vector3(.188f,.016f,-.045f),
            new Vector3(.058f,.049f,-.042f),new Vector3(-.083f,.061f,-.048f)
        };
        var bend=new Vector3(-.055f,-.427f,-.264f);
        for(int i=0;i<edge.Length;i++)
        {
            int j=(i+1)%edge.Length;
            (i%4==0||i==5||i==9?light:shade).Sheet(bend,edge[i],edge[j]);
        }
        vaelenPilgrimMantleShade=EchoArtMesh("Narrow torn olive warlock mantle",shade);
        vaelenPilgrimMantleLight=EchoArtMesh("Threadbare mantle lit folds",light);
    }

    void BuildPilgrimLantern(Transform grip,Material bronze,Material leather,Material soot,Material steel,Material amber,Material hot)
    {
        var staff=EchoArtPivot(grip,"Pilgrim / Lantern staff",new Vector3(.010f,-.027f,.032f));
        EchoArtPiece(staff,"Weathered staff stave",new Vector3(0,.125f,0),new Vector3(.063f,1.853f,.062f),leather);
        EchoArtPiece(staff,"Tapered bronze staff-butt",new Vector3(0,-.761f,0),new Vector3(.076f,.172f,.073f),bronze,true);
        EchoArtPiece(staff,"Stave iron spine",new Vector3(0,.610f,.014f),new Vector3(.045f,.897f,.040f),soot);
        for(int q=0;q<6;q++)
        {
            var binding=EchoArtPiece(staff,"Grip cord wrap",new Vector3(0,-.123f+q*.040f,0),new Vector3(.078f,.024f,.079f),q%3==0?bronze:soot);
            binding.localRotation=Quaternion.Euler(12,12*q,-10);
        }
        // Both the fingers and the shaft are in the wrist's staff frame, remaining
        // visibly closed around the grip even when the thrust pose levels the staff.
        EchoArtPiece(staff,"Staff-hand leather palm",new Vector3(.042f,-.001f,.002f),new Vector3(.069f,.112f,.104f),leather);
        EchoArtPiece(staff,"Staff-hand iron knuckles",new Vector3(.048f,.007f,-.038f),new Vector3(.070f,.092f,.036f),steel);
        for(int i=0;i<3;i++)
        {
            var finger=EchoArtPiece(staff,"Closed plated staff fingers",new Vector3(.003f,.031f-i*.028f,.047f),
                new Vector3(.091f,.024f,.041f),i==1?steel:soot);
            finger.localRotation=Quaternion.Euler(0,-i*7,0);
        }
        EchoArtPiece(staff,"Crossed gauntlet thumb",new Vector3(-.027f,.049f,-.019f),new Vector3(.044f,.075f,.041f),steel)
            .localRotation=Quaternion.Euler(-26,13,26);

        EchoArtPiece(staff,"Open bronze lantern saddle",new Vector3(0,1.018f,0),new Vector3(.181f,.080f,.155f),bronze);
        EchoArtPiece(staff,"Amber glass and floating wick",new Vector3(0,1.148f,0),new Vector3(.126f,.186f,.114f),amber,true);
        EchoArtPiece(staff,"Warm lantern heart",new Vector3(0,1.159f,.051f),new Vector3(.046f,.096f,.036f),hot,true);
        for(int j=0;j<6;j++)
        {
            float a=j*Mathf.PI/3;
            var low=new Vector3(Mathf.Cos(a)*.075f,1.034f,Mathf.Sin(a)*.075f);
            var rim=new Vector3(Mathf.Cos(a)*.105f,1.151f,Mathf.Sin(a)*.105f);
            var high=new Vector3(Mathf.Cos(a)*.061f,1.278f,Mathf.Sin(a)*.061f);
            EchoArtLink(EchoArtPiece(staff,"Lower lantern cage rib",Vector3.zero,Vector3.one,bronze),low,rim,.020f,.020f);
            EchoArtLink(EchoArtPiece(staff,"Upper lantern cage rib",Vector3.zero,Vector3.one,soot),rim,high,.021f,.021f);
        }
        EchoArtPiece(staff,"Lantern crown",new Vector3(0,1.283f,0),new Vector3(.143f,.047f,.146f),bronze);
        EchoArtPiece(staff,"Bent lantern finial",new Vector3(.021f,1.331f,-.013f),new Vector3(.033f,.071f,.033f),soot,true)
            .localRotation=Quaternion.Euler(0,0,20);
    }

    static void ShadePilgrimWithLantern(Vector3 position,float strength)
    {
        Shader.SetGlobalVector(pilgrimFirePosition,new Vector4(position.x,position.y,position.z,strength));
    }
 }
}
