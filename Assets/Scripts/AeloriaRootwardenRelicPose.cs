using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    void PoseWard(Adversary foe,float gait,float amount){
        if(!wardChest||!wardJaw)return;
        float ease=Mathf.SmoothStep(0,1,amount),arc=Mathf.Sin(wardGait);
        float stagger=Mathf.Clamp01(foe.guardStagger/.6f);
        float wind=wardWind>0?ease:0f,reach=wardRelease>0?Mathf.Clamp01(wardRelease/Mathf.Max(.01f,wardReleaseSpan)):0f;
        float elapsed=reach>0?wardReleaseSpan-wardRelease:0f;
        bool charge=wardMove==RootwardenMove.BriarCharge,bloom=wardMove==RootwardenMove.CageBloom,volley=wardMove==RootwardenMove.AmberVolley;
        // Volley pulses at the same three release beats as the amber projectiles.
        float kick=volley&&reach>0?Mathf.Max(WardVolleyRecoil(elapsed,WardPulseAt[0]),Mathf.Max(WardVolleyRecoil(elapsed,WardPulseAt[1]),WardVolleyRecoil(elapsed,WardPulseAt[2]))):0;
        float advance=charge&&reach>0?Mathf.Sin((1-reach)*Mathf.PI):0f;
        float plant=bloom&&reach>0?Mathf.Sin((1-reach)*Mathf.PI):0f;
        bool drop=wardMove==RootwardenMove.KeystoneDrop,fault=wardMove==RootwardenMove.AmberFault;
        float landing=drop&&reach>0?WardVolleyRecoil(elapsed,WardDropImpact):0f;
        float split=fault&&reach>0?WardVolleyRecoil(elapsed,WardFaultImpact):0f;
        float stoneLean=0,twist=0;
        if(wardMove==RootwardenMove.StoneSweep){
            twist=wind>0?wind*36f:-reach*34f;
            stoneLean=wind>0?-wind*6f:reach*17f;
        }else if(wardMove==RootwardenMove.Shackle)stoneLean=wind*4f;
        else if(wardMove==RootwardenMove.RootEruption)stoneLean=-ease*12f;
        else if(charge){stoneLean=wind*21+advance*24;twist=-wind*15+advance*6;}
        else if(bloom)stoneLean=-wind*15+plant*20;
        else if(volley){stoneLean=wind*13+reach*8-kick*14;twist=-wind*10-reach*7;}
        if(drop)stoneLean=-25f*wind+20f*reach+30f*landing;
        if(fault){stoneLean=12f*wind+18f*split;twist=wind*19f-split*32f;}
        if(wardShiftLeft>0)stoneLean=-20f*Mathf.Sin(wardShiftLeft/.86f*Mathf.PI);
        float breath=Mathf.Sin(combatClock*(wardSecond?3.8f:1.68f));
        wardChest.localPosition=new(0,2.047f+gait*Mathf.Abs(arc)*.047f+breath*.023f-(charge?wind*.12f:0)-plant*.075f,0);
        wardChest.localRotation=Quaternion.Euler(stoneLean-stagger*16f+gait*6f+breath*(wardSecond?2.8f:1.35f),
            twist+gait*arc*6f,stagger*8f+foe.hit*12f-arc*gait*3.5f);
        wardJaw.localRotation=Quaternion.Euler(wardMove==RootwardenMove.RootEruption?-18*ease:stagger*-14,
            -twist*.27f,gait*arc*2.9f);
        wardAshMantle.localRotation=Quaternion.Euler(-Mathf.Abs(arc)*gait*13f-advance*34f,arc*gait*4f,breath*2.1f);
        wardAmberKeystone.localScale=Vector3.one*(1+.065f*kick);
        if(wardSecond){
            WardRigSwitch(wardAmberKeystone,false);WardRigSwitch(wardWarmEyes,false);
            WardRigSwitch(wardVioletEyes,true);
            wardFracture.localScale=Vector3.one*(.94f+breath*.039f+.055f*ease+.068f*kick);
        }
        for(int i=0;i<2;i++){
            float side=i==0?-1:1;
            float step=arc*gait*side+(charge?Mathf.Sin(elapsed*23f)*advance*side*.95f:0f);
            wardLegs[i].localPosition=new(side*.63f,1.54f+Mathf.Max(0,-step)*.105f,-.12f+step*.27f);
            wardLegs[i].localRotation=Quaternion.Euler(step*7f,side*6,side*2+gait*arc*3);
            wardAnkles[i].localRotation=Quaternion.Inverse(wardLegs[i].localRotation)*Quaternion.Euler(0,side*3f,0);
            float pitch=12f-step*24f,around=side*-7f,roll=side*9f,elbow=-14f-step*12f;
            if(wardMove==RootwardenMove.RootEruption){
                pitch=-113*ease;roll=side*Mathf.Lerp(16,42,ease);elbow=-34*ease;
            }else if(wardMove==RootwardenMove.StoneSweep&&i==1){
                pitch=wardWind>0?-66*ease:Mathf.Lerp(-19,-79,reach);
                roll=39*ease;around=wardWind>0?38*ease:-58*reach;
                elbow=wardWind>0?-44*ease:-9*reach;
            }else if(wardMove==RootwardenMove.Shackle&&i==0){
                pitch=-99*ease;roll=-28*ease;elbow=-18*ease;
            }else if(charge){
                pitch=i==1?12f-63*wind-49*advance:18f+14*wind+22*advance;
                around=i==1?-21*wind:-9*advance;
                elbow=i==1?-23f-49*wind-24*advance:-36*wind-44*advance;
                roll=side*(8+16*wind);
            }else if(bloom){
                pitch=9f-117*wind-51*plant;roll=side*(13f+27*wind+32*plant);
                elbow=-10-42*wind+24*plant;
            }else if(volley){
                // One clenched knuckle leads the volley; the other hand braces low
                // at the keystone. Keep it visually distinct from the paired bloom.
                pitch=i==1?-47f-34*wind-20*reach+26*kick:-9f-23*wind-10*reach;
                around=side*(i==1?-22f:-31f);roll=-side*(i==1?9f:14f);
                elbow=i==1?-14f-7*wind-17*reach-32*kick:-46f-29*wind;
            }
            if(drop){pitch=-135f*wind-56f*reach+65f*landing; roll=side*(13+29*wind); elbow=-25f-30f*wind;}
            if(fault){pitch=-32f-80f*wind+23*split;around=side*(14+37*wind);roll=side*(11+18f*split);}
            if(wardShiftLeft>0){pitch=-35f-Mathf.Sin(wardShiftLeft/.86f*Mathf.PI)*83;roll=side*31;}
            wardShoulders[i].localRotation=Quaternion.Euler(pitch-stagger*13,around,roll);
            wardElbows[i].localRotation=Quaternion.Euler(elbow,0,side*2f);
        }
    }

    static float WardVolleyRecoil(float elapsed,float cue)
    {
        float since=elapsed-cue;
        return since>=0&&since<.16f?Mathf.Exp(-since*19f):0;
    }

    static void WardRigSwitch(Transform piece,bool visible)
    {
        if(piece&&piece.gameObject.activeSelf!=visible)piece.gameObject.SetActive(visible);
    }

    void PoseWardRuin()
    {
        if(!wardChest||!wardJaw)return;
        wardChest.localPosition=new(0,1.78f,-.16f);
        wardChest.localRotation=Quaternion.Euler(28,0,-8);
        wardJaw.localRotation=Quaternion.Euler(17,4,0);
        for(int i=0;i<2;i++){
            float side=i==0?-1:1;
            wardShoulders[i].localRotation=Quaternion.Euler(-11,side*8,side*12);
            wardElbows[i].localRotation=Quaternion.Euler(-22,0,0);
        }
        WardRigSwitch(wardAmberKeystone,false);WardRigSwitch(wardWarmEyes,false);
        WardRigSwitch(wardVioletEyes,false);WardRigSwitch(wardReliquaryHalo,false);
    }
 }
}
