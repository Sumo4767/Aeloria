using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const int AelSoundRate = 24000;
        readonly List<AudioClip> aelSoundAssets = new();
        GameObject aelSoundRoot;
        AudioSource aelTitleVoice,aelTitleTail,aelExploreVoice,aelOuterVoice,aelWindVoice,aelFireVoice,aelUiVoice,aelTetherVoice,aelBootVoice;
        AudioClip[,] aelBootClips;
        AudioClip[] aelMenuClips,aelCastClips,aelCoreClips;
        AudioClip[] aelMenuTracks;
        readonly bool[] aelMenuFailed=new bool[aelTrackNames.Length];
        bool aelAmbienceAttempted,aelWorldAttempted,aelOuterAttempted;
        int aelRequestedTrack,aelActiveTrack;
        Coroutine aelBedLoad;
        int aelFoot;
        float aelFootTravel,aelMusicGain=1,aelEffectsGain=1;
        Vector3 aelSoundLast;
        bool aelSoundHasPosition;

        void BuildAeloriaSound()
        {
            if(aelSoundRoot)return;
            aelSoundRoot=new GameObject("Aeloria / original music and sound");
            aelSoundRoot.transform.SetParent(transform,false);
            aelMenuTracks=new AudioClip[aelTrackNames.Length];
            aelRequestedTrack=Mathf.Clamp(PlayerPrefs.GetInt(AelMenuTrackPreference,0),0,aelTrackNames.Length-1);
            aelActiveTrack=aelRequestedTrack;
            aelTitleVoice=AelVoice("Title music deck A",0,0,182);
            aelTitleTail=AelVoice("Title music deck B",0,0,182);
            aelExploreVoice=AelVoice("Paths Through Ash",0,0,256-79);
            aelOuterVoice=AelVoice("Beyond the Last Lantern",0,0,256-79);
            aelWindVoice=AelVoice("Basin wind and water",0,0,210);
            aelFireVoice=AelVoice("Shrine fire ring",.75f,0,195);
            aelFireVoice.transform.position=new Vector3(-8.2f,.62f,-5.1f);
            aelFireVoice.minDistance=2.5f;aelFireVoice.maxDistance=20;
            aelUiVoice=AelVoice("Menu foley",0,.60f,82);
            aelTetherVoice=AelVoice("Tether and core resonance",.18f,.74f,90);
            aelBootVoice=AelVoice("Traveler footfalls",.26f,.77f,106);
            aelBootVoice.minDistance=3.4f;aelBootVoice.maxDistance=18;
            aelBootClips=new AudioClip[3,4];
            string[] floors={"grit","wet stone","plank"};
            for(int surface=0;surface<3;surface++)for(int i=0;i<4;i++)
                aelBootClips[surface,i]=AelClip("Boot / "+floors[surface]+" "+(i+1),AelMakeBoot(surface,i),1);
            aelMenuClips=new[]{AelClip("Menu / parchment tick",AelMakeCue(0),1),AelClip("Menu / wax seal chime",AelMakeCue(1),1)};
            aelCastClips=new AudioClip[4];
            for(int i=0;i<4;i++)aelCastClips[i]=AelClip("Tether / "+i,AelMakeCue(2+i),1);
            aelCoreClips=new[]{AelClip("Ashward core awakens",AelMakeCue(6),1),AelClip("The Root-Spire answers",AelMakeCue(7),1)};
            // Only pure PCM math runs on the worker; Unity resources are created on the main thread.
            BuildSceneAudio();
            aelBedLoad=StartCoroutine(AelFinishBeds());
        }

        AudioSource AelVoice(string label,float spatial,float volume,int priority)
        {
            var go=new GameObject(label);go.transform.SetParent(aelSoundRoot.transform,false);
            var v=go.AddComponent<AudioSource>();
            v.playOnAwake=false;v.spatialBlend=spatial;v.volume=volume;v.priority=priority;
            v.dopplerLevel=0;v.rolloffMode=AudioRolloffMode.Logarithmic;v.minDistance=4;v.maxDistance=32;
            return v;
        }

        AudioClip AelClip(string name,float[] pcm,int channels)
        {
            var c=AudioClip.Create(name,pcm.Length/channels,channels,AelSoundRate,false);
            c.SetData(pcm,0);aelSoundAssets.Add(c);return c;
        }

        const int AelNoCue=-1,AelWorldCue=-2,AelOutskirtsCue=-3,AelWindHearth=-4;

        bool AelIsWaitingForTrack(int track)=>track>=0&&aelMenuTracks!=null&&track<aelMenuTracks.Length&&
            !aelMenuFailed[track]&&!aelMenuTracks[track];

        int AelNextAudioJob()
        {
            if(AelIsWaitingForTrack(aelRequestedTrack))return aelRequestedTrack;
            if(!aelAmbienceAttempted)return AelWindHearth;
            if(AelIsWaitingForTrack(0))return 0;
            if(!aelWorldAttempted)return AelWorldCue;
            for(int i=1;i<AelClassicTrackCount;i++)if(AelIsWaitingForTrack(i))return i;
            return !aelOuterAttempted?AelOutskirtsCue:AelNoCue;
        }

        IEnumerator AelFinishBeds()
        {
            // Only one raw buffer in flight. A new menu choice gets priority over
            // the existing background warm-up, but never blocks the editor/game thread.
            while(aelSoundRoot)
            {
                int slot=AelNextAudioJob();
                if(slot==AelNoCue)break;
                if(slot==AelWindHearth)
                {
                    aelAmbienceAttempted=true;
                    var ambience=Task.Run(()=>(wind:AelAmbient(false),fire:AelAmbient(true)));
                    while(!ambience.IsCompleted)yield return null;
                    if(!aelSoundRoot)yield break;
                    if(ambience.Status==TaskStatus.RanToCompletion)
                    {
                        AelStartLoop(aelWindVoice,"Basin wind and distant runoff",ambience.Result.wind,2);
                        AelStartLoop(aelFireVoice,"Ashward shrine / quiet hearth",ambience.Result.fire,1);
                    }
                    else if(ambience.IsFaulted)
                        Debug.LogWarning("Aeloria ambience could not be prepared: "+ambience.Exception?.GetBaseException().Message);
                    ambience=null;yield return null;continue;
                }

                if(slot==AelWorldCue)aelWorldAttempted=true;
                if(slot==AelOutskirtsCue)aelOuterAttempted=true;
                int classic=slot==AelWorldCue?4:slot==AelOutskirtsCue?7:slot>=4?slot+1:slot;
                var job=Task.Run(()=>slot>=AelAfterlightFirst?AelComposeAfterlightRecording(slot-AelAfterlightFirst):
                    slot>=AelClassicTrackCount?
                    AelComposeQuietRecording(slot-AelClassicTrackCount):AelComposeMenuScore(classic));
                while(!job.IsCompleted)yield return null;
                if(!aelSoundRoot)yield break;
                if(job.Status!=TaskStatus.RanToCompletion)
                {
                    if(slot>=0)
                    {
                        aelMenuFailed[slot]=true;
                        if(slot==aelRequestedTrack)
                        {
                            // Keep the song that is actually playing, or fall back
                            // to the healthy title theme without overriding a saved preference.
                            aelRequestedTrack=aelTitleVoice.clip?aelActiveTrack:0;
                            if(aelMenuFailed[aelRequestedTrack])
                                for(int i=1;i<AelClassicTrackCount;i++)
                                    if(!aelMenuFailed[i]){aelRequestedTrack=i;break;}
                        }
                    }
                    Debug.LogWarning("Aeloria audio "+slot+" could not be prepared: "+job.Exception?.GetBaseException().Message);
                }
                else
                {
                    var pcm=job.Result;
                    if(slot==AelWorldCue)AelStartLoop(aelExploreVoice,"Paths Through Ash / original score",pcm,2);
                    else if(slot==AelOutskirtsCue)AelStartLoop(aelOuterVoice,"Beyond the Last Lantern / original score",pcm,2);
                    else if(slot<AelClassicTrackCount||slot==aelRequestedTrack)
                    {
                        aelMenuTracks[slot]=AelClip(aelTrackNames[slot]+" / original score",pcm,2);
                        TryApplyAeloriaMenuTrack();
                    }
                    // A superseded extra never allocates a native AudioClip.
                    pcm=null;
                }
                job=null;yield return null;
            }
            aelBedLoad=null;
        }

        void DropInactiveQuietRecordings()
        {
            if(aelMenuTracks==null)return;
            for(int i=AelClassicTrackCount;i<aelMenuTracks.Length;i++)
            {
                AudioClip clip=aelMenuTracks[i];
                if(!clip||i==aelRequestedTrack||clip==aelTitleVoice.clip||clip==aelTitleTail.clip)continue;
                aelMenuTracks[i]=null;aelSoundAssets.Remove(clip);Destroy(clip);
            }
        }

        void ChooseAeloriaMenuTrack(int track)
        {
            if(track<0||track>=aelTrackNames.Length||aelMenuFailed[track]||!aelSoundRoot)return;
            if(aelRequestedTrack==track)
            {
                if(AelIsWaitingForTrack(track)&&aelBedLoad==null)aelBedLoad=StartCoroutine(AelFinishBeds());
                return;
            }
            aelRequestedTrack=track;
            PlayerPrefs.SetInt(AelMenuTrackPreference,track);
            PlayerPrefs.Save();
            AeloriaMenuSound(false);
            TryApplyAeloriaMenuTrack();
            if(AelIsWaitingForTrack(track)&&aelBedLoad==null)aelBedLoad=StartCoroutine(AelFinishBeds());
        }
        void TryApplyAeloriaMenuTrack()
        {
            if(!aelTitleVoice||aelMenuTracks==null||!aelMenuTracks[aelRequestedTrack])return;
            if(aelTitleVoice.clip==aelMenuTracks[aelRequestedTrack])return;
            if(aelTitleTail.clip&&aelTitleTail.volume>.014f)return; // latest click wins during a fade
            if(aelTitleVoice.clip)
            {
                var swap=aelTitleVoice;aelTitleVoice=aelTitleTail;aelTitleTail=swap;
            }
            aelTitleVoice.Stop();aelTitleVoice.clip=aelMenuTracks[aelRequestedTrack];
            aelTitleVoice.time=0;aelTitleVoice.volume=0;aelTitleVoice.loop=true;
            aelTitleVoice.Play();aelActiveTrack=aelRequestedTrack;
        }

        void AelStartLoop(AudioSource voice,string label,float[] pcm,int channels)
        {
            voice.clip=AelClip(label,pcm,channels);
            voice.volume=0;voice.loop=true;voice.Play();
        }

        void DisposeAeloriaSound()
        {
            DisposeSceneAudio();
            if(aelBedLoad!=null)StopCoroutine(aelBedLoad);
            aelBedLoad=null;aelMenuTracks=null;
            aelAmbienceAttempted=aelWorldAttempted=aelOuterAttempted=false;
            Array.Clear(aelMenuFailed,0,aelMenuFailed.Length);
            if(aelSoundRoot){aelSoundRoot.SetActive(false);Destroy(aelSoundRoot);}
            aelSoundRoot=null;aelSoundHasPosition=false;aelFootTravel=0;
            foreach(var sound in aelSoundAssets)if(sound)Destroy(sound);
            aelSoundAssets.Clear();
        }

        // Can be wired to sliders later without affecting the separate blade voices or world saves.
        void SetAeloriaSoundLevels(float music,float effects)
        {
            aelMusicGain=Mathf.Clamp01(music);aelEffectsGain=Mathf.Clamp01(effects);
        }

        void TickAeloriaSound(float delta,bool title,bool intro,bool playing,bool moving,bool sprinting)
        {
            if(!aelSoundRoot)return;
            delta=Mathf.Clamp(delta,0,.10f);
            float fade=1-Mathf.Exp(-delta*1.42f);
            TryApplyAeloriaMenuTrack();
            float titleTarget=aelTitleVoice.clip?(title?.62f:intro?.68f:0)*aelMusicGain:0;
            aelTitleVoice.volume=Mathf.Lerp(aelTitleVoice.volume,titleTarget,1-Mathf.Exp(-delta*6.2f));
            if(aelTitleTail.clip)
            {
                aelTitleTail.volume=Mathf.MoveTowards(aelTitleTail.volume,0,delta*1.5f);
                if(aelTitleTail.volume<=.001f){aelTitleTail.Stop();aelTitleTail.clip=null;}
            }
            DropInactiveQuietRecordings();
            float scoreDuck=TickSceneAudio(delta,playing);
            float explore=(!title&&!intro?(playing?.49f:.19f):0)*aelMusicGain*(1-scoreDuck);
            float outer=walker&&aelOuterVoice.clip?Mathf.SmoothStep(0,1,Mathf.InverseLerp(45f,66f,walker.position.z)):0f;
            aelExploreVoice.volume=Mathf.Lerp(aelExploreVoice.volume,explore*(1-outer),fade);
            aelOuterVoice.volume=Mathf.Lerp(aelOuterVoice.volume,explore*outer,fade);
            aelWindVoice.volume=Mathf.Lerp(aelWindVoice.volume,(title?.26f:intro?.38f:playing?.63f:.28f)*aelEffectsGain,fade);
            aelFireVoice.volume=Mathf.Lerp(aelFireVoice.volume,(playing?.67f:0)*aelEffectsGain,fade);
            if(!walker){aelSoundHasPosition=false;return;}
            var current=walker.position;
            Vector3 offset=current-aelSoundLast;offset.y=0;
            float traveled=aelSoundHasPosition?offset.magnitude:0;
            aelSoundHasPosition=true;aelSoundLast=current;
            if(!playing||!moving||traveled>=3.5f||(body&&!body.isGrounded))
            {
                aelFootTravel=Mathf.MoveTowards(aelFootTravel,0,delta*2.9f);
                return;
            }
            aelFootTravel+=traveled;
            float stride=sprinting?1.58f:1.17f;
            if(aelFootTravel<stride)return;
            aelFootTravel%=stride;
            int ground=current.z>102&&current.z<110&&current.x>17&&current.x<27?2:
                (Mathf.Abs(current.z-17)<8||Mathf.Abs(current.z-88)<9||Mathf.Abs(current.z-106)<6)&&Mathf.Abs(current.x)<9?1:0;
            aelFoot=(aelFoot+1)%4;
            aelBootVoice.transform.position=current+Vector3.up*.12f;
            aelBootVoice.pitch=1+(aelFoot-1.5f)*.035f+(sprinting?.055f:0);
            aelBootVoice.PlayOneShot(aelBootClips[ground,aelFoot],(sprinting?.59f:.43f)*aelEffectsGain);
        }

        void AeloriaMenuSound(bool confirm)
        {
            if(aelUiVoice&&aelMenuClips!=null)
                aelUiVoice.PlayOneShot(aelMenuClips[confirm?1:0],(confirm?.64f:.48f)*aelEffectsGain);
        }

        void AeloriaCastSound(int tether)
        {
            if(!aelTetherVoice||aelCastClips==null)return;
            if(walker)aelTetherVoice.transform.position=walker.position+Vector3.up;
            aelTetherVoice.PlayOneShot(aelCastClips[Mathf.Clamp(tether,0,3)],.67f*aelEffectsGain);
        }

        void AeloriaCoreSound(bool major)
        {
            if(!aelTetherVoice||aelCoreClips==null)return;
            if(walker)aelTetherVoice.transform.position=walker.position+Vector3.up*.9f;
            aelTetherVoice.PlayOneShot(aelCoreClips[major?1:0],.78f*aelEffectsGain);
        }

        static double AelHz(double midi)=>440*Math.Pow(2,(midi-69)/12);
        static double AelSin(double x)=>Math.Sin(x*Math.PI*2);
        static double AelCut(double m)=>Math.Max(0,Math.Min(1,m));

        static float[] AelScore(bool main)
        {
            double bar=main?3.72:4.2;
            const int bars=8;
            var score=new float[(int)Math.Round(bar*bars*AelSoundRate)*2];
            // D minor / suspended colors. The major-sixth shadow at nightfall resolves to the same quiet D.
            int[,] chords={
                {38,50,57,64,65},{34,46,53,60,65},{43,50,55,62,69},{36,48,55,62,64},
                {38,50,57,64,65},{34,46,53,60,62},{40,52,59,62,67},{33,45,52,60,67}
            };
            int[,] motif={
                {74,77,81,76},{72,69,74,0},{67,69,74,77},{76,72,67,0},
                {74,81,77,76},{72,74,69,0},{71,67,74,76},{72,69,64,0}
            };
            for(int b=0;b<bars;b++)
            {
                int chord=main?b:(b+2)%bars;
                for(int n=0;n<5;n++)
                {
                    // Soft organ/viola bed, hand-spaced and panned instead of stacking a hard synth chord.
                    double start=b*bar-.55+n*.11;
                    double length=bar+1.07-n*.08;
                    double loud=(n==0?.067:n<3?.032:.019)*(main?1:.81);
                    AelNote(score,start,length,chords[chord,n],loud,-.42+n*.175,n==0?0:1);
                }
                for(int beat=0;beat<4;beat++)
                {
                    int key=main?motif[b,beat]:(beat==0&&b%2==0?chords[chord,3]+12:beat==3&&b%3!=0?chords[chord,2]+12:0);
                    if(key==0)continue;
                    double offset=beat==0?.13:beat==1?.78:beat==2?1.68:2.49;
                    double velocity=(beat==0?.108:beat==3?.062:.077)*(main?1:.72);
                    double pan=beat%2==0?-.27:.23;
                    AelNote(score,b*bar+offset,2.14,key,velocity,pan,2);
                    AelNote(score,b*bar+offset+.22,1.91,key,velocity*.23,-pan*.74,2);
                }
                if(b%4==0||b==6)
                {
                    AelNote(score,b*bar+.88,3.32,chords[chord,0]+12,main?.037:.044,.14,3);
                    if(main)AelNote(score,b*bar+2.77,2.66,chords[chord,2],.031,-.22,3);
                }
            }
            AelGuard(score,.50);
            return score;
        }

        static void AelNote(float[] buf,double at,double duration,int key,double strength,double pan,int instrument)
        {
            int len=(int)(duration*AelSoundRate),total=buf.Length/2;
            int from=((int)Math.Round(at*AelSoundRate)%total+total)%total;
            double phase=0,hz=AelHz(key), left=Math.Sqrt((1-pan)*.5),right=Math.Sqrt((1+pan)*.5);
            for(int i=0;i<len;i++)
            {
                double t=i/(double)AelSoundRate;
                double ramp=instrument<2?.78:instrument==2?.017:.24;
                double env=AelCut(t/ramp)*AelCut((duration-t)/(instrument<2?1.04:.16));
                env*=env*(3-2*env);
                double y;
                phase+=hz/AelSoundRate*(1+(instrument==0?.001:.0031)*AelSin(t*2.3+key*.017));
                if(instrument==0)
                    y=AelSin(phase)*.79+AelSin(phase*2+.05)*.16+AelSin(phase*3)*.033;
                else if(instrument==1)
                    y=(AelSin(phase)*.69+AelSin(phase*2+.03)*.19+AelSin(phase*3.002)*.041+AelSin(phase*.996+.08)*.14)*(.86+.14*AelSin(t*.59+.09*key));
                else if(instrument==2)
                    y=(AelSin(phase)*.65+AelSin(phase*2.011)*.22*Math.Exp(-1.7*t)+AelSin(phase*3.982)*.085*Math.Exp(-2.9*t)+AelSin(phase*6.817)*.033*Math.Exp(-4*t))*Math.Exp(-1.72*t);
                else
                    y=(AelSin(phase)*.65+AelSin(phase*2.77)*.16*Math.Exp(-.62*t)+AelSin(phase*.498)*.11)*Math.Exp(-.59*t);
                double sample=strength*env*y;
                int j=((from+i)%total)*2;
                buf[j]+=(float)(sample*left);
                buf[j+1]+=(float)(sample*right);
            }
        }

        static float[] AelAmbient(bool fire)
        {
            int count=AelSoundRate*(fire?9:13),channels=fire?1:2;
            int blend=AelSoundRate/4;
            var data=new float[(count+blend)*channels];
            var random=new System.Random(fire?6241:7147);
            double low=0,deep=0,medium=0,side=0,crackle=0,click=0,phase=0,drip=0;
            for(int i=0;i<count+blend;i++)
            {
                double u=i/(double)count;
                double white=random.NextDouble()*2-1,lr=random.NextDouble()*2-1;
                low+=(white-low)*.04;deep+=(white-deep)*.0023;medium+=(white-medium)*.21;side+=(lr-side)*.036;
                if(fire)
                {
                    if(random.NextDouble()<.0027)crackle=.08+random.NextDouble()*.38;
                    if(random.NextDouble()<.00039)click=.24+random.NextDouble()*.18;
                    double roof=.77+.18*AelSin(u*3)+.08*AelSin(u*7);
                    data[i]=(float)((low*.164+deep*.32)*roof+(white*.35+medium*.65)*crackle*.48+click*AelSin(phase)*.23);
                    phase+=((750+1320*click)/AelSoundRate);crackle*=.945;click*=.97;
                }else{
                    double swell=.58+.24*AelSin(u*2+.19)+.16*AelSin(u*3+.46);
                    if(random.NextDouble()<.000055){drip=.10+random.NextDouble()*.16;phase=.0;}
                    phase+=(340+drip*890)/AelSoundRate;
                    double run=(medium-deep)*.024+drip*AelSin(phase)*.1;
                    double wind=(deep*.88+low*.27)*swell;
                    data[i*2]=(float)(wind+run+side*.056);
                    data[i*2+1]=(float)(wind*.95+run*1.11-side*.057);
                    drip*=.99984;
                }
            }
            // The end plays into its original continuation. Blend that continuation into the head of the next cycle.
            for(int i=0;i<blend;i++)
            {
                double w=i/(double)(blend-1);w=w*w*(3-2*w);
                for(int c=0;c<channels;c++)
                {
                    int head=i*channels+c;
                    data[head]=(float)(data[(count+i)*channels+c]*(1-w)+data[head]*w);
                }
            }
            Array.Resize(ref data,count*channels);
            AelGuard(data,fire?.35:.23);
            return data;
        }

        static float[] AelMakeBoot(int floor,int variant)
        {
            int count=(int)(AelSoundRate*(floor==2?.29:.21));
            var x=new float[count];var random=new System.Random(20252+floor*131+variant*31);
            double color=.89+variant*.074,low=0,warm=0,phase=0,pebble=0;
            for(int i=0;i<count;i++)
            {
                double t=i/(double)AelSoundRate, white=random.NextDouble()*2-1;
                low+=(white-low)*.14;warm+=(white-warm)*.022;
                if(random.NextDouble()<.013)pebble=.64+random.NextDouble()*.44;
                phase+=(55+49*Math.Exp(-45*t))*color/AelSoundRate;
                double boot=AelSin(phase)*Math.Exp(-31*t)*.23+(low-warm)*Math.Exp(-21*t)*.47;
                double grit=(white*.24+low*.58)*Math.Exp(-10*t)*pebble*.23;
                if(floor==1)grit+=AelSin(t*265*color)*Math.Exp(-25*t)*.072+(white-low)*Math.Exp(-19*t)*.046;
                if(floor==2)grit+=AelSin(t*155*color)*Math.Exp(-14*t)*.14+AelSin(t*431*color)*Math.Exp(-23*t)*.04;
                double toe=AelCut((t-.045)*140)*Math.Exp(-28*Math.Max(0,t-.048))*(low*.19+(white-low)*.035);
                x[i]=(float)((boot+toe+grit)*AelCut(t*540)*AelCut((count-i)/(AelSoundRate*.022)));
                pebble*=.93;
            }
            AelGuard(x,.38);
            return x;
        }

        static float[] AelMakeCue(int variant)
        {
            double duration=variant==0?.096:variant==1?.34:variant==6?1.18:variant==7?1.85:.59+variant*.055;
            var x=new float[(int)(duration*AelSoundRate)];
            var random=new System.Random(7913+193*variant);
            double p=0,low=0,vel=0;
            int[] notes={70,74,50,45,81,37,55,50};
            double hz=AelHz(notes[variant]);
            for(int i=0;i<x.Length;i++)
            {
                double t=i/(double)AelSoundRate, white=random.NextDouble()*2-1;
                low+=(white-low)*.073;vel+=(white-vel)*.0074;
                p+=hz*(1+(variant==5?.32:.13)*Math.Exp(-8*t))/AelSoundRate;
                double up=AelCut(t*(variant<2?330:variant>=6?12:24)),end=AelCut((duration-t)*10);
                double y;
                if(variant<2)
                {
                    y=(AelSin(p)*.12+AelSin(p*2.014)*.031+low*.09)*Math.Exp(-13*t);
                    if(variant==1)y+=AelSin(t*587.33)*.10*Math.Exp(-5.4*t)*AelCut((t-.048)*54);
                }
                else if(variant>=6)
                {
                    y=(AelSin(p)*.13+AelSin(p*1.4983)*.067+AelSin(p*2.01)*.035)*Math.Exp(-1.52*t);
                    double second=Math.Max(0,t-.14);
                    y+=(AelSin(second*AelHz(notes[variant]+12))*.095+AelSin(second*AelHz(notes[variant]+19))*.052)*AelCut((t-.14)*24)*Math.Exp(-2.16*second);
                    if(variant==7)y+=AelSin(t*73.42)*.106*Math.Exp(-2.5*t);
                }
                else
                {
                    double snap=variant==3?14:variant==5?8:10;
                    double tone=variant==4?.055:.087;
                    double air=variant==3?.32:variant==5?.23:.13;
                    y=(AelSin(p)*tone+AelSin(p*(variant==4?2.992:1.502))*.055)*Math.Exp(-3.67*t)
                        +(low-vel)*air*Math.Exp(-4.95*t)+(white-low)*.035*Math.Exp(-snap*t);
                    if(variant==5)y+=vel*.5*Math.Exp(-2.05*t);
                }
                x[i]=(float)(y*up*end);
            }
            AelGuard(x,variant<2?.28:.46);
            return x;
        }

        static void AelGuard(float[] audio,double ceiling)
        {
            float highest=0;
            foreach(float y in audio)highest=Math.Max(highest,Math.Abs(y));
            if(highest<=ceiling)return;
            float gain=(float)(ceiling/highest);
            for(int i=0;i<audio.Length;i++)audio[i]*=gain;
        }
    }
}
