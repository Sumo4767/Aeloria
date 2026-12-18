using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // A local gameplay tool, not a shell. No reflection, arbitrary coordinates, user
    // scripts, file paths, URLs, networking, or commands forwarded outside the game.
    const int DesignerLineLimit=144,DesignerHistoryLimit=18,DesignerLogLimit=25;
    readonly List<string> designerLog=new(),designerHistory=new();
    Keyboard designerKeyboard;
    string designerInput="",designerDraft="";
    int designerHistoryAt=-1;
    bool designerLiteral,designerGod;
    Screen designerReturn=Screen.Play;

    readonly struct DesignerPlace {
        public readonly string name,alias;
        public readonly Vector3 position;
        public DesignerPlace(string name,string alias,Vector3 position){
            this.name=name;this.alias=alias;this.position=position;
        }
    }
    static DesignerPlace[] DesignerPlaces(){
        // Coordinates are the established feature anchors, not save or story transitions.
        var places=new List<DesignerPlace>{
            new("Ashward","home",Home),
            new("Bellcourt","cedarfell",SolvathBellcourt),
            new("Lantern Refuge","refuge",SolvathRefuge+new Vector3(3,0,-2)),
            new("Root-Spire","spire",RootCourt+new Vector3(2.4f,0,-4)),
            new("High Lantern","overlook",SolvathHighLantern),
            new("River Gate","gate",SolvathGateCourt+new Vector3(0,0,-4)),
            new("Solvath","city",CivicArrival+new Vector3(1.7f,0,4.0f)),
            new("Charterlight Academy","academy",CharterlightMainGate+new Vector3(0,.12f,9)),
            new("Bellmantle Castle","castle",CivicAt(-.37f,216)),
            new("Hollowbark Abbey","abbey",AbbeyCourt),
            new("Alder Mere","mere",new Vector3(MereBridgeA.x,0,MereBridgeA.z))
        };
        for(int i=0;i<Mathf.Min(frontierTowns.Length,SolvathFrontierAnchors.Length);i++)
            places.Add(new DesignerPlace(frontierTowns[i],i==0?"frontier":"",SolvathFrontierAnchors[i]+new Vector3(0,0,-3.5f)));
        return places.ToArray();
    }

    void DesignerListen(Keyboard value){
        if(value==designerKeyboard)return;
        if(designerKeyboard!=null)designerKeyboard.onTextInput-=DesignerText;
        designerKeyboard=value;
        if(designerKeyboard!=null)designerKeyboard.onTextInput+=DesignerText;
    }
    void DesignerText(char c){
        if(c=='`'){designerLiteral=true;return;}
        if(screen!=Screen.Designer||designerInput.Length>=DesignerLineLimit)return;
        if(char.IsLetterOrDigit(c)||c==' '||c=='-'||c=='_')designerInput+=c;
    }
    void ResetDesignerSession(){
        designerGod=false;designerLiteral=false;designerInput=designerDraft="";
        designerHistoryAt=-1;designerHistory.Clear();designerLog.Clear();
    }
    void CloseDesigner(){
        designerInput=designerDraft="";designerHistoryAt=-1;
        SetStoryScreen(designerReturn==Screen.Pause?Screen.Pause:Screen.Play);
    }
    bool TickDesignerInput(Keyboard k){
        DesignerListen(k);
        bool openClose=(k?.backquoteKey.wasPressedThisFrame==true)||designerLiteral;
        designerLiteral=false;
        if(screen==Screen.Designer){
            if(openClose||escapePressed){
                CloseDesigner();return true;
            }
            if(k==null)return true;
            if(k.backspaceKey.wasPressedThisFrame&&designerInput.Length>0)
                designerInput=designerInput.Substring(0,designerInput.Length-1);
            if(k.upArrowKey.wasPressedThisFrame)DesignerRecall(-1);
            if(k.downArrowKey.wasPressedThisFrame)DesignerRecall(1);
            if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame)SubmitDesignerLine();
            return true;
        }
        if(openClose&&sessionStarted&&(screen==Screen.Play||screen==Screen.Pause)){
            designerReturn=screen;designerInput=designerDraft="";designerHistoryAt=-1;
            if(designerLog.Count==0)DesignerReport("Single-player tools. Type help. Nothing leaves this game.");
            SetStoryScreen(Screen.Designer);
            return true;
        }
        return false;
    }
    void DesignerRecall(int offset){
        int count=designerHistory.Count;
        if(count==0)return;
        if(designerHistoryAt<0){
            if(offset>0)return;
            designerDraft=designerInput;designerHistoryAt=count;
        }
        designerHistoryAt=Mathf.Clamp(designerHistoryAt+offset,0,count);
        designerInput=designerHistoryAt==count?designerDraft:designerHistory[designerHistoryAt];
    }

    void DesignerReport(string line){
        foreach(string part in line.Split('\n')){
            designerLog.Add(part);
            if(designerLog.Count>DesignerLogLimit)designerLog.RemoveAt(0);
        }
    }
    static string NormalizeDesignerName(string text)=>
        string.Join(" ",text.Replace('-',' ').Replace('_',' ').Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries));
    static bool DesignerEquals(string a,string b)=>string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
    void SubmitDesignerLine(){
        string entry=designerInput.Trim();
        designerInput=designerDraft="";designerHistoryAt=-1;
        if(entry.Length==0)return;
        if(designerHistory.Count==0||designerHistory[designerHistory.Count-1]!=entry){
            designerHistory.Add(entry);
            if(designerHistory.Count>DesignerHistoryLimit)designerHistory.RemoveAt(0);
        }
        DesignerReport("> "+entry);
        string result=ExecuteDesigner(entry);
        if(!string.IsNullOrEmpty(result))DesignerReport(result);
    }

    string ExecuteDesigner(string entry){
        if(screen!=Screen.Designer||!sessionStarted||!walker||entry==null||entry.Length>DesignerLineLimit)
            return "Open the console in an active chronicle.";
        var args=entry.Trim().Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);
        if(args.Length==0)return "";
        string verb=args[0].ToLowerInvariant();
        if(InBossPractice&&(verb!="help"&&verb!="pos"&&verb!="exit"))
            return "Practice never changes your chronicle. Close the console and use the entrance to leave.";
        if(args.Length==1){
            switch(verb){
                case "help":
                    return "help   pos   heal   mana   refill   save   clear   exit\n"+
                        "god [on/off]  /  combat damage immunity, this session only\n"+
                        "places  /  list destinations      goto <place>\n"+
                        "spells  /  list runes      learn <rune name> or learn all\n"+
                        "practice rootwarden | practice threadwidow  /  after first victory, no saving\n"+
                        "give marks <1-99>  /  wallet capped at 99";
                case "pos":
                    return FormattableString.Invariant($"X {walker.position.x:0.00}  Y {walker.position.y:0.00}  Z {walker.position.z:0.00}  |  Chronicle {selectedSlot+1}");
                case "heal":hp=MaxHealth;return "Health refilled.";
                case "mana":energy=100;return "Mana refilled.";
                case "refill":
                    hp=MaxHealth;energy=100;guardValue=GuardCapacity;guardBrokenLeft=guardRegenDelay=0;
                    return "Health, mana and guard refilled.";
                case "god":return designerGod?"Combat damage immunity: ON (this session).":"Combat damage immunity: OFF.";
                case "places":
                    var names=DesignerPlaces();var found=new List<string>();
                    for(int i=0;i<names.Length;i+=4){
                        string line=names[i].name;
                        for(int j=1;j<4&&i+j<names.Length;j++)line+="  /  "+names[i+j].name;
                        found.Add(line);
                    }
                    return string.Join("\n",found);
                case "spells":
                    var rows=new List<string>();
                    for(int i=0;i<SchoolCount;i+=3){
                        string line="";
                        for(int j=i;j<Mathf.Min(i+3,SchoolCount);j++){
                            if(j>i)line+="  /  ";
                            line+=SchoolSpellNames[j]+(SchoolSpellKnown(j)?" (known)":"");
                        }
                        rows.Add(line);
                    }
                    return string.Join("\n",rows);
                case "save":SaveWorld();return "Saved the active chronicle "+(selectedSlot+1)+".";
                case "clear":designerLog.Clear();return "";
                case "exit":CloseDesigner();return "";
            }
        }
        switch(verb){
            case "god":
                if(args.Length!=2||(!DesignerEquals(args[1],"on")&&!DesignerEquals(args[1],"off")))return "Usage: god on | god off";
                designerGod=DesignerEquals(args[1],"on");
                return designerGod?"Combat damage immunity enabled for this session.":"Combat damage immunity disabled.";
            case "give":
                if(args.Length!=3||!DesignerEquals(args[1],"marks")||
                    !int.TryParse(args[2],NumberStyles.None,CultureInfo.InvariantCulture,out int count)||count<1||count>99)
                    return "Usage: give marks <1-99>";
                int before=Mathf.Clamp(civic.marks,0,99);
                civic.marks=Mathf.Min(99,before+count);
                return $"Added {civic.marks-before} guild marks. Balance: {civic.marks}/99.";
            case "goto":
                return args.Length<2?"Usage: goto <place>. Type places for names.":
                    DesignerGoto(NormalizeDesignerName(string.Join(" ",args,1,args.Length-1)));
            case "practice":
                return args.Length!=2?"Usage: practice rootwarden | practice threadwidow":StartBossPractice(args[1]);
            case "learn":
                return args.Length<2?"Usage: learn <rune name> | learn all. Type spells for names.":
                    DesignerTeach(NormalizeDesignerName(string.Join(" ",args,1,args.Length-1)));
            default:
                return "Unknown command or unexpected arguments. Type help.";
        }
    }

    string DesignerTeach(string name){
        bool all=DesignerEquals("all",name);
        int index=-1;
        if(!all)for(int i=0;i<SchoolCount;i++)if(DesignerEquals(SchoolSpellNames[i],name)){index=i;break;}
        if(index<0&&!all)return "No rune by that name. Type spells.";
        int add=all?SchoolAll:1<<index;
        if((schoolKnownMask&add)==add)return all?"Every academy rune is already known.":SchoolSpellNames[index]+" is already known.";
        bool keep=SchoolSpellKnown(schoolSpell);
        schoolKnownMask|=add;schoolMagicKnown=true;
        if(!keep)schoolSpell=all?0:index;
        schoolBookPeek=3.2f;
        return all?"Learned all academy runes.":("Learned "+SchoolSpellNames[index]+".");
    }

    static readonly float[] designerRings={0,1.15f,2.4f,3.8f,5.2f};
    string DesignerGoto(string name){
        foreach(var place in DesignerPlaces()){
            if(!DesignerEquals(NormalizeDesignerName(place.name),name)&&
                (place.alias.Length==0||!DesignerEquals(place.alias,name)))continue;

            Vector3 old=walker.position;
            PrewarmSolvathFrontier(place.position);
            Physics.SyncTransforms();
            if(!DesignerGround(place.position,out var target)){
                PrewarmSolvathFrontier(old);
                return "Couldn't find solid, clear footing at "+place.name+". You haven't moved.";
            }
            if(HorseMounted){
                // Preparing a distant streamed destination may have unloaded departure ground.
                // Restore it before the real dismount/parking check; SetWalker then warms arrival.
                PrewarmSolvathFrontier(old);
                Physics.SyncTransforms();
                if(!DismountAeloriaHorse())return "Find level ground to park Bracken before using goto.";
            }
            attack=dodge=0;moveVelocity=Vector3.zero;ResetDefense(false);
            ClearSchoolEffects();
            SetWalker(target);UpdateStoryCamera(true);
            return "Arrived at "+place.name+".";
        }
        return "Unknown destination. Type places.";
    }
    static bool DesignerGround(Vector3 anchor,out Vector3 point){
        point=default;
        for(int ring=0;ring<designerRings.Length;ring++)for(int i=0;i<(ring==0?1:8);i++){
            float theta=i*Mathf.PI*.25f;
            float x=anchor.x+Mathf.Cos(theta)*designerRings[ring],
                  z=anchor.z+Mathf.Sin(theta)*designerRings[ring];
            bool civicLand=InSolvathCivicXZ(x,z);
            float ground=InCharterlightCampusXZ(x,z)?CharterlightCampusFloor(x,z):civicLand?SolvathKingdomFloor(x-CivicOrigin.x,z-CivicOrigin.z):SolHeight(x,z);
            var probe=new Vector3(x,ground+2.9f,z);
            if(!SolvathCanRestore(new Vector3(x,ground+.12f,z)))continue;
            if(!Physics.Raycast(probe,Vector3.down,out var hit,5.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||
                hit.normal.y<.69f||Mathf.Abs(hit.point.y-ground)>1.45f)continue;
            Vector3 foot=hit.point+Vector3.up*.11f;
            if(!SolvathCanRestore(foot)||Physics.CheckCapsule(foot+Vector3.up*.34f,foot+Vector3.up*1.53f,
                .32f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            point=foot;return true;
        }
        return false;
    }

    void DrawDesigner(){
        AelFill(0,0,aelW,aelH,new Color(.04f,.027f,.05f,.47f));
        float w=Mathf.Min(1018,aelW-80),x=(aelW-w)*.5f,y=Mathf.Max(37,aelH*.092f);
        AelFrame(x,y,w,398,aelPlate);
        AelLabel(x+21,y+16,w-190,39,"Solvath  /  Designer console",24,aelBone,true);
        if(AelAction(x+w-146,y+19,125,34,"Esc  Close")){CloseDesigner();return;}
        AelLabel(x+23,y+59,w-47,25,designerGod?"LOCAL CHRONICLE  •  IMMUNITY ON":"LOCAL CHRONICLE  •  SINGLE-PLAYER TOOLS",
            13,designerGod?aelGold:aelDull,true);
        int top=Mathf.Max(0,designerLog.Count-10);
        for(int i=top;i<designerLog.Count;i++)
            AelLabel(x+23,y+91+(i-top)*22,w-47,22,designerLog[i],15,designerLog[i].StartsWith("> ",StringComparison.Ordinal)?aelGold:aelBone);
        AelFill(x+21,y+323,w-42,43,new Color(.029f,.029f,.046f,.95f));
        string tail=designerInput.Length>90?"..."+designerInput.Substring(designerInput.Length-90):designerInput;
        string caret=Time.unscaledTime%1.0f<.54f?"_":"";
        AelLabel(x+29,y+323,w-59,43,"> "+tail+caret,19,aelBone,true);
        AelLabel(x+23,y+370,w-47,21,"Enter  Run    /    Up, Down  History    /    Backtick or Esc  Close",13,aelDull);
    }
 }
}
