using UnityEngine;
using static UnityEngine.Mathf;

// Single-track chassis. Front fork and rear shock each have their own tire
// inertia, spring, compression/rebound damper and slip-limited contact patch.
public sealed class BikeDynamics : MonoBehaviour
{
    const float Wheelbase=1.43f;
    struct Contact
    {
        public Transform pivot;
        public Quaternion baseRotation;
        public Vector3 mount;
        public float spin,angle,compression,load,slip;
    }
    readonly RaycastHit[] hits=new RaycastHit[8];
    Contact fork,swing;
    Rigidbody rb;
    Ride r;
    float requestedLean,riderShift,lastTurn,assistTorque;
    Vector3 forward,right;

    public void Setup(Ride ride)
    {
        r=ride;rb=ride.body;rb.mass=274;
        r.Hull(new Vector3(0,.55f,0),new Vector3(.39f,.68f,1.17f));
        r.Hull(new Vector3(0,.625f,.43f),new Vector3(.283f,.41f,.70f));
        r.Hull(new Vector3(0,.53f,-.69f),new Vector3(.21f,.49f,.60f));
        rb.centerOfMass=new Vector3(0,.555f,-.025f);
        rb.inertiaTensorRotation=Quaternion.identity;rb.inertiaTensor=new Vector3(91,72,36);
        fork=ContactAt("WheelF",.305f,.715f);
        swing=ContactAt("WheelR",.316f,-.715f);
    }
    Contact ContactAt(string name,float rad,float z)
    {
        var p=r.Part(name);
        return new Contact{mount=new Vector3(0,rad,z),pivot=p,baseRotation=p?Quaternion.Inverse(transform.rotation)*p.rotation:Quaternion.identity};
    }
    public void Recover()
    {
        fork.spin=swing.spin=requestedLean=riderShift=lastTurn=0;
        fork.compression=swing.compression=0;
        fork.load=swing.load=fork.slip=swing.slip=0;
    }
    void FixedUpdate()
    {
        if(World.paused)return;
        float dt=Time.fixedDeltaTime;
        float speed=Abs(r.forwardSpeed),mu=1.16f*(1-.405f*Clamp01(World.wet));
        forward=Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;
        if(forward.sqrMagnitude<.5f)return;
        right=Vector3.Cross(Vector3.up,forward);
        float roll=Atan2(-Vector3.Dot(transform.up,right),transform.up.y);
        float rollRate=Vector3.Dot(rb.angularVelocity,forward);
        r.lean=roll;
        float maxLat=Min(9.45f,mu*8.2f);
        bool reversing=r.gear<0||r.forwardSpeed<-.15f;
        float steer=r.turn*Min(.48f,Atan(Wheelbase*maxLat/(speed*speed+12)));
        if(reversing)steer*=0.45f;
        float targetLat=reversing?0:Clamp(speed*speed*Tan(steer)/Wheelbase,-maxLat,maxLat);
        float targetLean=-Atan(targetLat/9.81f);
        requestedLean=MoveTowards(requestedLean,targetLean,dt*(1.85f+.35f*mu));
        float aboveWalk=InverseLerp(3,11,speed);
        // Momentarily steer opposite the requested lean as the rider applies
        // handlebar pressure. Reduce full lock once rolling at road speed.
        float pulse=Clamp((r.turn-lastTurn)/dt,-3,3);lastTurn=r.turn;
        float counter=reversing?0:aboveWalk*(pulse*.012f-(targetLean-roll)*.021f)/(1+speed*.045f);
        r.steerDegrees=Rad2Deg*(steer-counter);
        riderShift=Lerp(riderShift,-requestedLean*.046f,dt*6);
        rb.centerOfMass=new Vector3(riderShift,.555f,-.025f+.085f*r.load-.036f*r.brake);
        float drive=r.Shaft(swing.spin*60/(2*PI));
        float pitch=Asin(Clamp(transform.forward.y,-1,1));
        if(drive>0)
        {
            drive*=1-SmoothStep(0,1,InverseLerp(.015f,.055f,pitch));
            drive*=1-.72f*InverseLerp(.12f,.42f,swing.slip);
        }
        else if(reversing&&r.forwardSpeed<-.95f)
        {
            drive=0;
        }
        if(pitch>.035f&&swing.spin>0)
            swing.spin=MoveTowards(swing.spin,Max(0,r.forwardSpeed)/.316f,dt*60f);
        float frontBrake=Min(780,r.brake*770)*(1-InverseLerp(.065f,.15f,-pitch));
        float rearBrake=r.parking?580:r.brake*245;
        assistTorque=0;
        Tire(ref fork,true,0,frontBrake,mu,dt);
        Tire(ref swing,false,drive,rearBrake,mu,dt);
        r.grounded=fork.load>0||swing.load>0;
        if(r.grounded&&Abs(roll)<1.4f)
        {
            // The rider pushes against gravity and the lateral contact couple
            // through a bounded roll-only torque. Yaw comes entirely from tires.
            float frequency=Lerp(13.5f,9.5f,aboveWalk);
            float torque=36*((requestedLean-roll)*frequency*frequency-1.74f*frequency*rollRate);
            rb.AddTorque(forward*Clamp(torque-assistTorque,-2150,2150));
            if(pitch>.025f)
            {
                float pitchRate=Vector3.Dot(rb.angularVelocity,right);
                float restore=Clamp((pitch-.025f)*2200f-pitchRate*420f,0f,2800f);
                rb.AddTorque(right*restore);
            }
        }
        var velocity=rb.linearVelocity;
        rb.AddForce(-velocity*(velocity.magnitude*.232f));
    }

