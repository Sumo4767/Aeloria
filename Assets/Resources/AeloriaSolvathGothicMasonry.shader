Shader "Aeloria/SolvathGothicMasonry"
{
 Properties {
  _BaseColor("Stone pigment",Color)=(.30,.33,.39,1)
  _StoneMode("Dressed stone / cut trim / vault / roof / iron / window / glass / paving / bronze",Float)=0
  _GateOrigin("River Gate lantern origin",Vector)=(118,-1.55,617,0)
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Name "SolvathGothicMasonry"
   Tags { "LightMode"="SRPDefaultUnlit" }
   Cull Off ZWrite On ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

   CBUFFER_START(UnityPerMaterial)
   float4 _BaseColor;
   float4 _GateOrigin;
   float _StoneMode;
   CBUFFER_END

   struct VertexIn { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
   struct VertexOut { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

   VertexOut Vert(VertexIn input) {
     VertexOut o;
     o.world = TransformObjectToWorld(input.positionOS.xyz);
     o.positionCS = TransformWorldToHClip(o.world);
     o.normal = TransformObjectToWorldNormal(input.normalOS);
     return o;
   }

   float StoneHash(float2 p) {
     float3 h=frac(p.xyx*float3(.1031,.1030,.0973));
     h+=dot(h,h.yzx+33.33);
     return frac((h.x+h.y)*h.z);
   }

   float StoneNoise(float2 p) {
     float2 q=floor(p), u=frac(p);u=u*u*(3.0-2.0*u);
     return lerp(lerp(StoneHash(q),StoneHash(q+float2(1,0)),u.x),
                 lerp(StoneHash(q+float2(0,1)),StoneHash(q+1),u.x),u.y);
   }

   float GateLantern(float3 sampleAt,float3 origin,float range) {
     float3 delta=(sampleAt-origin)*float3(1.0,1.28,1.0);
     float fall=saturate(1-dot(delta,delta)/(range*range));
     return fall*fall;
   }

   float3 EngravedStone(float2 coord,float3 base,float gain,float mode,float rock,float rain,float glint) {
     // Rows have different offsets and an occasional shorter repair brick.
     // Chipped edges are painted on short, deliberately square ink clusters.
     float2 meters=mode>6.5?float2(1.64,1.23):mode>2.5?float2(.78,.46):mode>.5&&mode<1.5?float2(1.07,.49):float2(1.67,.72);
     float2 grid=coord/meters;
     float row=floor(grid.y), y=frac(grid.y);
     float x=grid.x+frac(row*.5)*.5+.31*StoneHash(float2(row,3.53));
     float col=floor(x), u=frac(x), tile=StoneHash(float2(col,row));
     float repaired=step(.73,tile);
     float seamX=min(min(u,1-u),lerp(.5,abs(u-(.36+.22*tile)),repaired));
     float chipped=smoothstep(.63,.89,rock);
     float hewn=StoneNoise(float2(coord.x*5.0,coord.y*1.8)+1.9);
     float jagged=.010+.018*chipped;
     float vertical=1-smoothstep(.018,.032,seamX+hewn*.022-jagged);
     float horizontal=1-smoothstep(.028,.060,min(y,1-y)+hewn*.028-jagged);
     float joint=max(vertical,horizontal);
     float bevel=smoothstep(.058,.084,y)*(1-smoothstep(.112,.175,y))*(1-.70*joint);
     float brokenTop=smoothstep(.80,.92,y)*(1-.57*joint);
     float tileValue=floor(tile*4.99)/4.0;
     float grain=floor((rock*.70+hewn*.30)*6.99)/6.0;
     float3 course=base*(.68+tileValue*.33+grain*.28);
     // Near-black saturated mortar, cool slate faces, thin silver chips.
     float3 mortar=base*.34+float3(.004,.006,.010);
     course=lerp(course,mortar,joint*.89*gain);
     course*=1-brokenTop*.13*gain;
     course+=base*(bevel*.20+chipped*.087)*gain;
     course=lerp(course,course*float3(.63,.70,.79)+float3(.004,.008,.013),rain*.39);
     course+=glint*base*float3(.18,.22,.27)*(1-joint*.92)*gain;
     return course;
   }

   half4 Frag(VertexOut input):SV_Target {
     float3 w=input.world;
     float3 toLens=GetCameraPositionWS()-w;
     float distanceToLens=max(.01,length(toLens));
     float3 look=toLens/distanceToLens;
     float3 norm=normalize(input.normal);
     norm*=dot(look,norm)>=0?1.0:-1.0;
     float3 facing=abs(norm);
     // World-aligned vertical courses continue across coplanar mesh pieces.
     // Almost-horizontal surfaces get their own fine, hard stone paving grain.
     float2 wall=facing.x>facing.z?w.zy:w.xy;
     float2 uv=facing.y>.78?w.xz:wall;
     if(_StoneMode>2.5&&_StoneMode<3.5) uv=float2(wall.x,w.y*.65+(facing.x>facing.z?w.x:w.z)*.35);
     uv=uv-_GateOrigin.xz*float2(.17,.014);
     float2 paint=(floor(uv*12.0)+.45)/12.0;
     float fold=StoneNoise(paint*.43+float2(3.5,5.63));
     float granule=StoneNoise(paint*3.8+float2(2.31,9.8));
     float speck=StoneHash(floor(paint*12));
     float rock=granule*.57+fold*.27+speck*.16;
     float rain=smoothstep(.47,.74,StoneNoise(paint*float2(1.17,.16)+fold*.93));
     float drip=smoothstep(.68,.86,StoneNoise(paint*float2(3.38,.36)+7.66))*rain;
     float damp=smoothstep(.32,.70,fold*.81+drip*.19);
     float glint=step(.78,granule)*damp;
     float gain=1-smoothstep(73,158,distanceToLens);
     float3 base=_BaseColor.rgb;
     float3 color=EngravedStone(paint,base,gain,_StoneMode,rock,rain,glint);
     float height=w.y-_GateOrigin.y;
     float low=1-smoothstep(.3,7.6,height);
     float moss=damp*low*smoothstep(.46,.69,StoneNoise(paint*.71+float2(16.43,3.7)))*(.40+.60*step(.44,rock));
     float soot=drip*.65+smoothstep(.70,.88,fold)*.24;
     float rake=saturate(dot(norm,normalize(float3(-.54,.43,-.72))));
     float crown=max(0,norm.y);

     if(_StoneMode<3.5 || (_StoneMode>6.5 && _StoneMode<7.5)) {
       color=lerp(color,color*float3(.71,.82,.83)+float3(.008,.014,.012),moss*.54*(.7+.3*facing.y));
       color*=1-soot*lerp(.18,.34,1-crown);
       if(_StoneMode>1.5&&_StoneMode<2.5) color*=.69+.17*rake;
       else color*=.71+.17*rake+.18*crown;
       if(_StoneMode>2.5&&_StoneMode<3.5) {
          float verdigris=damp*smoothstep(.57,.84,fold*.69+granule*.31);
          color=lerp(color,color*.65+float3(.008,.019,.020),verdigris*.75);
       }
     } else if(_StoneMode<4.5) {
       float grooves=StoneNoise(paint*float2(6.5,.39));
       color=base*(.51+.37*floor(grooves*5.99)/5.0+.23*rock);
       color+=base*.11*step(.76,granule);
     } else if(_StoneMode<5.5) {
       color=base*(.47+.31*rock)*(1-.46*rain);
     } else if(_StoneMode<6.5) {
       // Low amber behind lead: stained panes, never a flat yellow rectangle.
       float tint=floor((rock*.7+fold*.3)*5.99)/5.0;
       color=lerp(base*float3(.67,.54,.45),base*float3(1.12,.99,.84),tint);
       color+=float3(.043,.019,.006)*step(.67,granule);
     } else {
       float patina=smoothstep(.42,.75,fold*.52+granule*.48);
       color=lerp(base*(.66+.32*rock),base*.44+float3(.011,.029,.023),patina*.77);
       color+=base*.17*rake*(.65+.35*rock);
     }

     float3 gate=_GateOrigin.xyz;
     float lamps=GateLantern(w,gate+float3(-6.23,2.04,-4.20),6.6);
     lamps+=GateLantern(w,gate+float3(6.23,2.04,-4.20),6.6);
     lamps+=GateLantern(w,gate+float3(7.75,1.53,20.30),4.2)*.75;
     lamps=floor(saturate(lamps)*12+.45)/12;
     if(_StoneMode<4.5 || _StoneMode>6.5)
       color+=float3(.142,.055,.017)*lamps*(.59+.41*rock);
     // The sky gives upper edges cool silver; warm glints are localized to lanterns.
     if(_StoneMode<3.5)
       color+=float3(.010,.016,.023)*(.18+.52*rake+.38*crown)*(1-soot*.66);
     float airNoise=StoneNoise(w.xz*.016+3.0);
     float3 mist=lerp(float3(.046,.091,.122),float3(.100,.139,.156),airNoise);
     mist=lerp(mist,float3(.141,.166,.185),smoothstep(26.0,91.0,height)*.48);
     float fog=smoothstep(40.0,293.0,distanceToLens);
     color=lerp(color,mist,fog*(_StoneMode>5.5&&_StoneMode<6.5?.68:.96));
     return half4(max(color,0),1);
   }
   ENDHLSL
  }
 }
}
