using System;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const int ExecutionFoleyRate=24000,ExecutionFoleyVariations=3;
        AudioSource executionFoleyVoice;
        AudioClip[,] executionFoleyClips;
        int executionFoleySequence;

        void PlayExecutionFoley(Vector3 position,bool steel,bool spectral)
        {
            if(aelEffectsGain<=.001f)return;
            if(!executionFoleyVoice)
            {
                var source=new GameObject("Execution / local impact and droplets");
                source.transform.SetParent(transform,false);
                executionFoleyVoice=source.AddComponent<AudioSource>();
                executionFoleyVoice.playOnAwake=false;
                executionFoleyVoice.spatialBlend=.83f;
                executionFoleyVoice.dopplerLevel=0;
                executionFoleyVoice.rolloffMode=AudioRolloffMode.Logarithmic;
                executionFoleyVoice.minDistance=3.8f;
                executionFoleyVoice.maxDistance=22f;
                executionFoleyVoice.priority=74;
                executionFoleyClips=new AudioClip[3,ExecutionFoleyVariations];
            }
            int kind=spectral?2:steel?0:1;
            int variation=executionFoleySequence;
            executionFoleySequence=(executionFoleySequence+1)%ExecutionFoleyVariations;
            var clip=executionFoleyClips[kind,variation];
            if(!clip)
            {
                var pcm=RenderExecutionFoley(kind,variation);
                clip=AudioClip.Create("Execution foley "+kind+" / "+variation,pcm.Length,1,ExecutionFoleyRate,false);
                clip.SetData(pcm,0);
                executionFoleyClips[kind,variation]=clip;
            }
            executionFoleyVoice.Stop();
            executionFoleyVoice.transform.position=position;
            executionFoleyVoice.clip=clip;
            executionFoleyVoice.volume=(spectral?.59f:.86f)*aelEffectsGain;
            executionFoleyVoice.Play();
        }

        void DisposeExecutionFoley()
        {
            if(executionFoleyVoice)
            {
                executionFoleyVoice.Stop();
                executionFoleyVoice.clip=null;
                Destroy(executionFoleyVoice.gameObject);
            }
            if(executionFoleyClips!=null)
                foreach(var clip in executionFoleyClips)if(clip)Destroy(clip);
            executionFoleyClips=null;
            executionFoleyVoice=null;
        }

        // Original procedural foley: damp transient, pitched-down weight, and small
        // irregular droplets. Spectral remnants get a dry rupture without liquid.
        static float[] RenderExecutionFoley(int kind,int variation)
        {
            bool spectral=kind==2,steel=kind==0;
            double length=spectral?.54:steel?.57:.50;
            var pcm=new float[(int)(ExecutionFoleyRate*length)];
            uint seed=(uint)(1901+613*kind+103*variation);
            double smear=0,thud=0,detail=0,hiss=0,previous=0,phase=0;
            float[] drips={
                .085f+variation*.004f,.126f+variation*.003f,.169f-variation*.004f,
                .218f+variation*.007f,.287f-variation*.009f,.363f+variation*.003f
            };
            const double twoPi=2.0*Math.PI;
            for(int i=0;i<pcm.Length;i++)
            {
                double t=i/(double)ExecutionFoleyRate;
                seed=unchecked(seed*1664525u+1013904223u);
                double n=(seed>>8)/8388607.5-1.0;
                thud+=(n-thud)*.024;smear+=(n-smear)*.13;detail+=(n-detail)*.50;
                hiss+=(n-hiss)*.79;
                double bodyPhase=twoPi*((steel?99:85)+variation*3)*(.054*(1-Math.Exp(-t/.054))+t*.27);
                double weight=(.48*Math.Sin(bodyPhase)+.08*Math.Sin(1.66*bodyPhase)+thud*.65)*Math.Exp(-t*35);
                double sample;
                if(spectral)
                {
                    double ring=(Math.Sin(twoPi*124*t)+.46*Math.Sin(twoPi*197*t)+.16*Math.Sin(twoPi*291*t))*Math.Exp(-t*10.8);
                    double crush=(hiss-detail)*.78*Math.Exp(-74*t)+(detail-smear)*.50*Math.Exp(-26*t);
                    sample=weight*.52+ring*.13+crush;
                }
                else
                {
                    // An uneven abrasive attack, kept short so the wetter slap is audible underneath.
                    double slice=(detail-smear)*Math.Exp(-t*(steel?96:140))*(steel?1.04:.36);
                    double slap=Math.Max(0,t-.005);
                    double slapGate=Math.Min(1,slap*475);
                    double sticky=1+.24*Math.Sin(twoPi*((steel?46:37)*slap+slap*slap*88));
                    double wet=(smear-thud*.60)*sticky*slapGate*Math.Exp(-slap*(steel?31:36))*(steel?1.6:1.34);
                    double armor=0;
                    if(steel&&t>.018)
                    {
                        double z=t-.018;
                        armor=(Math.Sin(twoPi*1174*z)*.071+Math.Sin(twoPi*1889*z)*.037+
                            Math.Sin(twoPi*2648*z)*.021)*Math.Min(1,z*610)*Math.Exp(-z*79);
                    }
                    double drops=0;
                    for(int d=0;d<(steel?6:5);d++)
                    {
                        double a=t-drips[d]-(steel?0:.012);
                        if(a<0||a>.037)continue;
                        double f=550+(d%3)*113+variation*29;
                        double drip=twoPi*f*(a*.43+.0019*(1-Math.Exp(-a/.0038)));
                        drops+=(Math.Sin(drip)*.43+(detail-smear)*.77)*Math.Min(a*1600,1)*
                            Math.Exp(-a*(120+d*13))*(.19-d*.019);
                    }
                    double secondary=0;
                    if(t>.103)
                    {
                        double a=t-.103;
                        secondary=(thud*.70+.19*Math.Sin(twoPi*61*a))*Math.Min(a*125,1)*
                            Math.Exp(-a*51)*(steel?.26:.36);
                    }
                    sample=weight*(steel?.86:1.12)+slice+wet+armor+drops+secondary;
                }
                // Gentle peak control, zero-edge ramp, and tiny DC blocker keep layering safe.
                double clean=sample-previous+.997*phase;
                previous=sample;phase=clean;
                double ramp=Math.Min(1,i/17.0)*Math.Min(1,(pcm.Length-1-i)/220.0);
                pcm[i]=(float)(Math.Tanh(clean*1.12)*.88*ramp);
            }
            return pcm;
        }
    }
}
