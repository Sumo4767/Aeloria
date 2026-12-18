using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const float WardFractureThreshold=.52f;
    const float WardDropImpact=.49f,WardDropTime=.74f,WardDropRadius=2.30f;
    const float WardFaultImpact=.23f,WardFaultTime=.72f,WardFaultWidth=1.06f;
    readonly Vector3[] wardFaultA=new Vector3[2],wardFaultB=new Vector3[2];
    readonly LineRenderer[] wardFaultLines=new LineRenderer[2];
    readonly LineRenderer[] wardFaultShoulders=new LineRenderer[4];
    Vector3 wardDropAt;
    LineRenderer wardDropMark;
    bool wardFractureContact;

    static bool WardFractureMove(RootwardenMove move)=>move==RootwardenMove.KeystoneDrop||move==RootwardenMove.AmberFault;
    static bool WardDropContains(Vector3 landing,Vector3 feet)=>Mathf.Abs(feet.y-landing.y)<1.30f&&
        FlatDistance(landing,feet)<=WardDropRadius;
    static bool WardFaultContains(Vector3 a,Vector3 b,Vector3 feet)=>Mathf.Abs(feet.y-a.y)<1.30f&&
        FlatDistance(a,b)>.9f&&WardLineOffset(a,b,feet)<=WardFaultWidth*WardFaultWidth;

    bool StartWardFractureMove(RootwardenMove move,Vector3 heading){
        if(!WardFractureMove(move))return false;
        wardFractureContact=false;
        var side=Vector3.Cross(Vector3.up,heading);
        if(move==RootwardenMove.KeystoneDrop){
            // Lock the landing once. The raised diamond and impact use the same center and width.
            float runway=WardRunway(wardFrom,heading);
            wardDropAt=ClampWardFoot(wardFrom+heading*Mathf.Min(FlatDistance(wardFrom,walker.position),runway));
            wardDropMark??=WardStroke("Rootwarden / Keystone Drop landing diamond",9);
            wardWind=wardWindMax=1.09f;
            PlayDefenseSound(3,wardFrom+Vector3.up*1.5f);
        }else{
            // Offset the gap toward the interior, away from the likely wall a player is hugging.
            Vector3 aimed=ClampWardFoot(walker.position);
            float offset=Vector3.Dot(wardCenter-aimed,side)<0?-2.80f:2.80f;
            Vector3 gap=ClampWardFoot(aimed+side*offset);
            for(int i=0;i<2;i++){
                Vector3 to=side*(i==0?-1f:1f);
                wardFaultA[i]=ClampWardFoot(gap+to*2.13f);
                wardFaultB[i]=ClampWardFoot(gap+to*9.75f);
                wardFaultA[i].y=wardFaultB[i].y=wardCenter.y+.075f;
                wardFaultLines[i]??=WardStroke("Rootwarden / Amber Fault seam "+i,15);
                for(int edge=0;edge<2;edge++)wardFaultShoulders[i*2+edge]??=WardStroke("Rootwarden / Amber Fault edge "+i+"/"+edge,2);
            }
            wardWind=wardWindMax=1.42f;
            AeloriaCastSound(2);
        }
        PaintWardFractureMove(0,false);
        return true;
    }
    bool ReleaseWardFractureMove(){
        if(!WardFractureMove(wardMove))return false;
        bool plunge=wardMove==RootwardenMove.KeystoneDrop;
        wardReleaseSpan=wardRelease=plunge?WardDropTime:WardFaultTime;
        wardRecover=wardReleaseSpan+(plunge?1.23f:1.34f);
        return true;
    }
    bool TickWardFractureMove(Adversary foe,float elapsed){
        if(!WardFractureMove(wardMove))return false;
        bool plunge=wardMove==RootwardenMove.KeystoneDrop;
        float impact=plunge?WardDropImpact:WardFaultImpact;
        if(plunge){
            float t=Mathf.Clamp01(elapsed/impact);
            foe.root.position=Vector3.Lerp(wardFrom,wardDropAt,t)+Vector3.up*(Mathf.Sin(Mathf.PI*t)*1.46f);
        }
        if(!wardFractureContact&&elapsed>=impact){
            wardFractureContact=true;
            if(plunge){
                BossBurst(wardDropAt,0,BossInk.Amber,1.24f,26,wardAxis);
                PlayDefenseSound(3,wardDropAt+Vector3.up*.50f);
                if(WardDropContains(wardDropAt,walker.position)&&WardLine(wardDropAt,walker.position))
                    ApplyWalkerHarm(foe,30f,false);
            }else{
                AeloriaCastSound(0);
                bool harms=false;
                for(int i=0;i<2;i++){
                    var a=wardFaultA[i];var b=wardFaultB[i];
                    if(FlatDistance(a,b)<.9f)continue;
                    for(int j=1;j<=4;j++)BossBurst(Vector3.Lerp(a,b,j*.19f),0,BossInk.Root,j==2?.64f:0,8,b-a,38f);
                    var toward=b-a;float t=Mathf.Clamp01(Vector3.Dot(walker.position-a,toward)/toward.sqrMagnitude);
                    harms|=WardFaultContains(a,b,walker.position)&&WardLine(a+toward*t,walker.position);
                }
                if(harms)ApplyWalkerHarm(foe,24f,false);
            }
            if(wardBoss!=foe||!foe.root||!foe.root.gameObject.activeSelf)return true;
        }
        PaintWardFractureMove(Mathf.Clamp01(elapsed/wardReleaseSpan),true);
        return true;
    }
    bool PaintWardFractureMove(float t,bool release){
        if(!WardFractureMove(wardMove))return false;
        if(wardMove==RootwardenMove.KeystoneDrop){
            var mark=wardDropMark;
            var side=Vector3.Cross(Vector3.up,wardAxis);
            mark.enabled=true;
            float lift=wardFractureContact?.075f:.17f;
            for(int i=0;i<9;i++){
                // Eight corners produce an angular footprint, not a red target circle.
                float angle=i*Mathf.PI*.25f;
                var d=wardAxis*Mathf.Cos(angle)+side*Mathf.Sin(angle);
                mark.SetPosition(i,wardDropAt+d*(WardDropRadius*1.083f)+Vector3.up*(lift+(i%2==0?.105f:0)));
            }
            mark.startWidth=mark.endWidth=release&&wardFractureContact?Mathf.Lerp(.23f,.072f,t):Mathf.Lerp(.055f,.135f,t);
            InkWard(mark,Color.Lerp(WardBriar,WardWhite,release?.68f:t*.57f));
        }else for(int i=0;i<wardFaultLines.Length;i++){
            var mark=wardFaultLines[i];var a=wardFaultA[i];var b=wardFaultB[i];
            mark.enabled=FlatDistance(a,b)>.9f;
            var side=Vector3.Cross(Vector3.up,(b-a).normalized);
            for(int j=0;j<mark.positionCount;j++){
                float along=j/(mark.positionCount-1f);
                var zig=side*(j%2==0?-.29f:.29f);
                float lift=release&&wardFractureContact?(j%2==0?.14f:Mathf.Lerp(.95f,.24f,t)):.12f;
                mark.SetPosition(j,Vector3.Lerp(a,b,along)+zig+Vector3.up*lift);
            }
            for(int edge=0;edge<2;edge++){
                var shoulder=wardFaultShoulders[i*2+edge];
                Vector3 border=side*(edge==0?-WardFaultWidth:WardFaultWidth)+Vector3.up*.035f;
                shoulder.enabled=mark.enabled;shoulder.SetPosition(0,a+border);shoulder.SetPosition(1,b+border);
                shoulder.startWidth=shoulder.endWidth=.043f+t*.022f;
                InkWard(shoulder,Color.Lerp(WardPurple,WardWhite,t*.21f));
            }
            mark.startWidth=mark.endWidth=Mathf.Lerp(.065f,release?.26f:.177f,t);
            InkWard(mark,Color.Lerp(WardPurple,WardWhite,release?(wardFractureContact?.72f:.41f):t*.56f));
        }
        return true;
    }
    void ClearWardFractureStrokes(){
        if(wardDropMark)wardDropMark.enabled=false;
        foreach(var line in wardFaultLines)if(line)line.enabled=false;
        foreach(var line in wardFaultShoulders)if(line)line.enabled=false;
    }
 }
}
