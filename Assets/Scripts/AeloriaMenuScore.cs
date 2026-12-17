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

        enum AelInstrument { Cello,Strings,Piano,Harp,Flute,Celesta,Drum }

        static float[] AelWriteOrchestra(int mode,double bar,int measures,int[,] harmony,int[,] melody)
        {
            int frameCount=(int)Math.Round(measures*bar*AelSoundRate);
            var pcm=new float[frameCount*2];
            bool sparse=mode==4;
            for(int b=0;b<measures;b++)
            {
                double at=b*bar;
                bool middle=b>=8&&b<16, reprise=b>=16, coda=b>=measures-2;
                float shape=coda?.67f:middle?1.04f:reprise?.92f:.86f;
                if(mode==0&&b<8)shape=.92f;
                int bass=harmony[b,0];
                AelOrch(pcm,at-.28,bar+1.04,bass,.073*shape*(sparse?.73:1),-.16,AelInstrument.Cello);
                for(int n=1;n<5;n++)
                {
                    double level=(n<3?.038:.026)*shape*(sparse?.72:1);
                    double ahead=mode==2?.09+n*.074:-.40+n*.115;
                    AelOrch(pcm,at+ahead,bar+.86-n*.071,harmony[b,n],level,-.46+n*.21,AelInstrument.Strings);
                }
                if(!sparse && !(mode==0&&b<4) && !coda)
                {
                    if(mode==2)
                    {
                        // Six-eighth journey rhythm; accented one and four without a modern drum grid.
                        for(int k=0;k<6;k++)
                        {
                            int chordTone=k switch{0=>1,1=>2,2=>4,3=>1,4=>3,_=>2};
                            int key=harmony[b,chordTone]+(k%3==0?0:12);
                            AelOrch(pcm,at+k*bar/6.0+.018,.91,key,(k%3==0?.043:.061)*shape,k%2==0?-.42:-.16,AelInstrument.Harp);
                        }
                        if((b%2==0&&b>=4)||middle)
                        {
                            AelOrch(pcm,at+.017,.78,bass-8,.057*shape,-.10,AelInstrument.Drum);
                            AelOrch(pcm,at+bar*.59,.57,bass-5,.034*shape,.21,AelInstrument.Drum);
                        }
                    }
                    else if(mode==3)
                    {
                        // Sparse bass and two small answering chords give this piece a waltz pulse.
                        AelOrch(pcm,at+.042,1.6,bass+12,.065*shape,-.32,AelInstrument.Piano);
                        for(int k=1;k<3;k++)
                        {
                            AelOrch(pcm,at+k*bar/3+.026,1.34,harmony[b,1+k],.056*shape,-.36,AelInstrument.Piano);
                            AelOrch(pcm,at+k*bar/3+.052,1.31,harmony[b,2+k],.034*shape,-.19,AelInstrument.Piano);
                        }
                    }
                    else
                    {
                        int count=(mode==1&&middle)?7:5;
                        for(int k=0;k<count;k++)
                        {
                            if((b+k)%8==3)continue;
                            int tone=1+((k+(b&1))%4);
                            int key=harmony[b,tone]+(k%4==0?0:12);
                            double start=at+.23+k*bar/(count+.7)+(k%2==0?0:.054);
                            AelOrch(pcm,start,1.48,key,(k==0?.067:.039)*shape,-.47+k*.055,AelInstrument.Harp);
                        }
                    }
                }
                else if(sparse&&middle&&b%2==0)
                {
                    AelOrch(pcm,at+2.07,2.2,harmony[b,3],.031,.35,AelInstrument.Harp);
                }

                for(int beat=0;beat<5;beat++)
                {
                    int key=melody[b,beat];
                    if(key==0)continue;
                    double offset=mode==0&&b<8?beat switch{0=>.13,1=>.78,2=>1.68,3=>2.49,_=>3.17}:
                        mode==2?beat switch{0=>.073,1=>.53,2=>1.06,3=>1.61,_=>2.31}:
                        mode==3?beat switch{0=>.17,1=>.65,2=>1.35,3=>2.12,_=>2.88}:
                        beat switch{0=>.15,1=>.69,2=>1.49,3=>2.04,_=>2.70};
                    var lead=mode==0?(b<8?AelInstrument.Celesta:middle?AelInstrument.Flute:AelInstrument.Piano):
                        mode==1?(middle||b%4>1?AelInstrument.Flute:AelInstrument.Piano):
                        mode==2?(middle?AelInstrument.Flute:AelInstrument.Strings):
                        mode==3?(middle&&b%3!=2?AelInstrument.Flute:AelInstrument.Celesta):AelInstrument.Celesta;
                    double duration=lead==AelInstrument.Flute?(beat==0?.97:.67):
                        lead==AelInstrument.Strings?(beat==0?1.08:.76):2.12;
                    double lift=(coda&&beat==0)?1.22:1;
                    AelOrch(pcm,at+offset,duration,key,(beat==0?.137:beat==4?.069:.103)*shape*lift*(sparse?.66:1),.14+beat*.035,lead);
                    if((mode==0&&b<8)||lead==AelInstrument.Celesta)
                        AelOrch(pcm,at+offset+.231,2.04,key,.014*shape,-.48,AelInstrument.Celesta);
                    if(!sparse&&reprise&&!coda&&beat==0&&b%3!=2)
                        AelOrch(pcm,at+offset+.09,1.31,key-12,.034*shape,-.34,mode==2?AelInstrument.Cello:AelInstrument.Piano);
                }

                if(!coda&&(middle||reprise)&&!sparse&&b%3==1)
                {
                    int alt=harmony[b,3]+12;
                    AelOrch(pcm,at+bar*.57,.91,alt,.050*shape,.47,AelInstrument.Flute);
                    if(mode!=3)AelOrch(pcm,at+bar*.81,.82,harmony[b,2]+12,.034*shape,.41,AelInstrument.Flute);
                }
                if(b==measures-1)
                {
                    int final=bass+24;
                    AelOrch(pcm,at+.30,bar+1,final,.079,-.16,mode==3?AelInstrument.Celesta:AelInstrument.Piano);
                    AelOrch(pcm,at+bar*.54,bar*.60,final+7,.042,.29,AelInstrument.Harp);
                }
            }
            // Spatial/arrangement headroom is deliberate. The bus can fade under one-shots without clipping.
            double squares=0,peak=0;
            foreach(float sample in pcm){squares+=sample*sample;peak=Math.Max(peak,Math.Abs(sample));}
            double rms=Math.Sqrt(squares/pcm.Length);
            float gain=(float)Math.Min(1.31,Math.Min(.46/Math.Max(.001,peak),(sparse?.046:.064)/Math.Max(.001,rms)));
            if(gain<.998f||gain>1.002f)for(int i=0;i<pcm.Length;i++)pcm[i]*=gain;
            return pcm;
        }

        // Small band-limited oscillators instead of samples; all calls are local/original and valid on the audio worker.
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
            bool held=instrument==AelInstrument.Cello||instrument==AelInstrument.Strings||instrument==AelInstrument.Flute;
            float attack=(float)(instrument switch{AelInstrument.Cello=>.61,AelInstrument.Strings=>duration>2?.53:.19,
                AelInstrument.Flute=>.091,AelInstrument.Harp=>.008,AelInstrument.Drum=>.010,_=>.014});
            float tail=(float)(instrument switch{AelInstrument.Cello=>.97,AelInstrument.Strings=>.61,
                AelInstrument.Flute=>.18,AelInstrument.Drum=>.14,_=>.20});
            if(duration<tail*1.5)tail=(float)duration*.36f;
            float aStep=1/(AelSoundRate*attack),rStep=1/(AelSoundRate*tail);
            uint p=0,p2=27000000,p3=(uint)(17*midi)*701223,p4=367000000,vib=0;
            bool fine=instrument==AelInstrument.Flute;
            uint d=AelDelta(hz),d2=AelDelta(hz*(instrument==AelInstrument.Celesta?2.012:instrument==AelInstrument.Drum?1.79:2)),
                d3=AelDelta(hz*(instrument==AelInstrument.Strings?1.0033:instrument==AelInstrument.Cello?.501:instrument==AelInstrument.Celesta?3.987:instrument==AelInstrument.Drum?2.337:3)),
                d4=AelDelta(hz*(instrument==AelInstrument.Celesta?6.81:instrument==AelInstrument.Harp?5.011:4)),
                vibStep=AelDelta(fine?4.54:3.34);
            float decay=1,bright=1,lowNoise=0;
            float fall=(float)Math.Exp(-(instrument switch{AelInstrument.Harp=>2.58,AelInstrument.Celesta=>1.47,AelInstrument.Piano=>1.99,AelInstrument.Drum=>6.8,_=>.072})/AelSoundRate);
            float darken=(float)Math.Exp(-(instrument==AelInstrument.Drum?11.9:instrument==AelInstrument.Piano?3.32:1.42)/AelSoundRate);
            uint noise=unchecked((uint)(841479 + midi*179 +(int)(at*873.1)));
            for(int i=0;i<len;i++)
            {
                float env=Math.Min(1,i*aStep)*Math.Min(1,(len-i)*rStep);env*=env*(3-2*env);
                int detune=held?(int)((fine?d*.0038:d*.0019)*AelRead(vib)*Math.Min(1,i*.000104f)):0;
                float wave=AelRead(p), hi=AelRead(p2), part=AelRead(p3), gloss=AelRead(p4);
                float f;
                switch(instrument)
                {
                    case AelInstrument.Cello:
                        f=wave*.71f+hi*.18f+part*.17f+gloss*.041f;break;
                    case AelInstrument.Strings:
                        f=(wave*.47f+part*.35f+hi*.129f+gloss*.041f)*(.95f+AelRead(vib>>1)*.05f);break;
                    case AelInstrument.Piano:
                        f=(wave*.72f+part*.14f*bright+hi*.25f*bright+gloss*.052f*bright)
                            *decay + wave*.085f*bright;break;
                    case AelInstrument.Harp:
                        f=(wave*.73f+hi*.21f*bright+part*.14f*bright+gloss*.047f*bright)*decay;break;
                    case AelInstrument.Flute:
                        noise=unchecked(1664525*noise+1013904223);
                        float air=((noise>>16)/32768f-1);
                        lowNoise+=(air-lowNoise)*.073f;
                        f=wave*.86f+hi*.086f+part*.044f+lowNoise*.085f;break;
                    case AelInstrument.Celesta:
                        f=(wave*.65f+hi*.22f*bright+part*.081f*bright+gloss*.035f*bright)*decay;break;
                    default:
                        noise=unchecked(1664525*noise+1013904223);
                        lowNoise+=(((noise>>16)/32768f-1)-lowNoise)*.066f;
                        f=(wave*.83f+hi*.17f*bright+part*.064f*bright+lowNoise*.13f)*decay;break;
                }
                pcm[j]+=f*left*env;
                pcm[j+1]+=f*right*env;
                j+=2;
                if(j>=pcm.Length)j=0;
                unchecked{p+=d+(uint)detune;p2+=d2+(uint)(detune*2);p3+=d3;p4+=d4;vib+=vibStep;}
                decay*=fall;bright*=darken;
            }
        }
    }
}
