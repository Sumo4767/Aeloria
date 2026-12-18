using System.Collections.Generic;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign : MonoBehaviour {
    // All visual assets here are original, procedural, and local to the campaign.
    static readonly Color aelBone=new(.92f,.87f,.76f),aelDull=new(.70f,.69f,.65f);
    static readonly Color aelGold=new(.91f,.65f,.36f),aelBlood=new(.77f,.27f,.33f);
    static readonly Color aelBlack=new(.030f,.035f,.057f),aelPlate=new(.048f,.055f,.076f,.97f);
    static readonly Color aelBorder=new(.34f,.32f,.32f,.88f),aelVeil=new(.017f,.020f,.034f,.68f);
    static readonly string[] aelIntroHeads={"The night the Spires cracked","Ashward keeps a spark","The Sundered Choir","The road into Ashward"};
    static readonly string[] aelIntroLines={
        "Five Spires held five lands in balance. A hundred years ago, they cracked in the same night. Daylight never quite came back.",
        "Ashward rebuilt around a little Spire. There is still light beneath its roots. The people keep their hearths lit and try not to ask why.",
        "The Sundered Choir is back on the roads out of Solvath. At its head rides Vaelen the Ash-Stained, a name the city thought it had buried.",
        "At the first lantern the road opens into Ashward Basin. Beyond it, a buried core waits for the hand that will wake it."
    };
    readonly Texture2D[] aelPanels=new Texture2D[5];
    GUIStyle aelText, aelButton;
    float aelW,aelH;

    void OnGUI(){
        float scale=Mathf.Min(UnityEngine.Screen.width/1280f,UnityEngine.Screen.height/720f);
        if(scale<=0)return;
        if(aelText==null){
            aelText=new GUIStyle(GUI.skin.label){padding=new RectOffset(),margin=new RectOffset(),wordWrap=true};
            aelButton=new GUIStyle{padding=new RectOffset(),margin=new RectOffset()};
        }
        aelW=UnityEngine.Screen.width/scale;aelH=UnityEngine.Screen.height/scale;
        var old=GUI.matrix;var depth=GUI.depth;DrawInkPresentation();
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));GUI.depth=-20;
        try{
            switch(screen){
                case Screen.Title:AelTitle();break;
                case Screen.Intro:AelIntro();break;
                case Screen.ArcOneEnding:DrawArcOneEnding();break;
                case Screen.Play:AelHud();AelVaelenSpeech(false);DrawMeridianWakeAfterCrash();break;
                case Screen.VaelenYield:AelVaelenYield();break;
                case Screen.VaelenExecution:AelVaelenExecution();break;
                case Screen.EncounterFate:AelEncounterFate();break;
                case Screen.Pause:AelPause();break;
                case Screen.Settings:AelSettings();break;
                case Screen.Choices:AelChoices();break;
                case Screen.SpireDecision:AelSpire();break;
                case Screen.Civic:DrawSolvathCivic();break;
                case Screen.Designer:DrawDesigner();break;
                case Screen.Inventory:DrawAeloriaInventory();break;
                case Screen.Map:DrawAeloriaBigMap();break;
                case Screen.SwordSkills:DrawSwordSkillTree();break;
                case Screen.ArcFlight:DrawMeridianFlight();break;
                case Screen.BrassTalk:DrawBrassDialogue();break;
                case Screen.ApexTalk:DrawApexDialogue();break;
                case Screen.ApexLiftRide:DrawApexLiftRide();break;
                case Screen.Tutorial:DrawControlTutorial();break;
            }
        }finally{GUI.matrix=old;GUI.depth=depth;}
    }
    void AelFill(float x,float y,float w,float h,Color color){
        var old=GUI.color;GUI.color=color;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=old;
    }
    void AelLabel(float x,float y,float w,float h,string value,int size,Color tint,
        bool heavy=false,TextAnchor anchor=TextAnchor.MiddleLeft){
        aelText.fontSize=size;aelText.alignment=anchor;aelText.fontStyle=heavy?FontStyle.Bold:FontStyle.Normal;
        aelText.normal.textColor=tint;
        GUI.Label(new Rect(x,y,w,h),value,aelText);
    }
    void AelFrame(float x,float y,float w,float h,Color body){
        AelFill(x,y,w,h,body);
        AelFill(x,y,w,1,aelBorder);AelFill(x,y+h-1,w,1,aelBorder);
        AelFill(x,y,1,h,aelBorder);AelFill(x+w-1,y,1,h,aelBorder);
        AelFill(x+4,y+4,w-8,1,new Color(.40f,.30f,.28f,.36f));
        AelFill(x+4,y+h-5,w-8,1,new Color(.34f,.22f,.25f,.48f));
        AelCorner(x,y,1,1);AelCorner(x+w,y,-1,1);
        AelCorner(x,y+h,1,-1);AelCorner(x+w,y+h,-1,-1);
    }
    void AelCorner(float x,float y,int sx,int sy){
        for(int i=0;i<4;i++){
            float dx=sx>0?x+i*2:x-i*2-2,dy=sy>0?y+i*2:y-i*2-2;
            AelFill(dx,dy,2,2,i<2?aelGold:aelBorder);
            if(i<3){
                AelFill(dx+sx*4,sy>0?y:y-2,2,2,aelGold);
                AelFill(sx>0?x:x-2,dy+sy*4,2,2,aelGold);
            }
        }
    }
    bool AelAction(float x,float y,float w,float h,string value,bool primary=false,bool available=true){
        var rect=new Rect(x,y,w,h);
        bool hot=available&&rect.Contains(Event.current.mousePosition);
        var face=!available?new Color(.062f,.066f,.085f):hot?aelBone:
            primary?new Color(.72f,.50f,.27f):new Color(.115f,.110f,.142f);
        AelFill(x,y,w,h,face);
        AelFill(x,y,h<35?2:3,h,available?aelGold:aelBorder);
        AelFill(x,y+h-1,w,1,aelBorder);
        AelLabel(x+12,y,w-24,h,value,h<35?13:17,
            !available?aelDull:hot||primary?aelBlack:aelBone,true);
        return available&&GUI.Button(rect,GUIContent.none,aelButton);
    }
    void AelArt(int variant,float x,float y,float w,float h){
        if(Event.current.type!=EventType.Repaint)return;
        if(!aelPanels[variant])aelPanels[variant]=NewAeloriaPrint(variant);
        GUI.DrawTexture(new Rect(x,y,w,h),aelPanels[variant],ScaleMode.ScaleAndCrop);
    }
    void AelTitle(){
        if(!aelInkDisplay){AelFill(0,0,aelW,aelH,aelBlack);AelArt(0,0,0,aelW,aelH);}
        float x=Mathf.Max(51,aelW*.062f),y=aelH*.117f;
        // Layered ink at the edge leaves the scene itself as the title illustration.
        for(int i=0;i<10;i++){
            float w=x+442+i*12;
            AelFill(0,0,w,aelH,new Color(.025f,.020f,.035f,(10-i)*.017f));
        }
        AelFill(x,y-6,40,2,aelGold);
        AelFill(x+44,y-6,7,2,aelBlood);
        AelLabel(x,y+4,400,25,"T H E   M E R I D I A N   C Y C L E",13,aelGold,true);
        AeloriaTitleMark(x-12,y+34,6.65f);
        AelLabel(x,y+127,414,30,"ACT I  /  THE ASHWARD BASIN",15,aelBone,true);
        AelLabel(x,y+163,338,53,"The old roads are yours. Something still wakes beneath them.",18,aelDull);
        AelFill(x,y+226,346,1,aelBorder);
        AelLabel(x,y+234,344,23,"C H R O N I C L E   S L O T",12,aelDull,true);
        if(DrawDeleteChronicle())return;
        for(int i=0;i<3;i++){
            bool selected=selectedSlot==i;
            if(AelAction(x+i*118,y+263,110,36,(i+1)+(HasWorld(i)?"   Saved":"   Empty"),selected))
                SetSlot(i);
        }
        bool saved=HasWorld(selectedSlot);
        if(AelAction(x,y+316,346,50,saved?"Continue chronicle":"Begin chronicle",true)){
            StartWorld(saved);return;
        }
        AelLabel(x,y+370,370,35,Time.unscaledTime<noticeUntil&&!string.IsNullOrEmpty(notice)?notice:saved?
            "Choose an empty slot for a separate run.":"The opening can be skipped.",14,aelDull);
        AelLabel(x,aelH-43,360,23,"SOLVATH   /   ASHWARD   /   v"+Application.version,12,aelGold,true);
        if(AelAction(x,y+414,170,39,"Settings  [F10]")){OpenSettings();return;}
        if(AelAction(x+176,y+414,170,39,"Delete save",false,saved)){BeginDeleteChronicle();return;}
        DrawAeloriaMusic();
    }
    void AelIntro(){
        int beat=IntroCard;
        float age=IntroBeatAge;
        if(Event.current.type==EventType.Repaint)
        {
            if(beat==0)DrawArcCinematicInk(0,age/PrologueBeatSeconds);
            else if(!aelInkDisplay)AelArt(beat+1,0,0,aelW,aelH);
            DrawCinematicMotes(age,beat,beat==2?new Color(.88f,.48f,.46f):aelGold);
            DrawCinematicFade(age,PrologueBeatSeconds);
        }
        DrawCinematicBand("PROLOGUE   /   THE MERIDIAN CYCLE",aelIntroHeads[beat],aelIntroLines[beat],
            beat,aelIntroHeads.Length,age/PrologueBeatSeconds,beat==3?"Enter Ashward   [Enter]":"Continue   [Enter]",
            "Skip opening   [Esc]",AdvanceIntro,FinishIntro);
    }
    // UI is redrawn at the same logical scale as the menus; only the HUD uses these tiny ink cels.
    Texture2D aelHudGlyphAtlas;
    static readonly Color aelHudIce=new(.52f,.70f,.86f);
    static readonly Color aelHudMint=new(.57f,.87f,.73f);
    static readonly Color aelHudEdge=new(.41f,.34f,.37f,.88f);
    static readonly Color aelHudSurface=new(.029f,.028f,.048f,.93f);
    static readonly string[] aelHudMagicNames={"Root","Ember","Frost","Storm"};
    static readonly string[] aelHudBladeNames={"Sweep","Backhand","Overhead"};

    // Twelve-pixel icons are hand-drawn in the same high-contrast woodcut palette as the game.
    static readonly string[][] aelHudGlyphs={
        new[]{"............","............","..##....##..",".####..####.","#####++#####","############",".##########.","..########..","...######...","....####....",".....##.....","............"}, // vital
        new[]{"............",".....##.....","....####....","...##++##...","..##+##+##..",".##+####+##.",".##+####+##.","..##+##+##..","...##++##...","....####....",".....##.....","............"}, // mana crystal
        new[]{"............","...######...","..########..",".###++++###.",".##+####+##.",".##+####+##.","..##+##+##..","..###++###..","...######...","....####....",".....##.....","............"}, // shield
        new[]{"...........#","..........##",".........##.","........##..",".......##...","......##....",".....##.....","...#+#......","..###.......","...#.#......",".##.........","##.........."}, // blade
        new[]{".....##.....","....####....","...##++##...","..##.##.##..",".##..##..##.","############","############",".##..##..##.","..##.##.##..","...##++##...","....####....",".....##....."}, // compass
        new[]{"............","..##...###..","...##.##....","....####....","...####.....","..##.##.##..",".....####...",".....###....","...###.##...","..##...###..","..#......##.","............"}, // root
        new[]{"............","......##....",".....####...","....##+###..","..###+####..","..##+##+###.",".###+##+###.",".##++##+###.","..##+++###..","...######...",".....##.....","............"}, // ember
        new[]{".....##.....",".##..##..##.","..##.##.##..","...######...",".##.####.##.","############","############",".##.####.##.","...######...","..##.##.##..",".##..##..##.",".....##....."}, // frost
        new[]{"........##..",".......###..",".....####...","....####....","...########.","..########..","......###...",".....###....","....###.....","....##......","...##.......","............"}, // storm
        new[]{".....##.....","....####....","...######...","..###++###..","..###++###..",".####++####.",".####++####.","#####++#####","#####++#####","############","#####++#####","############"}, // warning
        new[]{".....##.....",".....##.....","..#..##..#..","...######...","....####....","############","############","....####....","...######...","..#..##..#..",".....##.....",".....##....."} // parry
    };

    void AelHudGlyph(int id,float x,float y,float size,Color tint){
        if(Event.current.type!=EventType.Repaint)return;
        const int tile=12;
        int count=aelHudGlyphs.Length;
        if(!aelHudGlyphAtlas){
            var data=new Color32[tile*count*tile];
            int totalWidth=tile*count;
            for(int icon=0;icon<count;icon++){
                for(int row=0;row<tile;row++)for(int p=0;p<tile;p++){
                    char ink=aelHudGlyphs[icon][row][p];
                    if(ink=='.')continue;
                    byte light=ink=='#'?(byte)255:(byte)164;
                    data[icon*tile+p+(tile-1-row)*totalWidth]=new Color32(light,light,light,255);
                }
            }
            aelHudGlyphAtlas=new Texture2D(totalWidth,tile,TextureFormat.RGBA32,false){
                name="Aeloria / combat woodcut glyphs",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            aelHudGlyphAtlas.SetPixels32(data);aelHudGlyphAtlas.Apply(false,true);
        }
        var old=GUI.color;GUI.color=tint;
        GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),aelHudGlyphAtlas,new Rect(id/(float)count,0,1f/count,1));
        GUI.color=old;
    }

    void AelHudPlate(float x,float y,float w,float h,Color edge){
        AelFill(x+2,y+3,w,h,new Color(.007f,.008f,.019f,.62f));
        AelFill(x,y+2,w,h-4,aelHudSurface);
        AelFill(x+2,y,w-4,2,aelHudSurface);AelFill(x+2,y+h-2,w-4,2,aelHudSurface);
        AelFill(x+2,y,w-4,1,edge);AelFill(x+2,y+h-1,w-4,1,aelHudEdge);
        AelFill(x,y+2,1,h-4,aelHudEdge);AelFill(x+w-1,y+2,1,h-4,aelHudEdge);
        AelFill(x+2,y+1,5,1,edge);AelFill(x+w-7,y+1,5,1,edge);
    }

    void AelHudGauge(float x,float y,float w,float h,float value,Color ink,bool notches){
        AelFill(x,y,w,h,new Color(.103f,.092f,.122f,1));
        AelFill(x,y+h-1,w,1,new Color(.026f,.019f,.029f,1));
        float fill=Mathf.Round(w*Mathf.Clamp01(value));
        if(fill>0){
            AelFill(x,y,fill,h-1,Color.Lerp(ink,aelBlack,.21f));
            AelFill(x,y,fill,1,Color.Lerp(ink,aelBone,.25f));
            if(fill>2)AelFill(x+fill-2,y+1,2,h-2,ink);
        }
        if(notches)
            for(int q=1;q<=3;q++) AelFill(x+Mathf.Round(w*q*.25f),y+1,1,h-2,new Color(.02f,.02f,.03f,.49f));
    }

    void AelHudReadout(float x,float y,int icon,string label,float value,float capacity,Color color){
        AelHudGlyph(icon,x+11,y+2,14,color);
        AelLabel(x+32,y,60,18,label,11,aelBone,true);
        AelHudGauge(x+95,y+4,115,9,capacity>0?value/capacity:0,color,true);
        AelLabel(x+214,y,29,18,Mathf.CeilToInt(Mathf.Max(0,value)).ToString(),12,color,true,TextAnchor.MiddleRight);
    }

    void AelHudVitals(float x,float y){
        bool broken=guardBrokenLeft>0;
        Color guardTint=broken?aelBlood:guardHeld||parryFlash>0?aelHudMint:aelGold;
        AelHudPlate(x,y,256,93,broken?aelBlood:aelHudEdge);
        AelHudReadout(x,y+7,0,"VITALITY",hp,MaxHealth,aelBlood);
        AelHudReadout(x,y+27,1,"MANA",energy,100,aelHudIce);
        AelHudReadout(x,y+47,2,broken?"BROKEN":parryFlash>0?"PARRY":"GUARD",guardValue,GuardCapacity,guardTint);
        AelFill(x+11,y+68,232,1,aelHudEdge);
        AelLabel(x+11,y+70,232,18,echo.HasBoundAlly?"ASHWARD BASIN   /   ALLY BOUND":"ASHWARD BASIN   /   ACT I",10,aelDull,true);
    }

    void AelHudBoss(){
        if(!VaelenVisible||vaelenMax<=0||vaelenHp<=0||rival==null)return;
        float w=390,x=(aelW-w)*.5f,y=22;
        string foot=rival.returning?"Adapts to "+echo.lastDefeatMagic+"  /  Counter: "+echo.CounterMagic:"THE SUNDERED CHOIR";
        var phase=VaelenSpecials(rival);
        Color cue=rival.returning?aelGold:aelDull;
        if(phase.shiftLeft>0){foot="THE SEAL BREAKS";cue=aelGold;}
        else if(rival.guardStagger>0){foot="STAGGERED  /  OPEN TO ATTACK";cue=aelHudMint;}
        else if(rival.pending){
            foot=VaelenMotionSpecial(rival) switch{
                VaelenSpecial.Guillotine=>"CROSS GUILLOTINE  /  SIDESTEP OR PARRY",
                VaelenSpecial.AshenToll=>"ASHEN TOLL  /  LEAVE THE BRACKETS",
                VaelenSpecial.EmberSteps=>"EMBER STEPS  /  LEAVE THE CRACKS",
                VaelenSpecial.Gravehook=>"GRAVEHOOK  /  STEP OUT OR PARRY",
                VaelenSpecial.PaleVespers=>"PALE VESPERS  /  MOVE BETWEEN THE NEEDLES",
                _=>rival.manaWind?"MANA CAST  /  LEAVE THE MARK":"BLADE WINDUP  /  PARRY ON IMPACT"
            };
            cue=rival.manaWind?new Color(.78f,.66f,1):aelGold;
        }
        else if(rival.guardLeft>0){foot="GUARD UP  /  FLANK OR CAST";cue=aelGold;}
        AelHudPlate(x,y,w,60,aelHudEdge);
        AelLabel(x+30,y+2,w-60,21,echo.DisplayName+(phase.secondPhase?"  /  PHASE II":"  /  PHASE I"),16,aelBone,true,TextAnchor.MiddleCenter);
        AelHudGauge(x+16,y+26,w-32,8,vaelenHp/vaelenMax,phase.secondPhase?new Color(.89f,.34f,.18f):aelBlood,true);
        if(!phase.secondPhase)AelFill(x+16+(w-32)*VaelenSecondThreshold,y+25,2,10,aelGold);
        AelLabel(x+12,y+36,w-24,21,foot,11,cue,true,TextAnchor.MiddleCenter);
    }

    string AelHudSteering(out bool angled){
        bool left=inputHeld[(int)Binding.Left],right=inputHeld[(int)Binding.Right];
        bool forward=inputHeld[(int)Binding.Forward],back=inputHeld[(int)Binding.Backward];
        int x=(right?1:0)-(left?1:0),z=(forward?1:0)-(back?1:0);
        angled=x!=0||z!=0;
        if(hostileTargetLock!=null&&screen==Screen.Play)
            return "["+BoundName(Binding.TargetLock)+"] Release target   /   "+(targetLockClear?(angled?"Target-relative swing":"Neutral swing tracks the target"):"Target behind cover");
        if(!angled){
            if(left||right||forward||back)return "Opposing movement cancels  /  Swing toward camera aim";
            string lockKey=BoundName(Binding.TargetLock);
            if(lockKey=="Middle mouse")lockKey="MMB";
            return "Move to steer swing   /   Neutral = camera aim   /   ["+lockKey+"] Lock target";
        }
        string head=z>0?"forward":z<0?"back":"";
        string side=x>0?"right":x<0?"left":"";
        string direction=z!=0&&x!=0?head+"-"+side:z!=0?head:side;
        string held=z>0?BoundName(Binding.Forward):z<0?BoundName(Binding.Backward):"";
        if(x!=0)held+=(z!=0?" + ":"")+(x>0?BoundName(Binding.Right):BoundName(Binding.Left));
        return "Held "+held+"  /  Swing "+direction+" (camera-relative)";
    }

    void AelHudControls(){
        float w=486,x=(aelW-w)*.5f,y=aelH-66;
        string steer=AelHudSteering(out bool directed);
        AelHudPlate(x,y,w,48,directed?aelGold:aelHudEdge);
        AelHudGlyph(3,x+13,y+6,14,aelGold);
        bool swinging=attack>0&&pendingMagic==AeloriaEcho.Magic.Unmarked;
        bool canChain=bladeChainUntil>Time.unscaledTime;
        int style=Mathf.Clamp(bladePattern,0,2),next=(style+1)%3;
        string bladeKey=BoundName(Binding.Blade);
        if(bladeKey=="Left mouse")bladeKey="LMB";else if(bladeKey=="Right mouse")bladeKey="RMB";else if(bladeKey=="Middle mouse")bladeKey="MMB";
        string bladeLine=bladeFollowBuffered?"Queued: "+aelHudBladeNames[next]:
            "["+bladeKey+"]  "+(swinging?aelHudBladeNames[style]:canChain?aelHudBladeNames[next]:"Swing");
        AelLabel(x+34,y+3,116,21,bladeLine,11,bladeFollowBuffered?aelHudMint:aelBone,true);
        for(int i=0;i<3;i++){
            Color pip=bladeFollowBuffered&&i==next?aelHudMint:(swinging&&i==style||!swinging&&canChain&&i==next)?aelGold:aelHudEdge;
            AelFill(x+152+i*10,y+9,7,6,pip);
            AelFill(x+154+i*10,y+10,3,4,swinging&&i==style||bladeFollowBuffered&&i==next?pip:aelHudSurface);
        }
        AelFill(x+190,y+5,1,16,aelHudEdge);
        AelHudGlyph(2,x+201,y+6,13,aelHudMint);
        AelLabel(x+222,y+3,w-234,21,BoundName(Binding.Guard)+"   Tap to parry  /  Hold to block",12,aelBone,true);
        AelFill(x+10,y+25,w-20,1,aelHudEdge);
        AelHudGlyph(4,x+13,y+31,11,directed?aelGold:aelDull);
        AelLabel(x+33,y+27,w-47,17,steer,11,directed?aelGold:aelDull,true);
    }

    void AelHudTethers(){
        float w=241,x=aelW-w-22,y=aelH-111;
        AelHudPlate(x,y,w,93,aelHudEdge);
        AelLabel(x+12,y+3,96,20,"TETHERS",11,aelBone,true);
        AelLabel(x+107,y+3,122,20,"Cast ["+BoundName(Binding.Cast)+"]",11,aelDull,true,TextAnchor.MiddleRight);
        AelFill(x+10,y+24,w-20,1,aelHudEdge);
        for(int i=0;i<4;i++){
            float sx=x+10+i*56;
            bool chosen=i==chosenMagic;
            Color accent=MagicTint(artMagic[i]);
            AelFill(sx,y+28,53,37,chosen?new Color(.18f,.125f,.17f,1):new Color(.064f,.060f,.090f,1));
            if(chosen){
                AelFill(sx,y+28,53,1,aelGold);AelFill(sx,y+64,53,1,aelGold);
                AelFill(sx,y+28,1,37,aelGold);AelFill(sx+52,y+28,1,37,aelGold);
                AelFill(sx+47,y+31,2,2,aelGold);
            }
            AelHudGlyph(5+i,sx+20,y+31,14,chosen?accent:Color.Lerp(accent,aelDull,.29f));
            AelLabel(sx+2,y+46,49,15,aelHudMagicNames[i],10,chosen?aelBone:aelDull,chosen,TextAnchor.MiddleCenter);
            AelLabel(sx+2,y+68,49,18,BoundName((Binding)((int)Binding.Root+i)),11,
                chosen?aelGold:aelBone,chosen,TextAnchor.MiddleCenter);
        }
    }

    void AelHudMessages(){
        float cx=aelW*.5f,h=aelH;
        bool speech=vaelenTalking>=0&&Time.unscaledTime<vaelenTalkUntil;
        if(!string.IsNullOrEmpty(nearbyText)){
            AelHudPlate(cx-220,h-132,440,32,aelHudEdge);
            AelLabel(cx-209,h-132,418,32,nearbyText,15,aelBone,true,TextAnchor.MiddleCenter);
        }
        if(!string.IsNullOrEmpty(notice)&&Time.unscaledTime<noticeUntil){
            float y=h-(speech?246:177);
            AelHudPlate(cx-254,y,508,36,aelHudEdge);
            AelLabel(cx-239,y+2,478,32,notice,13,aelGold,true,TextAnchor.MiddleCenter);
        }
        bool broken=guardBrokenLeft>0;
        bool parried=ParryRiposteAvailable;
        if(broken||parried){
            Color accent=broken?aelBlood:aelHudMint;
            AelHudPlate(cx-118,h-94,236,22,accent);
            AelHudGlyph(broken?9:10,cx-108,h-89,12,accent);
            AelLabel(cx-89,h-94,200,22,broken?"GUARD BROKEN  /  BACK OFF":"RIPOSTE  /  STRIKE NOW",
                10,accent,true,TextAnchor.MiddleCenter);
            if(parried&&!broken)AelFill(cx-108,h-74,216*Mathf.Clamp01(ParryRiposteStartSeconds/.4592f),1,accent);
        }
    }
    void AelHud(){
        if(Event.current.type!=EventType.Repaint)return;
        AelHudBoss();
        DrawSolvathMiniMap();DrawMeridianBoss();DrawHostileTargetLock();DrawStoryWaypointHud();
        AelHudVitals(22,aelH-111);
        DrawSwordLoadoutHud();
        if(stage>0)AelHudTethers();
        AelHudSchoolMagic();
        AelHudControls();
        AelHudMessages();
    }
    void AelDialog(float w,float h,out float x,out float y){
        x=(aelW-w)*.5f;y=(aelH-h)*.5f;
        AelFill(0,0,aelW,aelH,aelVeil);AelFrame(x,y,w,h,aelPlate);
    }
    void AelPause(){
        AelDialog(616,496,out float x,out float y);
        AelLabel(x+25,y+16,565,23,"AELORIA   /   CHRONICLE "+(selectedSlot+1),13,aelGold,true);
        AelLabel(x+25,y+40,565,65,"Expedition paused",38,aelBone,true);
        AelLabel(x+25,y+112,565,48,
            BoundName(Binding.Guard)+" parry / block   /   "+BoundName(Binding.Dash)+" dash   /   "+BoundName(Binding.Blade)+" attack\nChange these bindings in Settings.",15,aelDull);
        if(AelAction(x+25,y+181,565,47,"Resume   [Esc]",true)){ResumeWorld();return;}
        if(AelAction(x+25,y+238,565,47,"Save chronicle   ["+BoundName(Binding.Save)+"]")){SaveWorld();return;}
        if(AelAction(x+25,y+295,274,47,"Settings   [F10]")){OpenSettings();return;}
        if(AelAction(x+309,y+295,281,47,"Inventory   ["+BoundName(Binding.Inventory)+"]")){OpenAeloriaInventory();return;}
        if(AelAction(x+25,y+352,565,47,"Sword skills   [K]")){OpenSwordSkillTree();return;}
        if(AelAction(x+25,y+409,565,47,"Save and return to title")){ReturnTitle();return;}
        if(!string.IsNullOrEmpty(notice)&&Time.unscaledTime<noticeUntil)
            AelLabel(x+25,y+461,565,31,notice,14,aelGold);
    }
    void AelChoices(){
        float x=aelW-654f,y=(aelH-632f)*.5f;
        AelFill(0,0,aelW,34,aelBlack);AelFill(0,aelH-34,aelW,34,aelBlack);
        AelFrame(x,y,626,632,aelPlate);
        AelLabel(x+28,y+19,570,24,"THE SUNDERED CHOIR   /   A TETHER AT THE BREAKING POINT",13,aelGold,true);
        AelLabel(x+28,y+52,570,52,echo.DisplayName,36,aelBone,true);
        bool broken=FateStatus(FateVaelen)==FateBindBroken;
        string line=vaelenQuestion<0?"Ask Vaelen what brought him here, or decide his fate now.":DialogueQuote(VaelenQuestions[vaelenQuestion].Answer);
        AelLabel(x+28,y+115,570,84,line,19,aelBone);
        for(int i=0;i<VaelenQuestions.Length;i++)
            if(AelAction(x+28+289*i,y+204,281,40,VaelenQuestions[i].Question,vaelenQuestion==i)){
                vaelenQuestion=vaelenQuestion==i?-1:i;return;
            }
        AelLabel(x+29,y+254,570,34,broken?"Vaelen resisted the Bind. Tether or Execute to finish.":BindStrengthLine,15,broken?aelBlood:aelGold,true);
        if(AelDecisionLine(x+28,y+300,570,"Execute","End this fight and restore some health and guard.")){
            ResolveChoice(AeloriaEcho.Choice.Execute);return;
        }
        if(AelDecisionLine(x+28,y+393,570,"Tether","Restrain him at the Root-Spire and strengthen your mana recovery. He will not join you.")){
            ResolveChoice(AeloriaEcho.Choice.Tether);return;
        }
        if(!broken){
            if(AelDecisionLine(x+28,y+486,570,"Bind "+BindChance(FateVaelen)+"%","One attempt. If the pact holds, Vaelen fights at your side."))
                ResolveChoice(AeloriaEcho.Choice.Bind);
        }else{
            AelFrame(x+28,y+486,570,72,aelPlate);
            AelLabel(x+45,y+495,526,54,"The pact cannot be attempted again in this chronicle.",16,aelDull);
        }
    }
    bool AelDecisionLine(float x,float y,float w,string action,string implication){
        AelFrame(x,y,w,72,new Color(.086f,.080f,.104f));
        AelLabel(x+183,y+6,w-201,60,implication,16,aelBone);
        return AelAction(x+9,y+10,153,52,action);
    }
    void AelSpire(){
        AelDialog(748,416,out float x,out float y);
        AelLabel(x+28,y+17,692,24,"THE ASHWARD BASIN   /   THE FIRST MERIDIAN",13,aelGold,true);
        AelLabel(x+28,y+53,692,57,"The Root-Spire",38,aelBone,true);
        AelLabel(x+28,y+115,692,60,
            "The Verdant Hollow wants the Spires broken. The cracked core gives you a choice about this one.",18,aelBone);
        if(AelDecisionLine(x+28,y+199,692,"Stabilize","Keep the core working and hold its energy inside.")){
            ChooseSpire(true);return;
        }
        if(AelDecisionLine(x+28,y+286,692,"Release","Open the core and let the energy out.")){
            ChooseSpire(false);
        }
    }
    void DisposeAeloriaUI(){
        DisposeSolvathMiniMap();
        DisposeArcCinematicInk();
        if(aelTitleInk)Destroy(aelTitleInk);
        if(aelHudGlyphAtlas)Destroy(aelHudGlyphAtlas);
        for(int i=0;i<aelPanels.Length;i++)if(aelPanels[i]){
            Destroy(aelPanels[i]);aelPanels[i]=null;
        }
    }

    // Tiny original woodcut-style illustrations: layered opaque shapes, selective highlights,
    // and sparse paper flecks. The UI text itself remains at native resolution.
    sealed class AelPrint {
        const int w=384,h=216;
        readonly Color32[] pixels=new Color32[w*h];
        public void Dot(int x,int y,Color32 ink){
            if(x>=0&&x<w&&y>=0&&y<h)pixels[x+(h-1-y)*w]=ink;
        }
        public void Rect(int x,int y,int sx,int sy,Color32 ink){
            for(int j=Mathf.Max(0,y);j<Mathf.Min(h,y+sy);j++)
                for(int i=Mathf.Max(0,x);i<Mathf.Min(w,x+sx);i++)Dot(i,j,ink);
        }
        public void Disk(int x,int y,int r,Color32 ink,int inner=0){
            for(int j=-r;j<=r;j++)for(int i=-r;i<=r;i++){
                int d=i*i+j*j;if(d<=r*r&&d>=inner*inner)Dot(x+i,y+j,ink);
            }
        }
        public void Poly(Color32 ink,params int[] xy){
            int n=xy.Length/2;var edges=new List<float>(n);
            int low=h,high=0;
            for(int i=0;i<n;i++){low=Mathf.Min(low,xy[i*2+1]);high=Mathf.Max(high,xy[i*2+1]);}
            for(int y=Mathf.Max(0,low);y<Mathf.Min(h,high);y++){
                edges.Clear();
                for(int i=0;i<n;i++){
                    int a=i*2,b=(i+1)%n*2;int ya=xy[a+1],yb=xy[b+1];
                    if((ya<=y&&yb>y)||(yb<=y&&ya>y))
                        edges.Add(xy[a]+(y+.5f-ya)*(xy[b]-xy[a])/(yb-ya));
                }
                edges.Sort();
                for(int i=1;i<edges.Count;i+=2)
                    Rect(Mathf.CeilToInt(edges[i-1]),y,Mathf.CeilToInt(edges[i])-Mathf.CeilToInt(edges[i-1]),1,ink);
            }
        }
        public Texture2D Finish(bool readable=false){
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false){hideFlags=HideFlags.DontSave,name="Aeloria original woodcut",
                filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            t.SetPixels32(pixels);t.Apply(false,!readable);return t;
        }
    }
    static Color32 AelInk(byte r,byte g,byte b)=>new(r,g,b,255);
    static Texture2D NewAeloriaPrint(int scene){
        var c=new AelPrint();var random=new System.Random(7311+scene*21);
        var deep=AelInk(10,12,23);var navy=AelInk(18,22,42);var island=AelInk(31,34,54);
        var ridge=AelInk(45,43,64);var wall=AelInk(52,46,61);var candle=AelInk(232,161,88);
        var mist=AelInk(87,54,71);var wine=AelInk(127,37,60);var red=AelInk(182,50,72);
        for(int y=0;y<216;y++){
            var p=(Color32)Color.Lerp(AelInk(14,19,37),scene==2?AelInk(95,65,52):AelInk(90,48,68),y/215f);
            c.Rect(0,y,384,1,p);
        }
        int orbX=scene==1?234:254, orbY=scene==2?96:77, orbR=scene==2?37:58;
        c.Disk(orbX,orbY,orbR+7,mist);c.Disk(orbX,orbY,orbR+2,wine);
        c.Disk(orbX,orbY,orbR,scene==2?AelInk(122,81,56):red);
        if(scene==2){
            c.Disk(orbX,orbY,29,candle,28);c.Disk(orbX,orbY,36,AelInk(246,207,121),35);
            c.Disk(orbX,orbY,19,AelInk(229,161,79),18);
            c.Poly(AelInk(252,204,114),orbX,orbY-18,orbX+10,orbY,orbX,orbY+19,orbX-10,orbY);
            c.Poly(AelInk(254,231,156),orbX,orbY-12,orbX+4,orbY,orbX,orbY+12,orbX-4,orbY);
        }
        for(int i=0;i<350;i++){
            int x=random.Next(384),y=random.Next(153);
            if((x-orbX)*(x-orbX)+(y-orbY)*(y-orbY)<orbR*orbR&&scene!=2)c.Rect(x,y,random.Next(1,7),1,wine);
            else if(random.Next(5)==0)c.Dot(x,y,mist);
        }
        for(int i=0;i<17;i++){
            int x=i*25+random.Next(-10,5), top=random.Next(91,147), w=random.Next(12,26);
            if(scene==2&&x>214&&x<289)top+=32;
            c.Poly(i%3==0?island:ridge,x,172,x+2,top+15,x+5,top+3,x+9,top+11,x+13,top,
                x+w-5,top+16,x+w,172);
            for(int n=0;n<4;n++)if(random.Next(3)>0)c.Rect(x+5+n%2*7,top+22+n*7,2,5,island);
        }
        c.Poly(island,0,148,19,138,47,144,87,132,116,141,141,129,171,140,208,132,241,141,
            271,128,308,140,339,125,384,141,384,216,0,216);
        for(int i=0;i<7;i++){
            int x=114+i*44+random.Next(-7,9);
            if(scene==2&&x>214&&x<288)continue;
            int y=random.Next(85,135);
            c.Rect(x,y,random.Next(11,21),89,navy);
            c.Poly(navy,x-1,y+12,x+9,y-18,x+20,y+12);
            c.Rect(x+8,y+18,3,11,wall);
            if(i%2==0)c.Rect(x+9,y+22,1,3,candle);
        }
        c.Poly(deep,0,0,36,0,44,30,43,67,57,85,56,117,79,151,105,165,83,216,0,216);
        c.Poly(deep,359,0,384,0,384,216,316,216,307,185,315,157,322,147,320,119,333,100,
            332,67,345,56,344,37);
        c.Poly(navy,5,0,30,0,38,29,34,83,51,126,50,145,42,139,26,101,23,60,7,38);
        c.Poly(navy,356,9,384,13,384,128,363,145,355,124,349,99,353,83,345,58,358,43);
        // The near cloister provides hard ink edges and selective amber windows.
        for(int i=0;i<4;i++){
            int x=296+i*21,s=80+i*11;
            c.Poly(deep,x-4,166,x-1,s+28,x+7,s,x+14,s+29,x+15,174);
            c.Poly(wall,x+3,s+40,x+3,s+25,x+7,s+10,x+10,s+25,x+10,s+40);
            c.Poly(scene==3?red:candle,x+5,s+37,x+5,s+26,x+7,s+16,x+8,s+26,x+8,s+36);
            c.Rect(x-1,s+42,16,3,island);
        }
        c.Poly(deep,0,166,44,163,74,172,108,173,138,184,180,174,208,173,228,165,265,166,
            281,179,322,176,384,163,384,216,0,216);
        c.Poly(wall,102,216,132,199,166,182,203,181,227,168,251,166,251,170,
            218,185,210,193,176,202,164,216);
        c.Poly(AelInk(107,75,70),157,209,178,198,208,190,218,183,238,175,227,182,203,196,184,199,164,213);
        for(int i=0;i<190;i++){
            int y=random.Next(170,216),x=random.Next(107,278);
            if(random.Next(4)==0)c.Rect(x,y,random.Next(1,5),1,i%5==0?mist:island);
        }
        int heroX=scene==3?205:191, heroY=185;
        c.Poly(deep,heroX-5,heroY+2,heroX+5,heroY+2,heroX+16,heroY+8,heroX-8,heroY+6);
        c.Poly(deep,heroX-5,heroY,heroX-3,heroY-9,heroX-3,heroY-15,heroX+1,heroY-18,
            heroX+4,heroY-15,heroX+4,heroY-11,heroX+6,heroY-2,heroX+3,heroY+2);
        c.Poly(wine,heroX-3,heroY-9,heroX,heroY-12,heroX+4,heroY-11,heroX+1,heroY-3);
        c.Rect(heroX+4,heroY-12,1,7,candle);
        if(scene==3)for(int i=0;i<11;i++){
            int x=213+i*12,y=168+random.Next(-26,1);
            c.Rect(x,y,1,11,deep);c.Rect(x-1,y-1,3,3,candle);
            c.Dot(x+1,y-3,red);
        }
        if(scene==4){
            c.Disk(239,157,15,AelInk(95,64,55),14);c.Disk(239,157,12,candle,11);
            c.Disk(239,157,3,AelInk(248,213,147));
        }
        return c.Finish();
    }
 }
}
