using UnityEngine;

namespace Aeloria
{
 public sealed partial class AeloriaCampaign
 {
    // The pixels are drawn from these animation joints, so the hollow-mask
    // silhouette and the relic keep their shape throughout real encounter poses.
    void BuildVaelenPilgrim(Adversary e)
    {
        if(e==null||!e.rig||FindVaelenJoint(e.rig,"Pilgrim / Cowl"))return;
        var rig=e.rig;
        EchoArtPivot(rig,"Pilgrim / Cowl",new Vector3(0,1.649f,-.018f));
        e.forelimb=EchoArtPivot(rig,"Pilgrim / Frayed mantle",new Vector3(-.037f,1.461f,-.088f));
        for(int side=-1;side<=1;side+=2){
            var hip=EchoArtPivot(rig,side>0?"Pilgrim / Right hip":"Pilgrim / Left hip",new Vector3(side*.158f,.913f,-.012f));
            var knee=EchoArtPivot(hip,"Pilgrim / Knee",Vector3.down*VaelenThigh);
            EchoArtPivot(knee,"Pilgrim / Ankle",Vector3.down*VaelenShin);
            var arm=EchoArtPivot(rig,side>0?"Pilgrim / Right shoulder":"Pilgrim / Left shoulder",new Vector3(side*.215f,1.443f,.005f));
            var elbow=EchoArtPivot(arm,"Pilgrim / Elbow",Vector3.down*.285f);
            var grip=EchoArtPivot(elbow,side>0?"Pilgrim / Grip":"Pilgrim / Palm",Vector3.down*.263f);
            if(side>0){
                e.arm=arm;
                var cross=EchoArtPivot(grip,"Vaelen / Cross reliquary",Vector3.zero);
                EchoArtPivot(cross,"Cross amber heart",new Vector3(0,.695f,.028f));
            }
        }
    }
 }
}
