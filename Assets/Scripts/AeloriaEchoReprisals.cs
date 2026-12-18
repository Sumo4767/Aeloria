using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // Each keeper answers a wound once per threshold. The markings stay at the
    // point of invocation, so circling or retreating before the strike is safe.
    Adversary reprisalOwner;
    float reprisalClock;
    int reprisalCount;
    Vector3 reprisalOrigin;
    readonly LineRenderer[] reprisalMarks=new LineRenderer[8];
    int reprisalSize;
    void EndReprisal(){
        for(int i=0;i<reprisalSize;i++)reprisalMarks[i].enabled=false;
        reprisalSize=0;reprisalClock=0;
    }
    void TickReprisals(float dt){
        var e=meridianArena==1&&wardActive&&!wardWon&&WardCombatZone(walker.position,wardCenter)?wardBoss:
            meridianArena==2&&arcOneSpiderFighting&&!arcOneSpiderDefeated?arcOneSpider:
            meridianArena==0&&TetherTargetable(rival)&&FlatDistance(walker.position,rival.root.position)<13?rival:null;
        if(!TetherTargetable(e))e=null;
        if(e!=reprisalOwner){
            EndReprisal();reprisalOwner=e;reprisalCount=0;
        }
        if(e==null||e.max<=0)return;
        bool silk=e==arcOneSpider,chain=e==wardBoss;
        float radius=silk?1.84f:chain?2.1f:1.56f;
        if(reprisalSize==0){
            if(reprisalCount>=2||e.health/e.max>(reprisalCount==0?.72f:.32f)||e.pending)return;
            reprisalCount++;reprisalClock=2.18f;
            reprisalOrigin=walker.position;
            if(chain)reprisalOrigin.y=wardCenter.y+.095f;
            else if(silk)reprisalOrigin.y=arcOneSpiderFloor.y+.095f;
            else reprisalOrigin.y=SolHeight(walker.position.x,walker.position.z)+.095f;
            reprisalSize=silk?7:chain?5:4;
            var heading=e.root.position-walker.position;heading.y=0;
            if(heading.sqrMagnitude<.01f)heading=Vector3.forward;
            var q=Quaternion.LookRotation(heading);
            for(int i=0;i<reprisalSize;i++){
                var l=reprisalMarks[i];
                if(!l){l=reprisalMarks[i]=MakeRing(transform,"Reprisal / sealed ground");l.widthMultiplier=.121f;}
                Vector3 spot=reprisalOrigin;
                if(i>0){
                    var axis=silk?Wheel((i-1)*Mathf.PI/3)*5:
                        chain?Wheel((i-1)*Mathf.PI/2)*3.85f:Vector3.right*(i-2)*3.4f+Vector3.forward*3;
                    spot+=q*Quaternion.Euler(0,reprisalCount==1?0:45,0)*axis;
                }
                if(!chain&&!silk)spot.y=SolHeight(spot.x,spot.z)+.1f;
                l.transform.position=spot;l.transform.localScale=Vector3.one*radius;l.enabled=true;
                SetRing(l,silk?new Color(.66f,.81f,1):chain?goldVein:ember);
            }
            StoryNote(silk?"Widow's cradle. Slip between the eggs.":chain?"The eye opens. Move between the chains.":"A choir of blades. Break away from the seals.");
        }
        reprisalClock=Mathf.Max(0,reprisalClock-dt);
        for(int i=0;i<reprisalSize;i++)reprisalMarks[i].widthMultiplier=.08f+.16f*(1-reprisalClock/2.18f);
        if(reprisalClock>0)return;
        bool hit=false;
        for(int i=0;i<reprisalSize;i++){
            var at=reprisalMarks[i].transform.position;
            hit|=FlatDistance(walker.position,at)<radius;
            BossBurst(at,radius,silk?BossInk.Silk:chain?BossInk.Amber:BossInk.Ember,.13f,10);
        }
        EndReprisal();if(hit)ApplyWalkerHarm(e,chain?21:silk?16:13,false);
    }
 }
}
