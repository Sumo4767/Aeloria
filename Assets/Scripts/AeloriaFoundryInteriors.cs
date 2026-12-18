using UnityEngine;

namespace Aeloria
{
    public sealed partial class AeloriaCampaign
    {
        void FurnishFoundryNightBunks(SolvathMesh b)
        {
            void Part(int ink,float x,float h,float z,float w,float y,float d)
                => b.Box(ink,new Vector3(x,ringY+h,z),new Vector3(w,y,d),Quaternion.identity);
            void Block(string label,float x,float h,float z,float w,float y,float d)
                => VeridiaCollider(label,new Vector3(x,ringY+h,z),new Vector3(w,y,d));
            // The door, roster and back wall remain linked by the same central aisle.
            for(int side=-1;side<=1;side+=2)
            {
                float x=85.8f+side*4.28f;
                for(int i=0;i<3;i++)
                {
                    float z=100.35f+3.60f*i;
                    Part(ViIron,x,.43f,z,1.38f,.14f,2.49f);
                    Part(ViRim,x,.57f,z,1.29f,.16f,2.36f);
                    Part((i+side)%2==0?ViVerdigris:ViCloth,x,.675f,z-.44f,1.32f,.068f,1.47f);
                    Part(ViSteel,x,.72f,z+.83f,.91f,.19f,.49f);
                    Part(ViCopper,x,.59f,z+1.23f,1.43f,.75f,.11f);
                    foreach(int dx in new[]{-1,1})
                    foreach(int dz in new[]{-1,1})
                        Part(ViIron,x+dx*.60f,.22f,z+dz*1.08f,.105f,.44f,.105f);
                    Block("Night Bunks / sleeping cot and bedframe",x,.37f,z,1.38f,.74f,2.40f);
                    float rail=x+side*.93f;
                    Part(ViIron,rail,1.82f,z, .085f,.19f,1.68f);
                    Part(ViCopper,rail-side*.04f,1.88f,z+.39f,.08f,.16f,.08f);
                    Part(i%2==0?ViCloth:ViSkyIron,rail-side*.14f,1.45f,z+.38f,.18f,.64f,.47f);
                }
                Part(ViIron,x,.55f,111.25f,1.46f,1.1f,.64f);
                Part(ViCopper,x,1.12f,111.25f,1.49f,.09f,.68f);
                Part(ViRim,x,.61f,110.91f,.25f,.11f,.05f);
                Block("Night Bunks / shared uniform locker",x,.55f,111.25f,1.46f,1.1f,.64f);
            }
            Part(ViCloth,85.74f,.028f,104.45f,1.56f,.025f,10.0f);
            foreach(float xx in new[]{85.01f,86.47f})
                Part(ViRim,xx,.045f,104.45f,.036f,.015f,9.87f);
            Part(ViStone,85.8f,.31f,111.48f,2.18f,.62f,.60f);
            Part(ViCopper,85.8f,.67f,111.48f,2.22f,.12f,.71f);
            Part(ViTeal,86.29f,.76f,111.46f,.37f,.10f,.26f);
            Block("Night Bunks / shared wash stand",85.8f,.34f,111.48f,2.18f,.68f,.62f);
            SolLight("Foundry workers' shaded bunks lamp",
                IronDockFloor+new Vector3(85.77f,ringY+2.65f,102.75f),new Color(1f,.54f,.33f),2f,7.1f,decorative:true);
        }

