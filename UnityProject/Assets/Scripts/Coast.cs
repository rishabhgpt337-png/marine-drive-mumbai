using System.Collections.Generic;
using UnityEngine;

// Geographical line data © OpenStreetMap contributors (ODbL 1.0), see GIS/.
public static class Coast {
 static readonly Vector3[] p = {
 // ROUTE BEGIN
new Vector3(0.000f,0,0.000f),
new Vector3(10.119f,0,12.393f),
new Vector3(20.240f,0,24.786f),
new Vector3(30.363f,0,37.176f),
new Vector3(40.493f,0,49.561f),
new Vector3(50.633f,0,61.938f),
new Vector3(60.785f,0,74.305f),
new Vector3(70.949f,0,86.661f),
new Vector3(81.124f,0,99.009f),
new Vector3(91.306f,0,111.351f),
new Vector3(101.491f,0,123.691f),
new Vector3(111.677f,0,136.029f),
new Vector3(121.864f,0,148.368f),
new Vector3(132.051f,0,160.706f),
new Vector3(142.236f,0,173.045f),
new Vector3(152.415f,0,185.390f),
new Vector3(162.568f,0,197.756f),
new Vector3(172.655f,0,210.175f),
new Vector3(182.612f,0,222.700f),
new Vector3(192.365f,0,235.384f),
new Vector3(201.862f,0,248.260f),
new Vector3(211.106f,0,261.320f),
new Vector3(220.150f,0,274.518f),
new Vector3(229.070f,0,287.801f),
new Vector3(237.926f,0,301.127f),
new Vector3(246.742f,0,314.479f),
new Vector3(255.505f,0,327.866f),
new Vector3(264.171f,0,341.316f),
new Vector3(272.689f,0,354.860f),
new Vector3(281.023f,0,368.518f),
new Vector3(289.177f,0,382.284f),
new Vector3(297.185f,0,396.136f),
new Vector3(305.090f,0,410.046f),
new Vector3(312.920f,0,424.000f),
new Vector3(320.672f,0,437.996f),
new Vector3(328.327f,0,452.046f),
new Vector3(335.864f,0,466.160f),
new Vector3(343.267f,0,480.344f),
new Vector3(350.529f,0,494.601f),
new Vector3(357.640f,0,508.934f),
new Vector3(364.599f,0,523.341f),
new Vector3(371.418f,0,537.816f),
new Vector3(378.121f,0,552.344f),
new Vector3(384.735f,0,566.913f),
new Vector3(391.274f,0,581.516f),
new Vector3(397.737f,0,596.152f),
new Vector3(404.106f,0,610.830f),
new Vector3(410.346f,0,625.563f),
new Vector3(416.416f,0,640.367f),
new Vector3(422.277f,0,655.254f),
new Vector3(427.911f,0,670.229f),
new Vector3(433.314f,0,685.289f),
new Vector3(438.493f,0,700.428f),
new Vector3(443.459f,0,715.638f),
new Vector3(448.231f,0,730.909f),
new Vector3(452.842f,0,746.230f),
new Vector3(457.328f,0,761.588f),
new Vector3(461.705f,0,776.978f),
new Vector3(465.969f,0,792.399f),
new Vector3(470.105f,0,807.855f),
new Vector3(474.111f,0,823.346f),
new Vector3(477.997f,0,838.867f),
new Vector3(481.787f,0,854.411f),
new Vector3(485.496f,0,869.975f),
new Vector3(489.119f,0,885.560f),
new Vector3(492.639f,0,901.168f),
new Vector3(496.036f,0,916.803f),
new Vector3(499.303f,0,932.466f),
new Vector3(502.435f,0,948.156f),
new Vector3(505.414f,0,963.876f),
new Vector3(508.201f,0,979.631f),
new Vector3(510.753f,0,995.426f),
new Vector3(513.056f,0,1011.259f),
new Vector3(515.141f,0,1027.123f),
new Vector3(517.072f,0,1043.006f),
new Vector3(518.917f,0,1058.899f),
new Vector3(520.723f,0,1074.797f),
new Vector3(522.515f,0,1090.696f),
new Vector3(524.303f,0,1106.596f),
new Vector3(526.081f,0,1122.497f),
new Vector3(527.827f,0,1138.401f),
new Vector3(529.489f,0,1154.315f),
new Vector3(530.981f,0,1170.245f),
new Vector3(532.205f,0,1186.197f),
new Vector3(533.089f,0,1202.172f),
new Vector3(533.626f,0,1218.163f),
new Vector3(533.883f,0,1234.160f),
new Vector3(533.958f,0,1250.160f),
new Vector3(533.942f,0,1266.160f),
new Vector3(533.891f,0,1282.160f),
new Vector3(533.821f,0,1298.160f),
new Vector3(533.718f,0,1314.160f),
new Vector3(533.546f,0,1330.159f),
new Vector3(533.250f,0,1346.156f),
new Vector3(532.776f,0,1362.149f),
new Vector3(532.083f,0,1378.133f),
new Vector3(531.152f,0,1394.106f),
new Vector3(529.993f,0,1410.064f),
new Vector3(528.631f,0,1426.005f),
new Vector3(527.095f,0,1441.931f),
new Vector3(525.397f,0,1457.841f),
new Vector3(523.524f,0,1473.731f),
new Vector3(521.449f,0,1489.595f),
new Vector3(519.155f,0,1505.429f),
new Vector3(516.656f,0,1521.233f),
new Vector3(513.985f,0,1537.008f),
new Vector3(511.175f,0,1552.760f),
new Vector3(508.242f,0,1568.488f),
new Vector3(505.196f,0,1584.195f),
new Vector3(502.050f,0,1599.883f),
new Vector3(498.829f,0,1615.555f),
new Vector3(495.548f,0,1631.216f),
new Vector3(492.208f,0,1646.863f),
new Vector3(488.785f,0,1662.493f),
new Vector3(485.250f,0,1678.097f),
new Vector3(481.582f,0,1693.671f),
new Vector3(477.776f,0,1709.211f),
new Vector3(473.836f,0,1724.719f),
new Vector3(469.744f,0,1740.186f),
new Vector3(465.458f,0,1755.601f),
new Vector3(460.924f,0,1770.945f),
new Vector3(456.102f,0,1786.200f),
new Vector3(450.995f,0,1801.363f),
new Vector3(445.651f,0,1816.444f),
new Vector3(440.147f,0,1831.467f),
new Vector3(434.562f,0,1846.460f),
new Vector3(428.948f,0,1861.443f),
new Vector3(423.309f,0,1876.417f),
new Vector3(417.604f,0,1891.365f),
new Vector3(411.772f,0,1906.264f),
new Vector3(405.762f,0,1921.092f),
new Vector3(399.560f,0,1935.841f),
new Vector3(393.190f,0,1950.518f),
new Vector3(386.693f,0,1965.139f),
new Vector3(380.108f,0,1979.721f),
new Vector3(373.459f,0,1994.274f),
new Vector3(366.754f,0,2008.802f),
new Vector3(359.989f,0,2023.301f),
new Vector3(353.157f,0,2037.769f),
new Vector3(346.257f,0,2052.205f),
new Vector3(339.311f,0,2066.618f),
new Vector3(332.364f,0,2081.031f),
new Vector3(325.445f,0,2095.458f),
new Vector3(318.519f,0,2109.881f),
new Vector3(311.470f,0,2124.244f),
new Vector3(304.153f,0,2138.473f),
new Vector3(296.482f,0,2152.512f),
new Vector3(288.466f,0,2166.359f),
new Vector3(280.195f,0,2180.054f),
new Vector3(271.773f,0,2193.658f),
new Vector3(263.281f,0,2207.219f),
new Vector3(254.763f,0,2220.762f),
new Vector3(246.227f,0,2234.296f),
new Vector3(237.664f,0,2247.811f),
new Vector3(229.049f,0,2261.293f),
new Vector3(220.349f,0,2274.722f),
new Vector3(211.539f,0,2288.078f),
new Vector3(202.605f,0,2301.351f),
new Vector3(193.545f,0,2314.538f),
new Vector3(184.368f,0,2327.644f),
new Vector3(175.091f,0,2340.680f),
new Vector3(165.744f,0,2353.667f),
new Vector3(156.366f,0,2366.629f),
new Vector3(146.990f,0,2379.595f),
new Vector3(137.643f,0,2392.581f),
new Vector3(128.331f,0,2405.591f),
new Vector3(119.048f,0,2418.624f),
new Vector3(109.788f,0,2431.672f),
new Vector3(100.546f,0,2444.732f),
new Vector3(91.322f,0,2457.806f),
new Vector3(82.119f,0,2470.894f),
new Vector3(72.934f,0,2483.995f),
new Vector3(63.755f,0,2497.100f),
new Vector3(54.551f,0,2510.188f),
new Vector3(45.279f,0,2523.227f),
new Vector3(35.886f,0,2536.180f),
new Vector3(26.329f,0,2549.012f),
new Vector3(16.597f,0,2561.711f),
new Vector3(6.704f,0,2574.286f),
new Vector3(-3.313f,0,2586.762f),
new Vector3(-13.421f,0,2599.164f),
new Vector3(-23.594f,0,2611.514f),
new Vector3(-33.812f,0,2623.826f),
new Vector3(-44.059f,0,2636.114f),
new Vector3(-54.324f,0,2648.388f),
new Vector3(-64.596f,0,2660.654f),
new Vector3(-74.873f,0,2672.918f),
new Vector3(-85.153f,0,2685.178f),
new Vector3(-95.443f,0,2697.430f),
new Vector3(-105.752f,0,2709.667f),
new Vector3(-116.092f,0,2721.877f),
new Vector3(-126.471f,0,2734.053f),
new Vector3(-136.893f,0,2746.193f),
new Vector3(-147.354f,0,2758.300f),
new Vector3(-157.846f,0,2770.379f),
new Vector3(-168.367f,0,2782.434f),
new Vector3(-178.917f,0,2794.463f),
new Vector3(-189.497f,0,2806.466f),
new Vector3(-200.105f,0,2818.444f),
new Vector3(-210.733f,0,2830.404f),
new Vector3(-221.374f,0,2842.352f),
new Vector3(-232.019f,0,2854.297f),
new Vector3(-242.660f,0,2866.246f),
new Vector3(-253.288f,0,2878.206f),
new Vector3(-263.896f,0,2890.184f),
new Vector3(-274.476f,0,2902.187f),
new Vector3(-285.023f,0,2914.218f),
new Vector3(-295.525f,0,2926.289f),
new Vector3(-305.959f,0,2938.419f),
new Vector3(-316.288f,0,2950.638f),
new Vector3(-326.477f,0,2962.974f),
new Vector3(-336.501f,0,2975.444f),
new Vector3(-346.348f,0,2988.055f),
new Vector3(-356.018f,0,3000.801f),
new Vector3(-365.537f,0,3013.662f),
new Vector3(-374.979f,0,3026.579f),
new Vector3(-384.486f,0,3039.447f),
new Vector3(-394.246f,0,3052.124f),
new Vector3(-404.429f,0,3064.462f),
new Vector3(-415.135f,0,3076.347f),
new Vector3(-426.371f,0,3087.732f),
new Vector3(-438.076f,0,3098.636f),
new Vector3(-450.161f,0,3109.118f),
new Vector3(-462.541f,0,3119.252f),
new Vector3(-475.142f,0,3129.111f),
new Vector3(-487.902f,0,3138.764f),
new Vector3(-500.767f,0,3148.276f),
new Vector3(-513.706f,0,3157.687f),
new Vector3(-526.715f,0,3167.002f),
new Vector3(-539.821f,0,3176.180f),
new Vector3(-553.074f,0,3185.143f),
new Vector3(-566.529f,0,3193.798f),
new Vector3(-580.225f,0,3202.065f),
new Vector3(-594.172f,0,3209.904f),
new Vector3(-608.351f,0,3217.312f),
new Vector3(-622.733f,0,3224.321f),
new Vector3(-637.280f,0,3230.981f),
new Vector3(-651.955f,0,3237.353f),
new Vector3(-666.727f,0,3243.499f),
new Vector3(-681.568f,0,3249.478f),
new Vector3(-696.451f,0,3255.351f),
// ROUTE END
 };
 public static float Length => (p.Length-1)*16;
 static Vector3 Base(float s) {
  int i=Mathf.Clamp(Mathf.FloorToInt(s/16),0,p.Length-2);
  return Vector3.LerpUnclamped(p[i],p[i+1],s/16-i);
 }
 static Vector3 Front(float s)=>(Base(s+8)-Base(s-8)).normalized;
 public static Quaternion Rot(float s)=>Quaternion.LookRotation(Front(s));
 public static Vector3 At(float s,float x=0)=>Base(s)+Vector3.Cross(Vector3.up,Front(s))*x;
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static readonly Vector3 U=Vector3.up;
 static readonly Vector3 R=Vector3.right;
 static readonly Vector3 F=Vector3.forward;
 static Vector3 P(float s,float x,float y)=>At(s,x)+U*y;

