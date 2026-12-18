using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    enum SceneCue { None=-1, Vaelen, Rootwarden, Threadwidow, Skiff }
    enum SkiffMagicCue { Launch, Strike, Rupture, Landing }
    static readonly string[] sceneTitles={"Ash-Stained Oath","Warden of the Root-Seal","The Widow's Loom","Cinders Across the Sky"};
    readonly AudioClip[] sceneClips=new AudioClip[4];
    readonly bool[] sceneAttempted=new bool[4];
    AudioClip[] skiffMagicClips;
    AudioSource sceneDeck,sceneTail,skiffEffects;
    Task<float[]> sceneJob;
    SceneCue sceneJobCue=SceneCue.None, scenePlaying=SceneCue.None;
    float sceneVaelenHold;
    int skiffCuesPlayed;

    void BuildSceneAudio(){
        sceneDeck=AelVoice("Scene score / deck A",0,0,105);
        sceneTail=AelVoice("Scene score / deck B",0,0,105);
        skiffEffects=AelVoice("Skiff / cinematic effects",0,0,66);
        skiffMagicClips=new AudioClip[4];
        for(int i=0;i<4;i++)skiffMagicClips[i]=AelClip("Skiff / "+(SkiffMagicCue)i,ComposeSkiffCue((SkiffMagicCue)i),1);
    }

    void DisposeSceneAudio(){
        // Worker closures capture only a cue enum; a pending job never touches Unity
        // objects or allocates AudioClips after its owning campaign is destroyed.
        sceneJob=null;sceneJobCue=scenePlaying=SceneCue.None;sceneVaelenHold=0;
        Array.Clear(sceneClips,0,sceneClips.Length);
        Array.Clear(sceneAttempted,0,sceneAttempted.Length);
        skiffMagicClips=null;skiffCuesPlayed=0;
    }

    void PlaySkiffMagicCue(SkiffMagicCue cue){
        if(!arcOneFlight||meridianPeacefulFlight||!skiffEffects||skiffMagicClips==null)return;
        int i=(int)cue,bit=1<<i;
        if((skiffCuesPlayed&bit)!=0)return;
        skiffCuesPlayed|=bit;
        if(!Application.isFocused||aelEffectsGain<=0)return;
        skiffEffects.volume=aelEffectsGain;
        skiffEffects.PlayOneShot(skiffMagicClips[i],cue==SkiffMagicCue.Landing?.76f:.86f);
    }

    SceneCue CurrentSceneCue(float dt,bool playing){
        if(arcOneFlight&&screen==Screen.ArcFlight&&!meridianPeacefulFlight)return SceneCue.Skiff;
        if(!playing||!walker){
            sceneVaelenHold=0;
            return SceneCue.None;
        }
        if(arcOneSpiderFighting&&!arcOneSpiderDefeated&&arcOneSpider!=null&&!arcOneSpider.down)return SceneCue.Threadwidow;
        if(ironFoe!=null)return SceneCue.Rootwarden;
        if(wardActive&&!wardWon&&wardBoss!=null&&!wardBoss.down)return SceneCue.Rootwarden;
        if(rival==null||rival.down||rival.ally||!rival.root){sceneVaelenHold=0;return SceneCue.None;}
        float d=(rival.root.position-walker.position).sqrMagnitude;
        if(d<12.5f*12.5f||(rival.pending&&d<22f*22f))sceneVaelenHold=2f;
        else sceneVaelenHold=Mathf.Max(0,sceneVaelenHold-dt);
        return sceneVaelenHold>0&&d<26f*26f?SceneCue.Vaelen:SceneCue.None;
    }
    void PrepareSceneCue(SceneCue wanted){
        if(sceneJob!=null&&sceneJob.IsCompleted){
            int id=(int)sceneJobCue;
            if(sceneJob.Status==TaskStatus.RanToCompletion)sceneClips[id]=AelClip(sceneTitles[id]+" / original scene score",sceneJob.Result,2);
            else if(sceneJob.IsFaulted)Debug.LogWarning("Aeloria scene score could not be prepared: "+sceneJob.Exception?.GetBaseException().Message);
            sceneJob=null;sceneJobCue=SceneCue.None;
        }
        if(sceneJob!=null)return;
        // Start with Vaelen during the menu; an encounter that is actually active
        // takes priority the next time the single render lane is available.
        int next=(int)wanted;
        if(next<0||sceneAttempted[next]){
            next=Array.FindIndex(sceneAttempted,built=>!built);
            if(next<0)return;
        }
        sceneAttempted[next]=true;
        var cue=(SceneCue)next;sceneJobCue=cue;
        sceneJob=Task.Run(()=>ComposeSceneScore(cue));
    }
    float TickSceneAudio(float dt,bool playing){
        if(!sceneDeck)return 0;
        bool focused=Application.isFocused;
        bool flight=arcOneFlight&&screen==Screen.ArcFlight&&!meridianPeacefulFlight;
        if(!flight){
            skiffCuesPlayed=0;
            // On normal landing let the wash resolve; aborted descent has no landing cue.
            if(skiffEffects.isPlaying&&meridianWakeAt<Time.unscaledTime-1.2f)skiffEffects.Stop();
        }
        skiffEffects.volume=focused?aelEffectsGain:0;
        if(!focused)skiffEffects.Stop();
        var wanted=CurrentSceneCue(dt,playing);
        PrepareSceneCue(wanted);
        if(wanted!=scenePlaying&&(wanted==SceneCue.None||sceneClips[(int)wanted])){
            // Let the older deck finish fading before recycling it, including
            // when several state transitions happen within the same frames.
            if(!sceneTail.clip||sceneTail.volume<=.008f){
                var prior=sceneDeck;sceneDeck=sceneTail;sceneTail=prior;
                sceneDeck.Stop();sceneDeck.clip=null;sceneDeck.volume=0;scenePlaying=wanted;
                if(wanted!=SceneCue.None){
                    sceneDeck.clip=sceneClips[(int)wanted];sceneDeck.loop=wanted!=SceneCue.Skiff;
                    if(wanted==SceneCue.Skiff)sceneDeck.time=Mathf.Clamp(arcOneFlightTime,0,sceneDeck.clip.length-.06f);
                    sceneDeck.Play();
                }
            }
        }
        float target=focused&&wanted==scenePlaying&&wanted!=SceneCue.None
            ?aelMusicGain*(wanted==SceneCue.Skiff?.65f:.60f):0;
        sceneDeck.volume=Mathf.Lerp(sceneDeck.volume,target,1-Mathf.Exp(-dt*4.5f));
        sceneTail.volume=Mathf.MoveTowards(sceneTail.volume,0,dt*1.35f);
        if(sceneTail.clip&&sceneTail.volume<=.003f){sceneTail.Stop();sceneTail.clip=null;sceneTail.volume=0;}
        // Logical activity grounds the bed duck even at zero music gain; no
        // sudden restoration burst while changing the slider during a fight.
        return wanted!=SceneCue.None&&sceneClips[(int)wanted]?1:0;
    }

    // Hand-authored themes. MIDI here is notation, not an imported recording.
    static readonly int[][][] SceneHarmony={
        new[]{new[]{38,45,53,57},new[]{34,41,50,53},new[]{36,43,52,55},new[]{33,40,49,55}},
        new[]{new[]{36,43,51,55},new[]{32,39,48,51},new[]{41,48,56,60},new[]{31,38,47,53}},
        new[]{new[]{40,47,55,59},new[]{41,48,52,60},new[]{36,43,55,59},new[]{35,42,51,57}},
        new[]{new[]{38,45,53,57},new[]{39,46,54,57},new[]{34,41,50,53},new[]{33,40,49,55}}
    };
    static readonly int[][] SceneMotifs={
        new[]{69,67,65,62, 65,69,72,70, 67,64,62,60, 61,64,67,69},
        new[]{60,67,70,67, 63,60,56,63, 65,68,72,68, 67,71,74,71},
        new[]{76,80,79,71, 72,77,76,72, 67,71,76,79, 75,71,69,66},
        new[]{62,65,69,72, 74,73,69,75, 77,74,72,70, 73,76,81,85}
    };
    static float[] ComposeSceneScore(SceneCue choice){
        int id=(int)choice;
        bool crash=choice==SceneCue.Skiff;
        double bar=id==0?2.16:id==1?2.52:id==2?1.96:2.10;
        int bars=crash?8:20;
        var score=new float[(int)(bar*bars*AelSoundRate)*2];
        var chords=SceneHarmony[id];
        var motif=SceneMotifs[id];
        for(int m=0;m<bars;m++){
            int change=(m+(m/4)%2)%4;
            int[] chord=chords[change];
            double a=m*bar, swell=crash?.64+.058*m:m<4?.82:m<12?1:m>16?.89:1.12;
            // Pedal organ and layered, quietly detuned bowed voices carry harmony
            // across measures. Felt piano states the theme without gate-chopping.
            AelNote(score,a-.14,bar*1.55,chord[0],.139*swell,-.07,0);
            AelNote(score,a+.19,bar*1.25,chord[1],.062*swell,.20,0);
            SceneBowed(score,a-.24,bar*1.59,chord[2],.093*swell,-.41,1.5);
            SceneBowed(score,a+.15,bar*1.46,chord[3],.084*swell,.41,3.1);
            if(m%4!=2||crash)
                SceneBowed(score,a+.06,bar*1.76,motif[change*4]+(id==1?-12:0),.086*swell,.12,4.2);
            int beats=id==2?5:4;
            for(int b=0;b<beats;b++){
                int k=motif[change*4+b%4]+(m>=12&&b==2?12:0);
                double offset=bar*((b+.12)/beats),velocity=(b==0?.202:b%2==1?.139:.121)*swell;
                AelNote(score,a+offset,1.64,k,velocity,b%2==0?-.26:.23,2);
                if((b==0||b==2)&&(m>=4||id==1))
                    AelNote(score,a+offset,1.01,chord[b==0?0:1]-12,.146*swell,.04,2);
                if(m>=8&&b==1)AelNote(score,a+offset+.24,1.18,k,.039*swell,.35,2);
            }
            SceneTimpani(score,a+.025,crash?.24+m*.02:.22*swell,38+id*4);
            if(m>=4)SceneTimpani(score,a+bar*.71,.106*swell,43+id*5);
        }
        if(crash){
            // The musical rise follows the first shot at 10.39; the dedicated
            // magic/impact effects still fire at exact cinematic crossings.
            SceneTimpani(score,10.85,.44,38);SceneTimpani(score,11.40,.39,34);SceneTimpani(score,14.04,.38,29);
            for(int i=0;i<score.Length/2;i++){
                double t=i/(double)AelSoundRate;
                float fade=(float)(AelCut(t/.14)*AelCut((bar*bars-t)/.55));
                score[i*2]*=fade;score[i*2+1]*=fade;
            }
        }
        AelGuard(score,.76);
        return score;
    }
    static void SceneBowed(float[] score,double at,double duration,int midi,double gain,double pan,double voice){
        int length=score.Length/2, from=((int)(at*AelSoundRate)%length+length)%length;
        int count=(int)(duration*AelSoundRate);
        double hz=AelHz(midi),left=Math.Sqrt((1-pan)*.5),right=Math.Sqrt((1+pan)*.5),phase=voice*.27;
        for(int i=0;i<count;i++){
            double t=i/(double)AelSoundRate,amp=AelCut(t/.54)*AelCut((duration-t)/.81);
            amp=amp*amp*(3-2*amp);
            phase+=hz/AelSoundRate*(1+.0038*AelSin(t*(4.83+voice*.09)+voice));
            double waveform=.64*AelSin(phase)+.185*AelSin(phase*2-.12)+.077*AelSin(phase*3)+
                .043*AelSin(phase*4+.08)+.038*AelSin(phase*5)+.105*AelSin(phase*.997+voice);
            double y=amp*waveform*gain*(.91+.09*AelSin(t*.8+voice));
            int n=((from+i)%length)*2;
            score[n]+=(float)(y*left);score[n+1]+=(float)(y*right);
        }
    }
    static void SceneTimpani(float[] score,double at,double gain,double hz){
        int length=score.Length/2, start=(int)(at*AelSoundRate);
        double phase=0;
        for(int i=0;i<(int)(.78*AelSoundRate);i++){
            double t=i/(double)AelSoundRate;
            phase+=(hz+27*Math.Exp(-17*t))/AelSoundRate;
            float n=(float)(gain*AelCut(t/.013)*Math.Exp(-6.7*t)*(.72*AelSin(phase)+.23*AelSin(phase*2.11)));
            int j=((start+i)%length)*2;score[j]+=n;score[j+1]+=n*.87f;
        }
    }
    static float[] ComposeSkiffCue(SkiffMagicCue kind){
        int id=(int)kind;
        double seconds=id==0?.72:id==1?.93:id==2?.79:1.24;
        var pcm=new float[(int)(seconds*AelSoundRate)];
        var rnd=new System.Random(41477+id*73);
        double low=0,mid=0,phase=0;
        for(int i=0;i<pcm.Length;i++){
            double t=i/(double)AelSoundRate,u=t/seconds;
            double white=rnd.NextDouble()*2-1;
            low+=(white-low)*.045;mid+=(white-mid)*.32;
            double curve=id==0?390+1320*u*u:id==1?57+78*Math.Exp(-17*t):id==2?99+151*Math.Exp(-10*t):43+37*Math.Exp(-14*t);
            phase+=curve/AelSoundRate;
            double y;
            if(id==0)y=(.32*AelSin(phase)+.15*AelSin(phase*1.51)+.35*(mid-low))*Math.Pow(u,.58)*(1-u);
            else if(id==1)y=.44*AelSin(phase)*Math.Exp(-9*t)+(.17*AelSin(phase*11.31)+.48*(mid-low))*Math.Exp(-6.1*t);
            else if(id==2)y=(.71*(mid-low)+.19*AelSin(phase*6.27))*Math.Exp(-6.4*t)*(.79+.21*AelSin(29*t));
            else y=.44*AelSin(phase)*Math.Exp(-5.4*t)+(.58*low+.19*mid)*Math.Exp(-2.7*t);
            pcm[i]=(float)(y*AelCut(t/.007)*AelCut((seconds-t)/.045));
        }
        AelGuard(pcm,.78);
        return pcm;
    }
 }
}
