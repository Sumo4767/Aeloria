using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    static readonly string[] vaelenVoiceNames={
        "00_FirstWarning","01_AdaptedReturn","02_ChoirCannotHear","03_ByYourWord"
    };
    static readonly float[] vaelenFallbackSeconds={4.0f,5.2f,3.6f,5.0f};
    readonly AudioClip[] vaelenVoiceClips=new AudioClip[4];
    AudioSource vaelenVoice;

    AudioClip VaelenVoiceClip(int index){
        if((uint)index>=vaelenVoiceNames.Length)return null;
        return vaelenVoiceClips[index] ? vaelenVoiceClips[index] :
            (vaelenVoiceClips[index]=Resources.Load<AudioClip>("AeloriaVoice/"+vaelenVoiceNames[index]));
    }
    float VaelenLineSeconds(int index){
        if((uint)index>=vaelenFallbackSeconds.Length)return 0f;
        var clip=VaelenVoiceClip(index);
        return clip ? clip.length : vaelenFallbackSeconds[index];
    }
    void PlayVaelenLine(int index,Vector3 point){
        var clip=VaelenVoiceClip(index);
        if(!clip)return;
        if(!vaelenVoice){
            var source=new GameObject("Vaelen / dialogue");
            source.transform.SetParent(transform,false);
            vaelenVoice=source.AddComponent<AudioSource>();
            vaelenVoice.playOnAwake=false;
            vaelenVoice.loop=false;
            vaelenVoice.priority=24;
            vaelenVoice.spatialBlend=.32f;
            vaelenVoice.dopplerLevel=0f;
            vaelenVoice.rolloffMode=AudioRolloffMode.Linear;
            vaelenVoice.minDistance=6.5f;
            vaelenVoice.maxDistance=32f;
        }
        vaelenVoice.Stop();
        vaelenVoice.volume=.82f*dialogueGain;
        vaelenVoice.transform.position=point;
        vaelenVoice.clip=clip;
        vaelenVoice.Play();
    }
    void StopVaelenVoice(){
        if(vaelenVoice)vaelenVoice.Stop();
    }
 }
}