 // One mesh per material per block. Surface quads and props share the same buffers.
 class Buffer {
  public List<Vector3> verts=new List<Vector3>();
  List<Vector2> uv=new List<Vector2>();
  List<int> idx=new List<int>();
  public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d) {
   int n=verts.Count;
   verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
   float h=(b-a).magnitude,w=(d-a).magnitude;
   uv.Add(Vector2.zero);uv.Add(new Vector2(0,h));uv.Add(new Vector2(w,h));uv.Add(new Vector2(w,0));
   idx.Add(n);idx.Add(n+1);idx.Add(n+2);
   if(c!=d){idx.Add(n);idx.Add(n+2);idx.Add(n+3);}
  }
  public Mesh Bake() {
   Mesh m=new Mesh {name="Coastal geometry"};
   if(verts.Count>65534)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
   m.SetVertices(verts);m.SetUVs(0,uv);m.SetTriangles(idx,0);
   m.RecalculateNormals();m.RecalculateTangents();
   return m;
  }
 }
 static Dictionary<Material,Buffer> surfaces=new Dictionary<Material,Buffer>();
 static Buffer B(Material m) {
  if(!surfaces.TryGetValue(m,out var buf))surfaces.Add(m,buf=new Buffer());
  return buf;
 }
 static Buffer M(string hex)=>B(G.M(hex));
 static void Strip(Buffer buf,float s,float t,float x,float z,float y,float y2) {
  buf.Quad(P(s,x,y),P(t,x,y),P(t,z,y2),P(s,z,y2));
 }
 static void Strip(Buffer buf,float s,float t,float x,float z,float y)=>Strip(buf,s,t,x,z,y,y);
 static Transform chunk;
 static void Collider(Vector3 center,Quaternion q,Vector3 size){
  Transform c=G.Node(chunk,center);
  c.rotation=q;
  c.gameObject.AddComponent<BoxCollider>().size=size;
 }
 static void Box(Buffer buf,Vector3 center,Quaternion q,float w,float h,float l,bool solid=false) {
  Vector3 a=q*R*(w*.5f),b=q*U*(h*.5f),c=q*F*(l*.5f);
  if(solid)Collider(center,q,V(w,h,l));
  for(int i=0;i<3;i++){
   buf.Quad(center-a-b-c,center-a+b-c,center+a+b-c,center+a-b-c);
   buf.Quad(center+a-b+c,center+a+b+c,center-a+b+c,center-a-b+c);
   Vector3 tmp=a;a=b;b=c;c=tmp;
  }
 }
 static void Tube(Buffer buf,Vector3 a,Vector3 b,float r,float end,int n=6,bool bevelCap=false){
  Vector3 axis=(b-a).normalized;
  Vector3 x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?F:U).normalized,z=Vector3.Cross(x,axis);
  Vector3 last=x;
  Vector3 tip=bevelCap?Vector3.Lerp(a,b,.93f):b;
  float tipR=bevelCap?end*.86f:end;
  for(int i=1;i<=n;i++){
   float angle=i*Mathf.PI*2/n;
   Vector3 next=x*Mathf.Cos(angle)+z*Mathf.Sin(angle);
   buf.Quad(a+last*r,tip+last*end,tip+next*end,a+next*r);
   if(bevelCap){
    buf.Quad(tip+last*end,b+last*tipR,b+next*tipR,tip+next*end);
    buf.Quad(b,b+next*tipR,b+last*tipR,b+last*tipR);
   }else{
    buf.Quad(b,b+next*end,b+last*end,b+last*end);
   }
   last=next;
  }
 }
 static System.Random rand;
 static float Range(float a,float b)=>a+(b-a)*(float)rand.NextDouble();
 static void Palm(float s,float x) {
  Vector3 root=At(s,x), top=root+V(Range(-1.1f,1.1f),Range(6.8f,10.4f),Range(-1.1f,1.1f));
  Vector3 bend1=Vector3.Lerp(root,top,.35f)+R*.18f;
  Vector3 bend2=Vector3.Lerp(root,top,.70f)+R*.24f;
  Tube(M("6E5540"),root,bend1,.25f,.19f,7);
  Tube(M("79624D"),bend1,bend2,.19f,.16f,7);
  Tube(M("79624D"),bend2,top,.16f,.13f,7);
  Collider((root+bend2)*.5f,Quaternion.FromToRotation(U,bend2-root),V(.34f,(bend2-root).magnitude,.34f));
  int fronds=s<768?18:14;
  for(int j=0;j<fronds;j++){
   float a=j*(Mathf.PI*2f/fronds)+s*.7f;
   Vector3 f=V(Mathf.Sin(a),0,Mathf.Cos(a)),right=Vector3.Cross(U,f);
   float lift=Range(1.0f,3.6f),span=Range(2.3f,3.8f);
   Buffer leaf=M(j%3==0?"698046":j%3==1?"415F35":"334D2D");
   Vector3 last=top;
   for(int k=1;k<=7;k++){
    float t=k/7f;
    Vector3 next=top+f*(span*t)+U*(lift*t-3*t*t);
    float width=.43f*Mathf.Sin(t*2.95f);
    for(int sign=-1;sign<=1;sign+=2){
     Vector3 flap=right*sign*width+f*.34f-U*.18f;
     Vector3 edgeA=last+flap,edgeB=next+flap*.86f;
     leaf.Quad(last,edgeA,edgeB,next);
     leaf.Quad(next,edgeB,edgeA,last);
    }
    last=next;
   }
  }
 }
 static void Lamp(float s){
  Vector3 bottom=At(s,-10.7f),top=bottom+U*8.2f,f=Rot(s)*R;
  Buffer metal=M("42454A");
  Tube(metal,bottom,top,.095f,.047f,7);
  Tube(metal,bottom,bottom+.7f*U,.18f,.12f,7);
  Collider(bottom+U*2,Quaternion.identity,V(.2f,4,.2f));
  for(int sign=-1;sign<=1;sign+=2){
   Vector3 mid=top+U*.55f+sign*f*.95f;
   Vector3 tip=top+U*.82f+sign*f*1.85f;
   Tube(metal,top,mid,.052f,.045f,6);
   Tube(metal,mid,tip,.045f,.038f,6);
   Box(metal,tip,Rot(s),1.12f,.11f,.48f);
   Box(B(G.Glow("FFD48B")),tip-U*.14f,Rot(s),.96f,.21f,.43f);
  }
 }
 static void Seat(float s){
  Quaternion q=Rot(s);Vector3 b=At(s,-19),right=q*R,f=q*F;
  Buffer concrete=M("9A9084"),wood=M("814B2B"),steel=M("42454A");
  for(int j=-1;j<=1;j+=2){
   Box(concrete,b+f*(.82f*j)+U*.21f,q,.55f,.42f,.13f);
   Box(concrete,b+f*(1.05f*j)+U*.48f,q,.62f,.32f,.09f); // Art Deco stone armrest
  }
  for(int j=-2;j<=2;j++)Box(wood,b+U*.45f+right*(j*.118f),q,.103f,.067f,2.2f);
  for(int j=0;j<3;j++)Box(wood,b+U*(.57f+j*.12f)+right*.282f,q,.064f,.105f,2.2f);
  Box(steel,b+U*.43f,q,.08f,.05f,2.1f);
  Collider(b+U*.24f,q,V(.56f,.48f,2.2f));
 }
 static readonly Vector3[] arms={V(1,1,1),V(-1,-1,1),V(1,-1,-1),V(-1,1,-1)};
 static void Pod(float s,float x,bool detailed){
  Vector3 a=P(s,x,Range(-.72f,-.25f)+(x+23)*.155f);
  Quaternion q=Quaternion.Euler(Range(0,360),Range(0,360),Range(0,360));
  Buffer cement=M(rand.Next(3)==1?"625F59":x<-26?"494D4D":"807E77");
  float scale=Range(.82f,1.18f);
  int sides=detailed?8:6;
  foreach(var arm in arms)Tube(cement,a,a+q*arm*(.68f*scale),.5f*scale,.295f*scale,sides,detailed);
 }
 static void Segment(float s,Buffer collision) {
  Buffer road=M("45464A"), paint=M("DBD9CA"), flag=M("B6A995"), grout=M("877F72"), curb=M("D19D40"), dark=M("2F3233");
  Strip(collision,s,s+4,-22,80,0);
  Strip(road,s,s+4,-10,80,0);
  Strip(flag,s,s+4,-22,-10,0);
  for(int k=1;k<12;k+=2)Strip(grout,s,s+4,k-22,k-21.97f,.007f);
  for(int k=0;k<4;k++)Strip(grout,s+k,s+k+.024f,-22,-10,.007f);
  Strip(curb,s,s+4,-10,-9.8f,.014f);
  for(int side=-1;side<=1;side+=2){
   for(int lane=1;lane<=2;lane++) {
    float x=side*(lane*3.15f+.35f);
    if(s%8==0&&s%144>8&&s%144<132)Strip(paint,s,s+3,x-.067f,x+.067f,.017f);
   }
   if(s%144>4&&s%144<136)Strip(paint,s,s+4,side*9.56f-.06f,side*9.56f+.06f,.018f);
  }
  Quaternion q=Rot(s+2);
  if(s%144>=12&&s%144<132){
   Box(s%8==0?curb:dark,P(s+2,0,.137f),q,.54f,.274f,4.015f,true);
   if(s%8==0)Box(paint,P(s+2,0,.286f),q,.32f,.025f,.1f);
  }
  if(s%144==8){
   for(int k=-9;k<=9;k++)Strip(paint,s,s+2.8f,k-.24f,k+.24f,.018f);
  }
  if(s%24==0)Lamp(s+3);
  if(s%32==0)Palm(s+10,-11.55f);
  if(s%60==0&&s>0)Seat(s);
  if(s%48==0&&s<3104){
   // Art Deco promenade coping pillar along seawall
   Box(grout,P(s+2,-21.9f,.55f),q,.68f,.30f,.68f);
   Box(flag,P(s+2,-21.9f,.74f),q,.76f,.09f,.76f);
  }
  if(s<3104){
   Box(grout,P(s+2,-22,-.87f),q,.53f,2.5f,4.09f,true);
   Box(flag,P(s+2,-22,.406f),q,.61f,.115f,4.08f);
   bool det=s<768;
   for(float x=-23;x>-29;x-=1.75f)for(int j=0;j<2;j++)Pod(s+j*2+Range(0,1),x+Range(-.43f,.43f),det);
  }else{
   foreach(var surf in new[]{M("C8AC7B"),collision}){
    Strip(surf,s,s+4,-70,-22,-.68f,0);
    Strip(surf,s,s+4,-97,-70,-2.15f,-.68f);
   }
   if(s%48==0)Palm(s+10,-29);
  }
 }
 static readonly List<(float s,GameObject go)> chunks=new List<(float,GameObject)>();
 public static void Stream(Vector3 view){
  for(int i=0;i<chunks.Count;i++){
   float s=chunks[i].s+64f;
   bool show=(At(s,0)-view).sqrMagnitude<900f*900f;
   if(chunks[i].go && chunks[i].go.activeSelf!=show)chunks[i].go.SetActive(show);
  }
 }
 public static void Build(){
  chunks.Clear();
  rand=new System.Random(2327);
  for(int block=0;block<Length;block+=128){
   chunk=G.Node(null,Vector3.zero);
   chunk.name="Queen's Necklace "+block;
   chunks.Add((block,chunk.gameObject));
   Buffer collision=new Buffer();
   for(int j=block;j<Mathf.Min(block+128,Length);j+=4)Segment(j,collision);
   if(block==0||block+128>=Length){
    float s=block==0?.7f:Length-.7f;
    for(int i=-20;i<80;i+=4)Box(i%8==0?M("D19D40"):M("2F3233"),P(s,i,.51f),Rot(s),4.01f,1.02f,.75f,true);
   }
   chunk.gameObject.AddComponent<MeshCollider>().sharedMesh=collision.Bake();
   foreach(var pair in surfaces){
    if(pair.Value.verts.Count==0)continue;
    var child=G.Node(chunk,Vector3.zero).gameObject;
    var mesh=pair.Value.Bake();
    child.AddComponent<MeshFilter>().sharedMesh=mesh;
    child.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
    mesh.UploadMeshData(true);
   }
   surfaces.Clear();
  }
 }
}
