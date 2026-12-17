using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const int pxSwimStart=82, pxSwimStrokeCount=12, pxSwimTreadCount=4;
        const float SwimmerDraft=.61f, SwimLowestBed=-10.43f, SwimDepthIn=.84f, SwimDepthOut=.70f;
        bool aeloriaSwimming;
        float swimSurface, swimPhase, swimTreadTime;
        static readonly float[] swimReach={25,24,21,15,7,0,-3,-1,4,11,18,23},
            swimSpread={5,9,15,20,23,21,16,11,7,5,4,5},
            swimHandRise={1,-2,-4,-3,-2,0,1,4,6,6,4,2},
            swimKick={2,4,3,1,-2,-4,-3,-2,0,2,3,3};

        // Only the authored, level basins are candidates. Waterfalls, spray, and
        // decoration don't register; ground and structures are tested separately.
        static bool TryAeloriaSwimSurface(float x,float z,out float surface)
        {
            if(x>=-253f&&x<-129f&&z>=487f&&z<587f)
            {
                // Match BuildAlderMereWater's four-metre quads, including the irregular shore.
                float tx=Mathf.Floor((x+253f)/4f)*4f-251f;
                float tz=Mathf.Floor((z-487f)/4f)*4f+489f;
                if(WildMereRadius(tx,tz)<=1.10f){surface=AlderMereWaterY;return true;}
            }
            if(x>=-95f&&x<=95f&&z>=218f&&z<=241f){surface=-5.52f;return true;}
            if(x>=-96f&&x<=SolvathDescentEast&&z>536f&&z<579f)
            {
                // Match the linear bank edges of the 104 rendered river strips.
                float step=(SolvathDescentEast+96f)/104f;
                float t=(x+96f)/step;
                float left=-96f+Mathf.Min(103f,Mathf.Floor(t))*step, right=left+step;
                float f=Mathf.Clamp01((x-left)/step);
                float axis=Mathf.Lerp(ReedwaterAxis(left),ReedwaterAxis(right),f);
                float span=Mathf.Lerp(ReedwaterSpan(left),ReedwaterSpan(right),f)+2.4f;
                if(Mathf.Abs(z-axis)<=span){surface=ReedwaterLevel;return true;}
            }
            surface=0;return false;
        }

        bool AeloriaCanSwim(Vector3 point,bool already,out float surface)
        {
            if(!TryAeloriaSwimSurface(point.x,point.z,out surface)||
                point.y>surface+.10f||point.y<SwimLowestBed)
                return false;
            // Start at the surface, not above a bridge. A player on a deck is
            // rejected by height; a submerged ledge or steps become the true
            // bottom. No floor in safe reach means the existing hazard remains.
            float top=surface+.16f;
            if(!Physics.Raycast(new Vector3(point.x,top,point.z),Vector3.down,out var hit,
                top-SwimLowestBed,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                return false;
            return surface-hit.point.y>=(already?SwimDepthOut:SwimDepthIn);
        }

        void ResetAeloriaSwimming()
        {
            aeloriaSwimming=false;swimSurface=0;swimPhase=swimTreadTime=0;
        }

        void RefreshAeloriaSwimming()
        {
            if(HorseMounted||!AeloriaCanSwim(walker.position,aeloriaSwimming,out float level))
            {
                if(aeloriaSwimming){ResetAeloriaSwimming();fall=0;}
                return;
            }
            if(!aeloriaSwimming){swimPhase=0;swimTreadTime=0;}
            aeloriaSwimming=true;swimSurface=level;
        }

        float StepAeloriaSwimming(Vector3 wish,float dt)
        {
            // The same capsule still blocks against terrain and structures. Only
            // its movement velocity changes, so the state needs no new save data.
            moveVelocity=Vector3.MoveTowards(moveVelocity,wish*2.85f,dt*(wish.sqrMagnitude>.01f?10f:14f));
            float draft=SwimmerDraft;
            if(wish.sqrMagnitude>.01f)
            {
                // Raise the legs before the capsule meets a shallow bank, where
                // staying at full draft would keep pushing into the same slope.
                // The probe is below dry walls/decks and never steps a wall.
                var ahead=walker.position+wish.normalized*(body.radius+.82f);
                ahead.y=swimSurface+.14f;
                if(Physics.Raycast(ahead,Vector3.down,out var shore,1.84f,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)&&shore.normal.y>.61f)
                    draft-=.56f*Mathf.InverseLerp(1.7f,.50f,swimSurface-shore.point.y);
            }
            float correction=(swimSurface-draft-walker.position.y)*8f;
            float rise=Mathf.Clamp(correction,-2.4f,5.6f);
            body.Move((moveVelocity+Vector3.up*rise)*dt);
            fall=0;
            if(wish.sqrMagnitude>.01f)
                walkerArt.rotation=Quaternion.Slerp(walkerArt.rotation,Quaternion.LookRotation(wish),1-Mathf.Exp(-dt*12f));
            RefreshAeloriaSwimming();
            var actual=body.velocity;
            return new Vector2(actual.x,actual.z).magnitude;
        }

        int AeloriaSwimAnimationCel(float dt,float speed)
        {
            if(speed>.22f)
            {
                swimTreadTime=0;
                swimPhase=Mathf.Repeat(swimPhase+dt*Mathf.Lerp(.51f,1.02f,Mathf.Clamp01(speed/2.85f)),1);
                return pxSwimStart+Mathf.Min(pxSwimStrokeCount-1,(int)(swimPhase*pxSwimStrokeCount));
            }
            swimTreadTime=Mathf.Repeat(swimTreadTime+dt*2.7f,pxSwimTreadCount);
            return pxSwimStart+pxSwimStrokeCount+(int)swimTreadTime;
        }

        // Painted part masks share the hero's palette and helmet, but the body
        // turns horizontal: hips trail the shoulders, knees kick from the hips,
        // and the arms reach, catch, pull, tuck, then recover above the surface.
        static void DrawAeloriaSwimCel(WalkerPixels p,int direction,int index)
        {
            bool tread=index>=pxSwimStrokeCount;
            int cel=index%pxSwimStrokeCount;
            float progress=(tread?index-pxSwimStrokeCount:cel)*Mathf.PI*2/(tread?pxSwimTreadCount:pxSwimStrokeCount);
            float a=direction*Mathf.PI/4, forwardX=Mathf.Sin(a), forwardY=Mathf.Cos(a)*.41f;
            float acrossX=Mathf.Cos(a), acrossY=-Mathf.Sin(a)*.33f;
            float bob=Mathf.Cos(progress-(tread?0:.64f))*(tread?1.45f:2.48f);
            PxJoint P(float ahead,float side,float high)=>new(
                Mathf.RoundToInt(pixelW*.5f+ahead*forwardX+side*acrossX),
                Mathf.RoundToInt(57+ahead*forwardY+side*acrossY-high+bob));
            void DrawLeg(int side,bool near)
            {
                float kick=tread?Mathf.Sin(progress+side*1.57f)*1.5f:swimKick[(cel+(side>0?6:0))%12];
                var hip=P(tread?-4:-13,side*4,-3);
                var knee=P(tread?-7:-23,side*(tread?7:4.6f),-4-kick*.45f);
                var ankle=P(tread?-9:-32,side*(tread?7:5.8f),-1+kick);
                var toe=P(tread?-11:-38,side*(tread?8:6),kick*.77f);
                PixelJointBar(p,hip,knee,4,3,false,true);
                PixelJointBar(p,knee,ankle,4,3,false);
                PixelJointBar(p,ankle,toe,3,2,near&&kick>1);
            }
            void DrawArm(int side,bool near)
            {
                int phase=(cel+(side>0?1:0))%12;
                float ext=tread?4+2.8f*Mathf.Sin(progress+side*.85f):swimReach[phase];
                float spread=tread?13+2.6f*Mathf.Cos(progress+side*.8f):swimSpread[phase];
                float high=tread?2+Mathf.Cos(progress+side):swimHandRise[phase];
                var shoulder=P(tread?1:4,side*8,tread?7:5);
                var elbow=P((tread?2:4)+(ext-(tread?1:4))*.56f,
                    side*(spread*.65f+6.0f),high*.55f+(tread?3:phase>=7?5:1));
                var hand=P(ext,side*spread,high);
                PixelJointBar(p,shoulder,elbow,5,3,near);
                PixelJointBar(p,elbow,hand,3,3,near);
                p.P(pxInk,hand.x-3,hand.y-2,hand.x+1,hand.y-3,hand.x+4,hand.y-1,
                    hand.x+3,hand.y+2,hand.x-2,hand.y+2);
                p.Line(near?pxCool:pxSteel,hand.x-1,hand.y-2,hand.x+3,hand.y-1);
                if(tread||phase==1||phase==2||phase==8)
                {
                    int y=Mathf.Min(58,hand.y+1);
                    p.Line(near?pxGlass:pxSteel,hand.x-3,y,hand.x+3,y+1);
                    p.Set(hand.x+side*5,y-2,pxGlass);
                    if(!tread&&phase==1)p.Set(hand.x+side*8,y-5,pxGleam);
                }
            }

            int nearSide=direction==0?1:-1;
            var tail=P(tread?-13:-33,-2+Mathf.Sin(progress)*3,-1);
            var tail2=P(tread?-10:-26,4,-2);
            var capeL=P(2,-7,4);var capeR=P(3,7,3);
            var hipL=P(tread?-5:-14,-5,0);var hipR=P(tread?-5:-14,5,-1);
            DrawLeg(-nearSide,false);DrawLeg(nearSide,true);
            DrawArm(-nearSide,false);
            p.P(pxRagDark,capeL.x,capeL.y,capeR.x,capeR.y,hipR.x,hipR.y,
                tail2.x,tail2.y,tail.x,tail.y,tail.x+2,tail.y+4,hipL.x,hipL.y);
            p.Line(pxRag,hipL.x,hipL.y,tail.x,tail.y);
            var front=P(tread?4:10,0,tread?9:8);
            var ribs=P(tread?-1:2,0,3);
            var hips=P(tread?-5:-14,0,-2);
            PixelJointBar(p,hips,ribs,5,8,direction<3);
            PixelJointBar(p,ribs,front,8,5,direction<3);
            Color32 trim=p.ArmorStyle==1?pxBrass:p.ArmorStyle==2?pxGlass:p.ArmorStyle==3?new Color32(117,135,90,255):pxRagLight;
            p.Line(trim,ribs.x-3,ribs.y+3,ribs.x+4,ribs.y+4);
            var head=P(tread?6:13,0,tread?15:11);
            PixelKnightHead(p,head.x,head.y-5,direction);
            DrawArm(nearSide,true);
            // Sparse glints under the body. Larger water shapes are still rendered by the river.
            int drift=tread?0:cel%4;
            p.Line(pxSteel,43-drift,61,49-drift,61);
            p.Line(pxGlass,64+drift,59,69+drift,59);
            if(!tread)p.Line(pxGlass,tail.x-5,Mathf.Min(60,tail.y+1),tail.x-1,Mathf.Min(60,tail.y+1));
        }
    }
}