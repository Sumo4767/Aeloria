using System;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        // Original score for Solvath. Each song has an exposition, a different middle and a varied reprise.
        // This file is PCM composition only: callers own asynchronous preparation, playback and AudioClip lifetime.
        static float[] AelComposeMenuScore(int track)
        {
            switch(track)
            {
                case 1: return AelWriteOrchestra(1,3.42,24,AelLanternChords,AelLanternMelody);
                case 2: return AelWriteOrchestra(2,3.00,28,AelCausewayChords,AelCausewayMelody);
                case 3: return AelWriteOrchestra(3,3.76,24,AelMoonChords,AelMoonMelody);
                case 4: return AelWriteOrchestra(4,4.20,24,AelPathChords,AelPathMelody);
                case 5: return AelWriteOrchestra(5,3.70,24,AelBellsBelowChords,AelBellsBelowMelody);
                case 6: return AelWriteOrchestra(6,3.52,24,AelLetterChords,AelLetterMelody);
                case 7: return AelWriteOrchestra(7,4.00,24,AelBeyondChords,AelBeyondMelody);
                default:return AelWriteOrchestra(0,3.72,24,AelOvertureChords,AelOvertureMelody);
            }
        }

        static readonly int[,] AelOvertureChords =
        {
            {38,50,57,64,65},{34,46,53,60,65},{43,50,55,62,69},{36,48,55,62,64},
            {38,50,57,64,65},{34,46,53,60,62},{40,52,59,62,67},{33,45,52,60,67},
            {41,53,57,60,67},{36,48,55,62,64},{38,50,57,60,65},{34,46,53,57,65},
            {43,50,55,62,65},{40,52,55,59,64},{34,46,53,62,67},{33,45,52,61,64},
            {38,50,57,64,65},{41,53,57,60,65},{43,50,55,62,69},{36,48,55,62,64},
            {34,46,53,57,62},{43,50,55,60,65},{33,45,52,61,67},{38,50,57,64,65}
        };
        static readonly int[,] AelOvertureMelody =
        {
            // The original Ashward Overture: melody, register and first eight bar positions retained.
            {74,77,81,76,0},{72,69,74,0,0},{67,69,74,77,0},{76,72,67,0,0},
            {74,81,77,76,0},{72,74,69,0,0},{71,67,74,76,0},{72,69,64,0,0},
            {77,81,84,86,84},{79,76,74,0,76},{77,76,74,69,72},{77,74,72,0,69},
            {67,70,74,79,77},{76,71,67,69,0},{70,74,77,81,77},{76,73,69,0,0},
            {74,77,81,88,84},{81,84,86,81,0},{79,74,69,74,77},{76,72,67,0,0},
            {77,74,69,72,0},{67,69,72,77,76},{73,76,69,64,0},{74,0,69,0,0}
        };

        static readonly int[,] AelLanternChords =
        {
            {46,53,58,62,69},{45,53,57,62,64},{39,51,55,58,65},{41,53,57,60,67},
            {43,50,58,62,69},{48,55,60,63,67},{39,51,55,62,65},{41,53,57,60,69},
            {38,50,53,57,60},{43,50,55,58,62},{44,51,56,60,67},{46,53,58,62,65},
            {38,50,53,57,65},{39,51,55,58,62},{40,47,55,58,64},{41,53,57,60,67},
            {46,53,58,62,69},{45,53,57,62,64},{39,51,55,58,65},{41,53,57,60,67},
            {43,50,55,58,62},{39,51,58,62,65},{41,53,57,60,65},{46,53,58,62,65}
        };
        static readonly int[,] AelLanternMelody =
        {
            {65,70,74,72,69},{77,76,74,69,0},{67,70,72,74,77},{72,69,67,65,0},
            {74,79,81,82,81},{79,75,72,70,0},{74,72,70,67,65},{69,72,77,0,0},
            {81,77,76,74,69},{70,74,79,81,79},{84,82,80,79,75},{77,74,70,0,65},
            {69,74,77,81,79},{77,74,70,67,65},{67,70,76,77,76},{72,69,65,0,0},
            {65,70,74,77,76},{77,76,74,69,72},{67,70,72,74,77},{79,77,72,69,0},
            {74,79,81,79,74},{75,74,70,67,65},{69,72,77,72,69},{70,0,65,0,0}
        };

        static readonly int[,] AelCausewayChords =
        {
            {45,52,57,60,64},{43,50,55,59,62},{41,48,53,57,60},{40,52,56,59,62},
            {45,52,57,60,67},{48,55,60,64,67},{38,50,57,60,65},{40,52,56,59,64},
            {48,55,60,64,71},{43,50,55,59,64},{45,52,60,64,67},{41,48,57,60,64},
            {38,50,57,62,65},{41,48,55,60,65},{47,54,57,62,65},{40,52,56,59,64},
            {45,52,57,60,64},{43,50,55,59,62},{41,48,53,57,60},{40,52,56,59,62},
            {45,52,57,60,67},{48,55,60,64,67},{38,50,57,60,65},{40,52,56,59,64},
            {41,48,53,57,60},{38,50,57,62,65},{40,52,56,59,62},{45,52,57,60,64}
        };
        static readonly int[,] AelCausewayMelody =
        {
            {69,71,72,76,0},{79,74,71,74,72},{69,72,77,76,72},{71,68,64,0,0},
            {69,72,76,79,81},{84,83,79,76,72},{74,77,81,79,77},{76,71,68,64,0},
            {76,79,84,86,84},{83,79,74,76,79},{81,84,88,86,84},{81,77,76,72,0},
            {74,77,81,86,84},{84,81,77,72,74},{77,74,71,69,66},{68,71,76,0,0},
            {69,71,72,76,79},{79,74,71,74,76},{77,76,72,69,72},{71,68,64,0,0},
            {72,76,79,81,84},{88,86,84,79,76},{77,81,86,84,81},{83,80,76,71,0},
            {77,76,72,69,0},{74,77,81,77,74},{76,71,68,64,0},{69,0,0,0,0}
        };

        static readonly int[,] AelMoonChords =
        {
            {40,47,52,55,59},{36,48,55,59,62},{43,50,55,59,62},{42,50,57,62,66},
            {40,47,52,55,64},{33,45,52,55,60},{36,48,55,59,64},{35,47,54,57,63},
            {43,50,55,59,62},{38,50,57,62,66},{40,47,52,55,59},{36,48,52,55,59},
            {39,51,55,58,65},{36,48,55,58,63},{33,45,52,55,60},{35,47,54,57,63},
            {40,47,52,55,59},{36,48,55,59,62},{43,50,55,59,62},{42,50,57,62,66},
            {40,47,52,55,64},{33,45,52,55,60},{35,47,54,57,63},{40,47,52,55,59}
        };
        static readonly int[,] AelMoonMelody =
        {
            {83,79,76,78,0},{76,72,67,74,0},{71,74,79,81,79},{78,74,69,0,0},
            {76,79,83,86,83},{84,79,76,72,0},{74,76,79,76,71},{75,71,66,0,0},
            {79,83,86,90,86},{81,86,90,88,86},{83,79,76,79,83},{84,79,76,0,0},
            {82,77,75,79,82},{79,75,72,0,0},{76,79,81,84,81},{78,75,71,0,0},
            {83,79,76,78,0},{76,72,67,71,74},{79,83,86,88,86},{90,86,81,78,0},
            {79,83,88,86,83},{84,81,79,76,72},{75,78,83,81,78},{76,0,71,0,0}
        };

        static readonly int[,] AelPathChords =
        {
            {43,50,55,62,69},{36,48,55,62,64},{38,50,57,64,65},{34,46,53,60,62},
            {40,52,59,62,67},{33,45,52,60,67},{38,50,57,64,65},{34,46,53,60,65},
            {38,50,55,60,64},{41,53,57,60,65},{43,50,57,62,65},{38,50,57,60,65},
            {36,48,55,62,64},{34,46,53,60,64},{43,50,55,62,69},{33,45,52,60,67},
            {38,50,55,60,64},{36,48,55,62,64},{38,50,57,64,65},{34,46,53,60,62},
            {40,52,59,62,67},{43,50,55,62,65},{33,45,52,60,67},{38,50,57,64,65}
        };
        static readonly int[,] AelPathMelody =
        {
            {74,0,0,67,0},{0,0,0,0,0},{76,0,0,69,0},{0,0,0,70,0},
            {74,0,67,0,0},{0,0,0,0,0},{76,0,0,69,0},{0,0,0,70,0},
            {72,0,74,76,0},{0,0,0,69,0},{77,0,76,74,0},{0,0,0,0,0},
            {76,0,72,0,0},{0,0,0,74,0},{74,0,69,67,0},{0,0,0,0,0},
            {76,0,74,72,0},{0,0,0,67,0},{77,0,76,0,0},{0,0,0,0,0},
            {74,0,67,0,0},{0,0,0,69,0},{76,0,73,69,0},{74,0,0,0,0}
        };

        // Further Solvath themes. Indexed append only: cue IDs 0–4 keep their arrangements unchanged.
        static readonly int[,] AelBellsBelowChords =
        {
            {38,50,57,60,65},{34,46,53,57,62},{43,50,55,58,62},{33,45,52,60,64},
            {38,50,57,64,65},{41,53,57,60,67},{34,46,53,57,65},{33,45,52,61,67},
            {34,46,53,57,62},{36,48,55,62,65},{41,53,57,64,67},{38,50,57,60,65},
            {35,47,53,58,62},{43,50,55,58,65},{34,46,53,62,65},{33,45,52,61,64},
            {38,50,57,60,65},{34,46,53,57,62},{43,50,55,58,62},{40,52,55,59,64},
            {41,53,57,60,65},{34,46,53,57,62},{33,45,52,61,67},{38,50,57,64,65}
        };
        static readonly int[,] AelBellsBelowMelody =
        {
            {69,0,72,74,77},{76,74,70,0,0},{67,70,74,69,0},{73,0,69,64,0},
            {65,0,69,72,74},{76,77,81,0,79},{77,74,70,0,69},{67,0,64,61,0},
            {74,77,81,82,0},{79,0,81,77,76},{84,81,79,77,0},{77,76,74,69,0},
            {77,0,74,71,70},{74,77,79,82,81},{77,74,72,0,70},{73,0,76,69,0},
            {69,0,72,74,77},{82,81,77,74,0},{79,77,74,70,0},{71,0,67,64,0},
            {69,72,77,76,0},{74,0,70,65,0},{67,73,76,69,0},{74,0,0,0,0}
        };

        static readonly int[,] AelLetterChords =
        {
            {39,46,55,58,65},{43,50,55,62,65},{44,51,56,60,67},{41,53,56,60,63},
            {46,53,58,60,65},{43,50,58,62,67},{36,48,55,58,63},{46,53,57,60,65},
            {36,48,55,60,63},{44,51,55,60,63},{39,46,55,58,65},{43,50,55,58,62},
            {44,51,56,60,67},{41,53,56,60,65},{47,54,59,63,65},{46,53,58,62,65},
            {39,46,55,58,65},{43,50,55,62,65},{44,51,56,60,67},{41,53,56,60,63},
            {36,48,55,58,63},{44,51,56,60,63},{46,53,58,62,65},{39,46,55,58,63}
        };
        static readonly int[,] AelLetterMelody =
        {
            {67,70,75,72,70},{74,72,67,65,0},{68,72,77,79,0},{75,72,68,0,65},
            {70,72,77,74,0},{67,70,74,79,77},{75,72,70,67,0},{69,65,70,0,0},
            {72,75,79,82,80},{84,79,75,72,0},{70,75,79,82,81},{79,77,74,70,0},
            {68,72,75,80,79},{77,75,72,68,0},{71,75,78,77,75},{74,70,65,0,0},
            {67,70,75,72,70},{74,72,67,65,67},{68,72,77,79,80},{84,80,77,75,72},
            {70,72,75,79,77},{80,79,75,72,68},{70,74,77,70,0},{75,0,70,67,0}
        };

        static readonly int[,] AelBeyondChords =
        {
            {40,47,52,57,66},{38,50,57,62,66},{40,47,54,59,67},{45,52,57,59,64},
            {40,47,52,57,66},{43,50,55,62,69},{38,50,57,62,64},{40,47,54,57,64},
            {42,49,54,57,64},{45,52,57,61,66},{40,47,52,59,66},{43,50,55,59,64},
            {38,50,57,62,66},{45,52,57,61,64},{42,49,54,57,62},{40,47,52,57,64},
            {40,47,52,57,66},{38,50,57,62,66},{40,47,54,59,67},{45,52,57,59,64},
            {43,50,55,62,69},{38,50,57,62,66},{45,52,57,59,64},{40,47,52,57,66}
        };
        static readonly int[,] AelBeyondMelody =
        {
            {66,0,71,0,0},{69,0,0,66,0},{64,0,67,0,0},{0,0,0,69,0},
            {66,0,71,0,0},{74,0,69,0,0},{66,0,64,62,0},{64,0,0,0,0},
            {69,0,73,0,0},{76,0,73,69,0},{71,0,0,66,0},{67,0,71,74,0},
            {69,0,66,0,0},{0,0,0,73,0},{74,0,69,66,0},{64,0,0,0,0},
            {66,0,71,0,0},{69,0,74,0,0},{76,0,71,67,0},{69,0,0,64,0},
            {67,0,71,0,0},{66,0,69,74,0},{73,0,71,69,0},{64,0,0,0,0}
        };

        enum AelInstrument { ChapelOrgan,Cello,Violins,Piano }

        static float[] AelWriteOrchestra(int mode,double bar,int measures,int[,] harmony,int[,] melody)
        {
            int frames=(int)Math.Round(measures*bar*AelSoundRate);
            var pcm=new float[frames*2];
            bool sparse=mode==4||mode==7;
            AelHoldOrgan(pcm,mode,bar,measures,harmony);

            var noteTimes=new System.Collections.Generic.List<double>();
            var notes=new System.Collections.Generic.List<int>();
            var bars=new System.Collections.Generic.List<int>();
            var beats=new System.Collections.Generic.List<int>();
            for(int b=0;b<measures;b++)
            {
                double at=b*bar;
                bool middle=b>=8&&b<16, reprise=b>=16, coda=b>=measures-2;
                double shape=coda?.72:middle?1.04:reprise?.93:.88;
                int bass=harmony[b,0];
                int inner=harmony[b,2];

                // Under the pipe organ, the ensemble trades long phrase arcs.
                // Avoid doubling the pulses: the past drum, chimes and running harp voices are gone.
                if(mode==2||b%2==0||middle&&mode==1)
                {
                    int cello=bass+(mode==2||bass<39?12:0);
                    AelOrch(pcm,at-.21,bar+1.12,cello,(mode==2?.069:sparse?.035:.048)*shape,-.29,AelInstrument.Cello);
                    if(!coda&&middle&&mode!=4&&b%4==1)
                        AelOrch(pcm,at+bar*.59,bar*.68,harmony[b,1]+12,.027*shape,-.34,AelInstrument.Cello);
                }
                if(!sparse && (middle||b%2==0))
                {
                    int held=harmony[b,4]+(mode==3||mode==1?12:0);
                    AelOrch(pcm,at+.63,bar+.42,held,(middle?.041:.026)*shape,.39,AelInstrument.Violins);
                }

                if(!sparse && !coda && (!(mode==0&&b<4)) && (mode!=0||b%2==0))
                {
                    // Felt piano harmony falls once per phrase instead of alternating beats.
                    double chordTime=at+(mode==3?.12:mode==1?.29:mode==2?.42:.50);
                    double chordStrength=(mode==6?.051:mode==1?.048:mode==3?.043:.041)*shape;
                    for(int i=0;i<3;i++)
                    {
                        int tone=harmony[b,i+1]+(i==2&&mode==2?12:0);
                        AelOrch(pcm,chordTime+i*.031,bar*(.82+i*.031)+.68,tone,chordStrength*(1-i*.15),
                            -.32+i*.168,AelInstrument.Piano);
                    }
                }
                else if(sparse&&b%4==1)
                {
                    AelOrch(pcm,at+.53,bar+1.13,inner,.039,-.30,AelInstrument.Piano);
                }

                for(int beat=0;beat<5;beat++)
                {
                    int key=melody[b,beat];
                    if(key==0)continue;
                    double offset=mode==0&&b<8?beat switch{0=>.13,1=>.78,2=>1.68,3=>2.49,_=>3.17}:
                        mode==2?beat switch{0=>.073,1=>.53,2=>1.06,3=>1.61,_=>2.31}:
                        mode==3?beat switch{0=>.17,1=>.65,2=>1.35,3=>2.12,_=>2.88}:
                        beat switch{0=>.15,1=>.69,2=>1.49,3=>2.04,_=>2.70};
                    noteTimes.Add(at+offset);notes.Add(key);bars.Add(b);beats.Add(beat);
                }

                if(b==measures-1)
                {
                    AelOrch(pcm,at+.36,bar+1.66,bass+24,sparse?.060:.089,-.16,AelInstrument.Piano);
                    AelOrch(pcm,at+bar*.42,bar*.78,bass+19,sparse?.027:.045,.21,AelInstrument.Cello);
                }
            }

            for(int i=0;i<notes.Count;i++)
            {
                int b=bars[i],beat=beats[i],key=notes[i];
                double at=noteTimes[i];
                double span=(i+1<notes.Count?noteTimes[i+1]:measures*bar+noteTimes[0])-at;
                bool middle=b>=8&&b<16, reprise=b>=16, coda=b>=measures-2;
                double phrase=(coda?.73:middle?1.08:reprise?1:.94)*(beat==0?1:beat==4?.66:.82);
                double pianoLevel=mode==5?.137:mode==6?.179:mode==7?.091:mode==0?.152:mode==1?.167:mode==2?.121:mode==3?.149:.101;
                double stringLevel=mode==5?.074:mode==6?.048:mode==2?.081:mode==3?.058:mode==1?.047:middle?.072:.038;
                bool stringLead=!sparse&&(mode==2||middle||reprise&&b%3!=2);
                AelOrch(pcm,at,Math.Max(2.34,Math.Min(5.2,span+1.08)),key,
                    pianoLevel*phrase,-.12+(key-70)*.0105,AelInstrument.Piano);
                if(stringLead || !sparse&&beat==0&&b%2==0)
                {
                    double bow=stringLead?Math.Max(.78,Math.Min(3.86,span+.29)):Math.Max(1.75,Math.Min(3.40,span+.63));
                    int violinMode=mode==2&&key>80?key-12:key;
                    AelOrch(pcm,at+.034,bow,violinMode,stringLevel*phrase,.31,AelInstrument.Violins);
                }
                if(!sparse&&reprise&&!coda&&beat==0&&b%3==0)
                    AelOrch(pcm,at+.12,Math.Max(1.97,span+.68),key-12,.043*phrase,-.33,AelInstrument.Cello);
            }

            AelChapelRoom(pcm,mode);
            double squares=0,peak=0;
            foreach(float sample in pcm){squares+=sample*sample;peak=Math.Max(peak,Math.Abs(sample));}
            double rms=Math.Sqrt(squares/pcm.Length);
            float gain=(float)Math.Min(1.23,Math.Min(.46/Math.Max(.001,peak),(sparse?.047:.067)/Math.Max(.001,rms)));
            if(gain<.998f||gain>1.002f)for(int i=0;i<pcm.Length;i++)pcm[i]*=gain;
            return pcm;
        }

        static void AelHoldOrgan(float[] pcm,int mode,double bar,int measures,int[,] harmony)
        {
            for(int tone=33;tone<=76;tone++)
            {
                var weights=new float[measures];
                int active=0;
                for(int b=0;b<measures;b++)
                {
                    for(int n=0;n<5;n++)if(harmony[b,n]==tone){
                        float weight=n==0?.083f:n<=2?.054f:n==3?.047f:.037f;
                        weights[b]=Math.Max(weights[b],weight);
                    }
                    if(weights[b]>0)active++;
                }
                if(active==0)continue;
                double gain=mode==5?1.16:mode==6?.81:mode==7?.94:mode==4?.82:mode==3?.96:mode==1?.86:mode==2?1.04:1;
                if(active==measures)
                {
                    AelOrch(pcm,-.24,bar*measures+.55,tone,weights[0]*gain,(tone-55)*.008,AelInstrument.ChapelOrgan);
                    continue;
                }
                for(int b=0;b<measures;b++)
                {
                    if(weights[b]==0||weights[(b+measures-1)%measures]>0)continue;
                    int run=1;
                    float amount=weights[b];
                    while(run<measures&&weights[(b+run)%measures]>0){amount+=weights[(b+run)%measures];run++;}
                    // The common pitch is never re-attacked across adjacent bars, even over the loop seam.
                    double stagger=(tone%6)*.025;
                    AelOrch(pcm,b*bar-.36+stagger,run*bar+1.02-stagger,tone,amount/run*gain,(tone-55)*.009,AelInstrument.ChapelOrgan);
                }
            }
        }

        static void AelChapelRoom(float[] pcm,int mode)
        {
            // Damped four-line room: a soft stereo tail, not a series of audible delay taps.
            var d0=new float[1831];var d1=new float[2221];var d2=new float[2683];var d3=new float[3163];
            int p0=0,p1=0,p2=0,p3=0;
            float f0=0,f1=0,f2=0,f3=0;
            float wet=mode==5?.38f:mode==6?.26f:mode==7?.34f:mode==3?.36f:mode==4?.32f:.30f;
            int total=pcm.Length/2;
            int warm=Math.Min(total-1,AelSoundRate*5);
            for(int frame=-warm;frame<total;frame++)
            {
                int j=(frame<0?frame+total:frame)*2;
                float l=pcm[j],r=pcm[j+1];
                f0+=(d0[p0]-f0)*.19f;f1+=(d1[p1]-f1)*.17f;
                f2+=(d2[p2]-f2)*.13f;f3+=(d3[p3]-f3)*.11f;
                d0[p0]=(.39f*l+.071f*r)+.356f*(f0+f1+f2+f3);
                d1[p1]=(.071f*l+.38f*r)+.356f*(f0-f1+f2-f3);
                d2[p2]=(.22f*l-.13f*r)+.356f*(f0+f1-f2-f3);
                d3[p3]=(-.12f*l+.21f*r)+.356f*(f0-f1-f2+f3);
                if(++p0==d0.Length)p0=0;if(++p1==d1.Length)p1=0;
                if(++p2==d2.Length)p2=0;if(++p3==d3.Length)p3=0;
                if(frame<0)continue;
                pcm[j]=l*.94f+wet*(.63f*f0+.39f*f2-.29f*f3);
                pcm[j+1]=r*.94f+wet*(.63f*f1+.39f*f3-.23f*f2);
            }
        }

        // Sampled sine components from an original synthesis. Long envelopes and damped harmonics keep it legato.
        const int AelTableBits=13;
        static readonly float[] AelWave=AelMakeWave();
        static float[] AelMakeWave()
        {
            var w=new float[1<<AelTableBits];
            for(int i=0;i<w.Length;i++)w[i]=(float)Math.Sin(i*2*Math.PI/w.Length);
            return w;
        }
        static float AelRead(uint phase)=>AelWave[phase>>(32-AelTableBits)];
        static uint AelDelta(double hz)=>(uint)(hz*(4294967296.0/AelSoundRate));

        static void AelOrch(float[] pcm,double at,double duration,int midi,double volume,double pan,AelInstrument instrument)
        {
            int frames=pcm.Length/2,len=(int)(duration*AelSoundRate);
            int j=((int)Math.Round(at*AelSoundRate)%frames+frames)%frames*2;
            float left=(float)(volume*Math.Sqrt((1-pan)*.5)),right=(float)(volume*Math.Sqrt((1+pan)*.5));
            double hz=440*Math.Pow(2,(midi-69)/12.0);
            bool organ=instrument==AelInstrument.ChapelOrgan,piano=instrument==AelInstrument.Piano,cello=instrument==AelInstrument.Cello;
            float attack=organ?.72f:piano?.030f:cello?.57f:.32f;
            float tail=organ?.91f:piano?.69f:cello?.88f:.51f;
            attack=Math.Min(attack,(float)duration*.34f);
            tail=Math.Min(tail,(float)duration*.46f);
            float aStep=1/(AelSoundRate*attack),rStep=1/(AelSoundRate*tail);
            uint p=0,p2=27000000,p3=(uint)(17*midi)*701223,p4=367000000,p5=230000000,vib=0,swell=(uint)((midi*7022099)%89557643);
            uint d=AelDelta(hz),d2=AelDelta(hz*(piano?2.0035:2)),
                d3=AelDelta(hz*(organ?3:cello?.9988:piano?3.0167:1.00195)),
                d4=AelDelta(hz*(piano?4.028:4)),d5=AelDelta(hz*(organ?.5004:piano?5.048:3)),
                vibStep=AelDelta(cello?3.21:4.41),swellStep=AelDelta(organ?.14:.31);
            float body=1,treble=1,upper=1;
            float fall=(float)Math.Exp(-(piano?.68+Math.Max(0,midi-66)*.019:.09)/AelSoundRate),
                damp=(float)Math.Exp(-(piano?1.72:.23)/AelSoundRate),
                felt=(float)Math.Exp(-(piano?5.35:.30)/AelSoundRate);
            for(int i=0;i<len;i++)
            {
                float envelope=Math.Min(1,i*aStep)*Math.Min(1,(len-i)*rStep);
                envelope*=envelope*(3-2*envelope);
                int detune=piano||organ?0:(int)(d*(cello?.00185:.00255)*AelRead(vib)*Math.Min(1,i*.000029f));
                float first=AelRead(p),second=AelRead(p2),third=AelRead(p3),fourth=AelRead(p4),fifth=AelRead(p5);
                float f;
                if(organ)
                    f=(.76f*first+.139f*second+.072f*third+.024f*fourth+.087f*fifth)
                        *(.91f+.07f*AelRead(swell));
                else if(piano)
                    f=(first*.79f+second*.157f*treble+third*.074f*treble+fourth*.023f*upper+fifth*.013f*upper)
                        *body*(.89f+.081f*treble);
                else
                    f=(first*(cello?.56f:.49f)+third*(cello?.27f:.31f)+second*.12f+fifth*.065f+fourth*.038f)
                        *(.93f+.07f*AelRead(swell));
                pcm[j]+=f*left*envelope;
                pcm[j+1]+=f*right*envelope;
                j+=2;if(j>=pcm.Length)j=0;
                unchecked{p+=d+(uint)detune;p2+=d2+(uint)(detune*2);p3+=d3+(uint)detune;p4+=d4;p5+=d5;vib+=vibStep;swell+=swellStep;}
                if(piano){body*=fall;treble*=damp;upper*=felt;}
            }
        }
    }
}
