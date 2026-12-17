using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        const float GrimoireReach=1.90f, GrimoireHeightReach=1.14f, GrimoireOpenAngle=-105f;
        const float GrimoireSeatDepth=.35f;
        sealed class GrimoireChest
        {
            public int spell;
            public string book;
            public Transform root,lid;
            public GameObject seal,unread,studied;
            public Vector3 front;
            public Coroutine motion;
            public bool opened,knownVisual;
        }
        readonly struct GrimoireSite
        {
            public readonly string Area,Book;
            public readonly int Spell,Woods;
            public readonly Vector2 At,Trail;
            public readonly float Height;
            public GrimoireSite(string area,string book,int spell,int woods,Vector2 at,Vector2 trail,float height=float.NaN)
            {Area=area;Book=book;Spell=spell;Woods=woods;At=at;Trail=trail;Height=height;}
        }
        static readonly GrimoireSite[] grimoireSites={
            new("Ashward's south verge","Lamplighter's Pocket Grimoire",8,24,new(5.22f,-31.68f),new(.70f,-30.25f)),
            new("Alder Mere lookout","Book of the Drowned Moon",10,65,new(-242.55f,537.25f),new(-246.4f,535.7f))
        };
        static readonly GrimoireSite[] grimoireFrontierSites={
            new("Ashen Archive","Wayfarer's Fold",4,24,new(-837,668),new(-833,668),12),
            new("Threefold Shrine","Canticle of Still Air",7,35,new(-1128,247),new(-1124,247),5),
            new("Watcher Stones","Briar Cantos",9,29,new(-1544,632),new(-1540,632),16)
        };
        static readonly Vector2[] grimoireSeatChecks={
            Vector2.zero,new(.43f,.31f),new(-.43f,.31f),new(.43f,-.31f),new(-.43f,-.31f)
        };
        static readonly Vector2[] grimoireFallback={
            Vector2.zero,new(.65f,.35f),new(-.65f,-.30f),new(.37f,-.75f),new(-.36f,.72f),
            new(1.04f,-.82f),new(-1.05f,.85f),new(1.30f,1.22f),new(-1.24f,-1.14f)
        };
        readonly List<GrimoireChest> grimoireChests=new(5);
        readonly bool[] grimoireFrontierBuilt=new bool[grimoireFrontierSites.Length];
        readonly float[] grimoireNextProbe=new float[grimoireFrontierSites.Length];
        bool grimoireFrontierRegistered;
        readonly Collider[] grimoireClearance=new Collider[16];
        readonly RaycastHit[] grimoireGroundHits=new RaycastHit[16];

        // Called after all terrain, road and structure colliders have been built.
        void BuildAeloriaGrimoireChests()
        {
            if(!solvathRoot||grimoireChests.Count>0)return;
            Physics.SyncTransforms();
            foreach(var site in grimoireSites)
            {
                if(!TryGrimoireSeat(site,out var seat,out var approach,out var orientation))
                {Debug.LogWarning("No safe grimoire chest seat in "+site.Area);continue;}
                BuildGrimoireChest(site,seat,approach,orientation);
            }
            RefreshAeloriaGrimoireChests();
        }

        // Register once after the frontier world exists. Its distant collision
        // chunks do not all exist at boot, so the props are seated on real ground
        // when the traveler approaches, not against an unloaded/analytic plane.
        void AddAeloriaOverworldGrimoireChests()=>grimoireFrontierRegistered=true;

        void EnsureGrimoireFrontierNearby(Vector3 p)
        {
            if(!grimoireFrontierRegistered||!solvathRoot)return;
            float now=Time.unscaledTime;
            for(int i=0;i<grimoireFrontierSites.Length;i++)
            {
                if(grimoireFrontierBuilt[i]||now<grimoireNextProbe[i])continue;
                GrimoireSite site=grimoireFrontierSites[i];
                float dx=p.x-site.At.x,dz=p.z-site.At.y;
                if(dx*dx+dz*dz>48f*48f)continue;
                grimoireNextProbe[i]=now+.35f;
                if(!TryGrimoireSeat(site,out var seat,out var front,out var facing))continue;
                BuildGrimoireChest(site,seat,front,facing);
                grimoireFrontierBuilt[i]=true;
            }
        }

        bool GrimoireGround(Vector2 point,float heightHint,out RaycastHit floor)
        {
            float y=float.IsNaN(heightHint)?SolHeight(point.x,point.y):heightHint;
            Vector3 ray=new(point.x,y+2.4f,point.y);
            int count=Physics.RaycastNonAlloc(ray,Vector3.down,grimoireGroundHits,5.3f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            floor=default;float nearest=float.PositiveInfinity;
            for(int i=0;i<count;i++)
            {
                var candidate=grimoireGroundHits[i];
                if(!candidate.collider||candidate.collider==body||candidate.distance>=nearest)continue;
                nearest=candidate.distance;floor=candidate;
            }
            return floor.collider&&floor.normal.y>.77f&&Mathf.Abs(floor.point.y-y)<.64f;
        }

        bool GrimoireClearanceBlocked(int count)
        {
            for(int i=0;i<count;i++)
                if(grimoireClearance[i]&&grimoireClearance[i]!=body)return true;
            return false;
        }

        bool TryGrimoireSeat(GrimoireSite site,out Vector3 seat,out Vector3 approach,out Quaternion orientation)
        {
            foreach(var offset in grimoireFallback)
            {
                Vector2 at=site.At+offset;
                if(!GrimoireGround(at,site.Height,out var floor))continue;
                Vector2 toward=(site.Trail-at).normalized;
                Quaternion facing=Quaternion.LookRotation(new Vector3(toward.x,0,toward.y));
                bool level=true;
                foreach(var corner in grimoireSeatChecks)
                {
                    Vector3 cornerPoint=floor.point+facing*new Vector3(corner.x,0,corner.y);
                    if(!GrimoireGround(new Vector2(cornerPoint.x,cornerPoint.z),site.Height,out var edge)||
                        Mathf.Abs(edge.point.y-floor.point.y)>.25f)
                    { level=false;break; }
                }
                if(!level||GrimoireClearanceBlocked(Physics.OverlapBoxNonAlloc(floor.point+Vector3.up*.64f,
                    new Vector3(.64f,.39f,.39f),grimoireClearance,facing,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)))continue;

                // Confirm a person-sized approach as well as ground beneath the prop.
                Vector2 standsAt=at+toward*1.39f;
                if(!GrimoireGround(standsAt,site.Height,out var feet)||Mathf.Abs(feet.point.y-floor.point.y)>.64f||
                    GrimoireClearanceBlocked(Physics.OverlapCapsuleNonAlloc(feet.point+Vector3.up*.41f,
                        feet.point+Vector3.up*1.51f,.29f,grimoireClearance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)))continue;
                if(Physics.Linecast(feet.point+Vector3.up*.71f,floor.point+Vector3.up*.59f,out var wall,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&wall.collider!=body)continue;
                seat=floor.point+Vector3.up*.041f;approach=feet.point+Vector3.up*.07f;orientation=facing;
                return true;
            }
            seat=approach=Vector3.zero;orientation=Quaternion.identity;return false;
        }

        void BuildGrimoireChest(GrimoireSite site,Vector3 seat,Vector3 approach,Quaternion facing)
        {
            var root=SolObject("Grimoire chest / "+site.Area).transform;
            root.SetPositionAndRotation(seat,facing);
            var collision=root.gameObject.AddComponent<BoxCollider>();
            collision.center=new Vector3(0,.265f,0);collision.size=new Vector3(1.18f,.54f,.67f);
            var tray=new SolvathMesh();
            void Box(SolvathMesh m,int sw,float x,float y,float z,float sx,float sy,float sz,float roll=0)=>m.Box(
                sw,new Vector3(x,y,z),new Vector3(sx,sy,sz),Quaternion.Euler(0,0,roll));
            var foot=GrimoireOctagon(.507f,.273f,.065f,.085f);
            var rim=GrimoireOctagon(.619f,GrimoireSeatDepth,.572f,.082f);
            var lip=GrimoireOctagon(.617f,GrimoireSeatDepth,.626f,.079f);
            var inn=GrimoireOctagon(.548f,.285f,.627f,.066f);
            for(int i=0;i<8;i++)
            {
                int j=(i+1)%8;
                tray.Quad(i%4==1?site.Woods:29,foot[i],foot[j],rim[j],rim[i]);
                tray.Quad(i%2==0?24:25,rim[i],rim[j],lip[j],lip[i]);
                tray.Quad(25,lip[i],lip[j],inn[j],inn[i]);
                tray.Quad(6,inn[i],inn[j],inn[j]+Vector3.down*.139f,inn[i]+Vector3.down*.139f);
            }
            Box(tray,49,0,.481f,.016f,1.08f,.070f,.565f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(tray,43,s*.394f,.089f,.226f,.218f,.244f,.158f,s*-5);
                Box(tray,43,s*.395f,.073f,-.214f,.204f,.215f,.148f,s*-6);
                Box(tray,24,s*.441f,.321f,.323f,.090f,.478f,.037f,s*-10);
                Box(tray,25,s*.438f,.404f,.347f,.045f,.252f,.029f,s*-9);
                Box(tray,25,s*.420f,.189f,.315f,.037f,.103f,.024f,s*-9);
                Box(tray,26,s*.403f,.415f,.371f,.048f,.054f,.018f);
                Box(tray,26,s*.417f,.243f,.347f,.044f,.042f,.017f);
                Box(tray,24,s*.563f,.325f,.008f,.082f,.104f,.217f,s*-9);
                for(int k=0;k<3;k++)
                    Box(tray,k%2==0?25:24,s*(.125f+k*.087f),.355f+(1-k)*.022f,.332f,
                        .063f,.028f,.027f,-s*(39f-k*10));
            }
            Box(tray,29,0,.316f,.325f,.23f,.29f,.042f);
            Box(tray,25,0,.382f,.354f,.139f,.117f,.029f,45);
            Box(tray,6,0,.384f,.373f,.030f,.064f,.022f);
            GrimoireArt(root,"Tapered ironbound chest body",tray);

            var hinge=new GameObject("Grimoire lid hinge").transform;
            hinge.SetParent(root,false);hinge.localPosition=new Vector3(0,.633f,-.34f);
            var lid=new SolvathMesh();
            float[] z={-.024f,.118f,.301f,.484f,.699f};
            float[] y={.04f,.139f,.203f,.147f,.035f};
            Vector3 Hood(float x,int k,float bump=0)=>new(x,y[k]+bump,z[k]);
            for(int k=0;k<4;k++)
            {
                lid.Quad(k%3==1?site.Woods:29,Hood(-.605f,k),Hood(.605f,k),Hood(.605f,k+1),Hood(-.605f,k+1));
                for(int s=-1;s<=1;s+=2)
                {
                    lid.Quad(k%2==0?24:43,Hood(s*.605f,k),Hood(s*.605f,k+1),
                        new Vector3(s*.605f,.005f,z[k+1]),new Vector3(s*.605f,.005f,z[k]));
                    float x=s*.431f;
                    lid.Quad(25,Hood(x-.048f,k,.014f),Hood(x+.048f,k,.014f),
                        Hood(x+.048f,k+1,.014f),Hood(x-.048f,k+1,.014f));
                    lid.Quad(26,Hood(x-.015f,k,.016f),Hood(x+.013f,k,.016f),
                        Hood(x+.013f,k+1,.016f),Hood(x-.015f,k+1,.016f));
                }
            }
            Box(lid,24,0,.022f,.674f,1.22f,.078f,.053f);
            Box(lid,6,0,.007f,.331f,1.19f,.034f,.678f);
            Box(lid,25,0,-.014f,.691f,.179f,.136f,.039f);
            Box(lid,26,0,-.015f,.717f,.111f,.082f,.022f,45);
            GrimoireArt(hinge,"Shingled tapered grimoire lid",lid);

            var unbroken=new SolvathMesh();
            Box(unbroken,36,0,.532f,.37f,.148f,.114f,.025f,45);
            Box(unbroken,37,0,.540f,.388f,.076f,.078f,.020f,43);
            Box(unbroken,26,0,.547f,.398f,.026f,.027f,.014f,42);
            var seal=GrimoireArt(root,"Unbroken wax and gilded signet",unbroken).gameObject;
            var unread=MakeGrimoireBook(root,false).gameObject;
            var read=MakeGrimoireBook(root,true).gameObject;
            var placed=new GrimoireChest{
                spell=site.Spell,book=site.Book,root=root,front=approach,lid=hinge,seal=seal,unread=unread,studied=read
            };
            grimoireChests.Add(placed);
            PaintGrimoireState(placed,SchoolSpellKnown(placed.spell),true);
        }

        static Vector3[] GrimoireOctagon(float halfX,float halfZ,float y,float chamfer)=>new Vector3[]{
            new(-halfX+chamfer,y,-halfZ),new(halfX-chamfer,y,-halfZ),new(halfX,y,-halfZ+chamfer),
            new(halfX,y,halfZ-chamfer),new(halfX-chamfer,y,halfZ),new(-halfX+chamfer,y,halfZ),
            new(-halfX,y,halfZ-chamfer),new(-halfX,y,-halfZ+chamfer)
        };

        Transform GrimoireArt(Transform parent,string label,SolvathMesh mesh)
        {
            var piece=SolRender(label,mesh);piece.SetParent(parent,false);return piece;
        }

        Transform MakeGrimoireBook(Transform parent,bool studied)
        {
            var p=new SolvathMesh();
            int cloth=studied?46:37, page=studied?65:28, shade=studied?64:27, ink=studied?44:35;
            var turn=Quaternion.Euler(0,-11,0);
            Vector3 At(float x,float y,float z)=>new Vector3(0,.517f,.061f)+turn*new Vector3(x,y,z);
            p.Box(cloth,At(0,.013f,0),new Vector3(.668f,.052f,.467f),turn);
            Vector3 spineNear=At(0,.089f,.205f),spineFar=At(0,.089f,-.201f);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 cornerA=At(side*.295f,.063f,.174f),cornerB=At(side*.295f,.063f,-.181f);
                p.Quad(page,spineNear,cornerA,cornerB,spineFar);
                p.Quad(shade,cornerA,cornerB,cornerB+Vector3.down*.025f,cornerA+Vector3.down*.025f);
                p.Quad(shade,spineNear,cornerA,cornerA+Vector3.down*.025f,spineNear+Vector3.down*.025f);
                for(int k=0;k<4;k++)
                {
                    float z=.13f-k*.071f,x1=side*.081f,x2=side*(k%2==0?.230f:.198f);
                    p.Quad(ink,At(x1,.087f,z),At(x2,.073f,z),At(x2,.073f,z-.015f),At(x1,.087f,z-.015f));
                }
            }
            p.Quad(studied?24:37,At(.028f,.084f,.178f),At(.063f,.080f,.174f),At(.071f,.031f,.268f),At(.030f,.032f,.254f));
            return GrimoireArt(parent,studied?"Studied spellbook":"Unread spellbook",p);
        }

        // Call after this chronicle's spell mask is loaded (or reset for a fresh slot).
        // Inspecting without reading gives nothing permanent, so an unread chest can close on reload.
        void RefreshAeloriaGrimoireChests()
        {
            for(int i=0;i<grimoireChests.Count;i++)
            {
                var chest=grimoireChests[i];
                if(!chest.root)continue;
                if(chest.motion!=null){StopCoroutine(chest.motion);chest.motion=null;}
                chest.opened=false;
                PaintGrimoireState(chest,SchoolSpellKnown(chest.spell),true);
            }
        }

        static void PaintGrimoireState(GrimoireChest chest,bool known,bool snap)
        {
            chest.knownVisual=known;
            bool laidOpen=known||chest.opened;
            chest.seal.SetActive(!laidOpen);
            chest.unread.SetActive(laidOpen&&!known);
            chest.studied.SetActive(known);
            if(snap)chest.lid.localRotation=Quaternion.Euler(laidOpen?GrimoireOpenAngle:0,0,0);
        }

        IEnumerator UnlatchGrimoire(GrimoireChest chest)
        {
            const float lift=.37f;
            float t=0;
            while(t<1&&chest.root)
            {
                t=Mathf.Min(1,t+Time.unscaledDeltaTime/lift);
                float ease=t*t*(3-2*t);
                chest.lid.localRotation=Quaternion.Euler(GrimoireOpenAngle*ease,0,0);
                yield return null;
            }
            if(chest.root)chest.lid.localRotation=Quaternion.Euler(GrimoireOpenAngle,0,0);
            chest.motion=null;
        }

        bool TryGrimoireChestContext(Vector3 p,bool pressed)
        {
            if(screen!=Screen.Play)return false;
            EnsureGrimoireFrontierNearby(p);
            if(HorseMounted)return false;
            GrimoireChest best=null;
            float nearest=GrimoireReach*GrimoireReach;
            for(int i=0;i<grimoireChests.Count;i++)
            {
                GrimoireChest chest=grimoireChests[i];
                if(!chest.root)continue;
                Vector3 delta=p-chest.root.position;
                if(Mathf.Abs(delta.y)>GrimoireHeightReach)continue;
                float d=delta.x*delta.x+delta.z*delta.z;
                if(d>=nearest)continue;
                if(Physics.Linecast(p+Vector3.up*.74f,chest.root.position+Vector3.up*.48f,out var hit,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&hit.transform!=chest.root&&
                    (body==null||hit.collider!=body))continue;
                best=chest;nearest=d;
            }
            if(best==null)return false;
            int spell=best.spell;
            bool known=SchoolSpellKnown(spell);
            if(known!=best.knownVisual)PaintGrimoireState(best,known,true);
            bool equipment=GearChestUnclaimed(spell);
            nearbyText=known?(equipment?InteractHint("Pack equipment from "+best.book):best.book+"  /  "+SchoolSpellNames[spell]+" already learned"):
                InteractHint(best.opened?"Read "+best.book:"Open the sealed grimoire chest");
            if(!pressed)return true;
            if(known){
                if(equipment)StoryNote("Packed "+ClaimGearChest(spell)+".");
                return true;
            }
            if(!best.opened)
            {
                best.opened=true;
                PaintGrimoireState(best,false,false);
                best.motion=StartCoroutine(UnlatchGrimoire(best));
                AeloriaMenuSound(false);
                nearbyText=InteractHint("Read "+best.book);
                return true;
            }
            if(LearnSchoolSpell(spell))
            {
                if(best.motion!=null){StopCoroutine(best.motion);best.motion=null;}
                PaintGrimoireState(best,true,true);
                nearbyText=best.book+"  /  "+SchoolSpellNames[spell]+" already learned";
                string loot=ClaimGearChest(spell);
                StoryNote(loot.Length>0?"Learned "+SchoolSpellNames[spell]+". Packed "+loot+".":
                    "Learned "+SchoolSpellNames[spell]+" from "+best.book+". ["+
                    BoundName(Binding.SchoolCast)+"] Cast  ["+BoundName(Binding.SchoolSelect)+"] Change rune");
            }
            return true;
        }
    }
}
