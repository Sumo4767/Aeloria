using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const float ringY = 9.5f;
        const float ringEast = 137f, ringNorth = 128f, ringSouth = 34f;
        static readonly Vector3 ringRampFoot = new(38, .015f, 42), ringRampHead = new(64.22f, ringY, 42);
        static readonly Vector3 ringGateAt = new(56, 6.53f, 42);
        static readonly Vector3 ringBypassAt = new(90.3f, ringY, 65.3f);
        static readonly Vector3 ringRecordAt = new(85.7f, ringY, 104.7f);
        const float ringGateRise = 3.9f, ringUpperY = 15.7f;
        Transform ringGate, ringGaugeNeedle;
        Material foundryLetterInk;
        bool foundryRingBuilt, foundryFeedBypassed;

        // The bounds describe the actual lower platform, not the distant silhouette.
        public static Rect FoundryRingBounds => new(IronDockFloor.x + 64, IronDockFloor.z + ringSouth,
            ringEast - 64, ringNorth - ringSouth);
        public static Vector3 FoundryRingWorld(float x, float z) => IronDockFloor + new Vector3(x, ringY + .12f, z);
        public static Vector3 FoundryRingEntry => IronDockFloor + new Vector3(38.3f, .13f, 42);
        public static Vector3 FoundryRingPumpHouse => FoundryRingWorld(85, 62);
        public static Vector3 FoundryRingShiftRow => FoundryRingWorld(92, 105);
        public static float FoundryRingFloor(float worldX, float worldZ)
        {
            var local = new Vector2(worldX - IronDockFloor.x, worldZ - IronDockFloor.z);
            return IronDockFloor.y + (local.x >= 64 ? ringY :
                Mathf.Lerp(ringRampFoot.y, ringRampHead.y, Mathf.InverseLerp(ringRampFoot.x, ringRampHead.x, local.x)));
        }

        // A pure resume helper for the new walkable footprint only. It ignores overlapping
        // old street coordinates and keeps the higher service ramp when saved on that deck.
        public static bool TryFoundryRingSurface(Vector3 p, out Vector3 grounded)
        {
            grounded = p;
            var v = p - IronDockFloor;
            if (v.x > 49.28f && v.x < 64.4f && Mathf.Abs(v.z - 42) <= 2.75f)
            {
                float y = FoundryRingFloor(p.x, p.z) - IronDockFloor.y;
                if (v.y < y - .65f || v.y > y + 4.0f) return false;
                grounded = IronDockFloor + new Vector3(Mathf.Clamp(v.x,49.4f,64.2f),y+.13f,Mathf.Clamp(v.z,39.45f,44.55f));
                return true;
            }
            if (v.x < 64.02f || v.x > ringEast || v.z < ringSouth || v.z > ringNorth) return false;
            float level = ringY;
            if (v.x >= 106.6f && v.x <= 130.4f && v.z >= 79.60f && v.z <= 83.80f &&
                v.y > ringUpperY - .75f) level = ringUpperY;
            else if (Mathf.Abs(v.x - 128.25f) < 1.88f && v.z >= 83.48f && v.z <= 112.19f)
            {
                float top = Mathf.Lerp(ringY,ringUpperY,Mathf.InverseLerp(112.1f,83.68f,v.z));
                if (v.y > top - .36f) level = top;
            }
            if (v.y < level - .65f || v.y > level + 4.0f) return false;
            grounded = IronDockFloor + new Vector3(Mathf.Clamp(v.x,64.37f,ringEast-.37f),level+.13f,
                Mathf.Clamp(v.z,ringSouth+.37f,ringNorth-.37f));
            return true;
        }

        static bool InFoundryRing(Vector3 p)
        {
            Vector3 v = p - IronDockFloor;
            // A small apron includes open-sided overlooks and the fall volume, not a new spawn.
            return v.x >= 37 && v.x <= ringEast + 3f && v.z >= ringSouth - 4f &&
                v.z <= ringNorth + 3f && v.y > -11.5f && v.y < 38f;
        }

        bool FoundryRingAdmitted => arcOne.veridiaUnlocked && arcOne.brassRoute >= 4;
        void ResetFoundryRingClue()
        {
            foundryFeedBypassed=(arcOne.brassEvidence&2)!=0;
            if (ringGaugeNeedle) ringGaugeNeedle.localRotation = Quaternion.Euler(0, 0, -55);
            if (ringGate)
            {
                var p = ringGateAt;
                p.y += FoundryRingAdmitted ? ringGateRise : 0;
                ringGate.localPosition = p;
            }
        }

        void BuildFoundryRing()
        {
            if (foundryRingBuilt || !veridiaIronDockRoot) return;
            foundryRingBuilt = true;
            BuildFoundryRingApproach();
            BuildFoundryRingDecks();
            BuildFoundryGaugeCourt();
            BuildFoundryShiftRow();
            BuildFoundryMaintenanceCrown();
            ResetFoundryRingClue();
        }

        void BuildFoundryRingApproach()
        {
            var b = new SolvathMesh();
            FoundrySpan(b, "Inspection ramp", ringRampFoot, ringRampHead, 5.8f, true);
            // Brass pips lead from the unchanged foreman's inspection lane to the ramp.
            for (int j = 0; j < 12; j++)
            {
                float t = j / 11f;
                var p = Vector3.Lerp(new(25, .068f, 38), new(38, .068f, 42), t);
                b.Box(j % 3 == 0 ? ViAmber : ViCopper, p, new(.37f, .034f, .16f), Quaternion.Euler(0,-17,0));
            }
            for (int i = 0; i < 3; i++)
            {
                float x = 43 + i * 8.9f, y = FoundryRingFloor(IronDockFloor.x + x, IronDockFloor.z + 42) - IronDockFloor.y;
                foreach (float side in new[] { -1f, 1f })
                {
                    var foot = new Vector3(x, -13f, 42 + side * 2.45f);
                    VeridiaPier(b, foot, 13 + y - .30f, .5f);
                    VeridiaTubeBrace(b, foot + Vector3.up * 11f,
                        new Vector3(x + 3.5f, y + .62f, 42 + side * 2.78f), .19f);
                }
            }
            foreach (int side in new[] { -1, 1 })
            {
                var at = ringGateAt + new Vector3(0, 0, side * 3.12f);
                VeridiaPier(b, at, 4.9f, .40f);
                VeridiaYardLight(b, at + new Vector3(-.74f, 0, side * .48f), 2.65f);
            }
            b.Box(ViCopper, ringGateAt + Vector3.up * 4.91f, new(.72f,.40f,7.15f), Quaternion.identity);
            FoundrySign("FOUNDRY RING ↑", new Vector3(36.2f,2.45f,39.55f), 90, .082f);
            FoundrySign("SHIFT AUTHORIZATION", ringGateAt + new Vector3(-.45f,4.29f,0), 90, .065f);
            VeridiaRender("Foundry Ring / true ramp and inspection hoist", b);

            ringGate = new GameObject("Foundry Ring / rising authorization grille").transform;
            ringGate.SetParent(veridiaIronDockRoot, false);
            Color copper = new(.57f,.31f,.18f), iron = new(.24f,.22f,.24f);
            for (int i = 0; i < 11; i++)
                ActorPiece(ringGate, PrimitiveType.Cube, new(0,1.58f,-2.6f+i*.52f), new(.17f,3.20f,.12f), i % 3 == 0 ? copper : iron);
            ActorPiece(ringGate, PrimitiveType.Cube, new(0,2.68f,0), new(.22f,.18f,5.63f), copper);
            ActorPiece(ringGate, PrimitiveType.Cube, new(0,.43f,0), new(.22f,.14f,5.63f), iron);
            var stop = ringGate.gameObject.AddComponent<BoxCollider>();
            stop.center = new(0,1.45f,0); stop.size = new(.37f,3.3f,5.72f);
        }

        void FoundrySpan(SolvathMesh b, string label, Vector3 from, Vector3 to, float width, bool railing)
        {
            Vector3 delta = to - from; float length = delta.magnitude;
            Quaternion slope = Quaternion.LookRotation(delta / length, Vector3.up);
            Vector3 platform = (from + to) * .5f - slope * Vector3.up * .24f;
            var deck = new Vector3(width,.48f,length + .155f);
            b.Box(ViIron,platform,deck,slope);
            VeridiaCollider(label + " / load-bearing floor", platform, deck, slope);
            int count = Mathf.CeilToInt(length / .94f);
            for (int i = 0; i < count; i++)
            {
                float t = (i+.5f)/count;
                var at = Vector3.Lerp(from,to,t);
                b.Box(i % 5 == 0 ? ViRim : ViSteel, at + slope*Vector3.up*.029f,
                    new(width-.09f,.053f,length/count-.061f), slope);
                for (int side = -1; side <= 1; side += 2)
                    b.Box(ViCopper, at + slope*new Vector3(side*(width*.5f-.24f),.067f,0), new(.11f,.035f,.42f), slope);
            }
            if(!railing)return;
            Vector3 across = slope * Vector3.right * (width * .5f - .14f);
            FoundryRails(b, label, from + across, to + across);
            FoundryRails(b, label, from - across, to - across);
        }

        void FoundryRails(SolvathMesh b, string label, Vector3 from, Vector3 to)
        {
            var delta = to-from;
            float length = delta.magnitude;
            var q = Quaternion.LookRotation(delta / length,Vector3.up);
            var mid = (from+to)*.5f;
            b.Box(ViIron,mid+Vector3.up*1.03f,new(.16f,.14f,length+.09f),q);
            b.Box(ViCopper,mid+Vector3.up*.59f,new(.12f,.09f,length+.065f),q);
            int count = Mathf.CeilToInt(length/2.45f);
            for(int i=0;i<=count;i++)
            {
                var p=Vector3.Lerp(from,to,i/(float)count);
                b.Box(i%4==0?ViCopper:ViSteel,p+Vector3.up*.53f,new(.19f,1.15f,.17f),Quaternion.identity);
            }
            // Box angle matches the ramp; the visual and physical boundary stay together.
            VeridiaCollider(label+" / visible guardrail",mid+Vector3.up*.58f,new(.19f,1.16f,length+.065f),q);
        }

        void BuildFoundryRingDecks()
        {
            const int size = 18;
            for (float z0=ringSouth; z0<ringNorth; z0+=size)
            for (float x0=64; x0<ringEast; x0+=size)
            {
                var b = new SolvathMesh();
                float x1 = Mathf.Min(x0+size,ringEast),z1=Mathf.Min(z0+size,ringNorth);
                var slab = new Vector3((x0+x1)*.5f,ringY-.68f,(z0+z1)*.5f);
                var span = new Vector3(x1-x0,1.36f,z1-z0);
                b.Box(ViIron,slab,span,Quaternion.identity);
                VeridiaCollider("Foundry Ring / district floor",slab,span);
                int nx=Mathf.CeilToInt(span.x/2.68f), nz=Mathf.CeilToInt(span.z/2.44f);
                for (int z=0;z<nz;z++)for(int x=0;x<nx;x++)
                {
                    float px=Mathf.Lerp(x0,x1,(x+.5f)/nx),pz=Mathf.Lerp(z0,z1,(z+.5f)/nz);
                    int n=((int)(px*19+pz*27)^(x*z*11))&15;
                    bool spine = Mathf.Abs(px-99)<2.55f || Mathf.Abs(pz-79)<2.7f;
                    int stain = spine ? (n<3?ViSteel:ViStone) : n<4?ViStone:n==11?ViVerdigris:ViCinder;
                    b.Box(stain,new(px,ringY+.023f,pz),new(span.x/nx-.048f,.043f,span.z/nz-.047f),Quaternion.identity);
                    if(n==1||n==7)b.Box(ViCopper,new(px-.78f,ringY+.053f,pz+.71f),new(.24f,.042f,.12f),Quaternion.identity);
                }
                VeridiaRender("Foundry Ring / paved bay "+x0+" "+z0,b);
            }
            var rim = new SolvathMesh();
            Vector3 R(float x,float z)=>new(x,ringY,z);
            FoundryRails(rim,"Factory south rim",R(64,ringSouth),R(ringEast,ringSouth));
            FoundryRails(rim,"Factory east rim",R(ringEast,ringSouth),R(ringEast,ringNorth));
            FoundryRails(rim,"Factory north rim",R(ringEast,ringNorth),R(64,ringNorth));
            FoundryRails(rim,"Factory west rim",R(64,ringNorth),R(64,45.10f));
            FoundryRails(rim,"Factory west rim",R(64,38.90f),R(64,ringSouth));
            foreach(float x in new[]{66f,86f,108f,132f})foreach(float z in new[]{36.8f,66f,97f,125.3f})
            {
                float h=22f+((x+z)%9f);
                var foot=new Vector3(x,ringY-h-.61f,z);
                VeridiaPier(rim,foot,h,1.14f);
                if (x < 70 || x > 130)
                {
                    VeridiaTubeBrace(rim,foot+Vector3.up*(h*.47f),
                        new Vector3(x+(x<70?6f:-6f),ringY-.58f,z),.31f);
                    VeridiaYardLight(rim,new Vector3(x,ringY,z),3.40f);
                }
            }
            VeridiaRender("Foundry Ring / visible iron perimeter, footings and lamps",rim);
        }

        void FoundryWorkshop(SolvathMesh b, string label, Vector3 at, float wide, float longSide,
            float tall, int trim, bool roofSlope, bool northDoor)
        {
            float hx=wide*.5f,hz=longSide*.5f;
            void Partition(float dx,float dz,float w,float d)
            {
                var p=at+new Vector3(dx,tall*.50f,dz);
                var size=new Vector3(w,tall,d);
                b.Box(trim,p,size,Quaternion.identity);
                VeridiaCollider(label+" / visible wall",p,size);
                for(int line=1;line<4;line++)
                    b.Box(line==2?ViCopper:ViRim,p+Vector3.up*(line*tall/4.0f-tall*.5f),
                        new(w+.065f,.074f,d+.071f),Quaternion.identity);
            }
            Partition(-hx,0,.54f,longSide); Partition(hx,0,.54f,longSide);
            void Front(float z,bool door)
            {
                if(!door){Partition(0,z,wide,.54f);return;}
                float run=hx-1.55f;
                Partition(-1.55f-run*.5f,z,run,.54f);Partition(1.55f+run*.5f,z,run,.54f);
                b.Box(ViCopper,at+new Vector3(0,3.09f,z),new(3.2f,.21f,.69f),Quaternion.identity);
                b.Box(ViIron,at+new Vector3(0,(3.14f+tall)*.5f,z),new(3.18f,tall-3.14f,.53f),Quaternion.identity);
            }
            Front(-hz,true); Front(hz,northDoor);
            foreach (int side in new[] {-1,1}) foreach (float z in new[] { -hz+.47f, -hz*.41f, hz*.41f, hz-.47f })
            {
                var p=at+new Vector3(side*(hx+.287f),tall*.48f,z);
                b.Box(roofSlope?ViIron:ViCopper,p,new(.29f,tall*.96f,.36f),Quaternion.identity);
                b.Box(ViSteel,p+Vector3.up*(tall*.43f),new(.40f,.15f,.48f),Quaternion.identity);
                b.Box(ViRim,p-Vector3.up*(tall*.36f),new(.402f,.32f,.52f),Quaternion.identity);
            }
            foreach (int wallSide in new[] {-1,1}) for (int j=0;j<3;j++)
            {
                var p=at + new Vector3(wallSide*(hx+.28f),tall*.61f,(j-1)*longSide*.30f);
                b.Box(ViIron,p,new(.16f,1.57f,1.36f),Quaternion.identity);
                b.Box(j%2==0?ViAmber:ViTeal,p+Vector3.right*(wallSide*.102f),new(.047f,1.26f,1.10f),Quaternion.identity);
                b.Box(ViCopper,p+new Vector3(wallSide*.143f,0,0),new(.058f,.084f,1.22f),Quaternion.identity);
                b.Box(ViIron,p+Vector3.right*(wallSide*.15f),new(.062f,1.35f,.105f),Quaternion.identity);
            }
            if(roofSlope)
            {
                Vector3 P(float dx,float y,float dz)=>at+new Vector3(dx,y,dz);
                b.Quad(ViIron,P(-hx-.44f,tall,-hz-.58f),P(-hx-.44f,tall,hz+.58f),P(0,tall+1.72f,hz+.58f),P(0,tall+1.72f,-hz-.58f));
                b.Quad(ViSkyIron,P(0,tall+1.72f,-hz-.58f),P(0,tall+1.72f,hz+.58f),P(hx+.44f,tall,hz+.58f),P(hx+.44f,tall,-hz-.58f));
                b.Box(ViCopper,P(0,tall+1.75f,0),new(.18f,.21f,longSide+1),Quaternion.identity);
                b.Face(trim,P(-hx,tall,-hz-.02f),P(0,tall+1.71f,-hz-.02f),P(hx,tall,-hz-.02f));
                b.Face(trim,P(hx,tall,hz+.02f),P(0,tall+1.71f,hz+.02f),P(-hx,tall,hz+.02f));
                b.Box(ViCopper,P(0,tall+.36f,-hz-.061f),new(3.4f,.096f,.08f),Quaternion.identity);
            }
            else b.Box(ViIron,at+Vector3.up*(tall+.24f),new(wide+.45f,.47f,longSide+.58f),Quaternion.identity);
            FoundrySign(label, at+new Vector3(0,3.51f,-hz-.35f),0,.069f);
        }

        void BuildFoundryGaugeCourt()
        {
            var b = new SolvathMesh();
            FoundryWorkshop(b,"GAUGE COURT / PUMP HOUSE",new(85,ringY,61),19.8f,19.0f,6.1f,ViStone,true,true);
            foreach(int j in new[]{-1,1})
            {
                var p = new Vector3(85+j*5.9f,ringY,60);
                b.Tube(ViIron,ViSteel,p,p+Vector3.up*3.70f,2.05f,1.78f,12);
                b.Tube(ViCopper,ViRim,p+Vector3.up*1.28f,p+Vector3.up*1.50f,2.10f,2.06f,12);
                b.Tube(ViVerdigris,ViTeal,p+Vector3.up*3.7f,p+Vector3.up*5.16f,.57f,.57f,8);
                b.Tube(ViCopper,ViRim,p+Vector3.up*5.15f,p+new Vector3(0,5.15f,14.4f),.51f,.51f,8);
                VeridiaCollider("Pressure vessel / visible base",p+Vector3.up*1.7f,new(3.58f,3.38f,3.62f));
                VeridiaYardLight(b,p+new Vector3(-j*2.53f,0,-3.71f),2.43f);
            }
            var p0=ringBypassAt+new Vector3(.81f,0,.38f);
            b.Box(ViIron,p0+Vector3.up*.60f,new(1.06f,1.20f,.82f),Quaternion.identity);
            b.Tube(ViCopper,ViSteel,p0+new Vector3(0,1.62f,-.40f),p0+new Vector3(0,1.62f,-.55f),.46f,.45f,12);
            b.Tube(ViIron,ViTeal,p0+new Vector3(0,1.62f,-.56f),p0+new Vector3(0,1.62f,-.60f),.34f,.34f,12);
            ringGaugeNeedle = new GameObject("Foundry relief gauge / pivot").transform;
            ringGaugeNeedle.SetParent(veridiaIronDockRoot,false);
            ringGaugeNeedle.localPosition=p0+new Vector3(0,1.62f,-.632f);
            ActorPiece(ringGaugeNeedle,PrimitiveType.Cube,new(0,.12f,0),new(.04f,.28f,.026f),new Color(.81f,.44f,.17f));
            FoundrySign("RELIEF  /  MANUAL",p0+new Vector3(0,2.37f,-.67f),0,.054f);
            foreach(float z in new[]{42f,78.6f})
            {
                VeridiaYardLight(b,new Vector3(101.7f,ringY,z),3.52f);
                VeridiaYardLight(b,new Vector3(71.6f,ringY,z),3.13f);
            }
            VeridiaFurnace(b,new Vector3(117,ringY,64),21.5f,4.35f);
            VeridiaCollider("Anchor furnace / visible shell",new(117,ringY+6.8f,64),new(7.6f,13.6f,7.65f));
            VeridiaRender("Foundry Ring / accessible pump hall and anchor furnace",b);
        }

        void BuildFoundryShiftRow()
        {
            var b = new SolvathMesh();
            FoundryWorkshop(b,"SHIFT ROW  /  NIGHT BUNKS",new(85.8f,ringY,105),12.4f,14.7f,5.25f,ViStone,true,false);
            FoundryWorkshop(b,"SHIFT ROW  /  TOOL LIBRARY",new(115.3f,ringY,112),13.9f,14.3f,7.25f,ViSkyIron,false,true);
            void Furnish(Vector3 at,int shade,int lamp)
            {
                var bench = at + Vector3.up*.53f;
                b.Box(shade,bench,new(1.58f,.19f,2.47f),Quaternion.identity);
                b.Box(lamp,bench+new Vector3(0,.16f,.81f),new(1.41f,.16f,.55f),Quaternion.identity);
                b.Box(ViIron,bench+new Vector3(.70f,-.28f,0),new(.12f,.54f,2.39f),Quaternion.identity);
                b.Box(ViIron,bench+new Vector3(-.70f,-.28f,0),new(.12f,.54f,2.39f),Quaternion.identity);
                VeridiaCollider("Visible furnishing",bench-Vector3.up*.18f,new(1.53f,.72f,2.41f));
            }
            for(int n=0;n<3;n++) Furnish(new(81.9f,ringY,100+n*3.6f),ViCloth,ViVerdigris);
            for(int n=0;n<3;n++) Furnish(new(119.24f,ringY,107+n*3.9f),ViCopper,ViRim);
            var table = ringRecordAt + new Vector3(1.3f,.78f,.74f);
            b.Box(ViIron,table,new(1.8f,.18f,1.15f),Quaternion.identity);
            VeridiaCollider("Visible shift roster desk",table-Vector3.up*.35f,new(1.74f,.84f,1.06f));
            b.Box(ViRim,table+Vector3.up*.117f,new(.55f,.046f,.48f),Quaternion.Euler(0,12,0));
            b.Box(ViCopper,table+new Vector3(.61f,.30f,.13f),new(.23f,.41f,.22f),Quaternion.identity);
            b.Box(ViAmber,table+new Vector3(.61f,.33f,-.001f),new(.14f,.22f,.085f),Quaternion.identity);
            FoundrySign("SHIFT ROSTER",table+new Vector3(0,1.4f,-.63f),0,.044f);
            foreach(float x in new[]{74,98,123})VeridiaYardLight(b,new Vector3(x,ringY,93.7f),3.42f);
            var vat = new Vector3(112.8f,ringY,87.2f);
            b.Tube(ViIron,ViCopper,vat,vat+Vector3.up*3.27f,3.1f,2.71f,12);
            b.Tube(ViCopper,ViAmber,vat+Vector3.up*3.08f,vat+Vector3.up*3.29f,2.76f,2.73f,12);
            b.Tube(ViIron,ViVerdigris,vat+Vector3.up*3.29f,vat+Vector3.up*5.42f,.44f,.36f,8);
            VeridiaCollider("Visible condensate vat",vat+Vector3.up*1.58f,new(5.43f,3.14f,5.43f));
            FoundrySign("SHIFT ROW  ·  NIGHT BUNKS / TOOLS",new(98.4f,ringY+2.52f,96.1f),0,.078f);
            VeridiaRender("Foundry Ring / two entered workshops and condenser lanes",b);
        }

        void BuildFoundryMaintenanceCrown()
        {
            var b = new SolvathMesh();
            // This bonus balcony is reached on foot, with a guard along every open side.
            Vector3 foot = new(128.25f,ringY,112.1f),top = new(128.25f,ringUpperY,83.68f);
            FoundrySpan(b,"Maintenance balcony ramp",foot,top,3.85f,true);
            var center = new Vector3(118.5f,ringUpperY-.31f,81.7f);
            b.Box(ViIron,center,new(23.8f,.62f,4.2f),Quaternion.identity);
            VeridiaCollider("Maintenance balcony vista floor",center,new(23.8f,.62f,4.2f));
            FoundryRails(b,"Lookout south",new(106.6f,ringUpperY,79.60f),new(130.4f,ringUpperY,79.60f));
            FoundryRails(b,"Lookout west",new(106.6f,ringUpperY,79.6f),new(106.6f,ringUpperY,83.8f));
            FoundryRails(b,"Lookout east",new(130.4f,ringUpperY,79.6f),new(130.4f,ringUpperY,83.8f));
            FoundryRails(b,"Lookout north",new(106.6f,ringUpperY,83.8f),new(126.25f,ringUpperY,83.8f));
            foreach(float x in new[]{108,119,129})
            {
                var footAt=new Vector3(x,ringY,80.4f);
                VeridiaPier(b,footAt,ringUpperY-ringY-.32f,.33f);
                VeridiaYardLight(b,new Vector3(x,ringUpperY,80.35f),2.50f);
            }
            FoundrySign("MAINTENANCE VISTA  ↑",foot+new Vector3(-2.95f,2.25f,2.1f),180,.061f);

            // From the new side angle, the old mooring silhouettes need their
            // under-frame, not another playable Apex platform.
            foreach (int side in new[] {-1,1})
            {
                float x=side*(side>0?27:22),z=90+4*side;
                for (int j=-1;j<=1;j++)
                {
                    var p=new Vector3(x+j*7.35f,-14,z);
                    VeridiaPier(b,p,27.55f,1.43f);
                    if(j<1)VeridiaTubeBrace(b,p+Vector3.up*7.1f,p+new Vector3(7.35f,26f,0),.36f);
                }
                b.Box(ViIron,new Vector3(x,-5.6f,z),new(19f,.77f,3.5f),Quaternion.identity);
            }
            VeridiaRender("Foundry Ring / walkable service ramp and raised vista",b);
        }


        void FoundrySign(string text, Vector3 at, float face, float size)
        {
            var shader = Resources.Load<Shader>("AeloriaFoundryLettering");
            if (!shader || !shader.isSupported) return;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!font) return;
            var sign = new GameObject("Foundry lettering / " + text).transform;
            sign.SetParent(veridiaIronDockRoot,false);sign.localPosition=at;sign.localRotation=Quaternion.Euler(0,face,0);
            var glyph=sign.gameObject.AddComponent<TextMesh>();
            glyph.font=font;glyph.text=text;glyph.characterSize=size;glyph.fontSize=43;
            glyph.anchor=TextAnchor.MiddleCenter;glyph.alignment=TextAlignment.Center;glyph.fontStyle=FontStyle.Bold;
            glyph.color=new Color(.95f,.72f,.46f);
            font.RequestCharactersInTexture(text,43,FontStyle.Bold);
            if(!foundryLetterInk)
            {
                foundryLetterInk=new Material(shader){name="Foundry / depth-tested painted letters"};
                solvathResources.Add(foundryLetterInk);
            }
            foundryLetterInk.SetTexture("_MainTex",font.material.mainTexture);
            sign.GetComponent<MeshRenderer>().sharedMaterial=foundryLetterInk;
        }

        void TickFoundryRing(float dt)
        {
            if(ringGate)
            {
                var at = ringGate.localPosition;
                at.y = Mathf.MoveTowards(at.y, ringGateAt.y + (FoundryRingAdmitted?ringGateRise:0), dt*3.45f);
                ringGate.localPosition = at;
            }
            if(ringGaugeNeedle)
            {
                var aim = Quaternion.Euler(0,0,foundryFeedBypassed?46f:-55f);
                ringGaugeNeedle.localRotation = Quaternion.RotateTowards(ringGaugeNeedle.localRotation,aim,dt*155);
            }
        }

        bool TryFoundryRingContext(Vector3 p, bool pressed)
        {
            bool Near(Vector3 at, float distance=2.7f)
            {
                at+=IronDockFloor;
                return Mathf.Abs(p.y-at.y)<1.65f&&FlatDistance(p,at)<distance&&
                    TetherWorldClear(p+Vector3.up*.92f,at+Vector3.up*.94f);
            }
            if(!FoundryRingAdmitted && Near(ringGateAt+Vector3.left*.56f,3.25f))
            {
                nearbyText=InteractHint("Read the Foundry clearance notice");
                if(pressed)StoryNote("The hoist needs a stamped clearance. Speak to Marrow or take the manifest to the foreman.");
                return true;
            }
            if(!FoundryRingAdmitted)return false;
            if(Near(ringBypassAt))
            {
                nearbyText=InteractHint(foundryFeedBypassed?"Check the relief gauge":"Open the relief bypass");
                if(pressed)
                {
                    if(!foundryFeedBypassed){
                        foundryFeedBypassed=true;
                        arcOne.brassEvidence|=2;SaveWorld();AeloriaMenuSound(false);
                    }
                    StoryNote("The gauge drops. Amber flows from the miners' line into the Crown feed. Search the Night Bunks for their roster.");
                }
                return true;
            }
            if(Near(ringRecordAt))
            {
                nearbyText=InteractHint("Read the night-shift roster");
                if(pressed)StoryNote(foundryFeedBypassed
                    ?"The same names appear in the amber quota, not the wage ledger. The miners are listed as fuel."
                    :"The roster pairs each worker with an amber quota. Compare it with the pressure gauge in the pump house.");
                return true;
            }
            return false;
        }
    }
}
