using UnityEngine;
using static UnityEngine.Mathf;

// Input, transmission and presentation common to both vehicles. Chassis forces
// are owned by separate controllers. A pose is assigned only at spawn/reset.
[DefaultExecutionOrder(-10)]
public sealed class Ride : MonoBehaviour
{
    public Transform eye,model,instruments,steering;
    public Rigidbody body;
    public bool active,bike,running=true,manual,testMode,lamps,wipe,braking,parking;
    public float speed,rpm,load,turn,slip,suspensionImpact;
    public float steeringSensitivity=1,throttleInput,steerInput,brakeInput;
    public int gear=1,blink;
    public float forwardSpeed,brake,clutch,steerDegrees,lean;
    public bool grounded;
    public CarDynamics car;
    public BikeDynamics motorcycle;
    Transform gloves,wiperL,wiperR;
    Quaternion wheelRest,wiperLRest,wiperRRest;
    float wiperPhase;
    Vector3 headStart,headVelocity;
    static readonly float[] carGears={3.25f,3.66f,2.29f,1.65f,1.29f,1.03f,.84f};
    static readonly float[] bikeGears={1.75f,2.62f,2.09f,1.73f,1.51f,1.36f,1.24f};

    public static Ride Create(bool bike,Vector3 pos,Quaternion rot)
    {
        var go=new GameObject(bike?"Krait 1000":"Kestrel GT");
        go.transform.SetPositionAndRotation(pos,rot);
        var r=go.AddComponent<Ride>();
        r.bike=bike;
        r.Build();
        return r;
    }

    public Transform Part(string label)
    {
        if(model) foreach(var t in model.GetComponentsInChildren<Transform>(true))
            if(t.name==label)return t;
        return null;
    }

    void Build()
    {
        Time.fixedDeltaTime=.01f;
        Time.maximumDeltaTime=.12f;
        var source=Resources.Load<GameObject>(bike?"Superbike":"Coupe");
        if(source)
        {
            model=Instantiate(source,transform,false).transform;
            var a=Part(bike?"WheelF":"WheelFL");
            var b=Part(bike?"WheelR":"WheelRL");
            if(a && b)
            {
                // Correct an exporter forward-axis or metre/unit mismatch.
                Vector3 dir=transform.InverseTransformDirection(a.position-b.position);
                if(Abs(dir.z)>.1f && dir.z<0)model.Rotate(Vector3.up,180,Space.Self);
                float scale=(bike?1.43f:2.67f)/Max(.0001f,Vector3.Distance(a.position,b.position));
                if(Abs(scale-1)>.02f)model.localScale*=scale;
                Vector3 target=bike?new Vector3(0,.305f,.715f):new Vector3(-.821f,.336f,1.325f);
                var delta=target-transform.InverseTransformPoint(a.position);
                if(!bike && Abs(delta.x)>1)delta.x=0;
                if(delta.magnitude>.02f)model.localPosition+=delta;
            }
            steering=Part("Steering");
            if(steering)wheelRest=Quaternion.Inverse(transform.rotation)*steering.rotation;
            gloves=Part("Gloves");
            instruments=Part("Instruments");
            wiperL=Part("WiperL");
            wiperR=Part("WiperR");
            if(wiperL)wiperLRest=wiperL.localRotation;
            if(wiperR)wiperRRest=wiperR.localRotation;
        }
        else Debug.LogWarning("Missing vehicle FBX: dynamics test only for "+name);
        var marker=Part("Eye");
        headStart=marker?transform.InverseTransformPoint(marker.position):
            (bike?new Vector3(0,1.32f,-.345f):new Vector3(.365f,1.066f,-.345f));
        eye=new GameObject("Driver view").transform;
        eye.SetParent(transform,false);eye.localPosition=headStart;
        body=gameObject.AddComponent<Rigidbody>();
        body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        body.interpolation=RigidbodyInterpolation.Interpolate;
        body.maxAngularVelocity=8;
        body.maxDepenetrationVelocity=4;
        body.solverIterations=10;
        body.solverVelocityIterations=5;
        body.angularDamping=.18f;
        if(bike){motorcycle=gameObject.AddComponent<BikeDynamics>();motorcycle.Setup(this);}
        else{car=gameObject.AddComponent<CarDynamics>();car.Setup(this);}
        if(model)VehicleFinish.Apply(this,model);
    }

    public void Hull(Vector3 center,Vector3 size)
    {
        var c=gameObject.AddComponent<BoxCollider>();c.center=center;c.size=size;
    }

    public void ResetTo(Vector3 pos,Quaternion rot)
    {
        transform.SetPositionAndRotation(pos,rot);
        body.position=pos;body.rotation=rot;
        body.linearVelocity=body.angularVelocity=Vector3.zero;
        speed=forwardSpeed=throttleInput=steerInput=brakeInput=turn=slip=load=lean=brake=clutch=steerDegrees=0;
        gear=1;running=true;
        eye.localPosition=headStart;headVelocity=Vector3.zero;
        if(bike)motorcycle.Recover();else car.Recover();
        Physics.SyncTransforms();
        body.WakeUp();
    }

    void Shift(int next)
    {
        if(next==gear)return;
        gear=next;clutch=bike?.075f:.125f;
    }

