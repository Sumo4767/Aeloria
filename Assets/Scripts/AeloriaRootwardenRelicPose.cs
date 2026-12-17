using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    void PoseWard(Adversary foe,float gait,float amount){
        if(!wardChest||!wardJaw)return;
        float ease=Mathf.SmoothStep(0,1,amount),arc=Mathf.Sin(wardGait);
        float stagger=Mathf.Clamp01(foe.guardStagger/.6f);
        float wind=wardWind>0?ease:0f,reach=wardRelease>0?Mathf.Clamp01(wardRelease/.33f):0f;
        float stoneLean=0,twist=0;
        if(wardMove==RootwardenMove.StoneSweep){
            twist=wind>0?wind*36f:-reach*34f;
            stoneLean=wind>0?-wind*6f:reach*17f;
        }else if(wardMove==RootwardenMove.Shackle)stoneLean=wind*4f;
        else if(wardMove==RootwardenMove.RootEruption)stoneLean=-ease*12f;
        float breath=Mathf.Sin(combatClock*(wardSecond?3.8f:1.68f));
        wardChest.localPosition=new(0,2.047f+gait*Mathf.Abs(arc)*.047f+breath*.023f,0);
        wardChest.localRotation=Quaternion.Euler(stoneLean-stagger*16f+gait*6f+breath*(wardSecond?2.8f:1.35f),
            twist+gait*arc*6f,stagger*8f+foe.hit*12f-arc*gait*3.5f);
        wardJaw.localRotation=Quaternion.Euler(wardMove==RootwardenMove.RootEruption?-18*ease:stagger*-14,
            -twist*.27f,gait*arc*2.9f);
        wardAshMantle.localRotation=Quaternion.Euler(-Mathf.Abs(arc)*gait*13f,arc*gait*4f,breath*2.1f);
        if(wardSecond){
            WardRigSwitch(wardAmberKeystone,false);WardRigSwitch(wardWarmEyes,false);
            WardRigSwitch(wardVioletEyes,true);
            wardFracture.localScale=Vector3.one*(.94f+breath*.039f+.055f*ease);
        }
        for(int i=0;i<2;i++){
            float side=i==0?-1:1;
            float step=arc*gait*side;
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
            }
            wardShoulders[i].localRotation=Quaternion.Euler(pitch-stagger*13,around,roll);
            wardElbows[i].localRotation=Quaternion.Euler(elbow,0,side*2f);
        }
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
