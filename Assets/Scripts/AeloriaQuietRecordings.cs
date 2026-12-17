using System;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        enum QuietTone { Harp, Glass, Air }
        sealed class QuietChart
        {
            public readonly double Bar;
            public readonly int[,] Harmony,Lead;
            public int Count=>Harmony.GetLength(0);
            public QuietChart(double bar,int[,] harmony,int[,] lead){Bar=bar;Harmony=harmony;Lead=lead;}
        }

        // Six original charts: separate keys, motifs, rhythmic forms and orchestration.
        // Pitches are MIDI, zero is a deliberate rest; lead lines resolve separately from the bass.
        static readonly QuietChart[] aelQuietCharts={
            // The Glass Orchard / D major, unresolved sixths in the interior.
            new QuietChart(3.90,new int[,]{
                {38,54,57,64,71},{42,50,57,62,69},{43,50,54,59,69},{45,52,55,59,66},
                {47,54,57,62,64},{40,55,57,62,66},{43,50,54,57,71},{45,52,57,61,66},
                {47,54,57,62,69},{46,53,57,60,65},{45,52,59,62,66},{40,55,59,62,69},
                {43,54,57,62,69},{42,54,57,62,64},{40,52,55,62,66},{45,52,57,61,67},
                {38,54,57,62,71},{42,50,57,64,69},{43,50,54,59,66},{45,52,57,62,67},
                {47,54,57,62,66},{43,54,59,62,64},{45,52,55,61,67},{38,54,57,64,71}
            },new int[,]{
                {69,66,71,0},{74,69,76,0},{78,76,71,69},{67,71,69,0},
                {66,71,74,76},{78,74,69,0},{67,74,73,71},{76,73,69,0},
                {74,78,81,76},{77,72,69,0},{78,74,71,74},{76,74,71,67},
                {74,81,83,78},{76,69,74,0},{71,67,69,66},{73,76,79,0},
                {69,66,71,76},{74,81,78,76},{74,71,69,66},{67,71,76,0},
                {78,76,74,71},{74,71,67,0},{69,73,67,0},{66,0,62,0}
            }),
            // Snow on the Hearth / spare F minor felt piano with a warmer Ab phrase.
            new QuietChart(4.45,new int[,]{
                {41,53,60,65,67},{40,53,60,63,68},{37,53,57,60,65},{36,52,58,62,67},
                {41,53,56,63,67},{39,51,55,62,65},{37,53,56,60,63},{36,52,58,61,67},
                {44,51,55,60,63},{43,51,58,62,67},{41,53,56,63,67},{46,53,56,60,65},
                {37,53,56,60,63},{39,51,55,62,68},{41,53,56,60,67},{36,52,58,61,65},
                {41,53,56,60,67},{39,51,55,60,67},{36,52,58,61,67},{41,53,60,65,67}
            },new int[,]{
                {72,0,65,0},{67,68,0,0},{65,0,61,0},{70,64,67,0},
                {65,68,75,0},{74,0,67,0},{72,68,65,0},{67,70,73,0},
                {75,72,79,0},{77,74,70,0},{72,68,75,77},{77,72,68,0},
                {68,72,73,0},{75,70,67,0},{65,67,72,0},{73,70,64,0},
                {72,0,65,0},{67,68,72,0},{70,64,67,0},{65,0,0,0}
            }),
            // A Window Above the Rain / lilting harp, E major with a Lydian sixth.
            new QuietChart(3.44,new int[,]{
                {40,52,59,63,66},{44,56,59,63,66},{42,54,61,66,70},{45,57,61,64,68},
                {40,52,56,59,66},{47,54,59,63,68},{49,56,61,64,68},{42,54,58,61,66},
                {45,57,61,64,71},{44,56,59,63,66},{42,54,59,61,66},{47,54,57,63,66},
                {49,56,59,64,66},{47,54,59,63,68},{45,52,57,61,66},{42,54,58,61,66},
                {40,52,59,63,66},{44,56,59,63,66},{42,54,61,66,70},{45,57,61,64,68},
                {49,56,61,64,68},{46,54,58,61,64},{47,54,57,63,66},{40,52,59,63,66}
            },new int[,]{
                {71,78,75,76},{80,75,71,0},{73,78,82,78},{81,76,73,0},
                {76,73,71,68},{71,75,78,80},{80,76,73,0},{78,73,70,0},
                {76,81,83,81},{80,78,75,0},{78,73,71,73},{75,78,81,0},
                {85,80,76,78},{83,80,75,0},{81,76,73,69},{70,73,78,0},
                {71,78,75,83},{80,75,71,0},{73,78,82,85},{81,76,73,0},
                {80,76,73,68},{70,73,76,0},{78,75,71,0},{76,0,71,0}
            }),
            // The Reedwater Psalm / A Dorian organ suspension & bowed response.
            new QuietChart(4.06,new int[,]{
                {45,52,57,60,71},{42,54,57,60,64},{43,50,55,59,64},{50,54,57,60,64},
                {45,52,57,60,67},{48,52,55,59,64},{47,54,57,62,64},{40,52,55,59,62},
                {43,50,55,59,62},{42,54,57,60,64},{45,52,57,60,71},{41,53,57,60,65},
                {40,52,55,59,62},{38,50,53,57,60},{43,50,55,62,65},{45,52,57,60,71},
                {45,52,57,60,71},{42,54,57,60,64},{43,50,55,59,64},{50,54,57,60,64},
                {48,52,55,60,64},{47,54,57,62,64},{40,52,56,59,62},{45,52,57,60,71}
            },new int[,]{
                {64,60,71,0},{69,66,0,0},{67,71,64,0},{66,69,72,0},
                {72,69,67,0},{64,67,71,0},{74,71,66,0},{67,64,0,0},
                {71,74,79,0},{76,72,66,0},{69,72,76,0},{77,72,69,0},
                {71,67,64,0},{65,69,74,0},{77,74,67,0},{71,69,0,0},
                {64,60,71,0},{69,66,72,0},{71,74,76,0},{78,74,69,0},
                {76,72,67,0},{66,69,71,0},{68,71,74,0},{69,0,0,0}
            }),
            // Small Hours at the Gate / expressive low cello; C major / borrowed flat VI.
            new QuietChart(4.20,new int[,]{
                {36,52,55,62,69},{43,50,57,60,64},{45,52,57,59,64},{44,51,55,60,65},
                {41,48,53,57,64},{40,52,55,62,67},{38,50,53,57,64},{43,50,57,59,65},
                {48,52,55,59,62},{47,50,55,59,66},{46,53,57,60,64},{41,53,57,60,64},
                {44,51,55,60,67},{43,50,55,60,67},{38,50,53,57,64},{43,50,55,59,65},
                {36,52,55,62,69},{43,50,57,60,64},{45,52,57,60,64},{44,51,55,60,65},
                {41,48,53,57,64},{38,50,53,57,64},{43,50,55,59,62},{36,52,55,62,69}
            },new int[,]{
                {55,62,59,0},{57,55,52,0},{60,64,59,57},{60,63,55,0},
                {53,60,57,0},{55,62,64,0},{65,64,60,57},{59,62,55,0},
                {64,67,66,0},{62,59,66,0},{65,60,57,0},{64,65,69,0},
                {67,63,60,55},{60,62,67,0},{65,64,60,62},{59,57,55,0},
                {55,62,59,64},{60,57,52,0},{64,67,60,57},{63,60,55,0},
                {57,64,60,0},{65,64,57,0},{62,59,55,0},{60,0,0,0}
            }),
            // Before the First Thaw / long flat-key pad and a few flecks of glass.
            new QuietChart(4.50,new int[,]{
                {42,54,61,65,68},{39,51,54,61,65},{35,47,54,58,61},{37,49,53,56,63},
                {42,54,58,61,68},{34,46,53,61,65},{35,47,54,58,66},{39,51,54,61,65},
                {35,47,54,61,66},{37,49,54,56,65},{39,51,54,61,65},{42,54,58,61,68},
                {44,56,59,63,66},{39,51,54,58,65},{35,47,54,58,66},{37,49,53,61,65},
                {42,54,61,65,68},{39,51,54,61,65},{35,47,54,58,61},{37,49,53,56,63},
                {39,51,54,58,65},{35,47,54,61,66},{37,49,56,61,65},{42,54,61,65,68}
            },new int[,]{
                {0,80,0,0},{77,0,73,0},{0,78,0,0},{80,75,0,0},
                {0,77,0,0},{82,0,77,0},{0,78,74,0},{73,0,0,0},
                {78,0,83,0},{80,77,0,0},{82,0,77,0},{85,80,0,0},
                {83,0,78,0},{77,75,0,0},{78,82,0,0},{80,77,0,0},
                {0,80,0,0},{77,0,73,0},{0,78,0,0},{80,75,0,0},
                {82,77,0,0},{78,0,73,0},{0,77,0,0},{78,0,0,0}
            })
        };

        static float AelQuietMenuSeconds(int index)=>(float)(aelQuietCharts[index].Bar*aelQuietCharts[index].Count);

        static float[] AelComposeQuietRecording(int recording)
        {
            if((uint)recording>=(uint)aelQuietCharts.Length)throw new ArgumentOutOfRangeException(nameof(recording));
            QuietChart chart=aelQuietCharts[recording];
            double bar=chart.Bar;
            var mix=new float[(int)Math.Round(bar*chart.Count*AelSoundRate)*2];
            if(recording==3)AelHoldOrgan(mix,5,bar,chart.Count,chart.Harmony);
            if(recording==5)AelQuietAirPedals(mix,chart);
            for(int b=0;b<chart.Count;b++)
            {
                double at=b*bar;
                bool center=b>=8&&b<16;
                bool reprise=b>=16,coda=b>=chart.Count-2;
                double arc=(.90+.12*Math.Sin(Math.PI*(b+.5)/chart.Count))*(center?1.08:reprise?1:.91)*(coda?.77:1);
                int root=chart.Harmony[b,0], low=chart.Harmony[b,1], heart=chart.Harmony[b,2],third=chart.Harmony[b,3], color=chart.Harmony[b,4];
                void Piano(double offset,double stay,int pitch,double volume,double pan=0)=>AelOrch(mix,at+offset,stay,pitch,volume*arc,pan,AelInstrument.Piano);
                void Bow(double offset,double stay,int pitch,double volume,double pan,bool cello)=>AelOrch(mix,at+offset,stay,pitch,volume*arc,pan,cello?AelInstrument.Cello:AelInstrument.Violins);
                void Filament(double offset,double stay,int pitch,double volume,double pan,QuietTone tone)=>AelQuietVoice(mix,at+offset,stay,pitch,volume*arc,pan,tone);

                switch(recording)
                {
                    case 0:
                        Piano(.18,4.8,root+12,.099,-.27);Piano(.224,4.11,heart,.069,-.19);Piano(.280,3.9,color,.047,.19);
                        if(b%2==1&&!coda)Piano(2.66,3.16,third,.045,.26);
                        Bow(-.27,bar+1.24,low,.066,-.37,true);
                        Bow(.58,bar+.45,center?color+12:third,.052,.34,false);
                        break;
                    case 1:
                        Piano(.31,5.31,root+12,.100,-.25);Piano(.373,4.31,low+12,.048,-.11);
                        if(b%3!=0)Piano(2.77,3.41,heart,.042,.23);
                        if(center||b>=17||b%4==2)Bow(-.30,bar+1.73,(root<39?root+24:root+12),.050,-.32,true);
                        if(center&&b%2==1)Bow(1.03,bar+.72,third,.027,.29,false);
                        break;
                    case 2:
                        // A naturally unmetered harp figure over two clusters in each 6/8 bar.
                        Filament(.075,3.07,low,.108,-.34,QuietTone.Harp);
                        Filament(.38,2.88,heart,.081,-.20,QuietTone.Harp);
                        Filament(.73,2.58,third,.057,.10,QuietTone.Harp);
                        if(!coda){
                            Filament(1.76,2.74,heart,.067,.13,QuietTone.Harp);
                            Filament(2.04,2.42,color,.073,.27,QuietTone.Harp);
                            if(b%2==0)Filament(2.76,2.26,third+12,.035,.31,QuietTone.Harp);
                        }
                        Bow(-.18,bar+1.08,root+12,.072,-.23,true);
                        if(center||b%2==1)Bow(.53,bar+.65,color,.047,.41,false);
                        break;
                    case 3:
                        // The unbroken shared organ tones are the pulse of this piece.
                        if((b%2==1||center)&&!coda)Bow(.42,bar+.67,low,.062,-.34,true);
                        if(center||b%4==3)Piano(2.38,4.50,third,.077,-.21);
                        if(reprise&&b%2==1)Piano(.12,4.61,root+12,.055,-.29);
                        break;
                    case 4:
                        Piano(.14,4.98,root+12,.105,-.35);Piano(.223,4.76,(b%2==1?third:heart),.069,-.17);
                        if(!coda)Piano(b%2==0?1.81:2.54,3.95,color,.067,.26);
                        if(b%2==0||center)Bow(.36,bar+.71,center?third+12:heart,.041,.40,false);
                        if(b%4==2)Bow(.91,bar+.28,low,.048,-.34,true);
                        break;
                    case 5:
                        if(b%2==1||center)Bow(.41,bar+1.60,center?color:third,.029,.40,false);
                        if(b%4==2)Piano(1.03,5.39,heart,.050,-.13);
                        if(center&&b%2==0)Piano(2.35,5.62,root+24,.045,.17);
                        break;
                }

                // Carry the tonic into the seam rather than leaving a hard level reset
                // from the settled coda to a new piano, harp or cello attack.
                if(b==chart.Count-1&&(recording==0||recording==1||recording==2||recording==4))
                {
                    double carry=recording switch{0=>.078,1=>.119,2=>.143,_=>.118};
                    Bow(bar*.20,bar*.86+1.03,root+12,carry,-.22,true);
                    Bow(bar*.28,bar*.81+.91,recording==2?heart:third,.047,.24,false);
                }

                for(int slot=0;slot<4;slot++)
                {
                    int pitch=chart.Lead[b,slot];if(pitch==0)continue;
                    double off=recording switch{
                        0=>slot switch{0=>.23,1=>1.17,2=>2.02,_=>3.11},
                        1=>slot switch{0=>.62,1=>1.82,2=>3.06,_=>3.81},
                        2=>slot switch{0=>.19,1=>.91,2=>1.82,_=>2.63},
                        3=>slot switch{0=>.09,1=>1.82,2=>2.98,_=>3.56},
                        4=>slot switch{0=>.14,1=>1.58,2=>2.69,_=>3.53},
                        _=>slot switch{0=>.75,1=>2.03,2=>3.36,_=>4.08}
                    };
                    double drag=(b%4==3?.102:0)+.033*Math.Sin((b*7+slot*3)*.99);
                    double emph=slot==0?1:slot==3?.75:.88;
                    double leadNext=slot<3&&chart.Lead[b,slot+1]>0?1.18:3.36;
                    double pan=(pitch-68)*.009;
                    if(recording==0){
                        Piano(off+drag,Math.Max(2.9,leadNext+1.5),pitch,.183*emph,pan-.07);
                        if(center&&slot<=1)Bow(off+.11,leadNext+.76,pitch,.054*emph,.32,false);
                        if(reprise&&b%3==1&&slot==0)Bow(off+.20,2.70,pitch-12,.043,-.33,true);
                    }else if(recording==1){
                        Piano(off+drag,Math.Max(3.5,leadNext+1.64),pitch,.171*emph,pan-.10);
                        if(center&&slot==0)Bow(off+.23,2.87,pitch-12,.048,-.22,true);
                    }else if(recording==2){
                        Filament(off+drag,leadNext+1.33,pitch,.162*emph,pan+.07,QuietTone.Harp);
                        if(b%4==2&&slot==0)Bow(off+.22,2.31,pitch,.056,.31,false);
                    }else if(recording==3){
                        AelOrch(mix,at+off+drag,leadNext+1.03,pitch,.089*emph*arc,-.10,AelInstrument.ChapelOrgan);
                        Bow(off+.18,leadNext+.79,pitch-12,.079*emph,.33,false);
                        if(center&&slot==0)Piano(off+drag+.21,2.9,pitch,.073*emph,-.17);
                    }else if(recording==4){
                        Bow(off,leadNext+.58,pitch,.139*emph,-.10,true);
                        if((slot==2||b%3==2&&slot==0)&&!coda)Piano(off+.28,3.00,pitch+12,.073*emph,.30);
                    }else{
                        Filament(off+drag,leadNext+2.18,pitch,.103*emph,pan-.09,QuietTone.Glass);
                        if(center&&slot==0)Bow(off+.39,leadNext+.98,pitch-12,.036,.33,false);
                    }
                }
            }
            AelChapelRoom(mix,recording switch{0=>6,1=>6,2=>3,3=>5,4=>3,_=>7});
            double sum=0,peak=0;
            for(int i=0;i<mix.Length;i++){sum+=(double)mix[i]*mix[i];peak=Math.Max(peak,Math.Abs(mix[i]));}
            double rms=Math.Sqrt(sum/mix.Length);
            double level=recording switch{0=>.065,1=>.050,2=>.060,3=>.061,4=>.060,_=>.047};
            float gain=(float)Math.Min(1.95,Math.Min(.48/Math.Max(.001,peak),level/Math.Max(.001,rms)));
            for(int i=0;i<mix.Length;i++)mix[i]*=gain;
            return mix;
        }

        static void AelQuietAirPedals(float[] mix,QuietChart sheet)
        {
            // Ride common notes through adjacent harmonies. No repeated pad attacks.
            int bars=sheet.Count;
            for(int midi=35;midi<=70;midi++)
            {
                var strength=new float[bars];
                int active=0;
                for(int b=0;b<bars;b++)
                {
                    for(int i=0;i<5;i++)if(sheet.Harmony[b,i]==midi)strength[b]=i==0?.107f:.067f;
                    if(strength[b]>0)active++;
                }
                if(active==0)continue;
                if(active==bars){AelQuietVoice(mix,-1.3,bars*sheet.Bar+2.8,midi,strength[0],0,QuietTone.Air);continue;}
                for(int b=0;b<bars;b++)
                {
                    if(strength[b]==0||strength[(b+bars-1)%bars]>0)continue;
                    int run=1;
                    while(run<bars&&strength[(b+run)%bars]>0)run++;
                    double delay=(midi%5)*.073;
                    AelQuietVoice(mix,b*sheet.Bar-.72+delay,run*sheet.Bar+2.40-delay,midi,strength[b],(midi-55)*.015,QuietTone.Air);
                }
            }
        }

        static void AelQuietVoice(float[] mix,double at,double seconds,int midi,double amplitude,double pan,QuietTone kind)
        {
            int count=mix.Length/2, length=(int)(AelSoundRate*seconds);
            int j=((int)Math.Round(at*AelSoundRate)%count+count)%count*2;
            float left=(float)(amplitude*Math.Sqrt((1-pan)*.5)),right=(float)(amplitude*Math.Sqrt((1+pan)*.5));
            double freq=440*Math.Pow(2,(midi-69)/12.0);
            bool air=kind==QuietTone.Air,glass=kind==QuietTone.Glass;
            float attack=1f/AelSoundRate/(air?1.20f:glass?.086f:.023f);
            float tail=1f/AelSoundRate/(air?1.39f:glass?.91f:.73f);
            uint a=0,b=91597824,c=15718414,d=5185793,e=65114537;
            uint da=AelDelta(freq),db=AelDelta(freq*(air?1.0019:glass?2.003:1.9989));
            uint dc=AelDelta(freq*(air?1.9959:glass?2.753:3.0065));
            uint dd=AelDelta(freq*(air?3.002:glass?4.041:4.015));
            uint de=AelDelta(air?.137:.27);
            float breath=1,brightness=1;
            float drop=(float)Math.Exp(-(air?.022:glass?.83:1.23)/AelSoundRate);
            float damp=(float)Math.Exp(-(air?.042:glass?2.30:4.80)/AelSoundRate);
            for(int i=0;i<length;i++)
            {
                float envelope=Math.Min(1,i*attack)*Math.Min(1,(length-i)*tail);
                envelope*=envelope*(3-2*envelope);
                float a0=AelRead(a),a1=AelRead(b),a2=AelRead(c),a3=AelRead(d),w=AelRead(e);
                float voice=air?(.57f*a0+.355f*a1+.098f*a2+.029f*a3)*(.89f+.086f*w):
                    glass?.865f*a0+brightness*(.154f*a1+.095f*a2+.027f*a3):
                    .77f*a0+.145f*a1*breath+brightness*(.114f*a2+.096f*a3);
                voice*=envelope*breath;
                mix[j]+=left*voice;mix[j+1]+=right*voice;
                j+=2;if(j==mix.Length)j=0;
                unchecked {a+=da;b+=db;c+=dc;d+=dd;e+=de;}
                breath*=drop;brightness*=damp;
            }
        }
    }
}
