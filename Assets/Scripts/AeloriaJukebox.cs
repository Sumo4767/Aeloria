using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const int AelClassicTrackCount=6, AelMusicPageSize=6;
    static readonly string[] aelTrackNames={
        "Ashward Overture","Where the Lanterns Go","The Silver Causeway","Moon Over Solvath","The Bells Below","A Letter by Lamplight",
        "The Glass Orchard","Snow on the Hearth","A Window Above the Rain","The Reedwater Psalm","Small Hours at the Gate","Before the First Thaw",
        "Dawn Through the Cedar","What the Fire Kept","Pilgrims on the Water","An Empty Chair","Snow Through the Skylight","First Light at Westglass"
    };
    static readonly string[] aelTrackBios={
        "Original title theme","Hearth piano and flute","Harp and processional strings","Moonlit piano and organ","Chapel organ and piano","Felt piano and warm strings",
        "Felt piano and warm strings","Sparse piano and low cello","Quiet harp and high strings","Organ chorale and bowed strings","Cello and distant piano","Warm pads and glass tones",
        "Felt-piano ballad and strings","Intimate minor-key felt piano","Lilting harp and gentle bows",
        "Two cellos and distant piano","Glass harmonics and long pads","Chamber organ, piano and strings"
    };
    static readonly float[] aelClassicTrackSeconds={89.28f,82.08f,84f,90.24f,88.8f,84.48f};
    static readonly string[] aelTitleCollections={"ORIGINAL RECORDINGS","QUIET RECORDINGS","AFTERLIGHT RECORDINGS"};
    const string AelMenuTrackPreference="Aeloria.Audio.MenuTrack";
    bool aelMusicPanel;
    int aelListFocus;
    int AelMusicPage=>aelListFocus/AelMusicPageSize;
    static int AelMusicPageCount=>(aelTrackNames.Length+AelMusicPageSize-1)/AelMusicPageSize;

    void ToggleAeloriaMusic(){
        aelMusicPanel=!aelMusicPanel;
        if(aelMusicPanel)aelListFocus=aelRequestedTrack;
        AeloriaMenuSound(false);
    }
    void MoveAeloriaMusicPage(int direction){
        int next=Mathf.Clamp(AelMusicPage+direction,0,AelMusicPageCount-1);
        if(next==AelMusicPage)return;
        aelListFocus=Mathf.Min(aelTrackNames.Length-1,next*AelMusicPageSize+aelListFocus%AelMusicPageSize);
        AeloriaMenuSound(false);
    }
    bool HandleTitleMusicKeys(Keyboard keys){
        if(keys==null)return aelMusicPanel;
        if(keys.mKey.wasPressedThisFrame){ToggleAeloriaMusic();return true;}
        if(!aelMusicPanel)return false;
        if(keys.escapeKey.wasPressedThisFrame){aelMusicPanel=false;return true;}
        if(keys.leftArrowKey.wasPressedThisFrame||keys.pageUpKey.wasPressedThisFrame)MoveAeloriaMusicPage(-1);
        else if(keys.rightArrowKey.wasPressedThisFrame||keys.pageDownKey.wasPressedThisFrame)MoveAeloriaMusicPage(1);
        else if(keys.upArrowKey.wasPressedThisFrame||keys.downArrowKey.wasPressedThisFrame){
            int shift=keys.upArrowKey.wasPressedThisFrame?-1:1;
            aelListFocus=(aelListFocus+shift+aelTrackNames.Length)%aelTrackNames.Length;
            AeloriaMenuSound(false);
        }
        if(keys.enterKey.wasPressedThisFrame||keys.numpadEnterKey.wasPressedThisFrame)ChooseAeloriaMenuTrack(aelListFocus);
        return true;
    }
    static float AelTitleTrackDuration(int slot)=>slot<AelClassicTrackCount?aelClassicTrackSeconds[slot]:
        slot<AelAfterlightFirst?AelQuietMenuSeconds(slot-AelClassicTrackCount):AelAfterlightMenuSeconds(slot-AelAfterlightFirst);
    static string AelTime(float duration){
        if(duration<=0||float.IsNaN(duration))return "";
        int seconds=Mathf.FloorToInt(duration);
        return (seconds/60)+":"+(seconds%60).ToString("00");
    }
    void AelMusicGlyph(float x,float y,Color ink){
        AelFill(x+5,y+1,3,14,ink);AelFill(x+12,y+1,2,12,ink);
        AelFill(x+5,y+1,9,3,ink);AelFill(x+1,y+12,7,4,ink);AelFill(x+9,y+10,5,4,ink);
    }
    void DrawAeloriaMusic(){
        const float width=339f,barHeight=52f,rowHeight=44;
        float x=aelW-width-28f,y=aelH-barHeight-26f;
        Rect closed=new Rect(x,y,width,barHeight);
        float panelHeight=94+AelMusicPageSize*rowHeight;
        Rect pane=new Rect(x,y-panelHeight-9,width,panelHeight);
        var ev=Event.current;
        if(aelMusicPanel&&ev.type==EventType.MouseDown&&ev.button==0&&!closed.Contains(ev.mousePosition)&&!pane.Contains(ev.mousePosition))
            aelMusicPanel=false;
        if(aelMusicPanel&&ev.type==EventType.ScrollWheel&&pane.Contains(ev.mousePosition)&&Mathf.Abs(ev.delta.y)>.01f){
            MoveAeloriaMusicPage(ev.delta.y>0?1:-1);ev.Use();
        }
        bool hot=closed.Contains(ev.mousePosition);
        AelFrame(x,y,width,barHeight,hot?new Color(.123f,.085f,.113f,.97f):aelPlate);
        AelMusicGlyph(x+12,y+16,aelGold);
        AelLabel(x+38,y+4,250,19,"M E N U   S O U N D T R A C K",10,aelGold,true);
        bool loaded=aelTitleVoice&&aelTitleVoice.clip;
        string current=loaded?aelTrackNames[aelActiveTrack]:aelTrackNames[aelRequestedTrack]+"  /  preparing";
        AelLabel(x+38,y+20,256,24,current,15,aelBone,true);
        AelLabel(x+width-52,y+12,38,25,aelMusicPanel?"CLOSE":"LIST",10,aelDull,true,TextAnchor.MiddleCenter);
        if(loaded){
            float position=aelTitleVoice.clip.length>0?aelTitleVoice.time/aelTitleVoice.clip.length:0;
            AelFill(x+8,y+46,width-16,1,aelBorder);AelFill(x+8,y+46,(width-16)*Mathf.Clamp01(position),2,aelGold);
        }
        if(GUI.Button(closed,new GUIContent("", "Choose a song (M)"),aelButton))ToggleAeloriaMusic();
        if(!aelMusicPanel)return;
        AelFrame(pane.x,pane.y,pane.width,pane.height,aelPlate);
        int page=AelMusicPage;
        AelLabel(pane.x+13,pane.y+5,218,26,aelTitleCollections[page],13,aelGold,true);
        AelLabel(pane.x+pane.width-69,pane.y+5,55,26,(page+1)+" / "+AelMusicPageCount,11,aelDull,true,TextAnchor.MiddleRight);
        AelFill(pane.x+13,pane.y+34,pane.width-26,1,aelBorder);
        int first=page*AelMusicPageSize, last=Mathf.Min(aelTrackNames.Length,first+AelMusicPageSize);
        for(int i=first;i<last;i++){
            var row=new Rect(pane.x+9,pane.y+40+(i-first)*rowHeight,pane.width-18,rowHeight-3);
            bool now=loaded&&aelActiveTrack==i,wants=i==aelRequestedTrack;
            bool ready=aelMenuTracks!=null&&aelMenuTracks[i];
            Color focus=now?new Color(.25f,.135f,.158f,.96f):new Color(.13f,.092f,.127f,.99f);
            if(row.Contains(ev.mousePosition)||aelListFocus==i||now)AelFill(row.x,row.y,row.width,row.height,focus);
            if(now||aelListFocus==i)AelFill(row.x,row.y+4,2,row.height-8,now?aelGold:aelBorder);
            AelLabel(row.x+9,row.y+4,23,30,(i+1).ToString("00"),11,now?aelGold:aelDull,true);
            AelLabel(row.x+39,row.y+1,220,21,aelTrackNames[i],14,aelBone,true);
            AelLabel(row.x+39,row.y+20,222,16,wants&&!now?ready?"Cued":"Preparing audio…":aelTrackBios[i],11,aelDull);
            float duration=ready?aelMenuTracks[i].length:AelTitleTrackDuration(i);
            string detail=aelMenuFailed[i]?"—":AelTime(duration);
            AelLabel(row.x+row.width-48,row.y+6,38,23,detail,12,ready?aelGold:aelDull,false,TextAnchor.MiddleRight);
            if(!aelMenuFailed[i]&&GUI.Button(row,new GUIContent("",aelTrackNames[i]),aelButton)){
                aelListFocus=i;ChooseAeloriaMenuTrack(i);
            }
        }
        float nav=pane.y+44+AelMusicPageSize*rowHeight;
        AelFill(pane.x+13,nav-4,pane.width-26,1,aelBorder);
        if(page>0&&AelAction(pane.x+10,nav,91,25,"< Previous"))MoveAeloriaMusicPage(-1);
        if(page+1<AelMusicPageCount&&AelAction(pane.x+pane.width-99,nav,89,25,"Next >"))MoveAeloriaMusicPage(1);
        AelLabel(pane.x+14,nav+24,pane.width-28,21,"Arrow keys · Enter to play · M to close",11,aelDull,false,TextAnchor.MiddleCenter);
    }
 }
}
