using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    const float DashDuration=.38f, DashCooldown=.52f, GuardWindow=.16f, BaseGuardCapacity=100f;
    bool guardHeld,guardNeedsRelease;
    float guardParryLeft,guardValue=BaseGuardCapacity,guardBrokenLeft,guardRegenDelay,parryFlash,dashCooldownLeft;
    Vector3 moveVelocity;
    int landedParries,landedBlocks,brokenGuards;
    float guardInkTime,echoDashClock;
    const int EchoCount=4;
    int echoDashNext;
    readonly SpriteRenderer[] dashEcho=new SpriteRenderer[EchoCount];
    readonly float[] dashEchoLife=new float[EchoCount];
    AudioClip[] defenseClips;
    AudioSource defenseVoice;
    Material dodgeInk,guardInk;
    LineRenderer guardStroke;
    bool DashInvulnerable=>dodge>0&&dodge<=DashDuration*.92f&&dodge>=DashDuration*.30f;

    void TickDefense(float dt){
        guardParryLeft=Mathf.Max(0,guardParryLeft-dt);parryFlash=Mathf.Max(0,parryFlash-dt);
        guardBrokenLeft=Mathf.Max(0,guardBrokenLeft-dt);
        TickParryRiposte(dt);
        guardRegenDelay=Mathf.Max(0,guardRegenDelay-dt);
        blink=Mathf.Max(0,blink-dt);dashCooldownLeft=Mathf.Max(0,dashCooldownLeft-dt);
        if(!guardHeld&&guardBrokenLeft<=0&&guardRegenDelay<=0)
            guardValue=Mathf.Min(GuardCapacity,guardValue+dt*GearGuardRegen);
    }
    void SetGuardInput(bool pressed,bool holding){
        if(!holding&&!pressed)guardNeedsRelease=false;
        if(dodge>0||attack>0||guardBrokenLeft>0||guardNeedsRelease){
            guardHeld=false;return;
        }
        if(pressed){
            ClearParryRiposte();
            guardParryLeft=GuardWindow;
            walkerArt.rotation=Quaternion.Euler(0,yaw,0);
        }
        guardHeld=holding;
        if(holding)walkerArt.rotation=Quaternion.Euler(0,yaw,0);
    }
    void ResetDefense(bool fresh){
        guardHeld=false;guardParryLeft=parryFlash=dodge=dashCooldownLeft=guardInkTime=0;
        guardNeedsRelease=true;moveVelocity=Vector3.zero;
        if(guardStroke)guardStroke.enabled=false;
        ClearParryImpact(true);ResetParryRiposte();
        for(int i=0;i<EchoCount;i++){dashEchoLife[i]=0;if(dashEcho[i])dashEcho[i].enabled=false;}
        if(fresh){guardValue=GuardCapacity;guardBrokenLeft=guardRegenDelay=0;}
    }
    bool BeginTetherDash(Vector3 direction){
        if(dodge>0||dashCooldownLeft>0||(screen!=Screen.Play&&screen!=Screen.Tutorial))return false;
        if(attack>0){
            if(pendingMagic==AeloriaEcho.Magic.Unmarked)CancelBladeForDodge();
            else{attack=0;attacked=true;spellTimer=0;}
        }
        ClearParryRiposte();
        // Dash drops the stance, not the held key. A guard break still requires a release.
        guardHeld=false;guardParryLeft=parryFlash=0;
        direction.y=0;
        dashDirection=direction.sqrMagnitude>.001f?direction.normalized:Quaternion.Euler(0,yaw,0)*Vector3.forward;
        walkerArt.rotation=Quaternion.LookRotation(dashDirection);
        if(iron.ending==IronEnding.Siphon)IronGravityPulse();
        dodge=DashDuration;dashCooldownLeft=DashCooldown;echoDashClock=0;moveVelocity=Vector3.zero;
        PlayDefenseSound(0,walker.position+Vector3.up*.65f);
        return true;
    }
    static float DashSpeed(float progress){
        if(progress<.19f)return Mathf.SmoothStep(4.2f,13.2f,progress/.19f);
        if(progress<.59f)return Mathf.SmoothStep(13.2f,9.6f,(progress-.19f)/.40f);
        return Mathf.SmoothStep(9.6f,2.1f,(progress-.59f)/.41f);
    }
    float ResolveGuardStrike(Adversary source,float damage,out bool blocked){
        blocked=false;
        if(source==null||!source.root||(!guardHeld&&guardParryLeft<=0)||guardBrokenLeft>0)return damage;
        Vector3 incoming=source.root.position-walker.position;incoming.y=0;
        if(incoming.sqrMagnitude<.001f||Vector3.Dot(walkerArt.forward,incoming.normalized)<.40f)return damage;
        incoming.Normalize();
        guardParryLeft=Mathf.Max(0,guardParryLeft);
        if(guardParryLeft>0){
            guardParryLeft=0;parryFlash=.19f;landedParries++;
            source.guardStagger=.76f;source.recover=Mathf.Max(source.recover,1.06f);
            source.pending=false;source.warm=0;source.hit=.32f;
            StartParryImpact(incoming);OpenParryRiposte(source);
            blocked=true;return 0;
        }
        if(!guardHeld)return damage;
        float cost=Mathf.Max(10f,damage*1.43f);
        guardRegenDelay=.67f;
        if(guardValue<=cost){
            guardValue=0;guardBrokenLeft=.74f;guardHeld=false;guardNeedsRelease=true;brokenGuards++;
            ClearParryRiposte();
            FlashDefense(3,incoming);return damage*.75f;
        }
        guardValue-=cost;landedBlocks++;blocked=true;
        FlashDefense(1,incoming);return damage*.22f;
    }

    void InitDefenseFeedback(){
        var group=new GameObject("Tether defense feedback").transform;group.SetParent(transform,false);
        defenseVoice=group.gameObject.AddComponent<AudioSource>();defenseVoice.playOnAwake=false;
        defenseVoice.spatialBlend=.29f;defenseVoice.minDistance=3.8f;defenseVoice.dopplerLevel=0;
        defenseClips=new AudioClip[4];
        for(int i=0;i<4;i++)if(i!=2)defenseClips[i]=BuildDefenseSound(i);
        var ghostShader=Resources.Load<Shader>("AeloriaDashInk");
        if(ghostShader&&ghostShader.isSupported){
            dodgeInk=new Material(ghostShader);
            for(int i=0;i<EchoCount;i++){
                var g=new GameObject("Dodge cel echo");g.transform.SetParent(transform,false);
                var sr=g.AddComponent<SpriteRenderer>();sr.sharedMaterial=dodgeInk;sr.enabled=false;
                dashEcho[i]=sr;
            }
        }
        var lineShader=Resources.Load<Shader>("AeloriaBladeInk");
        if(lineShader&&lineShader.isSupported){
            guardInk=new Material(lineShader);
            var guard=new GameObject("Parry edge light");guard.transform.SetParent(transform,false);
            guardStroke=guard.AddComponent<LineRenderer>();guardStroke.sharedMaterial=guardInk;
            guardStroke.useWorldSpace=true;guardStroke.positionCount=11;guardStroke.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            guardStroke.numCapVertices=0;guardStroke.enabled=false;
        }
        InitParryImpact(group);InitParryRiposte(group);
    }
    static AudioClip BuildDefenseSound(int cue){
        const int rate=24000;
        float length=cue==0?.18f:.21f;
        var p=new float[Mathf.RoundToInt(rate*length)];var rng=new System.Random(4137+cue*117);
        float bass=0,slow=0,phase=0;
        for(int i=0;i<p.Length;i++){
            float t=i/(float)rate,u=t/length,w=(float)rng.NextDouble()*2-1;
            bass+=(w-bass)*.19f;slow+=(w-slow)*.037f;
            float e=Mathf.Min(1,t*460)*Mathf.Clamp01((1-u)*8.4f);
            float f=cue==1?238:cue==3?105:139;
            phase+=2*Mathf.PI*f*(1+.11f*Mathf.Exp(-t*30))/rate;
            if(cue==0)p[i]=((bass-slow)*.78f+Mathf.Sin(phase)*.16f)*Mathf.Pow(Mathf.Sin(Mathf.PI*u),1.8f)*.85f;
            else{
                float hit=(bass-slow)*.51f*Mathf.Exp(-54*t);
                float bend=(Mathf.Sin(phase)*.24f+Mathf.Sin(phase*1.73f)*.105f+Mathf.Sin(phase*2.59f)*.077f)*Mathf.Exp(-24*t);
                p[i]=(hit+bend)*e*.91f;
            }
        }
        string label=cue==0?"Cloth dash":cue==1?"Damped block":"Broken guard";
        var clip=AudioClip.Create("Aeloria / "+label,p.Length,1,rate,false);clip.SetData(p,0);
        return clip;
    }
    void PlayDefenseSound(int cue,Vector3 center){
        if(!defenseVoice||defenseClips==null)return;
        defenseVoice.transform.position=center;defenseVoice.PlayOneShot(defenseClips[cue],.71f*aelEffectsGain);
    }
    Color guardPaint;
    float guardInkSpan;
    void FlashDefense(int cue,Vector3 incoming){
        PlayDefenseSound(cue,walker.position+Vector3.up*1.14f+incoming*.71f);
        if(!guardStroke)return;
        guardPaint=cue==3?new Color(.96f,.36f,.20f):new Color(.66f,.81f,.91f);
        guardInkTime=guardInkSpan=.108f;
        guardStroke.startWidth=.050f;guardStroke.endWidth=.014f;
        var center=walker.position+Vector3.up*1.12f+incoming*.68f;
        var side=Vector3.Cross(Vector3.up,incoming);
        for(int i=0;i<guardStroke.positionCount;i++){
            float t=i/(float)(guardStroke.positionCount-1),a=Mathf.Lerp(-1.11f,1.11f,t);
            guardStroke.SetPosition(i,center+side*Mathf.Sin(a)*.72f+Vector3.up*(Mathf.Cos(a)*.64f-.25f)+incoming*(t-.5f)*.12f);
        }
        guardStroke.enabled=true;
    }
    void TickDefenseVisuals(float dt){
        TickParryImpact(dt);TickParryRiposteVisuals(dt);
        if(guardStroke&&guardStroke.enabled){
            guardInkTime=Mathf.Max(0,guardInkTime-dt);
            float t=guardInkSpan>0?guardInkTime/guardInkSpan:0;
            guardStroke.startColor=new Color(guardPaint.r,guardPaint.g,guardPaint.b,t*.95f);
            guardStroke.endColor=new Color(guardPaint.r,guardPaint.g,guardPaint.b,t*.24f);
            if(t<=0)guardStroke.enabled=false;
        }
        for(int i=0;i<EchoCount;i++)if(dashEcho[i]&&dashEcho[i].enabled){
            dashEchoLife[i]-=dt;
            if(dashEchoLife[i]<=0){dashEcho[i].enabled=false;continue;}
            dashEcho[i].transform.rotation=storyCamera.transform.rotation;
            dashEcho[i].color=new Color(.55f,.38f,.65f,dashEchoLife[i]/.14f*.34f);
        }
        if(dodge<=0||!walkerPixelRenderer||!dodgeInk)return;
        echoDashClock-=dt;if(echoDashClock>0)return;echoDashClock+=.045f;
        UpdateAeloriaPixelFacing();
        int n=echoDashNext;echoDashNext=(n+1)%EchoCount;
        var sr=dashEcho[n];if(!sr)return;
        sr.sprite=walkerPixelRenderer.sprite;
        var v=walkerPixelRenderer.transform;
        sr.transform.SetPositionAndRotation(v.position,storyCamera.transform.rotation);
        sr.transform.localScale=v.lossyScale;
        sr.flipX=walkerPixelRenderer.flipX;
        sr.color=new Color(.62f,.46f,.72f,.34f);dashEchoLife[n]=.14f;sr.enabled=true;
    }
    void DisposeDefenseFeedback(){
        DisposeParryImpact();
        if(defenseClips!=null)foreach(var clip in defenseClips)if(clip)Destroy(clip);
        if(dodgeInk)Destroy(dodgeInk);
        if(guardInk)Destroy(guardInk);
    }
 }
}
