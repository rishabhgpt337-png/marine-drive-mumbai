using System.Collections.Generic;
using UnityEngine;
using Rng = System.Random;

// Local x points inland, local z follows the boulevard. Atlas tiles 64+ are shop signs.
public class City : MonoBehaviour {
    Material mat;
    Rng dice = new Rng(1911);
    int Pick(int lo, int hi) => dice.Next(lo,hi);
    class Geometry {
        readonly List<Vector3> v = new();
        readonly List<Vector2> uv = new();
        readonly List<int> tri = new();
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int tile){
            int k=v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            tri.Add(k); tri.Add(k+1); tri.Add(k+2); tri.Add(k); tri.Add(k+2); tri.Add(k+3);
            bool sign = tile>=64;
            float x = sign ? (tile%2)*512 : (tile%16)*64;
            float y = sign ? (tile-64)/2*64 : 512+(tile/16)*64;
            float u = (x+4)/1024, w=(x+(sign ? 508:60))/1024;
            float t=1-(y+4)/1024, s=1-(y+60)/1024;
            uv.Add(new(u,s)); uv.Add(new(u,t)); uv.Add(new(w,t)); uv.Add(new(w,s));
        }
        public void Box(int tile,float x,float y,float z,float sx,float sy,float sz,float angle=0,bool front=false){
            Vector3 p = new(x,y,z);
            Quaternion q = Quaternion.Euler(0,angle,0);
            Vector3 l=q*Vector3.left*(sx*.5f),u=Vector3.up*(sy*.5f),f=q*Vector3.forward*(sz*.5f);
            Vector3 a=p+l-u+f,b=p+l+u+f,c=p+l+u-f,d=p+l-u-f;
            Quad(a,b,c,d,tile);
            if(front) return;
            Vector3 e=p-l-u+f,g=p-l+u+f,h=p-l+u-f,i=p-l-u-f;
            Quad(i,h,g,e,tile); Quad(e,g,b,a,tile); Quad(d,c,h,i,tile);
            Quad(b,g,h,c,tile); Quad(d,i,e,a,tile);
        }
        public void Drum(int tile,float x,float y,float z,float radius,float height,int n=12,bool wheel=false){
            Vector3 p=new(x,y,z),up=(wheel?Vector3.right:Vector3.up)*height*.5f;
            Vector3 a=p+Vector3.forward*radius;
            for(int j=1;j<=n;j++){
                float t=j*2*Mathf.PI/n;
                Vector3 b=p+radius*(Vector3.forward*Mathf.Cos(t)+(wheel?Vector3.down:Vector3.right)*Mathf.Sin(t));
                Quad(b-up,b+up,a+up,a-up,tile);
                Quad(a+up,b+up,p+up,p+up,tile);
                if(wheel) Quad(b-up,a-up,p-up,p-up,tile);
                a=b;
            }
        }
        public Mesh Finish(){
            var m=new Mesh{name="City | combined"};
            if(v.Count>65534) m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetTriangles(tri,0); m.SetUVs(0,uv); m.RecalculateNormals();
            m.UploadMeshData(true); v.Clear(); uv.Clear(); tri.Clear(); return m;
        }
    }
    Transform Piece(string label,Transform parent,Vector3 pos,Mesh mesh=null,bool shadows=true){
        var o=new GameObject(label); var tr=o.transform;
        tr.SetParent(parent,false); tr.localPosition=pos;
        if(mesh!=null){
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=o.AddComponent<MeshRenderer>(); r.sharedMaterial=mat;
            if(!shadows) r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return tr;
    }
    void Solid(Transform parent,Vector3 pos,Vector3 size){
        var b=parent.gameObject.AddComponent<BoxCollider>(); b.center=pos; b.size=size;
    }
    void Start(){
        mat = new Material(G.M("FFFFFF",.21f));
        mat.SetTexture("_BaseMap", Resources.Load<Texture2D>("CityAtlas"));
        var em = new Texture2D(16,16,TextureFormat.RGBA32,false,true);
        em.filterMode=FilterMode.Point;
        for(int j=0;j<16;j++)for(int k=0;k<16;k++){
            Color c=Color.black;
            if(j>=8) c=new Color(.23f,.16f,.09f);
            if(j==5 && k<8) c=k==5?new Color(1,.04f,.01f):k==4?new Color(.95f,.9f,.75f):new Color(1,.63f,.27f);
            em.SetPixel(k,j,c);
        }
        em.Apply(); mat.SetTexture("_EmissionMap",em); mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor",Color.white*World.night);
        for(int i=0;i*144<Coast.Length;i++){
            for(int j=0;j<4;j++){
                float s=144*i+24+j*32;
                if(s+14<Coast.Length) Block(s,i,j);
            }
            float side=144*i;
            if(side+8<Coast.Length && i>0) Crossing(side);
        }
        PeopleAndTraffic();
    }
    void Crossing(float s){
        var g=new Geometry();
        var tr=Piece("Cross street",transform,Coast.At(s,10)); tr.rotation=Coast.Rot(s);
        for(float x=3;x<66;x+=6)g.Box(4,x,.012f,0,3,.012f,.11f);
        for(float z=-5.5f;z<=5.5f;z+=1)g.Box(4,3,.018f,z,3,.012f,.46f);
        g.Box(2,67,.42f,0,1,.85f,17);
        for(float z=-7;z<=7;z+=2)g.Box(11,66.45f,.6f,z,.14f,.3f,1);
        Solid(tr,new(67,.45f,0),new(1,.9f,17));
        Piece("Zebra",tr,Vector3.zero,g.Finish());
    }
    void Block(float s,int index,int j){
        var tr=Piece("Marine | "+s,transform,Coast.At(s,10)); tr.rotation=Coast.Rot(s);
        var g=new Geometry(); var near=new Geometry();
        int floors=Pick(4,8); int wall=Pick(16,32), trim=Pick(0,2)==0?5:4;
        int stripe=Pick(0,2)==0?Pick(7,11):Pick(12,14);
        float x=Pick(6,10),h=4+floors*3.1f;
        bool curve=Pick(0,4)!=0;
        g.Box(3,17,.035f,0,34,.07f,31.94f);
        g.Box(4,.22f,.09f,0,.42f,.18f,31.94f);
        g.Box(wall,x+10,h*.5f,0,20,h,28);
        Solid(tr,new(x+10,h*.5f,0),new(20,h,28));
        g.Box(trim,x+10,h,0,20.8f,.46f,28.8f);
        g.Box(wall,x+8,h+1.7f,2,6,3.4f,6);
        g.Drum(1,x+5,h+1.2f,-9,1.8f,2.4f);
        g.Drum(0,x+5,h+2.4f,-9,1.88f,.14f);
        g.Box(3,x+8,h+5.4f,3,.09f,5,.09f);
        g.Box(trim,x-.45f,h*.5f+.9f,0,1,h+1.8f,3.6f);
        for(int n=-1;n<=1;n++) g.Box(stripe,x-1,h*.5f+1.2f,n*.64f,.2f,h+2.5f-Mathf.Abs(n),.27f);
        for(int k=0;k<floors;k++){
            float y=4+k*3.1f;
            g.Box(trim,x-.38f,y,0,1.35f,.23f,28.4f);
            for(int dir=-1;dir<=1;dir+=2){
                float z=dir*10.8f;
                if(curve){
                    g.Drum(trim,x+1.15f,y,z,3.18f,.31f);
                    g.Drum(wall,x+1.15f,y+.47f,z,3.09f,.76f);
                    g.Drum(stripe,x+1.15f,y+.9f,z,3.12f,.12f);
                    near.Drum(trim,x+1.15f,y+1.09f,z,3.1f,.06f);
                } else {
                    g.Box(trim,x-.91f,y,z,2,.32f,6.1f);
                    g.Box(wall,x-1.78f,y+.5f,z,.22f,.89f,6.1f);
                    g.Box(stripe,x-1.78f,y+1,z,.23f,.16f,6.1f);
                }
                for(int l=0;l<4;l++){
                    float a=(3.35f+l*2.92f)*dir;
                    int glass=Pick(0,10)<3?Pick(32,36):Pick(6,8);
                    g.Box(glass,x-.07f,y+1.52f,a,.15f,1.96f,2.17f,0,true);
                    near.Box(4,x-.17f,y+1.52f,a,.08f,2,.065f);
                    near.Box(trim,x-.21f,y+2.57f,a,.5f,.13f,2.48f);
                    if(l<2 && Pick(0,3)==1){
                        near.Box(4,x-.3f,y+.55f,a,.65f,.68f,.96f);
                        near.Box(1,x-.64f,y+.55f,a,.04f,.49f,.53f,0,true);
                    }
                }
                for(int l=0;l<5;l++)g.Box(Pick(0,4)==1?32:6,x+2+l*3.8f,y+1.54f,dir*14,.0f+2.1f,1.79f,.2f);
                near.Box(1,x-1.17f,y+1,dir*4.76f,.08f,.07f,5.8f);
                for(int l=0;l<10;l++)near.Box(2,x-1.17f,y+.54f,dir*(2+.6f*l),.06f,1,.05f);
            }
        }
        for(int dir=-1;dir<=1;dir+=2){
            g.Box(6,x-.24f,1.6f,dir*7.83f,.52f,3,11.7f);
            g.Box(64+Pick(0,16),x-.78f,3.31f,dir*7.85f,.3f,1.33f,11.1f,0,true);
            g.Box(trim,x-.84f,2.56f,dir*7.85f,1.95f,.17f,11.68f);
            for(int l=0;l<7;l++)near.Box(2,x-.59f,1.3f,dir*(2.4f+l*1.8f),.16f,2.6f,.09f);
            near.Box(2,x-.1f,h*.5f,dir*13.79f,.19f,h,.18f);
        }
        g.Box(0,x-1.13f,1.62f,0,.17f,3.24f,2.41f);
        g.Box(3,x-1.56f,.13f,0,.88f,.25f,2.75f);
        // Second row, with taller commercial towers around Nariman Point.
        float H=s<660?Pick(45,98):Pick(20,61);
        int tower=Pick(16,32);
        g.Box(tower,52,H*.5f,0,25,H,26);
        Solid(tr,new(52,H*.5f,0),new(25,H,26));
        for(float y=3;y<H;y+=3.4f){
            g.Box(6,52,y,0,25.2f,1.84f,26.2f);
            if(Pick(0,3)==0)g.Box(33,39.3f,y,Pick(-10,11),.1f,1.73f,3.1f,0,true);
        }
        g.Box(3,52,H+2,0,14,4,12);
        g.Box(1,52,H+6,2,.22f,11,.22f);
        g.Box(37,52,H+11.5f,2,.59f,.45f,.59f);
        Piece("Waterfront",tr,Vector3.zero,g.Finish());
        var detail=Piece("Balcony details",tr,Vector3.zero,near.Finish(),false);
        var lod=detail.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(.17f,new Renderer[]{detail.GetComponent<Renderer>()})}); lod.RecalculateBounds();
    }
    class Actor {
        public Transform tr,la,ra,ll,rl;
        public float s,x,speed;
        public int dir;
        public bool human,bus;
    }
    List<Actor> actors=new();
    Mesh Car(int body,bool bus){
        var g=new Geometry();
        float w=bus?2.35f:1.77f,l=bus?9:4.27f;
        g.Box(body,0,.71f,0,w,.86f,l);
        g.Box(0,0,.4f,0,w+.05f,.18f,l+.08f);
        if(bus){
            g.Box(12,0,1.84f,0,w,1.87f,l);
            g.Box(6,0,2,0,w+.05f,1.17f,l+.05f);
            g.Box(5,0,2.82f,0,w+.1f,.19f,l);
            g.Box(11,0,1.23f,0,w+.07f,.19f,l+.07f);
            for(float i=-4.4f;i<4.5f;i+=1.1f)g.Box(0,0,2,i,w+.09f,1.22f,.08f);
        }else{
            g.Box(6,0,1.29f,-.17f,1.59f,.66f,2.47f);
            g.Box(body==40?11:body,0,1.61f,-.23f,1.68f,.19f,2.49f);
            g.Box(0,0,1.3f,-.27f,1.62f,.57f,.14f);
            g.Box(body,0,1.08f,1.59f,1.71f,.2f,.82f);
            g.Box(0,0,.79f,l*.5f,.89f,.23f,.09f);
            if(body==40)g.Box(11,0,1.78f,.1f,.46f,.18f,.17f);
        }
        for(int d=-1;d<=1;d+=2){
            for(int i=-1;i<=1;i+=2){
                g.Drum(0,d*w*.46f,.36f,i*l*.32f,.363f,.24f,12,true);
                g.Drum(3,d*w*.46f,.36f,i*l*.32f,.22f,.26f,10,true);
            }
            g.Box(36,d*w*.36f,.85f,l*.5f,.4f,.21f,.13f);
            g.Box(37,d*w*.36f,.89f,-l*.5f,.4f,.24f,.12f);
            g.Box(body,d*w*.54f,1.19f,l*.22f,.29f,.16f,.21f);
        }
        g.Box(11,0,.53f,-l*.5f,.44f,.16f,.18f);
        return g.Finish();
    }
    void PeopleAndTraffic(){
        Mesh[] cars={Car(40,false),Car(40,false),Car(12,true),Car(43,false),Car(42,false),Car(41,false),Car(47,false)};
        for(int i=0;i<2*Mathf.FloorToInt(Coast.Length/74);i++){
            int type=Pick(0,cars.Length),dir=i%2==0?1:-1;
            var tr=Piece("Traffic",transform,Vector3.zero,cars[type]);
            bool bus=type==2;
            var b=tr.gameObject.AddComponent<Rigidbody>(); b.isKinematic=true; b.useGravity=false;
            Solid(tr,new(0,bus?1.4f:.85f,0),bus?new(2.35f,2.65f,9):new(1.76f,1.46f,4.25f));
            actors.Add(new Actor{tr=tr,x=-4.95f*dir,s=i/2*74+Pick(0,31),speed=dir==1?10:12,dir=dir,bus=bus});
        }
        Geometry g=new();
        for(int i=0;i<Mathf.FloorToInt(Coast.Length/22);i++){
            int skin=Pick(56,59),shirt=Pick(48,56);
            g.Box(shirt,0,1.15f,0,.41f,.61f,.24f); g.Box(skin,0,1.55f,0,.22f,.33f,.24f); g.Box(0,0,1.69f,-.024f,.245f,.14f,.257f);
            g.Box(skin,0,1.55f,.13f,.06f,.07f,.047f);
            var tr=Piece("Walker",transform,Vector3.zero,g.Finish());
            g.Box(shirt,0,-.115f,0,.14f,.25f,.21f); g.Box(skin,0,-.41f,0,.108f,.38f,.125f);
            Mesh arm=g.Finish();
            g.Box(Pick(59,62),0,-.394f,0,.17f,.79f,.207f); g.Box(0,0,-.811f,.049f,.181f,.123f,.31f);
            Mesh leg=g.Finish();
            var a=new Actor{tr=tr,s=Pick(0,(int)Coast.Length),x=Pick(-168,-131)*.1f,dir=Pick(0,2)==1?1:-1,speed=Pick(10,19)*.1f,human=true};
            a.la=Piece("Arm",tr,new(-.266f,1.38f,0),arm); a.ra=Piece("Arm",tr,new(.266f,1.38f,0),arm);
            a.ll=Piece("Leg",tr,new(-.109f,.88f,0),leg); a.rl=Piece("Leg",tr,new(.109f,.88f,0),leg);
            actors.Add(a);
        }
    }
    void Update(){
        mat.SetColor("_EmissionColor",Color.white*(World.night*1.54f+.015f));
        Vector3 view=World.cam.transform.position;
        foreach(var a in actors){
            var t=a.tr;
            Vector3 p=Coast.At(a.s,a.x);
            bool visible=(view-p).sqrMagnitude<(a.human?110*110:360*360);
            if(t.gameObject.activeSelf!=visible)t.gameObject.SetActive(visible);
            var q=Coast.Rot(a.s)*Quaternion.Euler(0,a.dir<0?180:0,0);
            float move=a.speed*Time.deltaTime;
            if(visible && !a.human){
                float front=a.bus?4.7f:2.3f;
                if(Physics.Raycast(p+Vector3.up*.73f+q*Vector3.forward*front,q*Vector3.forward,7)) move=0;
            }
            a.s=Mathf.Repeat(a.s+a.dir*move,Coast.Length);
            if(!visible) continue;
            t.SetPositionAndRotation(p,q);
            if(a.human){
                float swing=23*Mathf.Sin(a.s*4.1f);
                a.la.localRotation=a.rl.localRotation=Quaternion.Euler(swing,0,0);
                a.ra.localRotation=a.ll.localRotation=Quaternion.Euler(-swing,0,0);
            }
        }
    }
}
