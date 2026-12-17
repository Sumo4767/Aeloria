using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const float ArcOneEndBeatSeconds=7.6f,ArcOneEndDissolveSeconds=1.45f;
        const int ArcOneEndBeats=3;
        readonly Texture2D[] arcCinematicInks=new Texture2D[6];
        Action arcOneEndCallback;
        float arcOneEndAt;
        int arcOneEndFate;
        int ArcOneEndBeat=>Mathf.Clamp((int)((Time.unscaledTime-arcOneEndAt)/ArcOneEndBeatSeconds),0,ArcOneEndBeats-1);

        // Progression owns whether/when the first arc is finished, and owns the save.
        // The cinematic does not teleport the player or advance the campaign.
        void BeginArcOneEndCinematic(Action onFinished)
        {
            if(!sessionStarted||screen!=Screen.Play)return;
            arcOneEndAt=Time.unscaledTime;
            arcOneEndFate=rootFate;
            arcOneEndCallback=onFinished;
            SetStoryScreen(Screen.ArcOneEnding);
        }

        void FinishArcOneEndCinematic()
        {
            if(screen!=Screen.ArcOneEnding)return;
            var done=arcOneEndCallback;
            arcOneEndCallback=null;
            SetStoryScreen(Screen.Play);
            UpdateStoryCamera(true);
            done?.Invoke();
        }

        void AdvanceArcOneEndCinematic()
        {
            if(ArcOneEndBeat==ArcOneEndBeats-1)FinishArcOneEndCinematic();
            else {
                arcOneEndAt=Time.unscaledTime-(ArcOneEndBeat+1)*ArcOneEndBeatSeconds-.015f;
                AeloriaMenuSound(false);
            }
        }

        void TickArcOneEndCinematic(Keyboard keys)
        {
            if(escapePressed||Time.unscaledTime-arcOneEndAt>=ArcOneEndBeatSeconds*ArcOneEndBeats)FinishArcOneEndCinematic();
            else if(keys?.enterKey.wasPressedThisFrame==true||keys?.numpadEnterKey.wasPressedThisFrame==true)AdvanceArcOneEndCinematic();
        }

        void DrawArcOneEnding()
        {
            int beat=ArcOneEndBeat;
            float age=Mathf.Clamp(Time.unscaledTime-arcOneEndAt-beat*ArcOneEndBeatSeconds,0,ArcOneEndBeatSeconds);
            string title,caption;
            int plate;
            if(beat==0)
            {
                title="What the roots kept";
                caption=arcOneEndFate==1?
                    "The roots close over the wound. Beneath Solvath, the Root-Spire keeps its quiet, imperfect beat.":
                    arcOneEndFate==2?
                    "Light runs out through the broken roots. The valley goes still, then the wind comes back.":
                    "The old roots still hum beneath Solvath. For the first time since Ashward, the valley has gone quiet.";
                plate=arcOneEndFate==2?2:1;
            }else if(beat==1){
                title="The sky edge";
                caption="At the last lantern the road ends. A wind-skiff slips out over the cloud sea, following a current that was not there before.";
                plate=3;
            }else{
                title="Veridia";
                caption="Beyond the clouds, the Crown of Brass cuts the sky. Searchlights start combing the descent lane.";
                plate=4;
            }
            if(Event.current.type==EventType.Repaint)
            {
                float t=age/ArcOneEndBeatSeconds;
                if(beat!=0&&age<ArcOneEndDissolveSeconds){
                    int from=beat==1?(arcOneEndFate==2?2:1):3;
                    DrawArcCinematicInk(from,1f);
                    DrawArcCinematicInk(plate,t,ArcOneSkyBlend(age));
                }else DrawArcCinematicInk(plate,t);
                DrawCinematicMotes(Time.unscaledTime-arcOneEndAt,3,new Color(.76f,.78f,.79f));
                float fade=ArcOneSkyEndVeil(beat,age);
                if(fade>.005f)AelFill(0,0,aelW,aelH,new Color(.018f,.018f,.027f,fade));
            }
            DrawCinematicBand("ARC I   /   THE ROOT-SPIRE",title,caption,beat,ArcOneEndBeats,
                age/ArcOneEndBeatSeconds,beat==ArcOneEndBeats-1?"Return   [Enter]":"Continue   [Enter]","Skip ending   [Esc]",
                AdvanceArcOneEndCinematic,FinishArcOneEndCinematic);
        }

        static float ArcOneSkyBlend(float age)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(age/ArcOneEndDissolveSeconds));
        static float ArcOneSkyEndVeil(int beat,float age){
            if(beat==0)return 1-Mathf.SmoothStep(0,1,Mathf.Clamp01(age/1.07f));
            if(beat==ArcOneEndBeats-1)return Mathf.SmoothStep(0,1,Mathf.Clamp01((age-ArcOneEndBeatSeconds+1.08f)/1.08f));
            return 0;
        }

        void DrawCinematicBand(string chapter,string title,string caption,int beat,int total,float progress,
            string next,string skip,Action advance,Action close)
        {
            float h=160,y=aelH-h,x=(aelW-Mathf.Min(aelW-76,1100))*.5f;
            float w=aelW-2*x;
            var ink=new Color(.032f,.023f,.041f);
            AelFill(0,0,aelW,28,ink);
            AelFill(0,y,aelW,h,ink);
            AelFill(x,y+1,w,1,aelGold);
            AelFill(x+1,y+5,37,2,aelGold);
            AelFill(x+41,y+5,7,2,aelBlood);
            AelLabel(x,y+15,w-220,21,chapter,12,aelGold,true);
            AelLabel(x,y+37,w-245,45,title,37,aelBone,true);
            AelLabel(x,y+87,Mathf.Min(722,w-244),52,caption,19,aelBone);
            for(int i=0;i<total;i++){
                float mark=x+i*37;
                AelFill(mark,y+143,31,2,i<beat?aelGold:aelBorder);
                if(i==beat)AelFill(mark,y+143,31*Mathf.Clamp01(progress),2,aelGold);
            }
            float bx=x+w-203;
            if(AelAction(bx,y+44,203,39,next,true)){advance();return;}
            if(AelAction(bx,y+92,203,35,skip))close();
        }

        void DrawCinematicMotes(float age,int beat,Color ink)
        {
            for(int i=0;i<27;i++)
            {
                float u=Mathf.Repeat(i*.389f+age*(.003f+(i%5)*.0018f)+beat*.13f,1);
                float v=Mathf.Repeat(i*.157f+beat*.17f-age*(.006f+i%4*.002f),1);
                float warm=.14f+Mathf.PingPong(age*.63f+i*.38f,.43f);
                var shade=new Color(ink.r,ink.g,ink.b,warm);
                float x=Mathf.Floor(u*aelW/3)*3,y=Mathf.Floor((31+v*(aelH-194))/3)*3;
                AelFill(x,y,i%6==0?5:2,2,shade);
            }
        }

        void DrawCinematicFade(float age,float length)
        {
            float open=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.56f));
            float close=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-length+.41f)/.41f));
            float alpha=Mathf.Max(open,close);
            if(alpha>.005f)AelFill(0,0,aelW,aelH,new Color(.021f,.017f,.032f,alpha));
        }

        void DisposeArcCinematicInk()
        {
            for(int i=0;i<arcCinematicInks.Length;i++)
                if(arcCinematicInks[i]){Destroy(arcCinematicInks[i]);arcCinematicInks[i]=null;}
            arcOneEndCallback=null;
        }
    }
}
