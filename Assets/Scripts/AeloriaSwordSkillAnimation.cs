using System;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // Six pose beats per art: entry, load, release, contact, overrun and exit.
    // Each sequence is keyed to the saved catalog ID. Letters name actual full-body
    // poses (weight transfer, lead boot, blade plane, free hand, and tip path).
    static readonly string[] swordChoreography={
        "BAFJZQ", // 0: Gatebreaker
        "DGEKYS", // 1: Iron Shoulder
        "CHIMXQ", // 2: Bellcourt Sweep
        "DBLNRH", // 3: Split the Shield
        "AELPRT", // 4: Mason's Hammer
        "IHGKYX", // 5: Wheel of Iron
        "QEONVS", // 6: Rivet Splitter
        "BEKJZR", // 7: Rampart Blow
        "CDHMYX", // 8: Millstone Turn
        "NELPRQ", // 9: Hammer the Hinge
        "DBIJST", // 10: Oath of Stone
        "CBFMVQ", // 11: Two-Gate Cleave
        "LDEPRT", // 12: Shatter Plate
        "DEGKZW", // 13: Ashward Ram
        "HIJMYX", // 14: Wagon Wheel
        "NLAPRY", // 15: Keystone Drop
        "AHDJXT", // 16: Siegebell
        "CBEKMQ", // 17: The Last Palisade
        "NDOPRZ", // 18: Break the Bastion
        "LEHMZW", // 19: The Iron Procession
        "QEKOVS", // 20: First Measure
        "DBEOVQ", // 21: Needlepoint
        "HGCKSQ", // 22: Turn the Wrist
        "BIFJXW", // 23: Borrowed Step
        "QBEOVW", // 24: Reedwater Pass
        "RCGKQY", // 25: Pocket of Silence
        "TAFMXW", // 26: Pilgrim's Slip
        "EGKOUR", // 27: Clock-Hand Thrust
        "HMGKXQ", // 28: Cut on the Turn
        "BFIXJW", // 29: Skipstone
        "BQTOVR", // 30: The Thin Line
        "ZQGKSY", // 31: False Retreat
        "IHBMXW", // 32: Dancer at Reedwater
        "QELOTR", // 33: Candle Snuffer
        "EMGKYQ", // 34: Velvet Reversal
        "HNIJXW", // 35: Swallow's Turn
        "TGBOUW", // 36: Horizon Puncture
        "SRGKYQ", // 37: The Unseen Hand
        "TBFJMW", // 38: Fleet of Foot
        "GQLORV", // 39: One Mortal Breath
        "SBEJTR", // 40: Shelter Cut
        "RBCKST", // 41: Hearth Guard
        "RDLPRQ", // 42: Threshold Nail
        "SIFJZT", // 43: The Bell Answers
        "RQLPRT", // 44: Pilgrim's Salve
        "TCFMJS", // 45: Doorpost Seal
        "TEGKYS", // 46: Lamplighter's Rebuke
        "EBIJZR", // 47: Rite of Return
        "TNLPRT", // 48: Stone Absolution
        "RCHMXS", // 49: Gong at Dusk
        "RBGKZR", // 50: Mend by Steel
        "HCRKYS", // 51: Chapel Threshold
        "QDGKZW", // 52: Turn the Trespasser
        "DRLOVS", // 53: Saint's Errand
        "SDFMJR", // 54: The Barred Arch
        "SSLPRT", // 55: The Still Hour
        "RBFJZQ", // 56: Refuge in Steel
        "THCKMS", // 57: Grave Door
        "RQHMXT", // 58: Ashward's Answer
        "TEHKMS", // 59: The Last Sanctuary
        "UCFJVR", // 60: Rimfrost Etch
        "VHGKSU", // 61: Glaze the Blade
        "TDLOPR", // 62: Bramble Etch
        "UHFJXS", // 63: Ashspark Slash
        "VUQOVT", // 64: Winter Rill
        "TRFMJS", // 65: Lattice of Thorns
        "UGEKSY", // 66: Static Wake
        "VIHKMU", // 67: Hoarfrost Ribbon
        "TDLOVS", // 68: Vinewake
        "UNLPRV", // 69: Emberglass Bite
        "VFHMJU", // 70: Whitewater Arc
        "THCKMT", // 71: Underkeep Net
        "UMHJXS", // 72: Cinder Halo
        "UVQOVR", // 73: Rimeglass Needle
        "STFMJQ", // 74: Briar Fathom
        "UNOPRV", // 75: Meridian Flare
        "VIGKMX", // 76: Glacier's Edge
        "RDFMJU", // 77: Blackthorn Crown
        "NULPRZ", // 78: Furnace of Glass
        "VIHMJU", // 79: Seam of Winter
    };
    static readonly float[] swordPoseBeats={0,.19f,.37f,MeleeContactProgress,.69f,.88f};

    readonly struct SwordPose {
        public readonly float angle,x,y,lean,drop,lead,heel,lift,off,turn,elevation,reach;
        public SwordPose(float a,float x,float y,float l,float d,float f,float h,float u,float o,float t,float e,float r)
        { angle=a;this.x=x;this.y=y;lean=l;drop=d;lead=f;heel=h;lift=u;off=o;turn=t;elevation=e;reach=r; }
        public static SwordPose Blend(SwordPose a,SwordPose b,float t){
            float L(float x,float y)=>Mathf.LerpUnclamped(x,y,t);
            return new SwordPose(a.angle+Mathf.DeltaAngle(a.angle,b.angle)*t,L(a.x,b.x),L(a.y,b.y),
                L(a.lean,b.lean),L(a.drop,b.drop),L(a.lead,b.lead),L(a.heel,b.heel),L(a.lift,b.lift),L(a.off,b.off),
                a.turn+Mathf.DeltaAngle(a.turn,b.turn)*t,L(a.elevation,b.elevation),L(a.reach,b.reach));
        }
    }
    static readonly SwordPose swordNeutral=new(24,8,21,0,0,1,-1,0,0,0,1.06f,.44f);
    //            blade/hand xy    weight/dip    boots/lift  freehand  world tip yaw/height/extension
    static readonly SwordPose[] swordPoseBoard={
        new(-76,-10,12,-6,5,-7,-4,0,-8,-104,1.27f,.69f), // A: draw blade behind the low hip
        new(-44,-1,13,-4,1,-4,2,2,-3,-53,1.47f,.57f), // B: reverse shoulder load
        new(-119,-13,26,-8,4,-10,-4,1,9,-126,.86f,.72f), // C: deep windmill coil
        new(-2,1,3,-2,3,0,-6,0,5,-28,2.04f,.51f), // D: knuckles above brow
        new(19,4,11,-3,-2,3,-6,4,-5,-13,1.74f,.47f), // E: high opposite foot passing
        new(-12,12,15,1,-1,6,-2,2,-4,-27,1.51f,.84f), // F: wide arm opening
        new(113,-3,19,-5,2,1,7,0,4,72,1.08f,.65f), // G: closed reverse grip
        new(157,-12,26,-8,6,-9,-1,1,7,128,.69f,.72f), // H: crouch, blade trails outside
        new(-64,4,8,2,-3,6,-8,3,12,-86,1.82f,.63f), // I: arcing sidestep
        new(89,16,15,5,1,9,-8,0,3,0,1.22f,1.02f), // J: level cross-cut through center
        new(-91,-8,15,-4,1,-4,8,0,-9,0,1.35f,.98f), // K: reverse cross-cut through center
        new(-14,-3,-1,-2,-4,2,-4,3,4,-17,2.58f,.67f), // L: fully lifted behind crown
        new(128,16,24,8,6,11,-11,0,-8,6,.76f,1.03f), // M: low crowd-cutter
        new(26,-5,-1,0,-6,5,-8,5,9,24,2.55f,.74f), // N: high opposite-side overhead
        new(78,20,16,10,4,17,-11,0,-12,0,1.31f,1.15f), // O: stretched point lunge
        new(155,11,25,5,6,7,-7,0,5,0,.71f,.98f), // P: grounded descending impact
        new(38,7,8,1,-2,2,-2,0,1,22,1.72f,.43f), // Q: high open reset
        new(48,4,18,-3,5,-2,-3,0,-7,25,1.37f,.47f), // R: folded guard
        new(-29,9,13,0,4,3,-4,0,-13,-33,1.51f,.54f), // S: buckled offhand shield
        new(61,11,26,-1,7,-6,2,0,6,27,.83f,.56f), // T: crouched blade dragged forward
        new(2,9,3,2,-6,4,-5,3,-10,0,2.26f,.67f), // U: sky-facing channel
        new(101,16,11,4,-3,7,-6,2,13,21,1.80f,1.05f), // V: upright edge extension
        new(111,15,22,7,1,14,-12,4,-11,72,.97f,.81f), // W: pass through high trailing step
        new(148,0,26,3,4,3,8,0,-10,132,.62f,.84f), // X: full overrun and shoulder turn
        new(-131,-9,14,-4,1,-6,9,2,10,-126,1.36f,.82f), // Y: reverse overrun behind neck
        new(54,8,25,5,6,7,-8,0,11,56,.82f,.76f) // Z: settle forward into guard
    };

    static SwordPose SampleSwordChoreography(int id,float phase){
        if((uint)id>=swordChoreography.Length)return swordNeutral;
        string seq=swordChoreography[id];
        int i=0;
        while(i+1<swordPoseBeats.Length&&phase>=swordPoseBeats[i+1])i++;
        SwordPose from=swordPoseBoard[seq[i]-'A'];
        SwordPose to=i+1<swordPoseBeats.Length?swordPoseBoard[seq[i+1]-'A']:swordNeutral;
        float u=Mathf.InverseLerp(swordPoseBeats[i],i+1<swordPoseBeats.Length?swordPoseBeats[i+1]:1f,phase);
        // Hold the load and let the release accelerate into the established hit frame.
        if(i==1)u=u*u;
        else if(i==2)u=1-(1-u)*(1-u);
        else u=Mathf.SmoothStep(0,1,u);
        return SwordPose.Blend(from,to,u);
    }

    Texture2D swordCelTexture;
    Sprite swordCelSprite;
    Color32[] swordCelPixels;
    WalkerPixels swordCelCanvas;
    int swordCelId=-1,swordCelBand=-1,swordCelDirection=-1,swordCelGear=-1;
    bool SwordChoreographyActive=>bladeSwordSkill!=null&&attack>0&&pendingMagic==AeloriaEcho.Magic.Unmarked&&
        dodge<=0f&&blink<=.28f&&parryFlash<=0f;

    static int SwordCelBand(float phase) {
        // Keep an exact contact sample in the pose sequence instead of rounding past it.
        if(phase<.44f)return Mathf.FloorToInt(Mathf.Clamp01(phase/.44f)*8);
        if(phase<.57f)return 8;
        return 9+Mathf.Clamp(Mathf.FloorToInt((phase-.57f)/.43f*8),0,8);
    }
    static float SwordCelTime(int band)=>band<8?band*.055f:band==8?MeleeContactProgress:.57f+(band-9)*.05375f;

    bool PresentSwordChoreography(int direction){
        if(!SwordChoreographyActive)return false;
        if(!swordCelSprite){
            swordCelPixels=new Color32[pixelW*pixelH];
            swordCelTexture=new Texture2D(pixelW,pixelH,TextureFormat.RGBA32,false){
                name="Tether-Walker / sword choreography buffer",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,anisoLevel=0};
            swordCelSprite=Sprite.Create(swordCelTexture,new Rect(0,0,pixelW,pixelH),new Vector2(.5f,1-pixelBaseline/(float)pixelH),37f,0,SpriteMeshType.FullRect);
            swordCelSprite.name="Tether-Walker / dynamic sword art cel";
        }
        int id=bladeSwordSkill.Id,band=SwordCelBand(1-attack/MeleeSwingDuration),gearStyle=GearArtSignature();
        if(swordCelCanvas==null||swordCelGear!=gearStyle)
            swordCelCanvas=new WalkerPixels(swordCelPixels,GearWeaponStyle,GearArmorStyle,GearBookStyle);
        if(id!=swordCelId||band!=swordCelBand||direction!=swordCelDirection||gearStyle!=swordCelGear){
            Array.Clear(swordCelPixels,0,swordCelPixels.Length);
            DrawSwordChoreography(swordCelCanvas,direction,SampleSwordChoreography(id,SwordCelTime(band)));
            swordCelTexture.SetPixels32(swordCelPixels);
            swordCelTexture.Apply(false,false);
            swordCelId=id;swordCelBand=band;swordCelDirection=direction;swordCelGear=gearStyle;
        }
        walkerPixelRenderer.sprite=swordCelSprite;
        walkerPixelLast=-1;
        return true;
    }

    static void DrawSwordChoreography(WalkerPixels p,int d,SwordPose pose){
        bool rear=d>=3,side=d==2;
        float view=side?1f:(d==1||d==3)?.80f:.42f;
        int x=pixelW/2-4,y=29+Mathf.RoundToInt(pose.drop);
        int X(float a)=>Mathf.RoundToInt(a*view);
        int R(float n)=>Mathf.RoundToInt(n);
        int center=x+X(pose.lean),hip=x+X(pose.lean*.44f),width=side?3:6,arm=side?5:9;
        int gripX=center+X(pose.x),gripY=y+R(pose.y);
        int freeX=center-arm+X(pose.off),freeY=y+18-R(Mathf.Abs(pose.off)*.43f);
        float angle=pose.angle;
        // Foreshorten the visible sword stroke for a frontal/rear view. Keep a
        // narrow thrust readable from behind without extending the combat reach.
        if(d==0||d==4) angle=Mathf.Atan2(Mathf.Sin(angle*Mathf.Deg2Rad)*.70f,
            Mathf.Cos(angle*Mathf.Deg2Rad))*Mathf.Rad2Deg;
        float scale=Mathf.Lerp(.84f,1.035f,Mathf.InverseLerp(.45f,1.15f,pose.reach));
        float viewLength=31.5f*scale*(d==0||d==4?.83f:d==2?1f:.94f)+(p.WeaponStyle==3?3.4f:p.WeaponStyle==1?1.7f:0);
        float radians=angle*Mathf.Deg2Rad;
        // Keep the complete sword tip inside the small held-sprite rectangle.
        // Move the grip and the matching arm together at the extreme poses.
        int tipX=gripX+R(Mathf.Sin(radians)*viewLength),tipY=gripY-R(Mathf.Cos(radians)*viewLength);
        gripX+=Mathf.Clamp(tipX,4,pixelW-5)-tipX;
        gripY+=Mathf.Clamp(tipY,4,pixelH-5)-tipY;
        int trail=3+R(Mathf.Abs(pose.lean)*.49f);
        void Blade()=>PixelKnightBlade(p,gripX,gripY,2,6,d,0,-1,angle,scale);
        if(rear&&pose.turn*.5f+pose.x<1)Blade();
        PixelKnightCloth(p,center-2,y+1,trail,-3-R(pose.lean*.32f),R(pose.heel*.20f),!rear||d==3);
        PixelKnightLeg(p,hip-width,y+26,x-width+X(pose.heel),pixelBaseline,false,side?1:0,false);
        PixelKnightLeg(p,hip+width,y+26,x+width+X(pose.lead),pixelBaseline-R(pose.lift),true,side?1:0,false);
        PixelKnightArm(p,center-arm,y+2,freeX,freeY,false,side?1:0);
        PixelKnightTorso(p,center,y,d,rear,center-hip);
        if(rear)PixelKnightCloth(p,center+1,y+1,trail,-4-R(pose.lean*.24f),R(pose.heel*.18f),true);
        PixelKnightHead(p,center+(side?2:0),y-13,d);
        if(!rear||pose.turn*.5f+pose.x>=1)Blade();
        PixelKnightArm(p,center+arm,y+1,gripX,gripY,true,side?1:0);
    }

    void PoseSwordChoreography3D(){
        var v=walkerVisual;
        if(v==null||!SwordChoreographyActive)return;
        var p=SampleSwordChoreography(bladeSwordSkill.Id,Mathf.Clamp01(1-attack/MeleeSwingDuration));
        v.pelvis.localPosition=new Vector3(p.lean*.012f,.960f-p.drop*.012f,p.lead*.008f);
        v.pelvis.localRotation=Quaternion.Euler(p.drop*2,p.turn*.18f,-p.lean*1.1f);
        v.chest.localRotation=Quaternion.Euler((p.y-13)*1.65f,p.turn*.42f,-p.lean*1.7f);
        v.head.localRotation=Quaternion.Euler(-p.drop*1.4f,-p.turn*.17f,p.lean*.74f);
        for(int i=0;i<2;i++){
            int side=i*2-1;
            var hip=v.pelvis.localPosition+v.pelvis.localRotation*new Vector3(side*.132f,0,0);
            PoseWalkerLeg(v,i,hip,new Vector3(side*.179f,.12f+(i==1?p.lift*.016f:0),
                (i==1?p.lead:p.heel)*.042f),i==1?-p.lift*2:0);
        }
        v.shoulder[1].localRotation=Quaternion.Euler(-83+(p.y-12)*4.1f,Mathf.Clamp(p.x*4.3f,-65,83),9+p.lean*2.2f);
        v.shoulder[0].localRotation=Quaternion.Euler(-28-Mathf.Abs(p.off)*1.5f,-13+p.off*2f,-11);
        v.elbow[1].localRotation=Quaternion.Euler(-53+(p.reach-.55f)*71f,0,0);
        v.elbow[0].localRotation=Quaternion.Euler(-42-p.off,0,0);
        v.hand[1].localRotation=Quaternion.Euler(-8,0,0);
        v.focus.localRotation=Quaternion.Euler(8,p.turn*.34f,-p.angle*.67f);
        PoseWalkerCloth(v,combatClock,.25f+Mathf.Abs(p.lead)*.085f,p.lean*.10f);
    }

    Vector3 SwordChoreographyTip(float t,float radius,float rise){
        float phase=Mathf.Lerp(.19f,.88f,t);
        var p=SampleSwordChoreography(bladeSwordSkill.Id,phase);
        float theta=Mathf.Clamp(p.turn,BladeAngleLow(),BladeAngleHigh())*Mathf.Deg2Rad;
        float reach=radius*Mathf.Clamp(p.reach,.4f,1.12f);
        return walker.position+bladeFacing*new Vector3(Mathf.Sin(theta)*reach,p.elevation+rise,Mathf.Cos(theta)*reach);
    }
    void DisposeSwordChoreography(){
        if(swordCelSprite)Destroy(swordCelSprite);
        if(swordCelTexture)Destroy(swordCelTexture);
        swordCelPixels=null;swordCelCanvas=null;
    }
 }
}