        void FurnishFoundryToolLibrary(SolvathMesh b)
        {
            void Part(int ink,float x,float h,float z,float w,float y,float d)
                => b.Box(ink,new Vector3(x,ringY+h,z),new Vector3(w,y,d),Quaternion.identity);
            void Block(string label,float x,float h,float z,float w,float y,float d)
                => VeridiaCollider(label,new Vector3(x,ringY+h,z),new Vector3(w,y,d));
            // A receiving counter faces the entry; the room is also usable from the north.
            Part(ViCopper,119.05f,1.03f,107.35f,2.46f,.17f,1.09f);
            Part(ViIron,119.05f,.49f,107.35f,2.25f,.98f,.91f);
            Part(ViRim,119.03f,.56f,106.88f,1.94f,.075f,.05f);
            Part(ViStone,118.57f,1.15f,107.33f,.55f,.067f,.39f);
            Part(ViAmber,119.84f,1.22f,107.31f,.20f,.25f,.21f);
            Block("Tool Library / receiving counter",119.05f,.54f,107.35f,2.43f,1.08f,1.06f);
            Part(ViSteel,111.63f,.94f,112.25f,1.23f,.17f,3.89f);
            foreach(float z in new[]{110.57f,113.93f})
                Part(ViIron,111.63f,.44f,z,1.09f,.88f,.22f);
            Block("Tool Library / repair bench",111.63f,.51f,112.25f,1.20f,1.02f,3.86f);
            Part(ViCopper,111.53f,1.18f,113.44f,.52f,.31f,.39f);
            Part(ViIron,111.55f,1.34f,113.49f,.54f,.11f,.24f);
            Part(ViRim,111.52f,1.07f,111.52f,.79f,.08f,.57f);
            for(int i=0;i<5;i++)
            {
                float z=110.58f+i*.72f;
                Part(ViSkyIron,110.82f,1.72f,z,.20f,.80f,.68f);
                Part(i%2==0?ViCopper:ViSteel,110.99f,1.62f,z,.093f,.48f,.10f);
                Part(ViRim,111.04f,1.82f,z,.105f,.105f,.26f);
            }
            foreach(float z in new[]{111.22f,114.66f,117.0f})
            {
                Part(ViIron,120.91f,1.1f,z,.83f,2.2f,1.45f);
                Block("Tool Library / numbered component shelf",120.91f,1.1f,z,.83f,2.2f,1.45f);
                for(int tier=0;tier<3;tier++)
                {
                    float h=.32f+tier*.64f;
                    Part(ViCopper,120.56f,h,z,.15f,.084f,1.46f);
                    for(int bin=0;bin<3;bin++)
                    {
                        Part(bin==tier?ViVerdigris:ViRim,120.43f,h+.17f,z+(bin-1)*.44f,.23f,.29f,.35f);
                        Part(ViStone,120.29f,h+.18f,z+(bin-1)*.44f,.047f,.064f,.17f);
                    }
                }
            }
            for(int i=0;i<10;i++)
                Part(i%3==0?ViCopper:ViSteel,115.3f,.035f,106.2f+i*1.23f,1.55f,.028f,.105f);
            SolLight("Tool Library / work light",IronDockFloor+new Vector3(113.1f,ringY+3.1f,112.8f),
                new Color(1f,.65f,.41f),2.4f,8.0f,decorative:true);
        }

        void FurnishFoundryPumpHouse(SolvathMesh b)
        {
            void Part(int ink,float x,float h,float z,float w,float y,float d)
                => b.Box(ink,new Vector3(x,ringY+h,z),new Vector3(w,y,d),Quaternion.identity);
            // Keep both doors and the condenser-to-relief-gauge path free. The painted stripe is walkable.
            for(int i=0;i<11;i++)
                Part(i%2==0?ViSteel:ViCopper,85f,.043f,53f+i*1.41f,1.82f,.032f,.11f);
            Part(ViCopper,77.1f,.94f,65.45f,1.48f,.16f,3.18f);
            Part(ViIron,77.1f,.48f,65.45f,1.31f,.96f,3f);
            VeridiaCollider("Pump House / maintenance workbench",new Vector3(77.1f,ringY+.52f,65.45f),new Vector3(1.46f,1.04f,3.15f));
            Part(ViRim,77.24f,1.09f,66.24f,.62f,.12f,.49f);
            Part(ViSkyIron,77.30f,1.1f,64.87f,.51f,.14f,1.22f);
            foreach(float z in new[]{64.54f,64.84f,65.17f})
                Part(ViSteel,77.33f,1.21f,z,.36f,.11f,.11f);
            Part(ViIron,93.1f,.74f,68.1f,.94f,1.48f,1.72f);
            Part(ViCopper,93.1f,1.52f,68.1f,.98f,.09f,1.75f);
            Part(ViTeal,92.59f,1.04f,68.14f,.10f,.15f,.61f);
            VeridiaCollider("Pump House / emergency tools cabinet",new Vector3(93.1f,ringY+.74f,68.1f),new Vector3(.94f,1.48f,1.72f));
            for(int side=-1;side<=1;side+=2)
            {
                float x=85+side*5.9f;
                var intake=new Vector3(x,ringY+2.60f,60);
                b.Tube(ViCopper,ViRim,intake,intake+Vector3.back*4.6f,.32f,.32f,8);
                b.Tube(ViIron,ViCopper,intake+Vector3.back*4.6f,intake+new Vector3(0,-2.45f,-4.6f),.32f,.29f,8);
                Part(ViRim,x,.24f,55.38f,.83f,.48f,.78f);
                VeridiaCollider("Pump House / visible intake foot",new Vector3(x,ringY+.27f,55.38f),new Vector3(.82f,.54f,.78f));
            }
            SolLight("Pump House / relief station task light",IronDockFloor+new Vector3(90.0f,ringY+3.0f,66.4f),
                new Color(1f,.60f,.29f),2.5f,8.2f,decorative:true);
        }
    }
}
