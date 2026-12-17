using UnityEngine;
using UnityEngine.Rendering;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        Material schoolInk;
        LineRenderer schoolBolt,schoolBoltCore,schoolBurst,schoolWard,schoolWardUpper,schoolMend,schoolDeskRune;
        AudioSource schoolVoice;
        AudioClip[] schoolNotes;

        void InitSchoolMagicFeedback()
        {
            var shader=Resources.Load<Shader>("AeloriaBladeInk");
            if(shader&&shader.isSupported)
            {
                schoolInk=new Material(shader){name="Solvath school / rune pigment"};
                schoolBolt=MakeSchoolLine("Cinder dart flight",7);
                schoolBoltCore=MakeSchoolLine("Hot cinder centre",3);
                schoolBurst=MakeSchoolLine("School rune burst",13);
                schoolWard=MakeSchoolLine("Bark Ward plates",17);
                schoolWardUpper=MakeSchoolLine("Bark Ward upper runes",8);
                schoolMend=MakeSchoolLine("Mend Thread stitch",25);
                schoolDeskRune=MakeSchoolLine("First lesson / practice rune",12);
            }
            schoolVoice=AelVoice("Solvath school spell cues",.22f,.68f,91);
            schoolNotes=new AudioClip[4];
            string[] label={"Cinder Dart / soft strike","Bark Ward / wood and glass","Mend Thread / bowed strings","First lesson / three quiet chimes"};
            for(int i=0;i<4;i++)schoolNotes[i]=AelClip(label[i],ComposeSchoolCue(i),1);
        }
        void DisposeSchoolMagic()
        {
            if(schoolInk)Destroy(schoolInk);
            schoolInk=null;
        }

        LineRenderer MakeSchoolLine(string label,int count)
        {
            var go=new GameObject(label);go.transform.SetParent(transform,false);
            var r=go.AddComponent<LineRenderer>();
            r.useWorldSpace=true;r.sharedMaterial=schoolInk;r.positionCount=count;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.textureMode=LineTextureMode.Stretch;r.alignment=LineAlignment.View;
            r.numCornerVertices=0;r.numCapVertices=0;r.enabled=false;return r;
        }
        static void SetSchoolLine(LineRenderer line,Color c,float w,float alpha)
        {
            line.startColor=new Color(c.r,c.g,c.b,alpha);
            line.endColor=new Color(c.r,c.g,c.b,alpha*.72f);
            line.startWidth=w;line.endWidth=w*.76f;
        }
        static bool SchoolLineActive(LineRenderer line,bool active)
        {
            if(!line)return false;
            line.enabled=active;
            return active;
        }
        void SchoolSignal(int tone,Vector3 p,bool sound=true)
        {
            schoolBurstTone=tone;schoolBurstOrigin=p;schoolBurstLeft=tone==3?.75f:.34f;
            if(!sound||!schoolVoice||schoolNotes==null||aelEffectsGain<=.001f)return;
            schoolVoice.transform.position=p;schoolVoice.PlayOneShot(schoolNotes[Mathf.Clamp(tone,0,3)],aelEffectsGain*.66f);
        }

        void UpdateSchoolMagicDrawing()
        {
            if(!walker)return;
            Vector3 p=walker.position;float t=combatClock;
            if(SchoolLineActive(schoolDeskRune,screen==Screen.Play&&FlatDistance(p,SolvathLessonDesk)<14.5f))
            {
                Vector3 center=SolvathLessonDesk+Vector3.up*.42f;
                var c=schoolMagicKnown?new Color(.59f,.82f,.64f):new Color(.93f,.78f,.43f);
                SetSchoolLine(schoolDeskRune,c,.040f,.71f);
                for(int i=0;i<12;i++)
                {
                    int j=i%5;
                    float a=j*2*Mathf.PI/5;
                    schoolDeskRune.SetPosition(i,center+new Vector3(Mathf.Cos(a)*.32f,Mathf.Sin(a)*.30f,0));
                }
            }
            if(SchoolLineActive(schoolBolt,schoolDartLeft>0))
            {
                SchoolLineActive(schoolBoltCore,true);
                SetSchoolLine(schoolBolt,SchoolSpellPigments[0],.112f,.84f);
                SetSchoolLine(schoolBoltCore,new Color(1f,.86f,.51f),.067f,1);
                float travel=SchoolDartRange-schoolDartLeft;
                // Snap the silhouette rather than drawing a continuously wavy energy hose.
                float step=Mathf.Floor(t*19)/19f;
                var cross=Vector3.Cross(schoolDartPath,Vector3.up).normalized;
                for(int i=0;i<7;i++)
                {
                    float n=i/6f;
                    var q=schoolDartPosition-schoolDartPath*(Mathf.Min(1.15f,travel)*n);
                    q+=cross*Mathf.Sin(step*56+n*8)*.095f*n+Vector3.up*Mathf.Cos(step*31+n*9)*.065f*n;
                    schoolBolt.SetPosition(i,q);
                }
                schoolBoltCore.SetPosition(0,schoolDartPosition+schoolDartPath*.13f);
                schoolBoltCore.SetPosition(1,schoolDartPosition-schoolDartPath*.10f);
                schoolBoltCore.SetPosition(2,schoolDartPosition-schoolDartPath*.28f);
            }
            else SchoolLineActive(schoolBoltCore,false);
            if(SchoolLineActive(schoolWard,schoolWardLeft>0))
            {
                SchoolLineActive(schoolWardUpper,true);
                var c=Color.Lerp(SchoolSpellPigments[1],Color.white,Mathf.Clamp01(schoolWardPulse/.28f)*.72f);
                float fade=Mathf.Min(1,schoolWardLeft*2.7f);
                SetSchoolLine(schoolWard,c,.059f,fade*.83f);
                SetSchoolLine(schoolWardUpper,c,.046f,fade*.76f);
                for(int i=0;i<17;i++)
                {
                    float a=i*Mathf.PI/8+t*.51f;
                    float r=i%2==0?1.0f:.96f;
                    schoolWard.SetPosition(i,p+new Vector3(Mathf.Cos(a)*r,i%2==0?.46f:.67f,Mathf.Sin(a)*r));
                }
                for(int i=0;i<8;i++)
                {
                    float a=i*2*Mathf.PI/7-t*.39f;
                    schoolWardUpper.SetPosition(i,p+new Vector3(Mathf.Cos(a)*.76f,1.14f+(i%2==0?.18f:0),Mathf.Sin(a)*.76f));
                }
            }
            else SchoolLineActive(schoolWardUpper,false);
            if(SchoolLineActive(schoolMend,schoolMendLeft>0))
            {
                SetSchoolLine(schoolMend,SchoolSpellPigments[2],.046f,Mathf.Min(.91f,schoolMendLeft*1.8f));
                for(int i=0;i<25;i++)
                {
                    float f=i/24f;
                    float a=t*3.25f+f*9.2f;
                    float r=.68f-.28f*f;
                    schoolMend.SetPosition(i,p+new Vector3(Mathf.Cos(a)*r,.15f+1.75f*f,Mathf.Sin(a)*r));
                }
            }
            if(SchoolLineActive(schoolBurst,schoolBurstLeft>0))
            {
                float length=schoolBurstTone==3?.75f:.34f;
                float f=1-schoolBurstLeft/length,r=.16f+f*.93f;
                var c=schoolBurstTone==3?new Color(1f,.78f,.43f):SchoolSpellPigments[schoolBurstTone];
                SetSchoolLine(schoolBurst,c,.049f+(.03f*(1-f)),Mathf.Clamp01((1-f)*1.45f));
                for(int i=0;i<13;i++)
                {
                    float a=i*Mathf.PI/6+t*.34f;
                    float s=i%2==0?1:.57f;
                    schoolBurst.SetPosition(i,schoolBurstOrigin+new Vector3(Mathf.Cos(a)*r*s,f*.43f+((i%2==0)?.07f:-.04f),Mathf.Sin(a)*r*s));
                }
            }
        }

        static float[] ComposeSchoolCue(int cue)
        {
            float duration=cue==3?.86f:cue==2?.74f:cue==1?.49f:.27f;
            var data=new float[Mathf.RoundToInt(AelSoundRate*duration)];
            var rng=new System.Random(617+13*cue);
            float phase=0,smear=0;
            float[] chord={220f,293.66f,349.23f};
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)AelSoundRate,f=t/duration,tail=Mathf.Pow(1-f,1.31f);
                phase+=(cue==0?370f-171f*f:cue==1?175f:cue==2?244f:200f)/AelSoundRate;
                float noise=(float)(rng.NextDouble()*2-1);
                smear=Mathf.Lerp(smear,noise,.14f);
                float wave=Mathf.Sin(phase*6.283185f);
                if(cue==0)wave=.15f*wave+.59f*smear+.14f*noise;
                else if(cue==1)wave=.32f*wave+.14f*Mathf.Sin(phase*12.56637f)+.065f*noise*Mathf.Exp(-t*21);
                else
                {
                    wave=0;
                    for(int n=0;n<3;n++)
                    {
                        float local=t-n*(cue==3?.111f:.076f);
                        if(local<0)continue;
                        wave+=Mathf.Sin(local*(chord[n]+(cue==2?37:0))*Mathf.PI*2)*Mathf.Clamp01(local*(cue==3?92:16))*
                            Mathf.Exp(-local*(cue==3?5.1f:3.4f))*.23f;
                    }
                }
                float bloom=Mathf.Clamp01(t*(cue==0?135:cue==1?86:32));
                data[i]=wave*bloom*tail*.62f;
            }
            return data;
        }

        void AelHudSchoolMagic()
        {
            if(!schoolMagicKnown)return;
            int selected=Mathf.Clamp(schoolSpell,0,2);
            var tint=SchoolSpellPigments[selected];
            float y=aelH-(stage>0?175:79),x=aelW-263,w=241;
            AelHudPlate(x,y,w,57,tint);
            AelLabel(x+10,y+2,120,18,"SOLVATH RUNES",10,aelBone,true);
            AelLabel(x+102,y+2,129,18,"["+BoundName(Binding.SchoolSelect)+"] Cycle  ["+BoundName(Binding.SchoolCast)+"] Cast",10,aelDull,true,TextAnchor.MiddleRight);
            AelLabel(x+10,y+18,143,20,SchoolSpellNames[selected],13,tint,true);
            string detail=schoolCooldown[selected]>.01f?schoolCooldown[selected].ToString("0.0")+" s":
                SchoolSpellCosts[selected].ToString("0")+" mana";
            AelLabel(x+147,y+18,83,20,detail,11,energy>=SchoolSpellCosts[selected]?aelBone:aelBlood,true,TextAnchor.MiddleRight);
            for(int i=0;i<3;i++)
            {
                float ready=1-schoolCooldown[i]/SchoolSpellCooldowns[i];
                AelHudGauge(x+10+i*74,y+41,70,7,ready,i==selected?SchoolSpellPigments[i]:aelDull,false);
            }
        }
    }
}
