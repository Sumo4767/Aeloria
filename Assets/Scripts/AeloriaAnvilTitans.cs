using UnityEngine;

namespace Aeloria {
 public sealed partial class AeloriaCampaign {
    sealed class Titan {
        public Adversary foe;
        public Transform head,left,right,footL,footR,regalia;
    }
    readonly Titan[] titans=new Titan[3];
    int form;
    static string AnvilName(int id)=>id==0?"Thorn King":id==1?"Furnace Maw":"Gilt Seraph";
    static void Plate(SolvathMesh m,Vector3 p,Vector3 r,int lower,int upper){
        int n=r.sqrMagnitude<.065f?5:r.sqrMagnitude<.42f?8:14;
        Vector3 V(int i,int j){
            float a=i*Mathf.PI/n,b=j*Mathf.PI/n;
            return p+Vector3.Scale(r,new Vector3(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Cos(a),Mathf.Sin(a)*Mathf.Sin(b)));
        }
        for(int i=0;i<n;i++)for(int j=0;j<2*n;j++){
            int tint=i+.5f>n*(.62f+.065f*Mathf.Cos(j*Mathf.PI*2/n))?lower:upper;
            var a=V(i,j);var b=V(i,j+1);var c=V(i+1,j+1);var d=V(i+1,j);
            if(i!=0)m.Face(tint,a,b,c);
            if(i!=n-1)m.Face(tint,a,c,d);
        }
    }
    Titan MakeTitan(int id){
        bool beast=id==1,angel=id==2;
        int shell=beast?WMoss:WChar,lip=beast?WPatina:angel?WBrass:WSlate;
        var root=WardPivot(anvilRoot,AnvilName(id),Vector3.zero);
        var rig=WardPivot(root,"Breath",Vector3.zero);
        Transform Part(string label,Vector3 pos,System.Action<SolvathMesh> sculpt){
            var t=WardPivot(rig,label,pos);WardRelicPiece(t,AnvilName(id)+label,sculpt);return t;
        }
        var t=new Titan();
        t.foe=new Adversary{root=root,rig=rig,type=id==2?71:70};
        t.foe.hurtAnchor=WardPivot(root,"Heart",Vector3.up*(beast?1.9f:2.15f));
        Part("Heart plates",Vector3.zero,m=>{
            if(beast){
                Plate(m,new Vector3(0,3,-2.6f),new Vector3(4.6f,3.2f,3.91f),WChar,WMoss);
                for(int j=0;j<7;j++)Plate(m,new Vector3(0,4.6f-j*.17f,-.46f-j*.8f),new Vector3(3.6f-j*.24f,2.48f,1.3f),WMoss,WPatina);
                return;
            }
            if(angel){
                Curve(m,WBasalt,new(0,4,0),new(0,6,-.5f),new(0,7.86f,0),.45f,.24f,.78f,16);
                for(int i=0;i<12;i++)Plate(m,new Vector3(0,4.14f+i*.252f,-.23f),new(.44f,.14f,.46f),WChar,WBrass);
                for(int s=-1;s<=1;s+=2){
                    Curve(m,WBrass,new(0,7.05f,0),new(s*1.7f,7.78f,0),new(s*2,7.1f,0),.34f,.32f,.48f);
                    Curve(m,WSlate,new(0,4.68f,0),new(s*.92f,4.62f,0),new(s*.94f,4.16f,0),.49f,.34f,.39f);
                    for(int i=0;i<5;i++)Curve(m,WBrass,new(s*.1f,6.03f+i*.29f,.38f),new(s*1.28f,5.94f+i*.31f,.67f),new(s*(.91f+i*.15f),6.55f+i*.23f,-.14f),.063f,.1f,.094f);
                }
                Shroud(m,new Vector3(0,8.26f,-.53f),2.94f,8.43f,2.44f,WCoal,WChar);
                Shroud(m,new Vector3(0,7.61f,-.8f),3.05f,7.93f,2.81f,WChar,WBasalt);
                for(int j=0;j<5;j++)Curve(m,j%2==0?WChar:WBasalt,new(-2.16f,7.6f+j*.13f,.23f),new(-.54f,6.21f+j*.26f,2.12f),new(1.98f,7.21f+j*.23f,.14f),.14f,.32f,.13f,14,15);
                return;
            }
            m.Tube(WChar,WSlate,Vector3.up*3.9f,Vector3.up*7,.54f,.79f,9);
            for(int i=0;i<7;i++){
                float y=4.55f+i*.41f,r=.76f+i*.126f;
                m.Tube(shell,lip,Vector3.up*y,Vector3.up*(y+.53f),r*.86f,r+.18f,10);
                m.Tube(WBasalt,angel?WHalo:WEdge,Vector3.up*(y+.47f),Vector3.up*(y+.53f),r+.18f,r+.19f,10);
            }
            for(int s=-1;s<=1;s+=2){
                Plate(m,new Vector3(.76f*s,7.22f,.52f),new Vector3(1.15f,.87f,1.13f),WChar,WBasalt);
                for(int i=0;i<6;i++)m.Tube(WChar,lip,new Vector3(.12f*s,7.4f-i*.39f,1.67f-i*.13f),
                    new Vector3((1.79f-i*.13f)*s,7.8f-i*.39f,.5f),.12f,.23f,5);
            }
            Plate(m,new Vector3(0,6.92f,1.62f),new Vector3(.19f,.53f,.19f),angel?WHot:WHem,WAmber);
            Shroud(m,new Vector3(0,4.88f,1.18f),1.09f,4.41f,-.1f,WCloth,WHem);
            for(int i=-6;i<=6;i++){
                float x=i*.21f;
                m.Quad(i%2==0?WCloth:angel?WChar:WHem,new(x,4.9f,.74f),new(x+.24f,4.87f,.74f),
                    new(x*1.63f+.3f,1.2f+.8f*Mathf.Sin(i*5),-.75f),new(x*1.63f,.54f+.37f*Mathf.Cos(i*3),-.98f));
            }
        });
        Part("Regalia of the lost",Vector3.zero,m=>{
            if(beast){
                // Plates overlap along the jaw and leave the throat clear.
                for(int i=0;i<25;i++){
                    float a=i*6.283185f/25;
                    var point=new Vector3(Mathf.Cos(a)*2.83f,3.17f+Mathf.Sin(a)*2.57f,2.01f);
                    Plate(m,point,new Vector3(.42f,.411f,.39f),WCloth,WHem);
                    for(int j=0;j<3;j++){
                        var toe=point+new Vector3(.093f*j-.09f,0,.24f);
                        Curve(m,WHem,toe,toe+Vector3.forward*.49f,toe+new Vector3(-Mathf.Cos(a)*.53f,-Mathf.Sin(a)*.54f,.67f+.1f*j),.124f,.106f,.017f,7,5);
                    }
                }
                return;
            }
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<(angel?0:5);j++){
                    var a=new Vector3(side*(.17f+j*.083f),7.8f-j*.28f,1.77f-.078f*j);
                    var b=new Vector3(side*(1.45f+j*.11f),8-j*.25f,1.01f);
                    m.Tube(WEdge,angel?WHalo:WSlate,a,b,.048f,.073f);
                    Plate(m,Vector3.Lerp(a,b,.29f),Vector3.one*.083f,WBrass,WMarrow);
                }
                if(!angel){
                    for(int j=0;j<8;j++){
                        var from=new Vector3(side*(.12f+j*.16f),4.93f,1.09f);
                        var end=from+new Vector3(side*(.22f+j*.064f),-3.9f+Mathf.Sin(j*2)*.71f,-.06f);
                        var offset=Vector3.right*side*.19f;
                        m.Quad(j%2==0?WHem:WCloth,from,from+offset,end+offset*1.29f,end);
                        m.Tube(WCloth,WHem,from,end,.036f,.022f);
                    }
                }else{
                    for(int j=0;j<6;j++){
                        var from=new Vector3(side*(.94f+.21f*j),7.98f,-.6f);
                        var mid=from+new Vector3(side*(1.46f+j*.34f),-1.23f-j*.41f,-1.31f);
                        var end=mid+new Vector3(side*(1.58f-.35f*j),-4.35f-j*.46f,-1.7f);
                        var seam=new Vector3(side*.23f,-1.55f,0);
                        var edge=mid+new Vector3(side*.89f,-1.81f,.68f);
                        var lower=end+new Vector3(side*.42f,Mathf.Sin(j*2.3f),-.4f);
                        m.Quad(j%2==0?WBasalt:WChar,from,from+seam,mid+seam,mid);
                        m.Quad(WChar,mid,mid+seam,edge+seam,edge);
                        m.Face(WCoal,edge,edge+seam,lower);
                        Curve(m,WBasalt,from,mid+Vector3.up*.3f,edge,.13f,.11f,.012f);
                    }
                }
            }
        });
        t.head=Part("Mask",beast?new(0,3.17f,1.17f):new(0,9.1f,.5f),m=>{
            if(beast){
                Plate(m,Vector3.zero,new Vector3(2.94f,2.79f,1.28f),WCloth,WHem);
                Plate(m,Vector3.forward*.57f,new Vector3(2.55f,2.29f,1.12f),WCoal,WCoal);
                for(int j=0;j<52;j++){
                    float a=j*6.283f/52;
                    var p=new Vector3((2.55f+.091f*Mathf.Sin(j*7))*Mathf.Cos(a),2.22f*Mathf.Sin(a),1.26f+.18f*Mathf.Cos(j*8));
                    Curve(m,WMarrow,p,p+Vector3.forward*1.24f,p*(.65f+.22f*Mathf.Sin(j*7))+Vector3.forward*1.91f,.112f,.078f,.005f,7);
                }
                for(int s=-1;s<=1;s+=2){
                    Plate(m,new Vector3(s*1.9f,2,-.04f),new Vector3(1.86f,1.65f,1.98f),WMoss,WPatina);
                    for(int j=0;j<35;j++){
                        float a=j*2.39996f,r=Mathf.Sqrt((j+.55f)/35);
                        var knot=new Vector3(s*(1.9f+1.74f*r*Mathf.Cos(a)),2+1.57f*r*Mathf.Sin(a),1.92f*Mathf.Sqrt(1-r*r));
                        Plate(m,knot,Vector3.one*(.08f+.077f*Mathf.Cos(j*1.76f)),WChar,WMoss);
                    }
                    for(int j=0;j<6;j++)DeathMask(m,new(s*(.25f+j*.34f),3.26f-.09f*j,1.27f),.35f);
                    for(int j=0;j<5;j++)DeathMask(m,new(s*(.19f+j*.32f),2.46f+.17f*Mathf.Sin(j*2),1.87f),.29f);
                    for(int j=0;j<4;j++)DeathMask(m,new(s*(.29f+j*.36f),2.93f,1.48f),.33f);
                    for(int j=0;j<11;j++)Plate(m,new(s*(1.58f+j*.125f),1.87f+.12f*Mathf.Cos(j*2),1.93f-j*.024f),Vector3.one*.074f,WCloth,WBrass);
                }
                return;
            }
            Plate(m,Vector3.zero,new(.69f,1.08f,.71f),WChar,angel?WHalo:WBasalt);
            m.Tube(WBrass,angel?WHot:WAmber,new Vector3(0,-.42f,.713f),new Vector3(0,.68f,.69f),.04f,.096f,5);
            m.Tube(WCloth,WAmber,new(-.42f,.09f,.65f),new(.42f,.09f,.65f),.053f,.053f);
            for(int i=angel?0:-4;i<=(angel?0:4);i++){
                var a=new Vector3(i*.156f,.39f,.18f);
                Curve(m,angel?WHalo:WChar,a,a+new Vector3(i*.19f,1,-.28f),a+new Vector3(i*.26f,2.99f-Mathf.Abs(i)*.49f,-.55f),.166f,.085f,.004f,8);
            }
            for(int j=0;j<3;j++)Plate(m,new(0,-.81f-j*.16f,.08f),new(1.34f+j*.26f,.38f,1.1f+j*.15f),WChar,WBasalt);
        });
        t.regalia=Part("Mantle",new(0,beast?3:8,-.9f),m=>{
            if(angel){
                Filigree(m,WHalo,new Vector3(0,1.1f,0),2.72f,.09f);
                for(int j=0;j<16;j++){
                    var d=Quaternion.Euler(0,0,j*22.5f)*Vector3.right;
                    m.Tube(WBrass,WHot,Vector3.up*.47f+d*2.26f,Vector3.up*.47f+d*(j%4==0?5.6f:2.99f),.14f,0);
                }
            }
            for(int j=-8;j<=8;j++){
                float x=.23f*j;
                if(beast)m.Tube(WMoss,WMarrow,new(x,2,-1),new(x*2,4.4f-Mathf.Abs(x),-3),.42f,0);
                else{
                    var a=new Vector3(x,0,0);var b=new Vector3(x*2,-3,-1.62f);
                    m.Quad(j%2==0?WChar:WBasalt,a,a+Vector3.right*.25f,b+Vector3.right*.5f,b);
                    m.Face(angel?WBasalt:WCloth,b,b+Vector3.right*.55f,new(x*3.2f,-7+Mathf.Cos(j*8),-3.45f));
                }
            }
        });
        for(int side=-1;side<=1;side+=2){
            int s=side;
            var arm=Part("Arm"+s,new(s*(beast?3.6f:2.1f),beast?4.46f:7.15f,0),m=>{
                float r=beast?1.61f:angel?.39f:.96f;
                Plate(m,Vector3.zero,new Vector3(r*1.09f,r*.93f,r),shell,lip);
                var elbow=new Vector3(s*(beast?1.8f:.62f),-2.24f,-.3f);
                var fist=new Vector3(s*(beast?1.56f:.49f),beast?-3.56f:-4.38f,beast?1.77f:.74f);
                Curve(m,shell,Vector3.zero,elbow*.45f+Vector3.forward*.43f,elbow,r*.77f,r*.81f,r*.42f,16);
                Plate(m,elbow,Vector3.one*r*.57f,shell,lip);
                var bow=(elbow+fist)*.5f+Vector3.right*s*.47f;
                Curve(m,shell,elbow,bow,fist,r*.43f,r*.53f,r*.29f,18);
                for(int j=0;j<5;j++){
                    float angle=(j-2)*.69f;
                    var v=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                    if(beast){
                        var kn=Vector3.Lerp(elbow,fist,.16f+j*.148f)+new Vector3(s*.22f,0,.1f);
                        Plate(m,kn,new Vector3(1.24f,.71f,1.13f)*(1-j*.09f),WMoss,WPatina);
                    }else{
                        Curve(m,angel?WBrass:WSlate,elbow+v*r*.4f,bow+v*r*.69f,fist+v*r*.22f,.07f,.079f,.038f,7);
                        Curve(m,angel?WBrass:WBasalt,v*r*.55f,v*r*.84f+elbow*.42f,elbow+v*r*.5f,.12f,.1f,.045f);
                    }
                }
                if(!angel)for(int j=0;j<42;j++){
                    float a=j*2.4f;
                    var axis=new Vector3(s*Mathf.Abs(Mathf.Cos(a)),.04f+(j%7)*.21f,Mathf.Sin(a)).normalized;
                    Curve(m,beast?WMoss:WBasalt,axis*r*.72f,axis*(r+.4f),axis*(r+.33f+(j%7)*.19f)+Vector3.up*.32f,.16f,.093f,.002f,6,4);
                }
                Plate(m,fist,new Vector3(.69f,.69f,.59f)*(angel?.74f:r),shell,lip);
                for(int j=-2;j<=2;j++){
                    var knuckle=fist+Vector3.right*(j*(beast?.42f:angel?.144f:.21f));
                    var curl=knuckle+new Vector3(0,beast?-.18f:-.63f,beast?1.02f:.31f);
                    var tip=curl+new Vector3(-s*.14f,-(beast?.63f:angel?.77f:.33f)+.09f*Mathf.Abs(j),beast?.63f:-.21f);
                    Curve(m,shell,knuckle,Vector3.Lerp(knuckle,curl,.56f)+Vector3.up*.15f,curl,r*.19f,r*.15f,r*.12f);
                    Curve(m,beast?WMarrow:angel?WHalo:WEdge,curl,curl+new Vector3(0,-.12f,.45f),tip,r*.13f,r*.093f,.003f);
                }
                if(!angel&&!beast)for(int j=0;j<5;j++){
                    var a=elbow+Vector3.up*j*.37f;
                    Curve(m,WChar,a,a+new Vector3(s*.96f,.44f,-.12f),a+new Vector3(s*1.58f,1.05f,-.5f),.23f,.115f,.002f);
                }
            });
            var leg=Part("Leg"+s,new(s*(beast?2.3f:.94f),4.31f,beast?-3:0),m=>{
                var knee=new Vector3(.31f*s,-2.18f,.59f);
                var toe=new Vector3(.52f*s,-4.12f,-.13f);
                float radius=beast?1.37f:angel?.38f:.72f;
                Curve(m,shell,Vector3.zero,knee*.42f+Vector3.right*s*.13f,knee,radius,radius*.94f,radius*.51f,14);
                Curve(m,shell,knee,Vector3.Lerp(knee,toe,.41f)+Vector3.back*.36f,toe,radius*.54f,radius*.85f,radius*.28f,14);
                Plate(m,knee,new Vector3(.9f,.95f,.91f)*radius,shell,lip);
                if(!angel)Plate(m,toe+Vector3.forward*.42f,new(.6f,.35f,1.16f),shell,WBasalt);
                for(int j=-1;j<=1;j++){
                    var a=knee+new Vector3(j*.41f,0,.74f)*radius;
                    Curve(m,angel?WBrass:lip,a,(knee+toe)*.5f+new Vector3(j*.28f,0,.43f)*radius,toe+new Vector3(j*.21f,-.11f,.21f),.1f,.081f,.01f);
                }
            });
            if(s<0){t.left=arm;t.footL=leg;}else{t.right=arm;t.footR=leg;}
        }
        if(angel){root.localScale=new Vector3(.255f,.354f,.255f);t.head.localScale=new Vector3(.75f,1,.84f);}
        if(beast){root.localScale=new Vector3(1.14f,1.21f,1.04f);t.head.localRotation=Quaternion.Euler(0,0,-6);}
        if(!beast&&!angel)root.localScale=new Vector3(.26f,.291f,.26f);
        if(!beast)t.foe.hurtAnchor.localPosition=Vector3.up*5.9f;
        t.foe.arm=t.right;t.foe.forelimb=t.left;
        return t;
    }
    void AnimateTitan(float wind,float hit,float stride){
        var t=titans[form];float a=combatClock;
        float walk=Mathf.Sin(a*5)*stride;
        t.footL.localRotation=Quaternion.Euler(walk*21,0,0);t.footR.localRotation=Quaternion.Euler(-walk*21,0,0);
        t.regalia.localRotation=Quaternion.Euler(5*Mathf.Sin(a*2),0,form==2?a*22:3*Mathf.Cos(a));
        t.head.localRotation=Quaternion.Euler(9*wind-17*hit,6*Mathf.Sin(a),-5*wind);
        t.left.localRotation=Quaternion.Euler(-walk*19-64*wind+35*hit,0,-12*wind);
        t.right.localRotation=Quaternion.Euler(walk*19-111*wind+38*hit,0,21*wind);
        t.foe.rig.localRotation=Quaternion.Euler(-7*wind+12*hit,wind*19-hit*16,0);
        t.foe.rig.localPosition=Vector3.up*(.084f*Mathf.Sin(2*a)+t.foe.hit*.51f+(form==2?.53f+.29f*Mathf.Sin(a):0));
    }
 }
}
