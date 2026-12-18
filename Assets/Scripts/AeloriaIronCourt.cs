using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    Transform ironCast,ironLens,ironValve;
    readonly Transform[] ironViews=new Transform[4];
    void BuildIronCourt(){
        var scholar=new GameObject("East Lookout / Scholar Mira").AddComponent<SpriteRenderer>();
        scholar.transform.SetParent(veridiaIronDockRoot,false);
        scholar.transform.position=IronScholar-Vector3.up*.1f;
        scholar.sprite=FrontierSprite(17,0,0);scholar.color=new Color(.76f,.98f,1);
        scholar.transform.localScale=Vector3.one*1.13f;
        brassCast.Add(scholar);ironCast=scholar.transform;
        var b=new SolvathMesh();
        var foot=UpperLocal(319,44);
        AncientSpire(IronDockFloor+foot+Vector3.back*3,.98f,true);
        VeridiaCollider("Furnace plinth",foot+Vector3.up, new Vector3(4,2,4));
        b.Tube(ViIron,ViRim,foot,foot+Vector3.up*2.2f,3,2,10);
        b.Tube(ViIron,ViSteel,foot+Vector3.up*2,foot+Vector3.up*21,1.74f,.46f,10);
        for(int i=0;i<8;i++){
            var axis=Quaternion.Euler(0,i*45,0)*Vector3.forward;
            var a=foot+axis*2.7f;
            b.Tube(ViCopper,ViRim,a,a+Vector3.up*8,.31f,.23f,6);
            b.Tube(ViCopper,ViRim,a+Vector3.up*8,foot+axis*.93f+Vector3.up*14,.23f,.10f,6);
            b.Gem(ViAmber,ViHeat,a+Vector3.up*8,new Vector3(.28f,.55f,.28f));
        }
        for(int j=1;j<=4;j++){
            var at=foot+Vector3.up*(j*4);
            b.Tube(ViCopper,ViRim,at,at+Vector3.up*.29f,3.4f-j*.37f,3.4f-j*.37f,12);
        }
        for(int n=0;n<48;n++){
            var q=Quaternion.Euler(0,7.5f*n,0);
            b.Box(n%3==0?ViAmber:ViRim,UpperLocal(319,57,.052f)+q*Vector3.forward*10,new Vector3(.97f,.018f,.21f),q);
        }
        var tablet=UpperLocal(274,49);
        b.Box(ViStone,tablet+Vector3.up*.7f,new Vector3(1.3f,1.4f,.4f),Quaternion.identity);
        for(int i=-2;i<=2;i++)b.Box(ViTeal,tablet+new Vector3(i*.19f,.84f,.21f),new Vector3(.07f,.74f-Mathf.Abs(i)*.18f,.05f),Quaternion.identity);
        var wheel=UpperLocal(341,61);
        b.Tube(ViIron,ViCopper,wheel,wheel+Vector3.up*.9f,.42f,.32f,8);
        b.Tube(ViRim,ViCopper,wheel+Vector3.up*.9f,wheel+Vector3.up*1.06f,.65f,.65f,8);
        var lamp=UpperLocal(274,141);
        b.Tube(ViIron,ViCopper,lamp,lamp+Vector3.up*.48f,.39f,.36f,6);
        VeridiaRender("Iron-Spire / furnace court and salvage",b);
        FoundrySign("IRON-SPIRE",UpperLocal(315,46,2),0,.082f,UpperApexY);
        ironValve=ActorPiece(veridiaIronDockRoot,PrimitiveType.Sphere,wheel+Vector3.up*1.2f,Vector3.one*.39f,ember,true);
        ironLens=ActorPiece(veridiaIronDockRoot,PrimitiveType.Sphere,lamp+Vector3.up*.83f,Vector3.one*.63f,rootGlow,true);
        for(int state=0;state<4;state++){
            b=new SolvathMesh();
            int light=state==1?ViHeat:state==2?ViTeal:state==3?ViSteel:ViAmber;
            for(int j=0;j<8;j++){
                var radial=Quaternion.Euler(0,45*j,0)*Vector3.forward;
                var top=foot+Vector3.up*(state==3?4:10);
                b.Gem(light,light,top+radial*2,new Vector3(.25f,state==3?.3f:1.3f,.25f));
                if(state==1){
                    var sun=foot+new Vector3(0,21,1.25f);
                    var ray=Quaternion.Euler(0,0,j*45)*Vector3.up;
                    b.Tube(ViHeat,ViAmber,sun+ray*1.5f,sun+ray*3.5f,.21f,.04f,6);
                    b.Gem(ViHeat,ViAmber,sun+ray*1.1f,Vector3.one*.78f);
                }else if(state==2){
                    var root=foot+radial*2;
                    for(int k=1;k<=6;k++){
                        var tip=foot+Quaternion.Euler(0,k*19,0)*radial*(2.8f+.18f*k)+Vector3.up*(k*2.6f);
                        b.Tube(ViVerdigris,ViTeal,root,tip,.52f,.38f,6);
                        b.Gem(ViVerdigris,ViTeal,tip+radial*.6f,new Vector3(1.2f,.65f,1.4f));root=tip;
                    }
                }else if(state==3){
                    b.Box(ViIron,foot+radial*4+Vector3.up*(6+j),Vector3.one*.82f,Quaternion.Euler(j*31,27,33));
                }
            }
            ironViews[state]=VeridiaRender("Iron-Spire / "+(IronEnding)state,b);
        }
        RefreshIronCourt();
    }
    void RefreshIronCourt(){
        if(!ironCast)return;
        ironCast.gameObject.SetActive(IronOpen);
        ironLens.gameObject.SetActive(IronOpen&&iron.nia<2);
        ironValve.gameObject.SetActive(IronOpen&&iron.iri<2);
        for(int i=0;i<ironViews.Length;i++)ironViews[i].gameObject.SetActive(i==(int)iron.ending);
    }
 }
}