    void Tire(ref Contact wheel,bool front,float torque,float brake,float mu,float dt)
    {
        float radius=wheel.mount.y;
        float inertia=front?.535f:.805f;
        float v=Abs(r.forwardSpeed);
        if(!r.parking&&v>2.5f&&wheel.slip>.17f)brake*=.28f;
        wheel.spin=MoveTowards(wheel.spin+torque*dt/inertia,0,(brake+4.7f)*dt/inertia);
        wheel.spin=Clamp(wheel.spin,-310,310);
        Vector3 origin=transform.TransformPoint(wheel.mount)+Vector3.up*.18f;
        float supportRadius=.072f+(radius-.072f)*Max(.35f,Cos(r.lean));
        float reach=.18f+supportRadius+.08f;
        int count=Physics.RaycastNonAlloc(origin,Vector3.down,hits,reach,~0,QueryTriggerInteraction.Ignore);
        int index=-1;
        for(int i=0;i<count;i++){
            if(hits[i].rigidbody==rb||hits[i].normal.y<.37f||hits[i].distance>=reach)continue;
            reach=hits[i].distance;index=i;
        }
        wheel.load=0;
        if(index<0){wheel.compression=MoveTowards(wheel.compression,-.067f,.8f*dt);wheel.slip=0;return;}
        var hit=hits[index];
        Vector3 contact=hit.point;
        Vector3 vel=rb.GetPointVelocity(contact);
        if(hit.rigidbody)vel-=hit.rigidbody.GetPointVelocity(contact);
        float compression=.18f+supportRadius-hit.distance;
        wheel.compression=Clamp(compression,-.067f,.084f);
        float heave=Vector3.Dot(vel,hit.normal);
        float spring=(front?1297:1391)+compression*(front?24800:28500);
        if(compression>.062f)spring+=(compression-.062f)*68000;
        float load=wheel.load=Clamp(spring-heave*(heave<0?2020:2640),0,6700);
        if(load<=0)return;
        r.suspensionImpact=Max(r.suspensionImpact,Clamp01((load-2200)/3000));
        Vector3 dir=front?Quaternion.AngleAxis(r.steerDegrees,Vector3.up)*forward:forward;
        dir=Vector3.ProjectOnPlane(dir,hit.normal).normalized;
        Vector3 lateral=Vector3.Cross(hit.normal,dir);
        float u=Vector3.Dot(vel,dir),w=Vector3.Dot(vel,lateral);
        float latAngle=Atan2(w,Max(2.45f,Abs(u)));
        // Integrate the tire torsion implicitly to avoid low-speed oscillation.
        float stiffness=load*13/Max(4,Abs(u));
        float error=wheel.spin*radius-u;
        float fx=stiffness*error/(1+stiffness*dt*(radius*radius/inertia+1/135f));
        if(brake>.1f&&Abs(wheel.spin)<.03f)
            fx=-Sign(u)*Min(Min(Abs(u)*103/dt,brake/radius),load*mu);
        float fy=-latAngle*load*(front?8.65f:10.15f);
        float grip=load*mu*(r.parking&&r.active&&!front?.74f:1);
        var combined=Vector2.ClampMagnitude(new Vector2(fx,fy),grip);
        wheel.spin-=combined.x*radius*dt/inertia;
        wheel.slip=Abs(wheel.spin*radius-u)/Max(3,Abs(u));
        r.slip=Max(r.slip,Max(wheel.slip,Abs(latAngle)));
        Vector3 force=hit.normal*load+dir*combined.x+lateral*combined.y;
        rb.AddForceAtPosition(force,contact);
        if(hit.rigidbody&&!hit.rigidbody.isKinematic)hit.rigidbody.AddForceAtPosition(-force,contact);
        assistTorque+=Vector3.Dot(Vector3.Cross(contact-rb.worldCenterOfMass,force),forward);
    }
    void Visual(ref Contact w,bool front)
    {
        if(!w.pivot)return;
        w.angle=Repeat(w.angle+w.spin*Rad2Deg*Time.deltaTime,360);
        var q=Quaternion.Euler(0,front?r.steerDegrees:0,0)*Quaternion.AngleAxis(w.angle,Vector3.right);
        w.pivot.SetPositionAndRotation(transform.TransformPoint(w.mount+Vector3.up*w.compression),transform.rotation*q*w.baseRotation);
    }
    void LateUpdate(){Visual(ref fork,true);Visual(ref swing,false);}
}