    void Update()
    {
        if(World.paused)return;
        if(gloves&&gloves.gameObject.activeSelf!=active)gloves.gameObject.SetActive(active);
        if(!active||testMode)return;
        if(Input.GetKeyDown(KeyCode.I))running=!running;
        if(Input.GetKeyDown(KeyCode.L))lamps=!lamps;
        if(Input.GetKeyDown(KeyCode.V))wipe=!wipe;
        if(Input.GetKeyDown(KeyCode.Q))blink=blink==-1?0:-1;
        if(Input.GetKeyDown(KeyCode.E))blink=blink==1?0:1;
        if(Input.GetKeyDown(KeyCode.N))manual=!manual;
        if(manual&&Input.GetKeyDown(KeyCode.LeftShift))Shift(Clamp(gear+1,1,6));
        if(manual&&Input.GetKeyDown(KeyCode.LeftControl))Shift(Max(1,gear-1));
    }

    void FixedUpdate()
    {
        if(World.paused)return;
        float dt=Time.fixedDeltaTime;
        forwardSpeed=Vector3.Dot(transform.forward,body.linearVelocity);
        speed=forwardSpeed*3.6f;
        if(!testMode)
        {
            float keyT=(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0);
            float keyS=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
            float joyT=Input.GetAxis("Vertical");
            float joyS=Input.GetAxis("Horizontal");
            throttleInput=Abs(keyT)>.05f?keyT:joyT;
            steerInput=Abs(keyS)>.05f?keyS:joyS;
            brakeInput=0;
        }
        float pedal=active?Clamp(throttleInput,-1,1):0;
        float target=active?Clamp(steerInput,-1,1):0;
        parking=!active||(!testMode&&Input.GetKey(KeyCode.Space));
        brake=!active||pedal*forwardSpeed<-.35f?1:Clamp01(brakeInput);
        braking=parking||brake>.01f;
        if(pedal<0&&forwardSpeed<=.35f&&gear>0)Shift(-1);
        if(pedal>0&&forwardSpeed>=-.35f&&gear<0)Shift(1);
        load=MoveTowards(load,running&&brake==0&&!parking?Abs(pedal):0,dt*(pedal==0?10:6));
        float rate=Lerp(3.0f,1.45f,Abs(forwardSpeed)/42);
        if(Abs(target)<Abs(turn)||target*turn<0)rate*=1.65f;
        turn=MoveTowards(turn,target,dt*rate*steeringSensitivity);
        clutch=Max(0,clutch-dt);
        slip=0;suspensionImpact=MoveTowards(suspensionImpact,0,dt*3);
    }

    // Coupled engine and gearbox. Returns wheel torque after final drive, in Nm.
    public float Shaft(float axleRPM)
    {
        float ratio=(bike?bikeGears:carGears)[Max(0,gear)]*(bike?5.08f:3.69f);
        float limit=bike?13700:8050,road=Abs(axleRPM)*ratio;
        float wheelRad=bike?.316f:.345f;
        float vehicleRPM=Abs(forwardSpeed)/wheelRad*(60/(2*PI))*ratio;
        float shiftRPM=Min(road,vehicleRPM*1.25f+600);
        float idle=bike?1460:915,launch=bike?3800:2400;
        float demand=Max(road,Lerp(idle,launch,load));
        rpm=MoveTowards(rpm,running?Min(demand,limit):0,Time.fixedDeltaTime*limit*2.5f);
        if(!manual&&clutch==0&&gear>0)
        {
            if(shiftRPM>limit*.90f&&gear<6)Shift(gear+1);
            else if(shiftRPM<limit*.38f&&gear>1)Shift(gear-1);
        }
        float revCap=bike?-1.05f:-8f;
        if(!running||braking||clutch>0||road>limit||gear<0&&forwardSpeed<revCap)return 0;
        float x=Clamp01(rpm/limit);
        float curve=bike?Lerp(66,115,Sin(PI*Min(1,x*.73f))):Lerp(294,510,Sin(PI*Min(1,x*.81f)));
        float drag=(bike?11:33)*Clamp01(road/2600)*(1-load);
        float revScale=bike?.25f:.47f;
        return ((gear>0?load:-load*revScale)*curve-drag*Sign(forwardSpeed))*ratio*.92f;
    }

    void LateUpdate()
    {
        if(World.paused)return;
        if(steering)
        {
            Quaternion q=bike?Quaternion.Euler(0,steerDegrees,0):Quaternion.Euler(0,0,-steerDegrees*11);
            steering.rotation=transform.rotation*q*wheelRest;
        }
        if(wiperL||wiperR)
        {
            if(wipe||wiperPhase>.01f)
            {
                wiperPhase=wipe?Repeat(wiperPhase+Time.deltaTime*2.8f,2f):MoveTowards(wiperPhase,0,Time.deltaTime*2.8f);
                float sweep=SmoothStep(0,1,PingPong(wiperPhase,1f))*68f;
                if(wiperL)wiperL.localRotation=wiperLRest*Quaternion.Euler(0,0,-sweep);
                if(wiperR)wiperR.localRotation=wiperRRest*Quaternion.Euler(0,0,-sweep);
            }
        }
        if(!active)return;
        var offset=bike?new Vector3(-lean*.072f,-Abs(lean)*.052f,-brake*.018f):
            new Vector3(-turn*.023f,0,brake*.032f-load*.018f);
        eye.localPosition=Vector3.SmoothDamp(eye.localPosition,headStart+offset,ref headVelocity,.105f);
        eye.localRotation=bike?Quaternion.Euler(0,0,-lean*Rad2Deg*.39f):Quaternion.identity;
    }
}
