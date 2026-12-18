using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    static readonly Color objectiveGold=new(1,.83f,.49f), objectiveShade=new(.060f,.039f,.083f,.96f);
    readonly struct StoryWaypoint {
        internal readonly Vector3 Position;
        internal readonly string Name;
        internal StoryWaypoint(Vector3 position,string name){Position=position;Name=name;}
    }
    bool TryStoryWaypoint(Vector3 here,out StoryWaypoint waypoint){
        waypoint=default;
        if(!sessionStarted||InBossPractice||meridianArena==4)return false;
        if(InArcOneRootwarden(here)){
            waypoint=arcOne.rootwarden?new StoryWaypoint(RootwardenDoor,"Descend to the Underkeep"):
                new StoryWaypoint(wardBoss?.root?wardBoss.root.position:RootwardenFloor,"Defeat the Rootwarden");return true;
        }
        if(InArcOneUnderkeep(here)){
            waypoint=arcOne.nightweft?new StoryWaypoint(UnderkeepFloor+new Vector3(0,.13f,19),"Leave for the wind-skiff dock"):
                arcOne.threadwidow?new StoryWaypoint(arcOneSpiderLootAt,"Recover the Nightweft Grimoire"):
                new StoryWaypoint(arcOneSpider?.root?arcOneSpider.root.position:UnderkeepFloor,"Defeat the Threadwidow");
            return true;
        }
        if(InVeridiaApproach(here)){
            if(!arcOne.veridiaUnlocked)return false;
            if(arcOne.brassRoute>=4){
                if(TryApexWaypoint(here,out waypoint))return true;
                if((arcOne.brassEvidence&2)!=0)return false;
                waypoint=InFoundryRing(here)?new StoryWaypoint(IronDockFloor+ringBypassAt,"Inspect the relief bypass"):
                    new StoryWaypoint(FoundryRingEntry,"Enter the Foundry Ring");return true;
            }
            if((arcOne.brassEvidence&1)!=0){
                bool directorate=arcOne.brassRoute==2;
                waypoint=directorate?new StoryWaypoint(BrassForeman,"Take the manifest to the Foreman"):
                    new StoryWaypoint(BrassMarrow,"Take the manifest to Marrow");return true;
            }
            waypoint=arcOne.brassRoute>=2?new StoryWaypoint(BrassLedger,"Find the Soul-Stoking manifest"):
                new StoryWaypoint(BrassKaelen,"Speak to Inspector Kaelen");
            return true;
        }
        if(stage==0){waypoint=new StoryWaypoint(SurfaceMeridian(Core),"Wake the broken core");return true;}
        if(!echo.IsResolved){
            if(echo.stage==AeloriaEcho.Stage.FirstEncounter||stage<2)
                waypoint=new StoryWaypoint(rival?.root?rival.root.position:SurfaceMeridian(new Vector3(0,0,17)),"Face Vaelen in Ashward");
            else if(echo.stage==AeloriaEcho.Stage.AwaitingChoice)
                waypoint=new StoryWaypoint(rival?.root?rival.root.position:SurfaceMeridian(SolvathReturnArena),"Decide Vaelen's fate");
            else
                waypoint=new StoryWaypoint(echo.stage==AeloriaEcho.Stage.ReturnEncounter&&rival?.root?rival.root.position:SurfaceMeridian(SolvathReturnArena),"Follow the Pilgrim Road to Vaelen");
            return true;
        }
        if(rootFate==0){waypoint=new StoryWaypoint(SurfaceMeridian(RootCourt),"Decide what to do with the Root-Spire");return true;}
        if(!ArcOneFinished){
            waypoint=new StoryWaypoint(SurfaceMeridian(RootCourt),arcOne.rootwarden?"Enter the Underkeep":"Enter the Rootwarden's chamber");
            return true;
        }
        waypoint=new StoryWaypoint(SurfaceMeridian(Dock),arcOne.endingSeen?"Board the wind-skiff to Veridia":"Return to the wind-skiff dock");
        return true;
    }

    void DrawStoryDiamond(Vector2 center,int radius){
        for(int y=-radius;y<=radius;y++){
            float half=radius-Mathf.Abs(y);
            AelFill(center.x-half-1,center.y+y-1,half*2+3,3,objectiveShade);
        }
        for(int y=-radius+2;y<=radius-2;y++){
            float half=radius-2-Mathf.Abs(y);
            AelFill(center.x-half,center.y+y,half*2+1,1,objectiveGold);
        }
        AelFill(center.x-1,center.y-1,3,3,aelBlack);
    }

    static Vector2 StoryMarkerInset(Rect box,Vector2 position){
        var delta=position-box.center;
        float halfW=box.width*.5f,halfH=box.height*.5f;
        float factor=Mathf.Max(Mathf.Abs(delta.x)/halfW,Mathf.Abs(delta.y)/halfH);
        return factor>1?box.center+delta/factor:position;
    }

    void DrawStoryChartMarker(Rect picture,Rect view,Vector3 viewer,int radius){
        if(!TryStoryWaypoint(viewer,out var point))return;
        var map=MiniScreenPoint(picture,view,MiniXZ(point.Position));
        if((map-picture.center).sqrMagnitude<16*16)return;
        var inset=new Rect(picture.x+radius+3,picture.y+radius+3,picture.width-2*(radius+3),picture.height-2*(radius+3));
        DrawStoryDiamond(StoryMarkerInset(inset,map),radius);
    }

    void DrawStoryWaypointHud(){
        if(!walker||!storyCamera)return;
        Vector3 here=walker.position;
        bool indoors=InAeloriaHouseInterior(here);
        if(!TryStoryWaypoint(AeloriaHouseSavePosition(here),out var point))return;
        float distance=FlatDistance(AeloriaHouseSavePosition(here),point.Position);
        const float x=22,y=22,w=280;
        AelHudPlate(x,y,w,54,objectiveGold);
        DrawStoryDiamond(new Vector2(x+15,y+14),6);
        AelLabel(x+29,y+3,w-42,20,"STORY OBJECTIVE",11,objectiveGold,true);
        AelLabel(x+10,y+23,w-56,26,indoors?"Return outside to continue":point.Name,13,aelBone,true);
        if(!indoors)AelLabel(x+w-52,y+23,44,26,Mathf.RoundToInt(distance)+" m",11,aelDull,false,TextAnchor.MiddleRight);
        if(indoors||distance<1.8f)return;
        var viewport=storyCamera.WorldToViewportPoint(point.Position+Vector3.up*2.1f);
        float px=viewport.x,py=1f-viewport.y;
        if(viewport.z<=0){
            var local=storyCamera.transform.InverseTransformPoint(point.Position);
            px=local.x<0?.02f:.98f;py=.45f;
        }
        var safe=new Rect(44,89,aelW-88,aelH-234);
        var pos=StoryMarkerInset(safe,new Vector2(px*aelW,py*aelH));
        if(pos.x>aelW-293&&pos.y<318)pos.y=318;
        DrawStoryDiamond(pos,8);
    }
 }
}