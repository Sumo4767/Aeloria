using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const int ValleyWaterRate=24000;
        const float FallsWaterReach=40f, CreekWaterReach=55f;
        static readonly Vector3 FallsWaterAnchor=new(47.8f,-3.8f,548f);
        static readonly Vector3 CreekWaterAnchor=new(67.8f,-8.4f,548.2f);
        Task<(float[] falls,float[] creek)> valleyWaterJob;
        AudioSource valleyFallsVoice,valleyCreekVoice;
        bool valleyWaterUnavailable;

        void TickSolvathValleyAudio(float delta)
        {
            bool hardMute=!walker||aelEffectsGain<=0||screen==Screen.Title||screen==Screen.Intro||
                (screen==Screen.Settings&&settingsReturn==Screen.Title);
            if(hardMute)
            {
                StopValleyWater(valleyFallsVoice);
                StopValleyWater(valleyCreekVoice);
                return;
            }

            bool playing=screen==Screen.Play;
            Vector3 p=walker.position;
            if(playing&&!valleyFallsVoice&&!valleyWaterUnavailable)
            {
                if(valleyWaterJob==null)
                {
                    // Prepare just before the lower trail comes into earshot. No Unity APIs on the worker.
                    if((p-FallsWaterAnchor).sqrMagnitude<61f*61f||(p-CreekWaterAnchor).sqrMagnitude<72f*72f)
                        valleyWaterJob=Task.Run(()=> (RenderValleyWater(true),RenderValleyWater(false)));
                }
                else if(valleyWaterJob.IsCompleted)
                {
                    var ready=valleyWaterJob;valleyWaterJob=null;
                    if(ready.Status==TaskStatus.RanToCompletion)
                    {
                        valleyFallsVoice=CreateValleyWater("Lamplighter Falls",FallsWaterAnchor,ready.Result.falls,207);
                        valleyCreekVoice=CreateValleyWater("Reedwater River",CreekWaterAnchor,ready.Result.creek,210);
                        valleyWaterUnavailable=!valleyFallsVoice;
                    }
                    else
                    {
                        valleyWaterUnavailable=true;
                        if(ready.IsFaulted)Debug.LogWarning("Valley ambience could not be prepared: "+ready.Exception?.GetBaseException().Message);
                    }
                }
            }

            delta=Mathf.Clamp(delta,0,.1f);
            float falls=playing?.165f*aelEffectsGain*ValleyWaterDistance(p,FallsWaterAnchor,6,FallsWaterReach):0;
            float creek=playing?.175f*aelEffectsGain*ValleyWaterDistance(p,CreekWaterAnchor,7,CreekWaterReach):0;
            EaseValleyWater(valleyFallsVoice,falls,delta);
            EaseValleyWater(valleyCreekVoice,creek,delta);
        }

        static float ValleyWaterDistance(Vector3 p,Vector3 anchor,float inner,float outer)
        {
            Vector3 offset=p-anchor;
            // River volume should fall away at the upper shelves as well as across the valley.
            offset.y*=1.35f;
            float radius=offset.sqrMagnitude;
            if(radius>=outer*outer)return 0;
            if(radius<=inner*inner)return 1;
            float t=(Mathf.Sqrt(radius)-inner)/(outer-inner);
            return (1-t)*(1-t)*(1+2*t);
        }

        AudioSource CreateValleyWater(string label,Vector3 anchor,float[] pcm,int priority)
        {
            var clip=AudioClip.Create(label+" / original water",pcm.Length,1,ValleyWaterRate,false);
            if(!clip.SetData(pcm,0)){Destroy(clip);return null;}
            var go=new GameObject(label+" / positional ambience");
            go.transform.SetParent(transform,false);go.transform.position=anchor;
            var v=go.AddComponent<AudioSource>();
            v.playOnAwake=false;v.loop=true;v.clip=clip;v.volume=0;
            v.spatialBlend=.9f;v.dopplerLevel=0;v.priority=priority;
            // Camera listener provides pan; the traveler-distance envelope above handles loudness.
            v.rolloffMode=AudioRolloffMode.Linear;v.minDistance=72;v.maxDistance=90;
            return v;
        }

        static void EaseValleyWater(AudioSource v,float target,float delta)
        {
            if(!v)return;
            if(!v.isPlaying)
            {
                if(target<=.0005f)return;
                v.volume=0;v.Play();
            }
            float response=target>v.volume?4.1f:6.8f;
            v.volume=Mathf.Lerp(v.volume,target,1-Mathf.Exp(-response*delta));
            if(target<=.0005f&&v.volume<.00055f)StopValleyWater(v);
        }

        static void StopValleyWater(AudioSource v)
        {
            if(!v)return;
            v.volume=0;
            if(v.isPlaying)v.Stop();
        }

        void DisposeSolvathValleyAudio()
        {
            valleyWaterJob=null;
            ReleaseValleyWater(valleyFallsVoice);ReleaseValleyWater(valleyCreekVoice);
            valleyFallsVoice=null;valleyCreekVoice=null;
        }

        void ReleaseValleyWater(AudioSource v)
        {
            if(!v)return;
            StopValleyWater(v);
            if(v.clip)Destroy(v.clip);
            Destroy(v.gameObject);
        }

        static double ValleyRandom(ref uint state)
        {
            state^=state<<13;state^=state>>17;state^=state<<5;
            return (state>>8)/16777216.0;
        }

        static float[] RenderValleyWater(bool falls)
        {
            const double Tau=2*Math.PI;
            int n=falls?158400:184800;
            uint seed=falls?0x71C4074Du:0xE93B153Bu;
            var data=new float[n];
            double bed=0,lower=0,mid=0,spray=0;
            // First pass primes the filters with the identical periodic sequence.
            // The second pass consequently joins the end at a normal sample-to-sample step.
            for(int pass=0;pass<2;pass++)
            {
                uint rng=seed;
                for(int i=0;i<n;i++)
                {
                    double s=ValleyRandom(ref rng)*2-1;
                    bed+=(s-bed)*(falls?.0059:.0082);
                    lower+=(s-lower)*(falls?.036:.061);
                    mid+=(s-mid)*(falls?.156:.209);
                    spray+=(s-spray)*(falls?.398:.45);
                    if(pass==0)continue;
                    double u=Tau*i/n;
                    double swell=.80+.10*Math.Sin(3*u+.1)+.09*Math.Sin(5*u+1.7)+.055*Math.Sin(17*u+.3);
                    double body=(lower-bed)*(falls?.81:.54)+bed*(falls?1.26:.69);
                    double continuous=(mid-lower)*(falls?.56:.44)+(spray-mid)*(falls?.135:.16);
                    data[i]=(float)((body+continuous*swell)*(falls?.89:.78));
                }
            }

            // Soft, irregular pebbly bubbles. Their falling resonances are deliberately
            // short and inharmonic, not a pitched ambience or repeating musical motif.
            uint bubbles=seed^0xDC273266u;
            for(int k=0;k<(falls?104:77);k++)
            {
                int start=(int)(ValleyRandom(ref bubbles)*n);
                double frequency=(falls?475:382)+(falls?870:1080)*ValleyRandom(ref bubbles);
                double glide=(falls?77:143)+(falls?186:400)*ValleyRandom(ref bubbles);
                double decay=(falls?39:45)+(falls?55:60)*ValleyRandom(ref bubbles);
                double amp=(falls?.013:.030)+(falls?.035:.073)*ValleyRandom(ref bubbles);
                double phase=ValleyRandom(ref bubbles)*Tau;
                int length=(int)((6.8/decay)*ValleyWaterRate);
                for(int j=0;j<length;j++)
                {
                    double t=j/(double)ValleyWaterRate;
                    double sweep=frequency*t-glide*t*t*4.5;
                    double envelope=(1-Math.Exp(-t*536))*Math.Exp(-t*decay);
                    double pop=Math.Sin(Tau*sweep+phase)+.26*Math.Sin(Tau*sweep*1.71+phase*.49);
                    int index=start+j;if(index>=n)index-=n;
                    data[index]+=(float)(pop*amp*envelope);
                }
            }
            // Put the period boundary on a natural quiet crossing, not a splice/fade
            // that would introduce a recurring dip in the stream.
            int first=n/3,origin=first;
            float best=float.MaxValue;
            for(int i=first;i<first+120;i++)
            {
                float edge=Math.Abs(data[i]-data[i-1])+.14f*Math.Abs(data[i]);
                if(edge<best){best=edge;origin=i;}
            }
            Array.Reverse(data,0,origin);
            Array.Reverse(data,origin,n-origin);
            Array.Reverse(data);
            return data;
        }
    }
}
