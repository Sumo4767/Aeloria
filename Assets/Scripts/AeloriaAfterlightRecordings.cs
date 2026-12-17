using System;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const int AelQuietTrackCount=6;
        const int AelAfterlightFirst=AelClassicTrackCount+AelQuietTrackCount;

        sealed class AfterlightScore
        {
            public readonly double Bar;
            public readonly int[,] Chords,Line;
            public int Bars=>Line.GetLength(0);

            public AfterlightScore(double seconds,int[,] voicings,string harmonicOrder,int[,] line)
            {
                Bar=seconds;Line=line;
                if(harmonicOrder.Length!=Bars)throw new ArgumentException("Afterlight chart bar count");
                Chords=new int[Bars,5];
                for(int b=0;b<Bars;b++)
                for(int voice=0;voice<5;voice++)Chords[b,voice]=voicings[harmonicOrder[b]-'0',voice];
            }
        }

        // Six original themes, each with its own written bass, voicing, chord
        // order, melody and cadence. None shares the earlier recordings' charts.
        static readonly AfterlightScore[] aelAfterlightScores={
            // Dawn Through the Cedar / E-flat major, climbing felt-piano ballad.
            new(4.12,new int[,]{
                {39,51,58,65,67},{43,55,58,62,65},{44,56,60,63,67},{46,53,60,63,68},
                {48,55,60,63,70},{41,53,56,63,67},{43,50,58,62,65},{46,53,58,62,67},
                {40,52,59,63,67},{42,54,58,61,65}
            },"0123452704638215012570",new int[,]{
                {67,63,70,65},{63,67,74,0},{72,70,67,65},{68,63,0,0},
                {75,70,72,79},{77,72,68,0},{72,75,77,70},{74,70,67,0},
                {79,77,82,75},{79,84,82,79},{77,86,82,0},{80,77,72,0},
                {75,79,83,0},{77,73,70,65},{72,79,75,72},{74,70,67,0},
                {67,63,70,79},{77,74,67,0},{72,75,70,65},{68,72,75,0},
                {77,74,70,67},{63,0,70,0}
            }),
            // What the Fire Kept / B minor, a restrained piano duet with itself.
            new(4.40,new int[,]{
                {47,54,57,62,66},{43,55,59,62,66},{38,50,57,61,66},{42,54,57,61,64},
                {40,52,55,59,66},{45,52,57,59,64},{49,54,59,64,68},{42,54,58,61,66},
                {46,53,58,61,65}
            },"01234017415268470170",new int[,]{
                {74,0,66,0},{67,71,0,0},{76,73,69,0},{73,69,66,0},
                {71,67,74,0},{78,0,74,0},{71,74,79,0},{76,73,70,66},
                {71,76,78,0},{79,74,71,0},{76,81,76,73},{78,74,69,0},
                {76,80,78,0},{77,73,70,0},{71,67,66,0},{70,73,66,0},
                {74,0,66,0},{67,71,74,0},{73,70,66,0},{71,0,0,0}
            }),
            // Pilgrims on the Water / F major, two uneven strokes of harp in 6/8.
            new(3.50,new int[,]{
                {41,53,57,60,67},{45,53,60,62,67},{46,53,58,62,65},{36,48,55,60,64},
                {38,50,57,60,65},{43,50,58,62,65},{39,51,55,58,65},{40,52,55,60,67},
                {45,52,55,60,64}
            },"012345231237652401250530",new int[,]{
                {72,77,74,69},{76,72,69,0},{74,82,77,74},{72,67,76,0},
                {74,77,84,81},{77,79,82,74},{77,74,70,0},{72,76,79,0},
                {81,77,84,88},{86,82,77,74},{84,79,76,0},{83,79,76,72},
                {82,79,77,75},{79,77,74,70},{77,82,86,82},{81,84,77,0},
                {72,77,74,81},{84,77,76,0},{82,86,84,77},{82,79,74,0},
                {77,69,72,79},{82,77,74,70},{76,72,67,0},{69,0,65,0}
            }),
            // An Empty Chair / C minor, a low cello eventually joined by a second bow.
            new(4.55,new int[,]{
                {36,48,55,62,63},{44,51,55,60,67},{39,51,55,62,65},{41,53,56,60,67},
                {43,50,55,62,65},{46,53,58,60,65},{38,50,53,60,65},{43,50,56,59,65}
            },"012346257321625703470",new int[,]{
                {55,63,58,0},{60,55,0,0},{58,62,67,0},{60,63,56,0},
                {62,58,55,0},{57,60,65,0},{63,67,70,0},{65,60,58,0},
                {62,65,68,71},{72,67,63,60},{67,70,74,67},{68,63,60,55},
                {60,65,69,65},{67,63,62,55},{65,70,74,65},{68,65,59,0},
                {55,63,58,60},{60,63,67,56},{62,58,55,0},{59,62,65,0},{60,0,0,0}
            }),
            // Snow Through the Skylight / A major with wandering, long Lydian suspensions.
            new(4.85,new int[,]{
                {45,52,57,61,71},{42,54,57,61,64},{40,52,56,59,66},{47,54,57,61,66},
                {44,52,56,59,63},{50,54,57,61,64},{51,54,61,64,68},{45,52,57,63,68},
                {46,53,57,60,65}
            },"0123457601537465012340",new int[,]{
                {0,81,0,0},{78,0,73,0},{0,80,76,0},{78,0,0,0},
                {0,83,80,0},{76,0,78,0},{80,0,85,0},{82,0,76,0},
                {81,0,88,0},{85,81,0,0},{86,0,81,0},{83,78,0,0},
                {85,80,87,0},{83,80,76,0},{82,0,80,0},{76,0,0,0},
                {0,81,0,0},{78,0,73,0},{0,80,76,0},{78,0,0,0},
                {80,0,83,0},{81,0,0,0}
            }),
            // First Light at Westglass / G major, small organ chorale and hopeful piano.
            new(4.36,new int[,]{
                {43,55,59,62,69},{47,54,59,62,67},{48,55,60,64,71},{50,57,60,64,67},
                {40,52,55,59,66},{45,52,57,60,67},{46,53,58,62,65},{39,51,58,62,67},
                {50,57,62,66,69},{44,51,55,60,65}
            },"012354280437962801234580",new int[,]{
                {71,67,74,0},{69,74,71,0},{76,72,67,0},{72,76,79,0},
                {81,76,72,69},{78,74,71,67},{76,79,74,72},{78,74,69,0},
                {79,83,86,83},{83,79,76,71},{84,81,79,76},{82,79,75,70},
                {80,77,72,67},{77,82,86,82},{84,79,76,72},{81,78,74,0},
                {71,67,74,79},{78,74,71,0},{76,79,84,79},{84,81,76,72},
                {78,79,83,79},{81,76,72,69},{78,74,69,0},{67,0,71,0}
            })
        };
        static readonly double[,] aelAfterlightLeadPosition={
            {.096,.277,.506,.799},{.177,.402,.731,.884},{.079,.275,.516,.762},
            {.073,.378,.669,.869},{.092,.446,.694,.829},{.114,.332,.593,.791}
        };

        static float AelAfterlightMenuSeconds(int slot)=>(float)(aelAfterlightScores[slot].Bars*aelAfterlightScores[slot].Bar);

        static float[] AelComposeAfterlightRecording(int slot)
        {
            if((uint)slot>=(uint)aelAfterlightScores.Length)throw new ArgumentOutOfRangeException(nameof(slot));
            var score=aelAfterlightScores[slot];
            double bar=score.Bar;
            var mix=new float[(int)Math.Round(bar*score.Bars*AelSoundRate)*2];
            if(slot==4)AelQuietAirPedals(mix,new QuietChart(bar,score.Chords,score.Line));
            if(slot==5)AelHoldOrgan(mix,6,bar,score.Bars,score.Chords);
            if(slot==0||slot==3)HoldAfterlightStrings(mix,score,slot);
            for(int b=0;b<score.Bars;b++)
            {
                bool middle=b>=8&&b<16,reprise=b>=16,coda=b>=score.Bars-2;
                double at=bar*b;
                double phrase=(.91+.14*Math.Sin(Math.PI*(b+.5)/score.Bars))*(middle?1.04:reprise?.99:.95)*(coda?.86:1);
                int bass=score.Chords[b,0],lower=score.Chords[b,1],inner=score.Chords[b,2],triad=score.Chords[b,3],glint=score.Chords[b,4];
                void Keys(double off,double time,int midi,double level,double pan)=>AelOrch(mix,at+off,time,
                    midi,level*phrase,pan,AelInstrument.Piano);
                void Bow(double off,double time,int midi,double level,double pan,bool bassVoice)=>AelOrch(mix,
                    at+off,time,midi,level*phrase,pan,bassVoice?AelInstrument.Cello:AelInstrument.Violins);
                void Glass(double off,double time,int midi,double level,double pan,QuietTone voice)=>AelQuietVoice(mix,
                    at+off,time,midi,level*phrase,pan,voice);

                switch(slot)
                {
                    case 0:
                        Keys(.12,bar+.91,bass+12,.093,-.30);
                        Keys(.169,bar+.52,inner,.060,-.13);
                        if((b&1)==0)Keys(.235,bar+.39,glint,.056,.14);
                        else if(!coda)Keys(bar*.59,3.99,triad,.045,.27);
                        if(middle||(reprise&&b%3==1))Bow(bar*.27,bar*.9,glint,.058,.36,false);
                        break;
                    case 1:
                        // Unhurried left-hand figures leave space between answers.
                        Keys(.30,5.10,bass+12,.123,-.30);
                        if(!coda||b+1==score.Bars)Keys(bar*.39,4.31,lower+12,.073,-.18);
                        if(middle||b%4==2)Keys(bar*.68,3.73,triad,.056,.27);
                        if(b==9||b==13||b>=score.Bars-2)Bow(bar*.43,bar+1.85,inner,.052,-.21,true);
                        break;
                    case 2:
                        Glass(.05,3.66,lower,.108,-.35,QuietTone.Harp);
                        Glass(.351,2.99,inner,.084,-.18,QuietTone.Harp);
                        Glass(.676,2.81,triad,.059,.16,QuietTone.Harp);
                        if(!coda)
                        {
                            Glass(1.74,2.99,bass+24,.070,-.20,QuietTone.Harp);
                            Glass(2.04,2.68,inner,.059,.08,QuietTone.Harp);
                            if(b%3!=1)Glass(2.32,2.32,glint,.049,.31,QuietTone.Harp);
                        }
                        Bow(-.27,bar+1.46,bass+12,middle?.077:.058,-.31,true);
                        if(middle||b%4==0)Bow(.31,bar+.93,glint,.050,.39,false);
                        break;
                    case 3:
                        if(b%2==0||middle){Keys(.51,5.2,lower,.050,-.25);Keys(.563,4.76,triad,.052,.25);}
                        if(middle&&!coda)Keys(bar*.59,4.38,glint+12,.046,.27);
                        if(b%3==2)Bow(-.18,bar+1.24,bass+12,.065,-.35,true);
                        break;
                    case 4:
                        if(b%4==1||b%4==3)Keys(.77,6.4,triad,.043,-.14);
                        if(middle&&b%2==0||b==score.Bars-1)Bow(.23,bar+1.78,glint,.050,.31,false);
                        if(b%8==5)Glass(3.05,3.8,inner+12,.045,.37,QuietTone.Glass);
                        break;
                    default:
                        if(b%2==0||middle)
                        {
                            Bow(-.20,bar+1.31,bass+12,.069,-.38,true);
                            Bow(.41,bar+1.02,glint,.037,.34,false);
                        }
                        if(b%3==0||middle)Keys(bar*.58,4.65,lower+12,.062,-.24);
                        if(b%4==3&&!coda)Glass(2.1,3.9,triad+12,.043,.26,QuietTone.Harp);
                        break;
                }

                if(b==score.Bars-1)
                {
                    // Leave a carried tonic under the first attack across the loop.
                    double level=slot switch{0=>.129,1=>.139,2=>.125,3=>.110,4=>.060,_=>.055};
                    Bow(bar*.24,bar*.86+1.24,bass+12,level,-.28,true);
                    if(slot!=4)Bow(bar*.37,bar*.76+.99,inner,.039,.32,false);
                    if(slot==1)
                    {
                        Keys(bar*.61,4.69,bass+24,.066,-.13);
                        // A brief low answer falls entirely before the loop point.
                        Keys(bar*.745,1.09,bass+12,.088,-.21);
                    }
                }

                for(int n=0;n<4;n++)
                {
                    int midi=score.Line[b,n];if(midi==0)continue;
                    double note=bar*aelAfterlightLeadPosition[slot,n];
                    double rubato=(b%4==3?.087:0)+.061*Math.Sin((b*4+n*3+slot)*1.71);
                    note+=rubato;
                    double next=LeadTimeAfter(score,slot,b,n)-at-note;
                    double swell=n==0?1:n==3?.77:.88;
                    double pan=(midi-68)*.007;
                    double hold=Math.Max(.9,Math.Min(4.7,next));
                    switch(slot)
                    {
                        case 0:
                            Keys(note,hold+1.82,midi,.182*swell,pan-.12);
                            if(middle&&n!=3||reprise&&n==0)Bow(note+.22,hold+.75,midi,.068*swell,.34,false);
                            break;
                        case 1:
                            Keys(note,hold+2.03,midi,.163*swell,pan-.14);
                            if(middle&&n>=1&&n!=3)Keys(note+.195,hold+1.26,midi-12,.047,-.32);
                            break;
                        case 2:
                            Glass(note,hold+1.17,midi,.145*swell,pan+.10,QuietTone.Harp);
                            if(middle&&n%2==0||b%4==1&&n==0)Bow(note+.20,hold+.67,midi-12,.063*swell,.38,false);
                            break;
                        case 3:
                            Bow(note,hold+.67,midi,.153*swell,-.15,true);
                            if(middle&&n<=1)Bow(note+.33,hold+.83,midi+12,.057*swell,.32,false);
                            if(reprise&&n==2)Keys(note+.26,3.9,midi+12,.055,.27);
                            break;
                        case 4:
                            Glass(note,hold+2.22,midi,.108*swell,pan-.14,QuietTone.Glass);
                            if(middle&&n==0)Keys(note+.46,4.18,midi-12,.051,-.09);
                            break;
                        default:
                            if(n==0||reprise)Keys(note,hold+1.60,midi,.128*swell,pan-.15);
                            Bow(note+.04,hold+.89,midi,.091*swell,.30,false);
                            if(middle&&n==0)Bow(note+.19,hold+.83,midi-12,.055,-.35,true);
                            break;
                    }
                }
            }
            AelChapelRoom(mix,slot switch{0=>6,1=>6,2=>3,3=>5,4=>7,_=>3});
            double sum=0,max=0;
            foreach(float p in mix){sum+=(double)p*p;max=Math.Max(max,Math.Abs(p));}
            double rms=Math.Sqrt(sum/mix.Length);
            double levelTarget=slot switch{0=>.063,1=>.050,2=>.060,3=>.049,4=>.046,_=>.060};
            float gain=(float)Math.Min(2.0,Math.Min(.47/Math.Max(.001,max),levelTarget/Math.Max(.001,rms)));
            for(int i=0;i<mix.Length;i++)mix[i]*=gain;
            return mix;
        }

        static double LeadTimeAfter(AfterlightScore score,int slot,int b,int n)
        {
            for(int step=1;step<=score.Bars*4;step++)
            {
                int index=b*4+n+step;
                int row=index/4,column=index%4;
                if(score.Line[row%score.Bars,column]>0)
                    return (row+aelAfterlightLeadPosition[slot,column])*score.Bar;
            }
            return (b+1)*score.Bar;
        }

        static void HoldAfterlightStrings(float[] mix,AfterlightScore score,int slot)
        {
            // The underside breathes in long phrases instead of re-accenting
            // every measure. Adjacent bars with a shared tone make a single bow.
            int voice=slot==0?1:2;
            for(int midi=40;midi<70;midi++)
            for(int b=0;b<score.Bars;b++)
            {
                if(score.Chords[b,voice]!=midi||score.Chords[(b+score.Bars-1)%score.Bars,voice]==midi)continue;
                int bars=1;
                while(bars<score.Bars&&score.Chords[(b+bars)%score.Bars,voice]==midi)bars++;
                if(slot==3&&b%4<2&&b<8)continue;
                double volume=slot==0?.064:b>=8&&b<16?.054:.034;
                AelOrch(mix,b*score.Bar-.29,bars*score.Bar+1.18,midi,volume,-.33,AelInstrument.Cello);
            }
        }
    }
}
