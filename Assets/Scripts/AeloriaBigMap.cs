using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        bool TickAeloriaBigMap(Keyboard keys)
        {
            if(screen==Screen.Map)
            {
                if(escapePressed||BoundDown(Binding.Map,keys))SetStoryScreen(Screen.Play);
                return true;
            }
            if(screen!=Screen.Play||!sessionStarted||escapePressed||!BoundDown(Binding.Map,keys))return false;
            SetStoryScreen(Screen.Map);
            return true;
        }

        // A centered view up to 1.46 times as wide as the HUD chart fits a normal
        // baked tile even at the corner of its key cell. Match screen and world aspect ratios.
        static Rect BigMapView(Vector2 p,int zone,float aspect,bool wide)
        {
            float width=MiniSpan(zone)*(wide?1.46f:1f),height=width/aspect;
            return new Rect(p.x-width*.5f,p.y-height*.5f,width,height);
        }

        void DrawAeloriaBigMap()
        {
            AelDialog(1080,638,out float x,out float y);
            AelLabel(x+25,y+16,530,24,"A E L O R I A   /   C A R T O G R A P H Y",12,aelGold,true);
            AelLabel(x+25,y+42,695,49,"Local chart",37,aelBone,true);
            if(AelAction(x+851,y+30,203,43,"Close   [Esc]",true))
            {
                SetStoryScreen(Screen.Play);
                return;
            }
            string mapKey=BoundName(Binding.Map);
            AelLabel(x+28,y+593,620,24,"Exploration paused",13,aelGold,true);
            AelLabel(x+682,y+593,372,24,"Close with "+mapKey+" or Esc",13,aelDull,false,TextAnchor.MiddleRight);
            if(Event.current.type!=EventType.Repaint)return;

            var picture=new Rect(x+29,y+109,732,469);
            AelFrame(picture.x-4,picture.y-4,picture.width+8,picture.height+8,aelBlack);
            AelFill(picture.x,picture.y,picture.width,picture.height,new Color(.102f,.123f,.158f));

            Vector3 position=walker?walker.position:Home;
            bool indoors=InAeloriaHouseInterior(position);
            var p=MiniXZ(AeloriaHouseSavePosition(position));
            bool charted=MiniOutdoor(p);
            int zone=MiniZone(p);
            float aspect=picture.width/picture.height;
            var view=BigMapView(p,zone,aspect,true);
            if(charted)
            {
                PumpMiniChart(p,zone);
                if(miniVisible?.image&&!MiniContains(miniVisible.bounds,view))view=BigMapView(p,zone,aspect,false);
            }
            bool ready=charted&&miniVisible?.image&&MiniContains(miniVisible.bounds,view);
            if(ready)
            {
                var tint=GUI.color;GUI.color=Color.white;
                GUI.DrawTextureWithTexCoords(picture,miniVisible.image,MiniUV(miniVisible.bounds,view),false);
                GUI.color=tint;
                DrawMiniLandmarks(picture,view,10);
                DrawBigMapScale(picture,view,zone);
            }
            if(charted){
                DrawStoryChartMarker(picture,view,AeloriaHouseSavePosition(position),8);
                DrawMiniPlayer(picture.center,indoors?0:MiniHeading(HorseMounted?AeloriaHorseFacing:walkerArt.forward));
            }
            if(!ready)
                AelLabel(picture.x+12,picture.center.y+29,picture.width-24,35,
                    charted?"Charting the area…":"No chart is available for this location.",16,aelDull,false,TextAnchor.MiddleCenter);
            DrawBigMapLegend(x+788,y+106,charted?MiniAreaTitle(p,zone):"UNCHARTED",indoors);
            DrawMeridianObjective(x+795,y+454,246);
        }

        void DrawBigMapLegend(float x,float y,string region,bool indoors)
        {
            AelFrame(x,y,266,333,new Color(.080f,.073f,.099f));
            AelLabel(x+16,y+10,230,27,"C H A R T   K E Y",12,aelGold,true);
            AelLabel(x+16,y+42,230,42,region,18,aelBone,true);
            AelFill(x+15,y+90,236,1,aelBorder);
            DrawMiniPlayer(new Vector2(x+26,y+113),0);
            AelLabel(x+49,y+100,198,27,indoors?"Building entrance":"You and your heading",14,aelBone);
            DrawBigMapLegendLine(x,y+134,miniRoadBright,"Roads and crossings");
            DrawBigMapLegendLine(x,y+165,miniDeep,"Water");
            DrawBigMapLegendLine(x,y+196,miniBuilding[1],"Buildings and ruins");
            DrawBigMapLegendLine(x,y+227,aelGold,"Named landmarks");
            DrawStoryDiamond(new Vector2(x+26,y+266),6);
            AelLabel(x+49,y+253,198,28,"Next story objective",14,aelBone);
            AelLabel(x+16,y+275,230,40,indoors?"The chart marks the door outside.":"North is always at the top.",13,aelDull);
        }

        void DrawBigMapLegendLine(float x,float y,Color tint,string label)
        {
            AelFill(x+17,y+6,19,15,aelBlack);
            AelFill(x+19,y+8,15,11,tint);
            AelLabel(x+49,y,198,28,label,14,aelBone);
        }

        void DrawBigMapScale(Rect picture,Rect view,int zone)
        {
            int metres=zone==MiniFrontier?300:zone==MiniCity?30:50;
            float width=picture.width*metres/view.width;
            float x=picture.x+13,y=picture.yMax-22;
            AelFill(x-5,y-5,width+60,23,new Color(.039f,.036f,.054f,.92f));
            AelFill(x,y+5,width,2,aelBone);
            AelFill(x,y,1,7,aelBone);
            AelFill(x+width-1,y,1,7,aelBone);
            AelLabel(x+width+7,y-4,48,21,metres+" m",12,aelBone);
            x=picture.xMax-45;y=picture.y+12;
            AelFrame(x,y,33,54,new Color(.039f,.036f,.054f,.92f));
            AelLabel(x+1,y+5,31,16,"N",12,aelGold,true,TextAnchor.MiddleCenter);
            AelFill(x+15,y+23,3,18,aelGold);
            AelFill(x+12,y+27,9,2,aelGold);
            AelFill(x+9,y+29,15,2,aelGold);
        }
    }
}
