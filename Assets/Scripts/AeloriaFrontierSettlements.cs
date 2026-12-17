using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    [Serializable] sealed class FrontierChronicle {
        public int bells, supplies, discoveries, rewards;
    }
    enum FrontierAct { Guide, Meal, Bell, Supply, ReturnSupplies, Monument, Beacon, FarRite }
    sealed class FrontierNode {
        public Vector3 point; public FrontierAct act; public int id; public string name,line;
        public SpriteRenderer person; public Vector3 center; public int portrait; public Transform prop;
    }
    sealed class FrontierGlow {
        public Transform rune; public int bit; public Vector3 home;
    }
    readonly List<FrontierNode> frontierNodes=new();
    readonly List<FrontierGlow> frontierGlows=new();
    readonly List<Transform> frontierNameBoards=new();
    readonly Dictionary<int,Sprite> frontierCels=new();
    static readonly string[] frontierTowns={"Thorncross","Reedhaven","Cairnwatch","Icefall Reach","Marlwater","Emberwake"};
    FrontierChronicle frontier=new();
    Func<float,float,float> frontierFloor;

    void LoadSolvathFrontier(FrontierChronicle prior){
        frontier=prior??new FrontierChronicle();
        frontier.bells=Mathf.Clamp(frontier.bells,0,3);
        frontier.supplies&=7;frontier.discoveries&=255;frontier.rewards&=63;
        RefreshFrontierGlows(0);
    }
    Vector3 FrontierPoint(Vector3 origin,float x,float z,float lift=0){
        x+=origin.x;z+=origin.z;
        return new Vector3(x,(frontierFloor!=null?frontierFloor(x,z):origin.y)+lift,z);
    }
    void FrontierNodeAt(Vector3 at,FrontierAct act,int id,string title,string line){
        frontierNodes.Add(new FrontierNode{point=at,center=at,act=act,id=id,name=title,line=line});
    }
    void FrontierFolkAt(Vector3 at,FrontierAct act,int id,string title,string line,int portrait){
        var pet=SolObject("Frontier resident / "+title).AddComponent<SpriteRenderer>();
        pet.transform.position=at;pet.sprite=FrontierSprite(portrait,0,0);
        frontierNodes.Add(new FrontierNode{point=at,center=at,act=act,id=id,name=title,line=line,person=pet,portrait=portrait});
    }
    Sprite FrontierSprite(int portrait,int view,int frame){
        int k=TownCell(Mathf.Clamp(portrait,0,TownOutfits-1),view,frame);
        if(frontierCels.TryGetValue(k,out var art))return art;
        var atlas=civicPeopleRenderer?civicPeopleRenderer.sharedMaterial.GetTexture("_BaseMap") as Texture2D:null;
        if(!atlas)return null;
        float x=k%TownColumns*TownTileW,y=k/TownColumns*TownTileH;
        art=Sprite.Create(atlas,new Rect(x,y,TownTileW,TownTileH),new Vector2(.5f,1-(TownGround+.25f)/TownTileH),36,0,SpriteMeshType.FullRect,Vector4.zero,false);
        art.name="Frontier traveler cel "+k;frontierCels[k]=art;solvathResources.Add(art);
        return art;
    }
    void BuildSolvathFrontierSettlements(Vector3[] anchors,Func<float,float,float> ground){
        if(anchors==null||anchors.Length<3||ground==null)return;
        frontierFloor=ground;frontierNodes.Clear();frontierGlows.Clear();frontierCels.Clear();frontierNameBoards.Clear();
        for(int i=0;i<Mathf.Min(anchors.Length,frontierTowns.Length);i++){
            var center=FrontierPoint(anchors[i],0,0);
            var buildings=new SolvathMesh();
            int style=i%3, dark=style==0?55:style==1?62:54, light=style==0?56:style==1?61:55, slate=style==0?60:style==1?64:65;
            FrontierCabin(buildings,FrontierPoint(center,-11,7),i==0?7:8,i==1?10:6,3.4f+style*.48f,dark,light,slate,12+i*24);
            FrontierCabin(buildings,FrontierPoint(center,13,5),i==2?6:7,7,4f+style*.26f,light,dark,slate,-18+i*15);
            FrontierCabin(buildings,FrontierPoint(center,6,-14),i==0?6:9,i==1?6:8,3.2f+style*.51f,dark,light,slate,41-i*24);
            if(i==2)FrontierCabin(buildings,FrontierPoint(center,-10,-12),5,6,7.2f,54,55,64,0);
            VaryFrontierSquare(buildings,center,style);
            SolRender("Frontier settlement / "+frontierTowns[i],buildings);
            var marker=FrontierPoint(center,1,-6);
            var nameBoard=SolObject(frontierTowns[i]);
            nameBoard.transform.position=marker+Vector3.up*1.57f;
            var label=nameBoard.AddComponent<TextMesh>();label.text=frontierTowns[i];label.fontSize=52;label.characterSize=.083f;
            frontierNameBoards.Add(nameBoard.transform);label.anchor=TextAnchor.MiddleCenter;label.color=new Color(.91f,.81f,.59f);
        }
        BuildWhitebarkFrontier(anchors[0]);BuildStillwaterFrontier(anchors[1]);BuildCairnwardFrontier(anchors[2]);
        for(int i=3;i<Mathf.Min(anchors.Length,frontierTowns.Length);i++)BuildFarFrontier(anchors[i],i);
    }
    void FrontierCabin(SolvathMesh b,Vector3 p,float w,float d,float h,int dark,int light,int slate,float yaw){
        var r=Quaternion.Euler(0,yaw,0);
        Vector3 A(float x,float y,float z)=>p+r*new Vector3(x,y,z);
        int seed=Mathf.Abs(Mathf.RoundToInt(p.x*17+p.z*31));
        HouseUse use=seed%9==0?HouseUse.Inn:seed%7==0?HouseUse.Workshop:HouseUse.Residence;
        string title=use==HouseUse.Inn?"Frontier inn":use==HouseUse.Workshop?"Frontier workshop":"Frontier cottage";
        RegisterAeloriaHouse(A(0,0,-d*.5f-.07f),r*Vector3.back,new Vector2(w,d),title,use,seed);
        b.Box(HouseSurface(seed,slate%6),p+Vector3.up*(h*.5f-.25f),new Vector3(w,h+.52f,d),r);
        b.Box(light,p+Vector3.up*.36f,new Vector3(w+.21f,.77f,d+.20f),r);
        float x=w*.5f+.36f,z=d*.5f+.27f, peak=h+Mathf.Min(3,w*.33f);
        b.Quad(slate,A(-x,h,-z),A(0,peak,-z),A(0,peak,z),A(-x,h,z));
        b.Quad(slate-1,A(0,peak,-z),A(x,h,-z),A(x,h,z),A(0,peak,z));
        b.Face(light,A(-x,h,-z+.15f),A(x,h,-z+.15f),A(0,peak,-z+.15f));
        b.Face(dark,A(x,h,z-.15f),A(-x,h,z-.15f),A(0,peak,z-.15f));
        for(int side=-1;side<=1;side+=2){
            float j=side*w*.29f;
            b.Box(6,A(j,1.98f,-d*.5f-.021f),new Vector3(.93f,1.45f,.065f),r);
            b.Box(74,A(j,2.01f,-d*.5f-.062f),new Vector3(.51f,1.03f,.044f),r);
            b.Box(29,A(j,2.06f,-d*.5f-.10f),new Vector3(.07f,1.19f,.04f),r);
            b.Box(69,A(j+side*.62f,1.99f,-d*.5f-.094f),new Vector3(.29f,1.61f,.077f),r);
        }
        b.Box(7,A(0,1.21f,-d*.5f-.014f),new Vector3(1.26f,2.32f,.071f),r);
        b.Box(light,A(0,2.46f,-d*.5f-.09f),new Vector3(1.89f,.25f,.24f),r);
        b.Box(dark,A(w*.29f,h+.35f,d*.17f),new Vector3(.92f,1.83f,.87f),r);
        var solid=SolObject("Frontier home collision");
        solid.transform.SetPositionAndRotation(p+Vector3.up*(h*.5f),r);
        solid.AddComponent<BoxCollider>().size=new Vector3(w,h+.32f,d);
    }
    void VaryFrontierSquare(SolvathMesh b,Vector3 p,int kind){
        for(int i=0;i<17;i++){
            float a=i*2.399963f,v=2.5f+i*.36f;
            var at=FrontierPoint(p,Mathf.Sin(a)*v,Mathf.Cos(a)*v,.048f);
            b.Box(i%4==0?59:53,at,new Vector3(.58f+(i%3)*.16f,.093f,.71f),Quaternion.Euler(0,i*21,0));
        }
        for(int i=0;i<5;i++){
            var at=FrontierPoint(p,-6.2f+i*2.7f,-8.2f+(i%2)*.89f);
            b.Box(68,at+Vector3.up*.54f,new Vector3(.16f,1.10f,.18f),Quaternion.identity);
            b.Box(69,at+Vector3.up*1.13f,new Vector3(.44f,.31f,.41f),Quaternion.identity);
            b.Box(74,at+Vector3.up*1.13f,new Vector3(.32f,.16f,.43f),Quaternion.identity);
        }
        if(kind==0){
            for(int n=0;n<5;n++)b.Box(23,FrontierPoint(p,-9,-6+n*.8f,.44f),new Vector3(2.2f,.46f,.52f),Quaternion.Euler(0,12,0));
        }else if(kind==1){
            for(int n=0;n<4;n++)b.Tube(68,70,FrontierPoint(p,8,-6+n*.65f,.44f),FrontierPoint(p,10.5f,-5.6f+n*.65f,.61f),.122f,.101f,5);
        }else{
            b.Tube(54,55,FrontierPoint(p,-2,6,.1f),FrontierPoint(p,-2,6,3.9f),1.30f,.71f,5);
            b.Gem(66,74,FrontierPoint(p,-2,6,4.28f),new Vector3(.49f,.61f,.47f));
        }
    }
    void BuildWhitebarkFrontier(Vector3 town){
        FrontierFolkAt(FrontierPoint(town,-4,-1),FrontierAct.Guide,0,"Bellwright Alis",
            "Three bells call our riders home. The song is carved on the old stone; the hill carries its answer.",5);
        FrontierFolkAt(FrontierPoint(town,4,-4),FrontierAct.Meal,0,"Mara at the bakefire",
            "Oak bread and a bowl of broth. Pay if you need the meal, not just the company.",6);
        FrontierFolkAt(FrontierPoint(town,7,2),FrontierAct.Guide,0,"Fen and her wooden horse",
            "I carved this horse from a hinge. It can gallop all the way to the bending road.",24);
        var altar=FrontierPoint(town,0,7);
        var props=new SolvathMesh();
        props.Tube(55,54,altar,altar+Vector3.up*1.43f,.64f,.46f,6);
        props.Gem(69,65,altar+Vector3.up*1.29f,new Vector3(.37f,.48f,.29f));
        FrontierNodeAt(altar,FrontierAct.Monument,0,"Thorncross songstone",
            "Carved in three bands: wound ROOT, passing RIVER, waking STAR. Ring them in the order the stone names them.");
        var offsets=new[]{new Vector2(-5,5),new Vector2(5,6.5f),new Vector2(0,12)};
        var names=new[]{"Root Bell","River Bell","Star Bell"};
        for(int i=0;i<3;i++){
            var q=FrontierPoint(town,offsets[i].x,offsets[i].y);
            props.Tube(68,70,q+Vector3.left*.63f,q+Vector3.left*.63f+Vector3.up*2.34f,.115f,.105f,5);
            props.Tube(68,70,q+Vector3.right*.63f,q+Vector3.right*.63f+Vector3.up*2.34f,.115f,.105f,5);
            props.Box(69,q+Vector3.up*2.45f,new Vector3(1.51f,.21f,.22f),Quaternion.identity);
            props.Tube(23+i,24+i,q+Vector3.up*1.57f,q+Vector3.up*2.14f,.36f,.16f,7);
            FrontierNodeAt(q,FrontierAct.Bell,i,names[i],"");
        }
        FrontGlow(FrontierPoint(town,0,7,2.04f),1);
        SolRender("Thorncross / the three bells",props);
    }
    void BuildStillwaterFrontier(Vector3 town){
        FrontierFolkAt(FrontierPoint(town,-4,-1),FrontierAct.ReturnSupplies,1,"Ferry keeper Iset",
            "Our ropes went down in the last storm. Look by the tipped cart, the south rail, and the stack of wet reeds.",11);
        FrontierFolkAt(FrontierPoint(town,4,-3),FrontierAct.Meal,1,"Ren of the shared kettle",
            "No ferries until the rope dries. Have a bowl while the weir does the waiting.",15);
        FrontierFolkAt(FrontierPoint(town,7,1),FrontierAct.Guide,1,"Edda the reed weaver",
            "We fold our reed boats with eight knots. A ninth would tell the water we'd decided not to come home.",23);
        var pieces=new[]{new Vector2(-11,-6),new Vector2(10,-12),new Vector2(9,12)};
        for(int i=0;i<pieces.Length;i++){
            var p=FrontierPoint(town,pieces[i].x,pieces[i].y);
            var b=new SolvathMesh();
            b.Box(68,p+Vector3.up*.37f,new Vector3(.97f,.72f,.69f),Quaternion.Euler(0,12+i*29,0));
            b.Tube(23,26,p+Vector3.up*.78f+Vector3.left*.19f,p+Vector3.up*.78f+Vector3.right*.17f,.21f,.19f,8);
            b.Box(70,p+Vector3.up*.14f+Vector3.right*.48f,new Vector3(.12f,.42f,1.03f),Quaternion.Euler(13,77,24));
            FrontierNodeAt(p,FrontierAct.Supply,i,"Storm-tossed rope bundle","");
            frontierNodes[frontierNodes.Count-1].prop=SolRender("Reedhaven / rope and torn cargo",b);
        }
        var marker=FrontierPoint(town,-5,8);
        var m=new SolvathMesh();
        m.Box(54,marker+Vector3.up*.59f,new Vector3(.96f,1.28f,.47f),Quaternion.identity);
        m.Gem(67,69,marker+Vector3.up*1.35f,new Vector3(.39f,.33f,.19f));
        SolRender("Reedhaven / former ferry steps",m);
        FrontierNodeAt(marker,FrontierAct.Monument,1,"Half-drowned ferry charter",
            "Every family here is named in the ferry charter, including those who could never pay the toll.");
        FrontGlow(FrontierPoint(town,-5,8,1.91f),2);
    }
    void BuildCairnwardFrontier(Vector3 town){
        FrontierFolkAt(FrontierPoint(town,-4,-1),FrontierAct.Guide,2,"Hospice keeper Levan",
            "The cairns are names, not graves. Read the three witnesses and you may light the fourth beacon.",21);
        FrontierFolkAt(FrontierPoint(town,4,-4),FrontierAct.Meal,2,"Perrin with the travelling pot",
            "A stranger told me this pass was empty. Then a widow left stew on the cairn for him every night.",13);
        FrontierFolkAt(FrontierPoint(town,7,1),FrontierAct.Guide,2,"Sella the star apprentice",
            "You can see the pass from the crown of the stone. Spend a little time up there if the sky is clear.",25);
        var b=new SolvathMesh();
        var stones=new[]{new Vector2(-9,11),new Vector2(0,13),new Vector2(11,10)};
        var names=new[]{"Witness of Flint","Witness of Reed","Witness of Rain"};
        var lines=new[]{"The first crossed barefoot so the cart horses could have the spare leather.",
            "The second left warm oil by the pass all winter. No one learned her name.",
            "The third followed the storm until it lost him. His children always kept a fourth lantern lit."};
        for(int i=0;i<3;i++){
            var q=FrontierPoint(town,stones[i].x,stones[i].y);
            b.Tube(54,56,q,q+Vector3.up*(2.15f+i*.33f),.84f,.45f,5);
            b.Gem(55,67,q+Vector3.up*(2.08f+i*.33f),new Vector3(.43f,.45f,.35f),i*1.13f);
            FrontierNodeAt(q,FrontierAct.Monument,2+i,names[i],lines[i]);
        }
        var peak=FrontierPoint(town,0,19);
        b.Tube(54,55,peak,peak+Vector3.up*4.2f,1.16f,.55f,7);
        b.Tube(54,67,peak+Vector3.up*4.1f,peak+Vector3.up*4.63f,.71f,.64f,7);
        FrontierNodeAt(peak+Vector3.forward*2,FrontierAct.Beacon,2,"The Fourth Beacon","");
        FrontGlow(peak+Vector3.up*4.86f,4);
        SolRender("Cairnwatch / the three witnesses and the Fourth Beacon",b);
    }
    void BuildFarFrontier(Vector3 town,int index){
        var guides=new[]{"Keeper Oris of the Lens","Hedda beneath the reeds","Senn of the wind mast"};
        var voices=new[]{
            "We set our windows facing the sun just once a year. If you want a seat at the gathering, first read the old polished prism.",
            "We were charcoal folk once. Now the flood takes the wood and repays us with reeds. Read the counting post before joining the water table.",
            "The wind pushes our waymarks flat. The apprentices set them up. Ask the carved mast what the knots are for."};
        var monuments=new[]{"Icefall sun prism","Marlwater counting post","Emberwake knot mast"};
        var stories=new[]{
            "No likeness is carved on the prism. The reach relied on sunlight rather than a king to count the day.",
            "The marsh settlers recorded rising water with a notch for each barn that moved uphill. The oldest notch is beneath your boot.",
            "One rider hung a bell where lost caravans could hear it. The surviving knots still name the passes."};
        var rites=new[]{"the prism gathering","the water-table toast","the travelers' lantern rite"};
        var rewards=new[]{
            "The prism catches the sky. The reach gives you three marks in polished blue glass.",
            "Marlwater shares the last of its birch ale. Three marks and a reed light for the road.",
            "The lantern bends west. Three guild marks are left beside the mast for a traveler."};
        int j=index-3;
        FrontierFolkAt(FrontierPoint(town,-4,-1),FrontierAct.Guide,index,guides[j],voices[j],j==0?4:j==1?20:17);
        FrontierFolkAt(FrontierPoint(town,4,-3),FrontierAct.Meal,index,new[]{"Stewkeeper Nara","Miller Rook","Dena the cart baker"}[j],
            "There's enough to go around. Watch the weather when you leave.",j==0?6:15);
        FrontierFolkAt(FrontierPoint(town,7,1),FrontierAct.Guide,index,new[]{"Lens apprentice Iona","Reedcutter Nessa","Orren of the salt road"}[j],
            new[]{"Sometimes the prism throws the color of rain before any cloud appears.","We weave two colors in a basket: one for the flood, one for the harvest.","Follow the upright stones, not the tracks under them. The sand remembers older roads."}[j],j==0?25:j==1?22:14);
        var b=new SolvathMesh();var q=FrontierPoint(town,-6,10);
        if(j==0){
            b.Tube(54,55,q,q+Vector3.up*2f,.90f,.58f,6);
            b.Gem(66,67,q+Vector3.up*2.55f,new Vector3(.91f,1.28f,.70f),-.23f);
        }else if(j==1){
            b.Tube(68,70,q,q+Vector3.up*4.10f,.51f,.24f,6);
            for(int i=0;i<6;i++)b.Box(i%2==0?23:26,q+new Vector3(.08f,.57f+.42f*i,-.41f+i*.019f),new Vector3(.74f,.12f,.13f),Quaternion.Euler(0,i*8,0));
        }else{
            b.Tube(68,75,q,q+Vector3.up*5.78f,.43f,.20f,7);
            b.Box(69,q+Vector3.up*4.54f,new Vector3(2.3f,.27f,.21f),Quaternion.Euler(0,29,0));
            b.Tube(24,26,q+new Vector3(.91f,3.87f,0),q+new Vector3(.91f,4.36f,0),.31f,.13f,7);
        }
        SolRender(frontierTowns[index]+" / witness monument",b);
        FrontierNodeAt(q,FrontierAct.Monument,2+index,monuments[j],stories[j]);
        FrontierNodeAt(FrontierPoint(town,0,7),FrontierAct.FarRite,index,rites[j],rewards[j]);
        FrontGlow(FrontierPoint(town,0,7,1.44f),1<<index);
    }

    void FrontGlow(Vector3 point,int bit){
        var light=new SolvathMesh();
        light.Gem(25,26,point,new Vector3(.31f,.45f,.30f));
        var item=SolRender("Frontier ritual / glimmer",light);
        frontierGlows.Add(new FrontierGlow{rune=item,home=point,bit=bit});
        item.gameObject.SetActive(false);
    }
    void RefreshFrontierGlows(float t){
        foreach(var glow in frontierGlows) if(glow.rune){
            bool on=(frontier.rewards&glow.bit)!=0;
            if(glow.rune.gameObject.activeSelf!=on)glow.rune.gameObject.SetActive(on);
            if(on)glow.rune.position=Vector3.up*(.095f*Mathf.Sin(t*2.75f+glow.bit));
        }
        foreach(var node in frontierNodes)
            if(node.act==FrontierAct.Supply&&node.prop)node.prop.gameObject.SetActive((frontier.supplies&(1<<node.id))==0);
    }
    void TickSolvathFrontierSettlements(float time){
        if(!walker||!storyCamera)return;
        Vector3 eye=storyCamera.transform.position;
        foreach(var sign in frontierNameBoards)if(sign){
            var away=sign.position-eye;away.y=0;
            if(away.sqrMagnitude<76*76&&away.sqrMagnitude>.01f)sign.rotation=Quaternion.LookRotation(away);
        }
        for(int i=0;i<frontierNodes.Count;i++){
            var n=frontierNodes[i];if(!n.person)continue;
            bool nearby=(walker.position-n.center).sqrMagnitude<140*140;
            if(n.person.enabled!=nearby)n.person.enabled=nearby;
            if(!nearby)continue;
            // Residents keep to small clear walks rather than moving through cabins or drifting off the pad.
            float k=(time*.53f+i*.817f)%2f;
            float pace=Mathf.PingPong(k,1)*3f-1.5f;
            bool forward=k<1f;
            float heading=(i*1.91f)%6.28f;
            Vector2 axis=new(Mathf.Cos(heading),Mathf.Sin(heading));
            if((walker.position-n.center).sqrMagnitude>3.0f)
                n.point=FrontierPoint(n.center,axis.x*pace,axis.y*pace,.018f);
            n.person.transform.position=n.point;
            Vector3 towards=eye-n.point;towards.y=0;
            if(towards.sqrMagnitude>.001f)n.person.transform.rotation=Quaternion.LookRotation(-towards);
            bool standing=(walker.position-n.point).sqrMagnitude<5.4f;
            int view=TownView(standing?new Vector2(towards.x,towards.z):(forward?axis:-axis),new Vector2(towards.x,towards.z),out bool flip);
            n.person.flipX=flip;
            n.person.sprite=FrontierSprite(n.portrait,view,standing?0:1+(int)(time*8.5f+i)%8);
        }
        RefreshFrontierGlows(time);
    }

    bool TrySolvathFrontierSettlementContext(Vector3 p,bool pressed){
        FrontierNode hit=null;float best=2.55f*2.55f;
        foreach(var n in frontierNodes){
            if(n.act==FrontierAct.Supply&&(frontier.supplies&(1<<n.id))!=0)continue;
            float d=(n.point-p).sqrMagnitude;
            if(d>=best)continue;
            hit=n;best=d;
        }
        if(hit==null)return false;
        nearbyText=InteractHint(FrontierPrompt(hit));
        if(pressed)UseSolvathFrontierNode(hit);
        return true;
    }
    string FrontierPrompt(FrontierNode n)=>n.act switch {
        FrontierAct.Meal=>hp<99&&civic.marks>0?"Buy stew from "+n.name+" (1 guild mark)":"Talk to "+n.name,
        FrontierAct.Bell=>"Ring the "+n.name,
        FrontierAct.Supply=>"Recover the "+n.name.ToLowerInvariant(),
        FrontierAct.Monument=>"Read the "+n.name,
        FrontierAct.FarRite=>"Attend "+n.name,
        FrontierAct.Beacon=>(frontier.rewards&4)==0?"Light "+n.name:"Read "+n.name,
        _=>"Talk to "+n.name
    };
    void FrontierAward(int bit,int marks,string text){
        if((frontier.rewards&bit)==0){
            frontier.rewards|=bit;
            civic.marks=Mathf.Min(99,civic.marks+marks);
            AeloriaMenuSound(true);
        }
        RefreshFrontierGlows(Time.unscaledTime);
        StoryNote(text);
    }
    void UseSolvathFrontierNode(FrontierNode n){
        switch(n.act){
            case FrontierAct.Meal:
                if(hp<99&&civic.marks>0){
                    civic.marks--;hp=Mathf.Min(100,hp+23);
                    StoryNote("Warm stew restores health. One guild mark spent.");
                }else StoryNote(n.line);
                break;
            case FrontierAct.Bell:
                if((frontier.rewards&1)!=0){StoryNote("The bells carry the completed song toward the west road.");break;}
                if(n.id==frontier.bells)frontier.bells++;
                else frontier.bells=n.id==0?1:0;
                if(frontier.bells==3)FrontierAward(1,3,"Thorncross answers. The bellwright leaves three guild marks. The ridge is lit.");
                else {
                    AeloriaMenuSound(false);
                    StoryNote(frontier.bells==0?"The note falls flat. The songstone has the order.":"The hill answers: "+frontier.bells+" of three notes.");
                }
                break;
            case FrontierAct.Supply:
                frontier.supplies|=1<<n.id;
                RefreshFrontierGlows(Time.unscaledTime);
                StoryNote("Recovered rope: "+((frontier.supplies&1)+((frontier.supplies>>1)&1)+((frontier.supplies>>2)&1))+" of three for Ferry keeper Iset.");
                break;
            case FrontierAct.ReturnSupplies:
                if((frontier.rewards&2)!=0)StoryNote("Iset thanks you. The ferry charter burns bright enough to read from the far bank.");
                else if(frontier.supplies==7)FrontierAward(2,4,"Ropes returned. Iset gives you four guild marks and lights the old ferry charter.");
                else StoryNote(n.line);
                break;
            case FrontierAct.Monument:
                frontier.discoveries|=1<<n.id;
                StoryNote(n.line);
                break;
            case FrontierAct.Beacon:
                if((frontier.discoveries&28)!=28){StoryNote("Three witness stones surround the beacon. Read their names before lighting it.");break;}
                if((frontier.rewards&4)==0){
                    hp=100;energy=100;
                    FrontierAward(4,3,"The Fourth Beacon shines. Cairnwatch offers hospitality and three guild marks.");
                }else StoryNote("The Fourth Beacon still shines. Levan has written the witnesses' names inside the lamp.");
                break;
            case FrontierAct.FarRite:
                if((frontier.rewards&(1<<n.id))!=0){StoryNote(n.line);break;}
                if((frontier.discoveries&(1<<(2+n.id)))==0){StoryNote("Start at the inscribed monument nearby. The hosts will wait.");break;}
                FrontierAward(1<<n.id,3,n.line);
                break;
            default:
                StoryNote(n.line);break;
        }
    }
 }
}
