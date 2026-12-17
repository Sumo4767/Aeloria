using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    // The Ash-Trenches are the armored launch deck of the Conclave's lift cradle.
    // All these below-deck fittings are presentation-only; the Iron-Spire, foot
    // routes, ship approach, floor colliders and chronicle anchors stay as before.
    readonly Transform[] crownLiftRotors=new Transform[4],crownLiftDischarge=new Transform[4];
    static readonly float[] crownHullStations={-83f,-75f,-66f,-58f,-49f,-28f,1f,29f,53f,65f,77f};
    static readonly float[] crownHullWidths={1.4f,9f,25f,42.5f,48.8f,49f,49f,49f,48.7f,38f,16.4f};
    static readonly float[] crownHullDrops={.7f,3f,8.8f,16f,22f,25f,26f,23.5f,19.6f,13.2f,3.9f};
    static readonly float[] crownRibBreadth={1f,.976f,.82f,.55f,.076f};
    static readonly float[] crownRibDescent={0,.19f,.43f,.70f,1f};

    static Vector3 CrownHullAt(int frame,int band,int side){
        float down=crownHullDrops[frame];
        return new Vector3(side*crownHullWidths[frame]*crownRibBreadth[band],
            -6.72f-down*crownRibDescent[band],crownHullStations[frame]);
    }
    static void CrownBar(SolvathMesh batch,int ink,Vector3 a,Vector3 b,float width,float depth){
        Vector3 along=b-a;
        if(along.sqrMagnitude<.0001f)return;
        var forward=along.normalized;
        batch.Box(ink,(a+b)*.5f,new Vector3(width,depth,along.magnitude+.032f),
            Quaternion.LookRotation(forward,Mathf.Abs(Vector3.Dot(forward,Vector3.up))>.96f?Vector3.forward:Vector3.up));
    }
    static void CrownAnnulus(SolvathMesh batch,Vector3 at,float radius,float hole,float halfHeight,int outer,int inner,int lip=ViCopper){
        const int points=16;
        for(int i=0;i<points;i++){
            float a=(i+.5f)*Mathf.PI*2/points,b=(i+1.5f)*Mathf.PI*2/points;
            Vector3 u=new(Mathf.Cos(a),0,Mathf.Sin(a)),v=new(Mathf.Cos(b),0,Mathf.Sin(b)),up=Vector3.up*halfHeight;
            var ox=at+u*radius;var oy=at+v*radius;var ix=at+u*hole;var iy=at+v*hole;
            batch.Quad(outer,ox-up,oy-up,oy+up,ox+up);
            batch.Quad(inner,ix+up,iy+up,iy-up,ix-up);
            batch.Quad(lip,ox+up,oy+up,iy+up,ix+up);
            batch.Quad(lip,ox-up,ix-up,iy-up,oy-up);
        }
    }
    Transform CrownLiftMovable(string name,SolvathMesh mesh,Vector3 origin){
        VeridiaRender(name,mesh);
        var motor=veridiaIronDockRoot.Find(name);
        if(motor)motor.localPosition=origin;
        return motor;
    }

    void BuildCrownLiftworks(){
        var hull=new SolvathMesh();
        for(int j=0;j<crownHullStations.Length-1;j++){
            for(int k=0;k<crownRibBreadth.Length-1;k++)
            foreach(int side in new[]{-1,1}){
                Vector3 a=CrownHullAt(j,k,side),b=CrownHullAt(j+1,k,side),
                    c=CrownHullAt(j+1,k+1,side),d=CrownHullAt(j,k+1,side);
                int plate=k==0?ViSkyIron:k==1&&j%3==0?ViStone:k==3?ViCinder:ViIron;
                hull.Quad(plate,a,b,c,d);
                // The longer strakes follow the hull flare, not vertical slabs.
                var off=new Vector3(side*.10f,0,0);
                CrownBar(hull,k==1?ViCopper:k==2?ViSteel:ViSkyIron,a+off,b+off,k==0?.43f:.28f,k==1?.33f:.23f);
                int rivets=Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(a,b)/3.85f),2,10);
                if(k<3)for(int n=0;n<rivets;n++){
                    float t=(n+.5f)/rivets;
                    var on=Vector3.Lerp(Vector3.Lerp(a,d,.22f),Vector3.Lerp(b,c,.22f),t)+off;
                    hull.Box(n%4==0?ViCopper:ViRim,on,new Vector3(.24f,.26f,.27f),Quaternion.identity);
                }
            }
            int keel=crownRibBreadth.Length-1;
            var p=CrownHullAt(j,keel,-1);var q=CrownHullAt(j,keel,1);
            var a0=CrownHullAt(j+1,keel,-1);var a1=CrownHullAt(j+1,keel,1);
            hull.Quad(ViCinder,p,q,a1,a0);
            CrownBar(hull,ViCopper,(p+q)*.5f-Vector3.up*.21f,(a0+a1)*.5f-Vector3.up*.21f,.86f,.48f);
        }
        foreach(int frame in new[]{0,crownHullStations.Length-1})
        for(int band=0;band<crownRibBreadth.Length-1;band++)
            hull.Quad(band==0?ViSkyIron:ViCinder,
                CrownHullAt(frame,band,-1),CrownHullAt(frame,band,1),
                CrownHullAt(frame,band+1,1),CrownHullAt(frame,band+1,-1));
        foreach(int side in new[]{-1,1}){
            for(int j=2;j<crownHullStations.Length-1;j++){
                for(int k=0;k<crownRibBreadth.Length-1;k++){
                    var nudge=new Vector3(side*.25f,0,0);
                    CrownBar(hull,k%2==0?ViSteel:ViIron,CrownHullAt(j,k,side)+nudge,CrownHullAt(j,k+1,side)+nudge,.44f,.51f);
                }
            }
            // Join the separate playing decks with sloped sheer plates and a windowed belt.
            for(int n=0;n<13;n++){
                float z=-56f+n*8.7f;
                var a=new Vector3(side*48.75f,-.84f,z);
                var d=new Vector3(side*48.98f,-7.02f,z);
                CrownBar(hull,n%3==0?ViCopper:ViIron,a,d,.62f,.69f);
                if(n<12){
                    hull.Box(ViSkyIron,new Vector3(side*48.64f,-4.35f,z+4.36f),new Vector3(.67f,5.1f,8.76f),Quaternion.identity);
                    hull.Box(ViIron,new Vector3(side*48.75f,-1.81f,z+4.35f),new Vector3(.83f,.71f,8.74f),Quaternion.identity);
                    for(int pane=1;pane<=3;pane++){
                        var p=new Vector3(side*49.03f,-3.48f,z+pane*2.14f);
                        hull.Box(ViCinder,p,new Vector3(.24f,1.44f,.64f),Quaternion.identity);
                        hull.Box(pane==2?ViHeat:ViAmber,p+new Vector3(side*.135f,-.07f,0),new Vector3(.075f,.96f,.34f),Quaternion.identity);
                    }
                }
            }
            // Hammered figurehead and thin bowsprit: low enough to stay below the landing lane.
            CrownBar(hull,ViSteel,new Vector3(side*.89f,-6.02f,-83.8f),new Vector3(side*.9f,-3.2f,-91.6f),.46f,.89f);
            CrownBar(hull,ViCopper,new Vector3(side*1.64f,-6.3f,-82.8f),new Vector3(side*6.4f,-8.89f,-75.5f),.24f,.52f);
        }
        hull.Gem(ViIron,ViCopper,new Vector3(0,-7.15f,-85.14f),new Vector3(1.6f,3.7f,3.8f),.36f);
        hull.Gem(ViAmber,ViHeat,new Vector3(0,-5.6f,-88.25f),new Vector3(.59f,1.14f,1.07f),.5f);

        VeridiaRender("Crown of Brass / plated bow, full ribbed underhull, keel and portholes",hull);

        var mounts=new SolvathMesh();
        var ports=new SolvathMesh();
        for(int i=0;i<4;i++){
            int side=(i%2==0)?-1:1;
            bool front=i<2;
            float spread=front?40.5f:48.7f;
            var at=new Vector3(side*spread,front?-16.35f:-19.1f,front?-59.8f:18.6f);
            BuildCrownManaMotor(mounts,i,at,side,front);
            if(front){
                // Intake heads and pressure glasses alongside the tram rail advertise
                // the huge under-deck engines from the normal walking route as well.
                var meter=new Vector3(side*18.55f,0,-25.7f);
                ports.Box(ViIron,meter+Vector3.up*.27f,new Vector3(1.15f,.54f,1.58f),Quaternion.identity);
                ports.Tube(ViIron,ViCopper,meter+Vector3.up*.54f,meter+Vector3.up*3.18f,.48f,.62f,8);
                ports.Tube(ViSteel,ViIron,meter+Vector3.up*3.15f,meter+Vector3.up*3.67f,.75f,.32f,8);
                for(int n=0;n<4;n++){
                    var rad=Quaternion.Euler(0,n*90,0)*Vector3.forward;
                    ports.Box(ViTeal,meter+rad*.57f+Vector3.up*2f,new Vector3(.22f,1.37f,.11f),Quaternion.Euler(0,n*90,0));
                }
                var inlet=new Vector3(side*17.99f,-2.7f,-25.7f);
                ports.Tube(ViCopper,ViRim,inlet,inlet-Vector3.up*3.1f,.28f,.32f,7);
                VeridiaSign("LIFT-MAIN  /  MANA PRESSURE",meter+new Vector3(0,3.85f,-.7f),0,.068f);
            }
        }
        VeridiaRender("Crown of Brass / bolted external mounts and four suspended lift-mana engines",mounts);
        VeridiaRender("Ash-Trenches / mana-engine feed heads and pressure sight glasses",ports);
    }

    void BuildCrownManaMotor(SolvathMesh fixedParts,int number,Vector3 at,int side,bool front){
        var coreTop=at+Vector3.up*8.2f;var mouth=at-Vector3.up*15.55f;
        float rad=front?8.25f:8.9f;
        // Main pressure tubes and inverted flying-buttress brackets are attached to the armor,
        // rather than loose engines hovering under it.
        for(int k=-1;k<=1;k+=2){
            float mountX=front&&k<0?12.45f:47.6f;
            var bracket=new Vector3(side*mountX,front&&k<0?-7.64f:-6.9f,at.z+k*12.7f);
            var top=coreTop+Vector3.forward*k*4.4f;
            var knee=at+new Vector3(side*3.57f,2.25f,k*8.6f);
            fixedParts.Tube(ViIron,ViSteel,bracket,knee,.91f,.62f,6);
            fixedParts.Tube(ViCinder,ViSkyIron,knee,top,.76f,1.23f,7);
            fixedParts.Tube(ViCopper,ViVerdigris,bracket+Vector3.left*side*1.55f,
                top+new Vector3(-side*1.9f,1.75f,-k*1.45f),.53f,.62f,8);
        }
        CrownAnnulus(fixedParts,coreTop,rad*.75f,rad*.62f,1.24f,ViIron,ViCopper,ViSteel);
        CrownAnnulus(fixedParts,at+Vector3.up*4.55f,rad,rad*.86f,.71f,ViSkyIron,ViIron);
        CrownAnnulus(fixedParts,at-Vector3.up*4.24f,rad*.95f,rad*.76f,1.25f,ViIron,ViVerdigris,ViRim);
        CrownAnnulus(fixedParts,mouth+Vector3.up*3.85f,rad*.71f,rad*.56f,1.33f,ViCinder,ViAmber);
        CrownAnnulus(fixedParts,mouth,rad*.75f,rad*.54f,.85f,ViSkyIron,ViTeal,ViCopper);
        for(int k=0;k<10;k++){
            float t=(k+.5f)*Mathf.PI*2f/10f,t2=t+.18f;
            Vector3 ray=new(Mathf.Cos(t),0,Mathf.Sin(t)),bend=new(Mathf.Cos(t2),0,Mathf.Sin(t2));
            var a=coreTop+ray*rad*.71f;var b=at+ray*rad*.98f+Vector3.up*3.93f;
            var c=at+bend*rad*.91f-Vector3.up*5.17f;var d=mouth+ray*rad*.71f;
            CrownBar(fixedParts,ViIron,a,b,.78f,1.02f);
            CrownBar(fixedParts,k%2==0?ViIron:ViSkyIron,b,c,1.04f,1.14f);
            CrownBar(fixedParts,ViIron,c,d,.74f,.92f);
            CrownBar(fixedParts,ViCopper,b+ray*.51f,Vector3.Lerp(b,c,.63f)+ray*.53f,.235f,.23f);
            CrownBar(fixedParts,k%2==0?ViTeal:ViAmber,Vector3.Lerp(c,d,.18f)+ray*.29f,
                Vector3.Lerp(c,d,.71f)+ray*.29f,.24f,.22f);
        }
        // The moving governor is a solid crystal and broken radial louvres, not a new
        // lighting pass. Existing warm etching and spectral pigments carry the glow.
        var rotor=new SolvathMesh();
        rotor.Gem(ViTeal,ViHeat,Vector3.up*.82f,new Vector3(rad*.49f,rad*1.12f,rad*.49f),.34f);
        for(int k=0;k<6;k++){
            float t=k*Mathf.PI/3f;
            Vector3 u=new(Mathf.Cos(t),0,Mathf.Sin(t));
            Vector3 v=new(Mathf.Cos(t+.47f),0,Mathf.Sin(t+.47f));
            var v0=u*rad*.44f+Vector3.up*1.03f;
            var v1=v*rad*.71f-Vector3.up*2.75f;
            CrownBar(rotor,ViCopper,v0,v1,.49f,.98f);
            CrownBar(rotor,ViAmber,v0+Vector3.up*.42f,v1+Vector3.up*.42f,.17f,.25f);
        }
        crownLiftRotors[number]=CrownLiftMovable("Cross-vane mana governor "+number,rotor,at);
        var flux=new SolvathMesh();
        // Three descending groups of luminous blocks below the throat keep the
        // direction of lift legible even in the distance. No fog or point lights.
        for(int row=0;row<5;row++)for(int k=0;k<7;k++){
            float t=k*Mathf.PI*2/7+row*.38f;
            var p=new Vector3(Mathf.Cos(t)*rad*(.36f-row*.039f),-.77f-row*1.70f,Mathf.Sin(t)*rad*(.36f-row*.039f));
            float width=1.02f-row*.11f;
            flux.Box((k+row)%4==0?ViHeat:ViTeal,p,new Vector3(width,1.18f-row*.12f,width*.79f),
                Quaternion.Euler(0,t*Mathf.Rad2Deg+35f,0));
        }
        crownLiftDischarge[number]=CrownLiftMovable("Downward lift discharge "+number,flux,mouth);
    }

    void FrameCrownDescent(ref Vector3 eye,ref Vector3 look,ref float verticalField){
        if(!meridianSkiff||!veridiaIronDockRoot||meridianPeacefulFlight)return;
        float beat=arcOneFlightTime;
        // Arrive behind the skiff first. This pre-ambush pullout ends before the close
        // combat framing takes over at 9.25 s, and can never affect flight or hit timing.
        float reveal=FlightResponse(beat,2.60f,4.55f)*(1f-FlightResponse(beat,7.75f,9.10f));
        if(reveal<=.001f)return;
        float drift=FlightResponse(beat,4.7f,7.7f);
        var wide=IronDockFloor+Vector3.Lerp(new Vector3(125f,50f,-159f),new Vector3(115f,22f,-135f),drift);
        eye=Vector3.Lerp(eye,wide,reveal);
        var tracked=(look-eye).normalized;
        var windskiff=(meridianSkiff.position+Vector3.up*1.9f-eye).normalized;
        var hull=(IronDockFloor+new Vector3(28,-11,-50)-eye).normalized;
        var framed=Vector3.Slerp(windskiff,hull,.615f);
        // Blend directions measured from the moving eye, not absolute look-at points.
        // That avoids throwing the skiff off the top of frame during the pullout.
        look=eye+Vector3.Slerp(tracked,framed,reveal)*42f;
        verticalField=Mathf.Lerp(verticalField,84f,reveal);
    }

    void TickCrownLiftworks(){
        if(!veridiaIronDockRoot||(!arcOneFlight&&meridianArena!=3))return;
        float now=Time.unscaledTime;
        for(int i=0;i<crownLiftRotors.Length;i++){
            var rotor=crownLiftRotors[i];if(!rotor)continue;
            var discharge=crownLiftDischarge[i];
            float clock=now+i*1.83f;
            float handed=i%2==0?1f:-1f;
            rotor.localRotation=Quaternion.Euler(0,clock*handed*(i<2?14.9f:11.5f),0);
            if(discharge){
                discharge.localRotation=Quaternion.Euler(0,-clock*handed*25.3f,0);
                float pulse=1f+.12f*Mathf.Sin(clock*2.48f);
                discharge.localScale=new Vector3(1f-.08f*Mathf.Sin(clock*2.15f),pulse,1f-.08f*Mathf.Sin(clock*2.15f));
            }
        }
    }
 }
}
