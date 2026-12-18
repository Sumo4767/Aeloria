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
            schoolNotes=new AudioClip[SchoolCount+1];
            for(int i=0;i<schoolNotes.Length;i++)
                schoolNotes[i]=AelClip(i==SchoolLearningCue?"Learning a rune / three quiet chimes":SchoolSpellNames[i]+" / original rune cue",ComposeSchoolCue(i),1);
            InitSchoolExtendedArt();
            InitCombatBlooms();
        }
        void DisposeSchoolMagic()
        {
            DisposeCombatBlooms();
            DisposeSchoolExtendedArt();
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
            schoolBurstTone=tone;schoolBurstOrigin=p;schoolBurstLeft=tone==SchoolLearningCue?.75f:.34f;
            QueueSchoolRune(tone,p,false);
            if(sound)PlaySchoolCue(tone,p,.68f);
        }
        void PlaySchoolCue(int tone,Vector3 p,float volume)
        {
            if(!schoolVoice||schoolNotes==null||aelEffectsGain<=.001f)return;
            schoolVoice.transform.position=p;
            schoolVoice.PlayOneShot(schoolNotes[Mathf.Clamp(tone,0,SchoolCount)],aelEffectsGain*volume);
        }

        void UpdateSchoolMagicDrawing()
        {
            if(!walker)return;
            Vector3 p=walker.position;float t=combatClock;
            if(SchoolLineActive(schoolDeskRune,screen==Screen.Play&&FlatDistance(p,SolvathLessonDesk)<14.5f))
            {
                Vector3 center=SolvathLessonDesk+Vector3.up*.42f;
                var c=HasAvailableRunes?new Color(.59f,.82f,.64f):new Color(.93f,.78f,.43f);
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
                float length=schoolBurstTone==SchoolLearningCue?.75f:.34f;
                float f=1-schoolBurstLeft/length,r=.16f+f*.93f;
                var c=schoolBurstTone==SchoolLearningCue?new Color(1f,.78f,.43f):SchoolSpellPigments[schoolBurstTone];
                SetSchoolLine(schoolBurst,c,.049f+(.03f*(1-f)),Mathf.Clamp01((1-f)*1.45f));
                for(int i=0;i<13;i++)
                {
                    float a=i*Mathf.PI/6+t*.34f;
                    float s=i%2==0?1:.57f;
                    schoolBurst.SetPosition(i,schoolBurstOrigin+new Vector3(Mathf.Cos(a)*r*s,f*.43f+((i%2==0)?.07f:-.04f),Mathf.Sin(a)*r*s));
                }
            }
            DrawSchoolOrnament();
        }

        static float[] ComposeSchoolCue(int cue)
        {
            float[] roots={370,175,244,454,329,206,472,136,352,288,261,196,306};
            float[] lengths={.27f,.49f,.74f,.59f,.34f,.38f,.35f,.48f,.62f,.25f,.81f,.85f,.86f};
            float root=roots[cue],duration=lengths[cue];
            var data=new float[Mathf.RoundToInt(AelSoundRate*duration)];
            var rng=new System.Random(617+13*cue);
            float phase=0,smear=0;
            bool chord=cue==2||cue==3||cue==8||cue==10||cue==11||cue==SchoolLearningCue;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)AelSoundRate,f=t/duration;
                float tail=Mathf.Pow(1-f,1.31f);
                phase+=root*(cue==4?.61f+.84f*f:cue==6||cue==9?1.25f-.85f*f:cue==0?1f-.46f*f:1f)/AelSoundRate;
                float noise=(float)(rng.NextDouble()*2-1);
                smear=Mathf.Lerp(smear,noise,cue==6?.32f:.14f);
                float s=Mathf.Sin(phase*6.283185f),wave;
                if(cue==0||cue==6||cue==9)
                    wave=.15f*s+(.48f*smear+.13f*noise)*(cue==6?.59f+.41f*Mathf.Sin(f*18)*Mathf.Sin(f*18):1);
                else if(!chord)
                    wave=.32f*s+.14f*Mathf.Sin(phase*12.56637f)+.065f*noise*Mathf.Exp(-t*18);
                else
                {
                    wave=0;
                    for(int n=0;n<3;n++)
                    {
                        float local=t-n*(cue==SchoolLearningCue?.11f:.059f);
                        if(local<0)continue;
                        float ratio=n==0?1:n==1?1.3333f:n==2&&cue is 2 or 10?1.59f:1.50f;
                        wave+=Mathf.Sin(local*root*ratio*Mathf.PI*2)*Mathf.Clamp01(local*(cue==SchoolLearningCue?92:18))*
                            Mathf.Exp(-local*(cue is 3 or 11?4.4f:3.4f))*.23f;
                    }
                }
                float bloom=Mathf.Clamp01(t*(cue is 0 or 6 or 9?120:cue is 1 or 5 or 7?80:30));
                data[i]=wave*bloom*tail*.62f;
            }
            return data;
        }

        void AelHudSchoolMagic()
        {
            if(!HasAvailableRunes)return;
            int selected=AvailableRune();
            var tint=RuneInk(selected);
            float y=aelH-(stage>0?190:90),x=aelW-263,w=241;
            AelHudPlate(x,y,w,70,tint);
            AelLabel(x+10,y+2,113,18,selected>=SchoolCount?"GRIMOIRE SPELL":"SOLVATH RUNES",10,aelBone,true);
            AelLabel(x+107,y+2,124,18,"["+BoundName(Binding.SchoolPrevious)+"] ‹  ["+BoundName(Binding.SchoolSelect)+"] ›  ["+BoundName(Binding.SchoolCast)+"] Cast",10,aelDull,true,TextAnchor.MiddleRight);
            AelLabel(x+10,y+17,151,21,RuneName(selected),14,tint,true);
            float manaCost=GearMana(RuneCost(selected));
            string state=schoolCooldown[selected]>.01f?schoolCooldown[selected].ToString("0.0")+" s":
                manaCost.ToString("0")+" mana";
            AelLabel(x+158,y+18,72,18,state,11,energy>=manaCost?aelBone:aelBlood,true,TextAnchor.MiddleRight);
            AelLabel(x+10,y+36,219,15,RunePurpose(selected),10,aelDull);
            for(int i=0;i<SchoolCount&&selected<SchoolCount;i++)
            {
                float dx=x+10+i*18.5f;
                bool known=SchoolSpellKnown(i);
                float ready=known?1-schoolCooldown[i]/SchoolSpellCooldowns[i]:0;
                AelHudGauge(dx,y+55,15,7,ready,i==selected?SchoolSpellPigments[i]:aelDull,false);
                if(i==selected)AelFill(dx+2,y+64,11,2,tint);
            }
            int wornIndex=gear!=null?BookSpellIndex(gear.book):-1;
            if(wornIndex>=0&&selected>=SchoolCount)
                for(int i=0;i<2;i++){
                    int spell=SchoolCount+wornIndex+i;
                    float ready=1-schoolCooldown[spell]/RuneCooldown(spell);
                    AelHudGauge(x+10+i*27,y+55,23,7,ready,spell==selected?RuneInk(spell):aelDull,false);
                    if(spell==selected)AelFill(x+12+i*27,y+64,18,2,tint);
                }
            if(schoolBookPeek<=0)return;
            float top=y-136;
            if(wornIndex>=0){
                top-=58;
                AelHudPlate(x,top,w,53,tint);
                AelLabel(x+10,top+2,216,16,"EQUIPPED GRIMOIRE SPELLS",9,aelGold,true);
                for(int i=0;i<2;i++){
                    int spell=SchoolCount+wornIndex+i;
                    AelLabel(x+10,top+18+i*15,215,15,RuneName(spell),11,spell==selected?tint:aelBone,spell==selected);
                }
                top+=58;
            }
            AelHudPlate(x,top,w,129,tint);
            AelLabel(x+10,top+3,215,16,"RUNE BOOK  ·  ACADEMY & FIELD GRIMOIRES",9,aelBone,true);
            for(int i=0;i<SchoolCount;i++)
            {
                bool known=SchoolSpellKnown(i);
                float col=x+8+(i/6)*115,row=top+21+(i%6)*16;
                Color line=i==selected?tint:known?aelBone:aelDull;
                if(i==selected)AelFill(col,row+1,109,14,new Color(.24f,.16f,.24f,.78f));
                AelFill(col+4,row+6,4,4,known?SchoolSpellPigments[i]:aelHudEdge);
                AelLabel(col+12,row,96,16,SchoolSpellNames[i],10,line,i==selected);
            }
        }
    }
}
