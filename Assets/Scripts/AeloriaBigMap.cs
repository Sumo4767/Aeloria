using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const float AtlasMinWidth=56f;
        static readonly Rect atlasSolvath=new(-12440,-3600,13590,8400);
        static Rect AtlasVeridia=>new(IronDockFloor.x-105,IronDockFloor.z-115,360,265);
        Rect atlasLimits;
        Vector2 atlasCenter,atlasMouseDown,atlasDragAt;
        float atlasWidth;
        bool atlasDragging,atlasMoved;
        int atlasSelected=-1;
        string atlasNotice;
        MiniBuild atlasBuild;
        Texture2D atlasImage;
        Rect atlasImageBounds;
        int atlasStamp=-1;

        bool TickAeloriaBigMap(Keyboard keys)
        {
            if(screen==Screen.Map)
            {
                if(escapePressed||BoundDown(Binding.Map,keys))
                {
                    atlasDragging=false;
                    SetStoryScreen(Screen.Play);
                    return true;
                }
                if(keys!=null&&atlasWidth>0)
                {
                    var picture=new Rect(0,0,732,469);
                    var move=new Vector2((keys.leftArrowKey.isPressed?1:0)-(keys.rightArrowKey.isPressed?1:0),
                        (keys.upArrowKey.isPressed?1:0)-(keys.downArrowKey.isPressed?1:0));
                    if(move.sqrMagnitude>0)AtlasPan(picture,move.normalized*(460*Mathf.Min(Time.unscaledDeltaTime,.05f)));
                    if(keys.equalsKey.wasPressedThisFrame||keys.numpadPlusKey.wasPressedThisFrame)
                        AtlasZoom(picture,picture.center,1f/1.22f);
                    if(keys.minusKey.wasPressedThisFrame||keys.numpadMinusKey.wasPressedThisFrame)
                        AtlasZoom(picture,picture.center,1.22f);
                }
                return true;
            }
            if(screen!=Screen.Play||!sessionStarted||escapePressed||!BoundDown(Binding.Map,keys))return false;
            ResetAtlas(walker?walker.position:Home);
            SetStoryScreen(Screen.Map);
            return true;
        }

        void ResetAtlas(Vector3 position)
        {
            var p=MiniXZ(AeloriaHouseSavePosition(position));
            bool veridia=InVeridiaApproach(position);
            atlasLimits=veridia?AtlasVeridia:atlasSolvath;
            atlasCenter=p;
            atlasWidth=veridia?180:MiniSpan(MiniZone(p))*1.40f;
            atlasDragging=false;atlasMoved=false;atlasSelected=-1;atlasNotice=null;
        }

        // North is always up: world north increases as interface Y decreases.
        static Rect AtlasViewport(Vector2 center,float width,float aspect)
        {
            float height=width/aspect;
            return new Rect(center.x-width*.5f,center.y-height*.5f,width,height);
        }
        static Vector2 AtlasPointUnderCursor(Rect picture,Rect view,Vector2 mouse)=>new(
            view.xMin+(mouse.x-picture.x)/picture.width*view.width,
            view.yMax-(mouse.y-picture.y)/picture.height*view.height);
        float AtlasOverviewWidth(Rect picture)=>Mathf.Max(atlasLimits.width,atlasLimits.height*picture.width/picture.height);
        void ClampAtlas(Rect picture)
        {
            var view=AtlasViewport(atlasCenter,atlasWidth,picture.width/picture.height);
            float hx=view.width*.5f,hy=view.height*.5f;
            atlasCenter.x=view.width>=atlasLimits.width?atlasLimits.center.x:Mathf.Clamp(atlasCenter.x,atlasLimits.xMin+hx,atlasLimits.xMax-hx);
            atlasCenter.y=view.height>=atlasLimits.height?atlasLimits.center.y:Mathf.Clamp(atlasCenter.y,atlasLimits.yMin+hy,atlasLimits.yMax-hy);
        }
        void AtlasZoom(Rect picture,Vector2 mouse,float factor)
        {
            float aspect=picture.width/picture.height;
            var before=AtlasPointUnderCursor(picture,AtlasViewport(atlasCenter,atlasWidth,aspect),mouse);
            atlasWidth=Mathf.Clamp(atlasWidth*factor,AtlasMinWidth,AtlasOverviewWidth(picture));
            var after=AtlasPointUnderCursor(picture,AtlasViewport(atlasCenter,atlasWidth,aspect),mouse);
            atlasCenter+=before-after;
            ClampAtlas(picture);
        }
        void AtlasPan(Rect picture,Vector2 guiDelta)
        {
            atlasCenter+=new Vector2(-guiDelta.x,guiDelta.y)*(atlasWidth/picture.width);
            ClampAtlas(picture);
        }

        void DrawAeloriaBigMap()
        {
            AelDialog(1080,638,out float x,out float y);
            var picture=new Rect(x+29,y+109,732,469);
            Vector3 position=walker?walker.position:Home;
            if(atlasWidth<=0)ResetAtlas(position);
            Vector3 mapped=AeloriaHouseSavePosition(position);
            var p=MiniXZ(mapped);
            bool veridia=InVeridiaApproach(position),charted=veridia||MiniOutdoor(p);
            bool indoors=InAeloriaHouseInterior(position);
            int zone=veridia?MiniCity:MiniZone(p);
            AelLabel(x+25,y+16,525,24,"A E L O R I A   /   C A R T O G R A P H Y",12,aelGold,true);
            AelLabel(x+25,y+42,450,49,veridia?"Veridia atlas":"Solvath atlas",37,aelBone,true);
            if(AelAction(x+870,y+31,184,43,"Close   [Esc]",true))
            {
                atlasDragging=false;
                SetStoryScreen(Screen.Play);
                return;
            }
            if(AelAction(x+437,y+44,44,31,"-",false,charted))AtlasZoom(picture,picture.center,1.35f);
            if(AelAction(x+486,y+44,44,31,"+",false,charted))AtlasZoom(picture,picture.center,1f/1.35f);
            if(AelAction(x+535,y+44,100,31,"Find me",false,charted))
            {
                atlasCenter=p;
                atlasWidth=veridia?180:MiniSpan(zone)*1.40f;
                ClampAtlas(picture);
            }
            if(AelAction(x+640,y+44,121,31,"Region view",false,charted))
            {
                atlasWidth=AtlasOverviewWidth(picture);
                atlasCenter=atlasLimits.center;
            }
            AelLabel(x+29,y+591,615,24,charted?"Wheel / +/- to zoom   /   Drag / arrows to move   /   Select a waystone":"Exploration paused",13,aelDull,false);
            AelLabel(x+699,y+591,355,24,"Close with "+BoundName(Binding.Map)+" or Esc",13,aelDull,false,TextAnchor.MiddleRight);

            ClampAtlas(picture);
            var view=AtlasViewport(atlasCenter,atlasWidth,picture.width/picture.height);
            if(charted)HandleAtlasInput(picture,view,veridia);
            view=AtlasViewport(atlasCenter,atlasWidth,picture.width/picture.height);
            if(Event.current.type==EventType.Repaint)
            {
                AelFrame(picture.x-4,picture.y-4,picture.width+8,picture.height+8,aelBlack);
                AelFill(picture.x,picture.y,picture.width,picture.height,new Color(.102f,.123f,.158f));
                if(charted)
                {
                    bool ready=DrawAtlasTerrain(picture,view,veridia?MiniCity:MiniZone(view.center));
                    if(!ready)
                        AelLabel(picture.x+12,picture.center.y+29,picture.width-24,35,
                            "Charting the area...",16,aelDull,false,TextAnchor.MiddleCenter);
                    DrawMiniLandmarks(picture,view,10);
                    DrawAtlasStoryMarker(picture,view,mapped,p);
                    DrawAtlasWaystoneMarkers(picture,view,veridia);
                    var player=MiniScreenPoint(picture,view,p);
                    if(AtlasInset(picture,12).Contains(player))
                        DrawMiniPlayer(player,indoors||walkerArt==null?0:MiniHeading(HorseMounted?AeloriaHorseFacing:walkerArt.forward));
                    DrawBigMapScale(picture,view);
                }
                else
                    AelLabel(picture.x+12,picture.center.y-25,picture.width-24,50,
                        "No chart is available for this location.",16,aelDull,false,TextAnchor.MiddleCenter);
            }
            DrawAtlasSidebar(x+788,y+106,charted?(veridia?"CROWN OF BRASS":MiniAreaTitle(atlasCenter,MiniZone(atlasCenter))):"UNCHARTED",veridia,charted);
        }

        static Rect AtlasInset(Rect r,float pad)=>new(r.x+pad,r.y+pad,r.width-pad*2,r.height-pad*2);

        void HandleAtlasInput(Rect picture,Rect view,bool veridia)
        {
            Event e=Event.current;Vector2 mouse=e.mousePosition;
            if(e.type==EventType.ScrollWheel&&picture.Contains(mouse))
            {
                AtlasZoom(picture,mouse,Mathf.Pow(1.15f,Mathf.Clamp(e.delta.y,-8,8)));
                e.Use();return;
            }
            if(e.type==EventType.MouseDown&&e.button==0)
            {
                atlasDragging=picture.Contains(mouse);atlasMoved=false;
                if(atlasDragging){atlasMouseDown=atlasDragAt=mouse;e.Use();}
                return;
            }
            if(!atlasDragging||e.button!=0)return;
            if(e.type==EventType.MouseDrag)
            {
                if(!atlasMoved)atlasMoved=(mouse-atlasMouseDown).sqrMagnitude>=16;
                if(atlasMoved){AtlasPan(picture,mouse-atlasDragAt);atlasDragAt=mouse;}
                e.Use();return;
            }
            if(e.type==EventType.MouseUp)
            {
                atlasDragging=false;
                if(!atlasMoved&&picture.Contains(mouse))
                {
                    atlasSelected=AtlasWaystoneAt(picture,view,mouse,veridia);
                    atlasNotice=null;
                }
                e.Use();
            }
        }

        bool IsAtlasWaystone(int id,bool veridia)=>WaystoneUnlocked(id)&&(WaystoneSites[id].Gate!=0)==veridia;

        int AtlasWaystoneAt(Rect picture,Rect view,Vector2 cursor,bool veridia)
        {
            int found=-1;float best=15*15;
            var inner=AtlasInset(picture,12);
            for(int id=0;id<WaystoneCount;id++)
            {
                if(!IsAtlasWaystone(id,veridia))continue;
                var point=MiniScreenPoint(picture,view,MiniXZ(WaystonePosition(id)));
                if(!inner.Contains(point))continue;
                float dist=(cursor-point).sqrMagnitude;
                if(dist>=best)continue;
                found=id;best=dist;
            }
            return found;
        }
        void DrawAtlasStoryMarker(Rect picture,Rect view,Vector3 viewer,Vector2 player)
        {
            if(!TryStoryWaypoint(viewer,out var objective))return;
            var target=MiniScreenPoint(picture,view,MiniXZ(objective.Position));
            var playerPoint=MiniScreenPoint(picture,view,player);
            if((target-playerPoint).sqrMagnitude<16*16)return;
            DrawStoryDiamond(StoryMarkerInset(AtlasInset(picture,11),target),8);
        }
        static readonly Color atlasWaystone=new(.40f,.89f,.85f);
        void DrawAtlasStone(Vector2 p,bool selected)
        {
            int r=selected?9:7;
            AelFill(p.x-r,p.y-r,2*r+1,2*r+1,aelBlack);
            AelFill(p.x-r+2,p.y-r+2,2*r-3,2*r-3,selected?aelBone:atlasWaystone);
            AelFill(p.x-2,p.y-3,5,7,aelBlack);
            AelFill(p.x-1,p.y-2,3,5,atlasWaystone);
        }
        void DrawAtlasWaystoneMarkers(Rect picture,Rect view,bool veridia)
        {
            var inner=AtlasInset(picture,12);
            var hover=AtlasWaystoneAt(picture,view,Event.current.mousePosition,veridia);
            for(int id=0;id<WaystoneCount;id++)
            {
                if(!IsAtlasWaystone(id,veridia))continue;
                var point=MiniScreenPoint(picture,view,MiniXZ(WaystonePosition(id)));
                if(inner.Contains(point)&&id!=atlasSelected&&id!=hover)DrawAtlasStone(point,false);
            }
            DrawHighlighted(atlasSelected);
            if(hover!=atlasSelected)DrawHighlighted(hover);
            void DrawHighlighted(int id)
            {
                if(id<0||id>=WaystoneCount||!IsAtlasWaystone(id,veridia))return;
                var point=MiniScreenPoint(picture,view,MiniXZ(WaystonePosition(id)));
                if(inner.Contains(point))DrawAtlasStone(point,true);
            }
        }

        void DrawAtlasSidebar(float x,float y,string region,bool veridia,bool charted)
        {
            AelFrame(x,y,266,355,new Color(.080f,.073f,.099f));
            AelLabel(x+16,y+6,232,27,"C H A R T   K E Y",12,aelGold,true);
            AelLabel(x+16,y+34,234,30,region,16,aelBone,true);
            DrawMiniPlayer(new Vector2(x+24,y+77),0);
            AelLabel(x+46,y+64,204,26,"You and your heading",13,aelBone);
            DrawStoryDiamond(new Vector2(x+24,y+99),6);
            AelLabel(x+46,y+86,204,26,"Next story objective",13,aelBone);
            DrawAtlasStone(new Vector2(x+24,y+121),false);
            AelLabel(x+46,y+108,204,26,"Discovered waystone",13,aelBone);
            AelFill(x+15,y+140,236,1,aelBorder);
            AelLabel(x+16,y+148,234,30,"W A Y S T O N E S",13,atlasWaystone,true);
            int count=0,first=-1;
            if(charted)
                for(int id=0;id<WaystoneCount;id++)
                    if(IsAtlasWaystone(id,veridia)){count++;if(first<0)first=id;}
            if(count==0)
            {
                AelLabel(x+16,y+186,233,43,"Find and attune a waystone\nto unlock fast travel.",14,aelDull);
            }
            else
            {
                bool selected=atlasSelected>=0&&atlasSelected<WaystoneCount&&IsAtlasWaystone(atlasSelected,veridia);
                AelLabel(x+16,y+179,232,23,count+" discovered in this region",13,aelDull);
                if(AelAction(x+16,y+207,112,31,"Previous"))CycleAtlasStone(veridia,-1,first);
                if(AelAction(x+138,y+207,112,31,"Next"))CycleAtlasStone(veridia,1,first);
                selected=atlasSelected>=0&&atlasSelected<WaystoneCount&&IsAtlasWaystone(atlasSelected,veridia);
                AelLabel(x+16,y+243,233,29,selected?WaystoneName(atlasSelected):"Select a stone on the chart",14,aelBone,true);
                string reason=selected?WaystoneTravelBlock(atlasSelected):null;
                if(AelAction(x+16,y+280,234,36,"Travel to waystone",true,selected&&string.IsNullOrEmpty(reason)))
                {
                    if(TryTravelWaystone(atlasSelected,out atlasNotice))
                    {
                        atlasDragging=false;
                        atlasNotice=null;
                        if(screen==Screen.Map)SetStoryScreen(Screen.Play);
                        return;
                    }
                }
                string message=atlasNotice??reason;
                if(!string.IsNullOrEmpty(message))AelLabel(x+16,y+317,234,34,message,11,aelDull);
            }
            DrawMeridianObjective(x+7,y+360,246);
        }
        void CycleAtlasStone(bool veridia,int dir,int first)
        {
            int n=WaystoneCount;
            if(atlasSelected<0)atlasSelected=first;
            else
            {
                for(int i=1;i<=n;i++)
                {
                    int id=(atlasSelected+dir*i+n)%n;
                    if(IsAtlasWaystone(id,veridia)){atlasSelected=id;break;}
                }
            }
            if(atlasSelected>=0&&atlasSelected<n)
            {
                atlasCenter=MiniXZ(WaystonePosition(atlasSelected));
                atlasWidth=Mathf.Min(atlasWidth,320);
                atlasNotice=null;
            }
        }

        bool DrawAtlasTerrain(Rect picture,Rect view,int zone)
        {
            InitMiniChart();
            if(atlasStamp!=Time.frameCount)
            {
                atlasStamp=Time.frameCount;
                // A square overscan buffer lets the view move and zoom while updating only when necessary.
                float wanted=Mathf.Pow(1.7f,Mathf.Ceil(Mathf.Log(view.width*1.36f,1.7f)));
                bool refresh=!atlasImage||!MiniContains(atlasImageBounds,view)||
                    atlasImageBounds.width>wanted*1.78f;
                if(refresh)
                {
                    if(atlasBuild==null||!MiniContains(atlasBuild.bounds,view)||atlasBuild.bounds.width>wanted*1.78f)
                    {
                        var bounds=AtlasViewport(view.center,wanted,1);
                        atlasBuild=new MiniBuild{key=new Vector3Int(0,0,view.width>1750?MiniFrontier:zone),bounds=bounds};
                    }
                    if(StepMiniBuild(atlasBuild))
                    {
                        if(atlasImage)Destroy(atlasImage);
                        atlasImage=MakeMiniTexture(atlasBuild,"Aeloria atlas viewport");
                        atlasImageBounds=atlasBuild.bounds;
                        atlasBuild=null;
                    }
                }
                else atlasBuild=null;
            }
            // Use the cached local map as a fallback while the atlas is baking a new viewport.
            if(miniVisible?.image)DrawAtlasTerrainPart(picture,view,miniVisible.bounds,miniVisible.image);
            if(atlasImage)DrawAtlasTerrainPart(picture,view,atlasImageBounds,atlasImage);
            return (atlasImage&&MiniContains(atlasImageBounds,view))||
                (miniVisible?.image&&MiniContains(miniVisible.bounds,view));
        }
        static void DrawAtlasTerrainPart(Rect picture,Rect view,Rect source,Texture2D image)
        {
            if(!source.Overlaps(view))return;
            var clip=Rect.MinMaxRect(Mathf.Max(source.xMin,view.xMin),Mathf.Max(source.yMin,view.yMin),
                Mathf.Min(source.xMax,view.xMax),Mathf.Min(source.yMax,view.yMax));
            var tl=MiniScreenPoint(picture,view,new Vector2(clip.xMin,clip.yMax));
            var br=MiniScreenPoint(picture,view,new Vector2(clip.xMax,clip.yMin));
            var tint=GUI.color;
            GUI.color=Color.white;
            GUI.DrawTextureWithTexCoords(Rect.MinMaxRect(tl.x,tl.y,br.x,br.y),image,MiniUV(source,clip),false);
            GUI.color=tint;
        }
        void DisposeAtlasTerrain()
        {
            if(atlasImage)Destroy(atlasImage);
            atlasImage=null;atlasBuild=null;atlasStamp=-1;atlasWidth=0;atlasDragging=false;
        }

        void DrawBigMapScale(Rect picture,Rect view)
        {
            float target=view.width*.16f,unit=Mathf.Pow(10,Mathf.Floor(Mathf.Log10(target))),ratio=target/unit;
            float metres=(ratio>=5?5:ratio>=2?2:1)*unit;
            float width=picture.width*metres/view.width;
            float x=picture.x+13,y=picture.yMax-22;
            AelFill(x-5,y-5,width+67,23,new Color(.039f,.036f,.054f,.92f));
            AelFill(x,y+5,width,2,aelBone);
            AelFill(x,y,1,7,aelBone);
            AelFill(x+width-1,y,1,7,aelBone);
            string label=metres>=1000?(metres/1000).ToString("0.#")+" km":metres.ToString("0")+" m";
            AelLabel(x+width+7,y-4,58,21,label,12,aelBone);
            x=picture.xMax-45;y=picture.y+12;
            AelFrame(x,y,33,54,new Color(.039f,.036f,.054f,.92f));
            AelLabel(x+1,y+5,31,16,"N",12,aelGold,true,TextAnchor.MiddleCenter);
            AelFill(x+15,y+23,3,18,aelGold);
            AelFill(x+12,y+27,9,2,aelGold);
            AelFill(x+9,y+29,15,2,aelGold);
        }
    }
}
