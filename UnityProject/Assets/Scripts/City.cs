using System.Collections.Generic;
using UnityEngine;
using Rng = System.Random;

// Local x points inland, local z follows the boulevard. Atlas tiles 64+ are shop signs.
public class City : MonoBehaviour {
    Material mat,greenLight,redLight,dim;
    Material[] plasterPalette;
    readonly List<(float s,Transform tr)> lots=new();
    readonly List<(Renderer top,Renderer bottom)> lights=new();
    int tick=-1;
    static Material Signal(string color){
        var m=new Material(G.M(color));m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",m.color*3.1f);return m;
    }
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
        // Ring stations are (center height, half width, half length, fore/aft offset).
        public void Loft(int tile,float x,float z,float exponent,int sides,params Vector4[] rings){
            float Power(float v)=>Mathf.Sign(v)*Mathf.Pow(Mathf.Abs(v),exponent);
            Vector3 Pt(Vector4 r,int j){
                float a=j%sides*Mathf.PI*2/sides;
                return new(x+r.y*Power(Mathf.Sin(a)),r.x,z+r.w+r.z*Power(Mathf.Cos(a)));
            }
            for(int i=0;i<rings.Length-1;i++)for(int j=0;j<sides;j++)
                Quad(Pt(rings[i],j),Pt(rings[i],j+1),Pt(rings[i+1],j+1),Pt(rings[i+1],j),tile);
            for(int j=0;j<sides;j++){
                var top=rings[rings.Length-1];var cp=new Vector3(x,top.x,z+top.w);
                Quad(Pt(top,j),Pt(top,j+1),cp,cp,tile);
            }
        }
        public void Arcade(int tile,float x,float y,float z,float r,float thick,float h){
            Vector3 up=Vector3.up*h;
            for(int j=0;j<16;j++){
                float a=Mathf.PI*j/16,b=Mathf.PI*(j+1)/16;
                Vector3 Pt(float t,float d)=>new(x-Mathf.Sin(t)*d,y,z+Mathf.Cos(t)*d);
                var p=Pt(a,r);var q=Pt(b,r);var u=Pt(a,r-thick);var v=Pt(b,r-thick);
                Quad(q,q+up,p+up,p,tile);Quad(u,u+up,v+up,v,tile);
                Quad(p+up,q+up,v+up,u+up,tile);Quad(u,v,q,p,tile);
            }
        }
        public Mesh Finish(){
            var m=new Mesh{name="City | combined"};
            if(v.Count>65534) m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetTriangles(tri,0); m.SetUVs(0,uv); m.RecalculateNormals();
            m.UploadMeshData(true); v.Clear(); uv.Clear(); tri.Clear(); return m;
        }
    }
    Transform Piece(string label,Transform parent,Vector3 pos,Mesh mesh=null,bool shadows=true,Material overrideMat=null){
        var o=new GameObject(label); var tr=o.transform;
        tr.SetParent(parent,false); tr.localPosition=pos;
        if(mesh!=null){
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=o.AddComponent<MeshRenderer>(); r.sharedMaterial=overrideMat?overrideMat:mat;
            if(!shadows) r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return tr;
    }
    void Solid(Transform parent,Vector3 pos,Vector3 size){
        var b=parent.gameObject.AddComponent<BoxCollider>(); b.center=pos; b.size=size;
    }
    void Start(){
        greenLight=Signal("21CD89");redLight=Signal("FF3421");dim=G.M("23262A");
        mat = new Material(G.M("FFFFFF",.21f)){enableInstancing=true};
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

        // Shared 4-swatch Art Deco stucco palette (uses chipped_concrete normal/AO with warm pastel Mumbai tones).
        var basePlaster=Resources.Load<Material>("PBR/chipped_concrete");
        if(basePlaster){
            Color[] tints={new(.96f,.88f,.74f),new(.95f,.81f,.71f),new(.79f,.89f,.87f),new(.92f,.87f,.76f)};
            plasterPalette=new Material[tints.Length];
            for(int i=0;i<tints.Length;i++){
                var pm=new Material(basePlaster){enableInstancing=true,color=tints[i]};
                pm.SetTextureScale("_BaseMap",new Vector2(.35f,.35f));
                pm.SetFloat("_Smoothness",.22f);
                plasterPalette[i]=pm;
            }
        }

        for(int i=0;i*144<Coast.Length;i++){
            for(int j=0;j<4;j++){
                float s=144*i+24+j*32;
                if(s+14<Coast.Length) Block(s,i,j);
            }
            float side=144*i;
            if(side+8<Coast.Length && i>0) Crossing(side);
        }
        // Nariman Point south-end skyline backdrop (cleanly south of s=0 barrier)
        Block(-18,0,0);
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
        // Inland backdrop building closing the side-street vista
        int bt=Pick(16,32);
        float bh=s<660?Pick(32,58):Pick(18,36);
        g.Box(bt,84,bh*.5f,0,22,bh,34);
        for(float y=4;y<bh-2;y+=3.4f)g.Box(6,72.8f,y,0,.25f,1.6f,28);
        g.Box(4,84,bh,0,22.8f,.45f,34.8f);
        if (s<600){
            for(int d=-1;d<=1;d+=2){
                float xp=d==1?-20.65f:.76f,z=-9.1f*d;
                g.Drum(1,xp,2.33f,z,.073f,4.66f);
                g.Drum(2,xp,.47f,z,.154f,.94f);
                g.Box(0,xp,3.715f,z,.52f,1.31f,.25f);
                g.Box(1,xp,4.37f,z-.072f*d,.59f,.064f,.402f);
                var signalLights=new Renderer[2];
                for(int j=0;j<3;j++){
                    float hy=4.117f-.406f*j;
                    g.Box(0,xp,hy+.172f,z-.196f*d,.364f,.053f,.294f);
                    var bulb=new Geometry();
                    bulb.Drum(0,0,0,0,.14f,.022f,14,true);
                    var lens=Piece("Signal lens",tr,new(xp,hy,z-.142f*d),bulb.Finish(),false);
                    lens.localRotation=Quaternion.Euler(0,90,0);
                    var renderer=lens.GetComponent<Renderer>();renderer.sharedMaterial=dim;
                    if(j!=1)signalLights[j/2]=renderer;
                }
                lights.Add((signalLights[0],signalLights[1]));
            }
        }
        Piece("Zebra",tr,Vector3.zero,g.Finish());
    }
    void Block(float s,int index,int j){
        var tr=Piece("Marine | "+s,transform,Coast.At(s,10)); tr.rotation=Coast.Rot(s);
        lots.Add((s,tr));
        bool showcase=s<660;
        var g=new Geometry(); var near=new Geometry();
        int floors=Pick(4,8); int wall=Pick(16,32), trim=Pick(0,2)==0?5:4;
        int stripe=Pick(0,2)==0?Pick(7,11):Pick(12,14);
        float x=Pick(6,10),h=4+floors*3.1f;
        bool curve=Pick(0,4)!=0;
        g.Box(3,17,.035f,0,34,.07f,31.94f);
        g.Box(4,.22f,.09f,0,.42f,.18f,31.94f);
        Renderer plasterRenderer=null;
        if(showcase&&plasterPalette!=null){
            var shell=new Geometry();shell.Box(wall,x+10,h*.5f,0,20,h,28);
            var facade=Piece("Weathered plaster",tr,Vector3.zero,shell.Finish(),true,plasterPalette[(index*4+j)%plasterPalette.Length]);
            plasterRenderer=facade.GetComponent<Renderer>();
        }else g.Box(wall,x+10,h*.5f,0,20,h,28);
        Solid(tr,new(x+10,h*.5f,0),new(20,h,28));
        g.Box(trim,x+10,h,0,20.8f,.46f,28.8f);
        g.Box(wall,x+8,h+1.7f,2,6,3.4f,6);
        g.Drum(1,x+5,h+1.2f,-9,1.8f,2.4f);
        g.Drum(0,x+5,h+2.4f,-9,1.88f,.14f);
        g.Box(3,x+8,h+5.4f,3,.09f,5,.09f);
        g.Box(trim,x-.45f,h*.5f+.9f,0,1,h+1.8f,3.6f);
        // Art Deco stepped central crown and sunburst parapet medallion
        g.Box(trim,x-.35f,h+1.95f,0,1.2f,1.5f,2.6f);
        g.Box(stripe,x-.35f,h+2.95f,0,.95f,.9f,1.5f);
        for(int n=-1;n<=1;n++) g.Box(stripe,x-1,h*.5f+1.2f,n*.64f,.2f,h+2.5f-Mathf.Abs(n),.27f);
        for(int k=0;k<floors;k++){
            float y=4+k*3.1f;
            g.Box(trim,x-.38f,y,0,1.35f,.23f,28.4f);
            if(showcase){
                // Porthole stairwell lights, geometric splayed finials, floor shadow reveals.
                near.Drum(2,x-1.154f,y+1.434f,0,.544f,.159f,20,true);
                near.Drum(4,x-1.231f,y+1.434f,0,.463f,.124f,20,true);
                near.Drum(k%3==1?33:6,x-1.297f,y+1.434f,0,.393f,.025f,20,true);
                near.Box(3,x-1.318f,y+1.433f,0,.025f,.034f,.762f);
                near.Box(3,x-1.318f,y+1.433f,0,.025f,.762f,.034f);
                near.Box(stripe,x-.382f,y-.163f,0,1.28f,.093f,28.42f);
            }
            for(int dir=-1;dir<=1;dir+=2){
                float z=dir*10.8f;
                if(curve){
                    g.Drum(trim,x+1.15f,y,z,3.18f,.31f);
                    g.Drum(wall,x+1.15f,y+.47f,z,3.09f,.76f);
                    g.Drum(stripe,x+1.15f,y+.9f,z,3.12f,.12f);
                    if(showcase){
                        near.Arcade(trim,x+1.15f,y+1.097f,z,3.115f,.068f,.064f);
                        near.Arcade(2,x+1.15f,y+1.306f,z,3.091f,.045f,.045f);
                        near.Arcade(trim,x+1.15f,y+2.816f,z,3.23f,1.915f,.135f);
                        near.Arcade(stripe,x+1.15f,y+2.756f,z,3.201f,.294f,.066f);
                        for(int bar=2;bar<15;bar++){
                            float a=bar*Mathf.PI/16;
                            near.Box(2,x+1.15f-3.055f*Mathf.Sin(a),y+1.109f,z+3.055f*Mathf.Cos(a),.037f,.46f,.036f);
                        }
                    }else near.Drum(trim,x+1.15f,y+1.09f,z,3.1f,.06f);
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
                    if(showcase){
                        for(int f=-1;f<=1;f+=2){
                            near.Box(trim,x-.175f,y+1.515f,a+f*1.109f,.391f,2.01f,.102f);
                            near.Box(2,x-.153f,y+1.512f,a+f*.622f,.085f,1.946f,.039f);
                        }
                        near.Box(4,x-.171f,y+2.017f,a,.081f,.044f,2.121f);
                        near.Box(4,x-.205f,y+.456f,a,.526f,.113f,2.36f);
                        if((l+k+j)%4==1)near.Box(wall,x-.159f,y+1.219f,a+.761f,.044f,1.354f,.541f);
                    }
                    if(l<2 && Pick(0,3)==1){
                        near.Box(4,x-.3f,y+.55f,a,.65f,.68f,.96f);
                        near.Box(1,x-.64f,y+.55f,a,.04f,.49f,.53f,0,true);
                        if(showcase)for(int f=0;f<7;f++)near.Box(3,x-.668f,y+.346f+.067f*f,a,.027f,.016f,.531f);
                    }
                }
                for(int l=0;l<5;l++)g.Box(Pick(0,4)==1?32:6,x+2+l*3.8f,y+1.54f,dir*14,2.1f,1.79f,.2f);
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
        if(showcase){
            g.Arcade(trim,x-.7f,3.263f,0,2.018f,1.997f,.222f);
            g.Arcade(stripe,x-.7f,3.482f,0,2.04f,.269f,.129f);
            for(int d=-1;d<=1;d+=2){
                near.Drum(trim,x-1.742f,1.624f,1.347f*d,.163f,3.258f);
                near.Drum(stripe,x-1.742f,.333f,1.347f*d,.212f,.666f);
                near.Box(6,x-1.245f,1.431f,.526f*d,.1f,2.287f,.912f);
                near.Box(9,x-1.329f,1.38f,.151f*d,.065f,.572f,.069f);
                near.Drum(3,x-.221f,h*.51f,13.51f*d,.059f,h);
                if(d>0)for(int b=0;b<4;b++)near.Box(4,x-1.736f,.032f+b*.056f,0,1.89f-b*.243f,.061f,3.78f);
                for(int k=0;k<5;k++)near.Drum(k%2==0?3:2,x+.725f,h+1.292f,(-4.5f+k*.158f)*d,.051f,2.601f);
            }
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
        var wf=Piece("Waterfront",tr,Vector3.zero,g.Finish());
        var detail=Piece("Balcony details",tr,Vector3.zero,near.Finish(),false);
        // Hierarchical LODGroup: full facade+balconies near, main shell mid, culled far.
        var wfR=wf.GetComponent<Renderer>();
        var dtR=detail.GetComponent<Renderer>();
        var lod=tr.gameObject.AddComponent<LODGroup>();
        var lod0=plasterRenderer!=null?new Renderer[]{wfR,dtR,plasterRenderer}:new Renderer[]{wfR,dtR};
        var lod1=plasterRenderer!=null?new Renderer[]{wfR,plasterRenderer}:new Renderer[]{wfR};
        lod.SetLODs(new[]{new LOD(.15f,lod0),new LOD(.025f,lod1)});
        lod.RecalculateBounds();
    }
    class Actor {
        public Transform tr,la,ra,ll,rl;
        public float s,x,speed;
        public int dir;
        public bool human,bus;
    }
    List<Actor> actors=new();
    Mesh Car(int body,bool bus,bool doubleDecker=false){
        var g=new Geometry();
        float w=bus?2.38f:1.77f,l=bus?9.2f:4.27f;
        if(bus){
            g.Box(body,0,.71f,0,w,.86f,l);
            g.Box(0,0,.4f,0,w+.05f,.18f,l+.08f);
            g.Box(body,0,1.84f,0,w,1.87f,l);
            g.Box(6,0,2,0,w+.05f,1.17f,l+.05f);
            g.Box(5,0,doubleDecker?4.32f:2.82f,0,w+.1f,.19f,l);
            g.Box(11,0,1.23f,0,w+.07f,.19f,l+.07f);
            if(doubleDecker){
                g.Box(body,0,3.26f,0,w,1.65f,l);
                g.Box(6,0,3.48f,0,w+.05f,1.08f,l+.05f);
                g.Box(11,0,2.68f,0,w+.07f,.16f,l+.07f);
                for(float i=-4.4f;i<4.5f;i+=1.1f)g.Box(0,0,3.48f,i,w+.09f,1.12f,.08f);
            }
            for(float i=-4.4f;i<4.5f;i+=1.1f)g.Box(0,0,2,i,w+.09f,1.22f,.08f);
        }else{
            bool taxi=body==40;
            int roof=taxi?11:body;
            g.Loft(0,0,0,.32f,20,new(.195f,.727f,1.94f,0),new(.325f,.853f,2.082f,0));
            g.Loft(body,0,0,.31f,20,new(.31f,.85f,2.082f,0),new(.52f,.882f,2.12f,0),new(.761f,.885f,2.074f,0),new(.886f,.847f,1.953f,-.029f),new(.971f,.814f,1.565f,-.143f));
            g.Loft(6,0,0,.39f,20,new(.962f,.812f,1.565f,-.143f),new(1.361f,.723f,1.091f,-.245f),new(1.456f,.697f,.936f,-.248f));
            g.Loft(roof,0,0,.46f,20,new(1.436f,.703f,.963f,-.248f),new(1.516f,.669f,.88f,-.275f),new(1.556f,.527f,.759f,-.295f));
            for(int a=-1;a<=1;a+=2){
                for(int k=0;k<3;k++)g.Loft(roof,a*(.799f-.046f*k),-.17f,.34f,8,new(.962f+.16f*k,.019f,.056f,0),new(1.124f+.16f*k,.022f,.056f,0));
                g.Box(3,a*.862f,.866f,-.289f,.035f,.026f,.178f);
                g.Box(3,a*.862f,.866f,.625f,.035f,.026f,.178f);
                g.Box(1,a*.866f,.313f,0,.039f,.095f,1.961f);
            }
            g.Box(0,0,.583f,2.082f,.913f,.254f,.095f);
            for(int k=0;k<4;k++)g.Box(3,0,.5f+.052f*k,2.132f,.797f,.014f,.014f);
            if(taxi)g.Box(11,0,1.631f,.1f,.46f,.15f,.17f);
        }
        for(int d=-1;d<=1;d+=2){
            for(int i=-1;i<=1;i+=2){
                g.Drum(0,d*w*.46f,.36f,i*l*.32f,.363f,.24f,12,true);
                g.Drum(3,d*w*.46f,.36f,i*l*.32f,.22f,.26f,10,true);
            }
            g.Box(36,d*w*.345f,bus?.85f:.734f,l*.5f-(bus?0:.159f),.405f,.131f,.158f,-d*13);
            g.Box(37,d*w*.34f,bus?.86f:.755f,-l*.5f+(bus?0:.11f),.387f,.147f,.137f,d*13);
            g.Box(body,d*w*.488f,bus?1.91f:1.025f,l*.19f,.242f,.109f,.153f);
        }
        g.Box(11,0,.53f,-l*.5f,.44f,.146f,.045f);
        return g.Finish();
    }
    Mesh AutoRickshaw(){
        var g=new Geometry();
        // Iconic Mumbai black-and-yellow 3-wheeler auto-rickshaw
        g.Box(0,0,.55f,0,1.28f,.68f,2.35f);
        g.Box(11,0,1.28f,-.15f,1.26f,.92f,1.88f);
        g.Box(6,0,1.18f,.65f,1.04f,.66f,.12f);
        g.Box(0,0,1.76f,-.12f,1.29f,.16f,1.98f);
        g.Box(3,0,.78f,.95f,.46f,.42f,.52f);
        g.Drum(0,0,.28f,.98f,.26f,.16f,10,true);
        g.Drum(0,-.58f,.28f,-.85f,.26f,.16f,10,true);
        g.Drum(0,.58f,.28f,-.85f,.26f,.16f,10,true);
        g.Box(36,0,.62f,1.20f,.22f,.18f,.08f);
        g.Box(37,-.44f,.60f,-1.18f,.18f,.12f,.06f);
        g.Box(37,.44f,.60f,-1.18f,.18f,.12f,.06f);
        return g.Finish();
    }
    void PeopleAndTraffic(){
        Mesh[] cars={Car(40,false),Car(40,false),Car(42,true,true),Car(43,false),Car(42,false),Car(41,false),Car(47,false),AutoRickshaw()};
        for(int i=0;i<2*Mathf.FloorToInt(Coast.Length/72);i++){
            int type=Pick(0,cars.Length),dir=i%2==0?1:-1;
            var tr=Piece("Traffic",transform,Vector3.zero,cars[type]);
            bool bus=type==2, rick=type==7;
            var b=tr.gameObject.AddComponent<Rigidbody>(); b.isKinematic=true; b.useGravity=false;
            Solid(tr,new(0,bus?2.1f:rick?.9f:.85f,0),bus?new(2.38f,4.2f,9.2f):rick?new(1.28f,1.7f,2.35f):new(1.76f,1.46f,4.25f));
            var lod=tr.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.015f,new Renderer[]{tr.GetComponent<Renderer>()})});
            lod.RecalculateBounds();
            actors.Add(new Actor{tr=tr,x=rick?-2.2f*dir:-4.95f*dir,s=i/2*72+Pick(0,31),speed=rick?8.2f:dir==1?10.5f:12.5f,dir=dir,bus=bus});
        }
        Geometry g=new();
        for(int i=0;i<Mathf.FloorToInt(Coast.Length/22);i++){
            int skin=Pick(56,59),shirt=Pick(48,56);
            int trousers=Pick(59,62);
            g.Loft(shirt,0,0,.84f,10,new(.814f,.169f,.117f,-.015f),new(.944f,.162f,.106f,0),new(1.19f,.187f,.123f,.015f),new(1.328f,.214f,.109f,.008f),new(1.399f,.093f,.086f,0));
            g.Drum(skin,0,1.418f,0,.068f,.119f,9);
            g.Loft(skin,0,0,.91f,10,new(1.449f,.052f,.061f,.047f),new(1.517f,.091f,.105f,.027f),new(1.609f,.099f,.115f,.014f),new(1.681f,.083f,.094f,0));
            g.Loft(0,0,0,.94f,10,new(1.536f,.101f,.071f,-.043f),new(1.612f,.106f,.12f,0),new(1.692f,.092f,.106f,.004f),new(1.728f,.051f,.066f,.005f));
            g.Box(skin,0,1.541f,.134f,.028f,.038f,.023f);
            for(int sign=-1;sign<=1;sign+=2)g.Box(0,sign*.039f,1.577f,.122f,.022f,.009f,.012f);
            var tr=Piece("Walker",transform,Vector3.zero,g.Finish());
            tr.localScale=Vector3.one*(Pick(89,109)/100f);
            g.Loft(shirt,0,0,.89f,8,new(-.21f,.061f,.066f,0),new(-.056f,.071f,.083f,.002f),new(.017f,.049f,.059f,.01f));
            g.Loft(skin,0,0,.97f,8,new(-.641f,.031f,.047f,.065f),new(-.542f,.033f,.036f,.048f),new(-.36f,.049f,.055f,.014f),new(-.201f,.053f,.06f,0));
            Mesh arm=g.Finish();
            g.Loft(trousers,0,0,.9f,9,new(-.792f,.064f,.068f,0),new(-.611f,.073f,.081f,-.021f),new(-.374f,.068f,.072f,.018f),new(-.101f,.096f,.108f,-.017f),new(0,.085f,.113f,-.016f));
            g.Loft(0,0,0,.61f,8,new(-.874f,.072f,.129f,.053f),new(-.816f,.073f,.137f,.049f),new(-.757f,.061f,.074f,0));
            Mesh leg=g.Finish();
            var a=new Actor{tr=tr,s=Pick(0,(int)Coast.Length),x=Pick(-168,-131)*.1f,dir=Pick(0,2)==1?1:-1,speed=Pick(10,19)*.1f,human=true};
            a.la=Piece("Arm",tr,new(-.216f,1.337f,0),arm); a.ra=Piece("Arm",tr,new(.216f,1.337f,0),arm);
            a.ll=Piece("Leg",tr,new(-.093f,.88f,0),leg); a.rl=Piece("Leg",tr,new(.093f,.88f,0),leg);
            actors.Add(a);
        }
    }
    public static bool freezeTraffic;
    void Update(){
        mat.SetColor("_EmissionColor",Color.white*(World.night*1.54f+.015f));
        Vector3 view=World.cam.transform.position;
        int phase=(int)(Time.time/8)%3;
        if(phase!=tick){tick=phase;foreach(var light in lights){
            light.top.sharedMaterial=phase==2?redLight:dim;
            light.bottom.sharedMaterial=phase==2?dim:greenLight;
        }}
        if(Time.frameCount%15==0)foreach(var lot in lots){
            bool show=(lot.tr.position-view).sqrMagnitude<760f*760f;
            if(lot.tr.gameObject.activeSelf!=show)lot.tr.gameObject.SetActive(show);
        }
        foreach(var a in actors){
            var t=a.tr;
            if(freezeTraffic&&!a.human){if(t.gameObject.activeSelf)t.gameObject.SetActive(false);continue;}
            Vector3 p=Coast.At(a.s,a.x);
            bool visible=(view-p).sqrMagnitude<(a.human?110*110:320*320);
            if(t.gameObject.activeSelf!=visible)t.gameObject.SetActive(visible);
            var q=Coast.Rot(a.s)*Quaternion.Euler(0,a.dir<0?180:0,0);
            float move=a.speed*Time.deltaTime;
            if(visible && !a.human){
                float front=a.bus?4.7f:2.3f;
                float junction=Mathf.Round(a.s/144)*144, delta=(junction-a.s)*a.dir;
                if(phase==2 && junction>0 && junction<600 && delta>=front+9 && delta<front+13)move=0;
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
