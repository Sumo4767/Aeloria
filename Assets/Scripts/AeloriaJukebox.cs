using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    static readonly string[] aelTrackNames={"Ashward Overture","Where the Lanterns Go","The Silver Causeway","Moon Over Solvath","The Bells Below","A Letter by Lamplight"};
    static readonly string[] aelTrackBios={"Original title theme","Hearth piano and flute","Harp and processional strings","Moonlit piano and organ","Chapel organ and piano","Felt piano and warm strings"};
    const string AelMenuTrackPreference="Aeloria.Audio.MenuTrack";
    bool aelMusicPanel;
    int aelListFocus;
    void ToggleAeloriaMusic(){
        aelMusicPanel=!aelMusicPanel;
        if(aelMusicPanel)aelListFocus=aelRequestedTrack;
        AeloriaMenuSound(false);
    }
    bool HandleTitleMusicKeys(Keyboard keys){
        if(keys==null)return aelMusicPanel;
        if(keys.mKey.wasPressedThisFrame){ToggleAeloriaMusic();return true;}
        if(!aelMusicPanel)return false;
        if(keys.escapeKey.wasPressedThisFrame){aelMusicPanel=false;return true;}
        if(keys.upArrowKey.wasPressedThisFrame||keys.downArrowKey.wasPressedThisFrame){
            int shift=keys.upArrowKey.wasPressedThisFrame?-1:1;
            aelListFocus=(aelListFocus+shift+aelTrackNames.Length)%aelTrackNames.Length;
            AeloriaMenuSound(false);
        }
        if(keys.enterKey.wasPressedThisFrame)ChooseAeloriaMenuTrack(aelListFocus);
        return true;
    }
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
        const float width=317f,barHeight=52f;
        float x=aelW-width-28f,y=aelH-barHeight-26f;
        Rect closed=new Rect(x,y,width,barHeight);
        float panelHeight=88+aelTrackNames.Length*46;
        Rect pane=new Rect(x,y-panelHeight-9,width,panelHeight);
        var ev=Event.current;
        if(aelMusicPanel&&ev.type==EventType.MouseDown&&ev.button==0&&!closed.Contains(ev.mousePosition)&&!pane.Contains(ev.mousePosition))
            aelMusicPanel=false;
        bool hot=closed.Contains(ev.mousePosition);
        AelFrame(x,y,width,barHeight,hot?new Color(.123f,.085f,.113f,.97f):aelPlate);
        AelMusicGlyph(x+12,y+16,aelGold);
        AelLabel(x+38,y+4,230,19,"M E N U   S O U N D T R A C K",10,aelGold,true);
        bool loaded=aelTitleVoice&&aelTitleVoice.clip;
        string current=loaded?aelTrackNames[aelActiveTrack]:aelTrackNames[aelRequestedTrack]+"  /  preparing";
        AelLabel(x+38,y+20,237,24,current,15,aelBone,true);
        AelLabel(x+width-52,y+12,38,25,aelMusicPanel?"CLOSE":"LIST",10,aelDull,true,TextAnchor.MiddleCenter);
        if(loaded){
            float position=aelTitleVoice.clip.length>0?aelTitleVoice.time/aelTitleVoice.clip.length:0;
            AelFill(x+8,y+46,width-16,1,aelBorder);AelFill(x+8,y+46,(width-16)*Mathf.Clamp01(position),2,aelGold);
        }
        if(GUI.Button(closed,new GUIContent("", "Choose a song (M)"),aelButton))ToggleAeloriaMusic();
        if(!aelMusicPanel)return;
        AelFrame(pane.x,pane.y,pane.width,pane.height,aelPlate);
        AelLabel(pane.x+13,pane.y+5,240,26,"AELORIA / TITLE RECORDINGS",13,aelGold,true);
        AelFill(pane.x+13,pane.y+34,pane.width-26,1,aelBorder);
        for(int i=0;i<aelTrackNames.Length;i++){
            var row=new Rect(pane.x+9,pane.y+40+i*46,pane.width-18,43);
            bool now=loaded&&aelActiveTrack==i,wants=i==aelRequestedTrack;
            bool ready=aelMenuTracks!=null&&aelMenuTracks[i];
            Color focus=now?new Color(.25f,.135f,.158f,.96f):new Color(.13f,.092f,.127f,.99f);
            if(row.Contains(ev.mousePosition)||aelListFocus==i||now)AelFill(row.x,row.y,row.width,row.height,focus);
            if(now)AelFill(row.x,row.y+4,2,row.height-8,aelGold);
            AelLabel(row.x+9,row.y+4,23,30,(i+1).ToString("00"),11,now?aelGold:aelDull,true);
            AelLabel(row.x+39,row.y+1,207,22,aelTrackNames[i],14,aelBone,true);
            AelLabel(row.x+39,row.y+21,209,16,wants&&!now?"Cued":aelTrackBios[i],11,aelDull);
            string detail=ready?AelTime(aelMenuTracks[i].length):aelMenuFailed[i]?"—":"···";
            AelLabel(row.x+row.width-51,row.y+6,41,23,detail,12,ready?aelGold:aelDull,false,TextAnchor.MiddleRight);
            if(!aelMenuFailed[i]&&GUI.Button(row,new GUIContent("",aelTrackNames[i]),aelButton)){
                aelListFocus=i;ChooseAeloriaMenuTrack(i);
            }
        }
        AelLabel(pane.x+13,pane.y+47+aelTrackNames.Length*46,250,30,"Click a song  /  M to close",11,aelDull);
    }
 }
}