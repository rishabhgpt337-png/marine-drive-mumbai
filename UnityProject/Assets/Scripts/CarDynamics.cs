using UnityEngine;
using static UnityEngine.Mathf;

// The four WheelColliders measure their own sprung mass, road load, angular
// velocity and tire slip. Forces act at the contact locations, below the CG.
public sealed class CarDynamics : MonoBehaviour
{
    const float Track=1.642f,Wheelbase=2.67f,Travel=.185f;
    readonly WheelCollider[] wheels=new WheelCollider[4];
    readonly Transform[] rim=new Transform[4];
    readonly Quaternion[] rest=new Quaternion[4];
    readonly WheelHit[] hit=new WheelHit[4];
    readonly bool[] touching=new bool[4];
    readonly float[] compression=new float[4],absValve={1,1,1,1};
    readonly TrailRenderer[] trails=new TrailRenderer[4];
    Ride r; Rigidbody rb;
    float traction=1;
    public void Setup(Ride ride)
    {
        r=ride;rb=r.body;
        r.Hull(new Vector3(0,.485f,0),new Vector3(1.826f,.70f,4.27f));
        r.Hull(new Vector3(0,1,-.24f),new Vector3(1.54f,.57f,1.84f));
        rb.mass=1440;
        rb.centerOfMass=new Vector3(0,.454f,-.185f);
        rb.inertiaTensorRotation=Quaternion.identity;
        rb.inertiaTensor=new Vector3(2095,2350,618);
        for(int i=0;i<4;i++)
        {
            bool front=i<2;
            string name="Wheel"+(front?"F":"R")+((i&1)==0?"L":"R");
            rim[i]=r.Part(name);
            if(rim[i])rest[i]=Quaternion.Inverse(transform.rotation)*rim[i].rotation;
            var obj=new GameObject(name+" suspension");
            obj.transform.SetParent(transform,false);
            float radius=front?.336f:.345f;
            obj.transform.localPosition=new Vector3((i%2==0?-.5f:.5f)*Track,radius+Travel*.5f,front?1.325f:-1.345f);
            var w=wheels[i]=obj.AddComponent<WheelCollider>();
            w.mass=front?21:24;w.radius=radius;w.suspensionDistance=Travel;
            w.wheelDampingRate=.28f;
            w.suspensionSpring=new JointSpring{spring=front?39000:46000,damper=front?3900:4500,targetPosition=.5f};
            w.forceAppPointDistance=.11f;
            w.ConfigureVehicleSubsteps(8,10,5);
            w.forwardFriction=new WheelFrictionCurve{extremumSlip=.35f,extremumValue=1.22f,asymptoteSlip=.9f,asymptoteValue=.87f,stiffness=1};
            w.sidewaysFriction=new WheelFrictionCurve{extremumSlip=.205f,extremumValue=1.19f,asymptoteSlip=.52f,asymptoteValue=.87f,stiffness=1};
            var mark=new GameObject("Contact rubber");mark.transform.SetParent(transform,false);
            var t=trails[i]=mark.AddComponent<TrailRenderer>();
            t.sharedMaterial=G.M("232423");t.widthMultiplier=front?.163f:.198f;
            t.alignment=LineAlignment.TransformZ;t.time=9;t.minVertexDistance=.16f;
            t.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;t.emitting=false;
        }
        wheels[0].ResetSprungMasses();
    }
    public void Recover()
    {
        traction=1;
        for(int i=0;i<4;i++)
        {
            var w=wheels[i];
            w.motorTorque=0;w.brakeTorque=3500;w.steerAngle=0;
            w.enabled=false;w.enabled=true;
            absValve[i]=1;trails[i].Clear();
        }
    }
    void FixedUpdate()
    {
        if(World.paused)return;
        float speed=Abs(r.forwardSpeed),dt=Time.fixedDeltaTime;
        float mu=1-.38f*Clamp01(World.wet);
        float delta=r.turn*Min(33,Atan(Wheelbase*10.4f/(speed*speed+13))*Rad2Deg+1.25f);
        r.steerDegrees=delta;
        float yawRadius=Wheelbase/Max(.0001f,Abs(Tan(delta*Deg2Rad)));
        float rearSlip=0;
        r.grounded=false;
        for(int i=0;i<4;i++)
        {
            var w=wheels[i];
            if(i<2)w.steerAngle=Abs(delta)<.01f?0:Sign(delta)*Atan(Wheelbase/(yawRadius+(i==0?1:-1)*Sign(delta)*Track*.5f))*Rad2Deg;
            touching[i]=w.GetGroundHit(out hit[i]);
            if(!touching[i]){compression[i]=0;continue;}
            r.grounded=true;
            var h=hit[i];
            compression[i]=Clamp(Travel+w.transform.InverseTransformPoint(h.point).y+w.radius,0,Travel);
            if(i>=2)rearSlip=Max(rearSlip,Abs(h.forwardSlip));
            r.slip=Max(r.slip,Max(Abs(h.forwardSlip),Abs(h.sidewaysSlip)*1.45f));
            r.suspensionImpact=Max(r.suspensionImpact,Clamp01(h.force/11000-.65f));
        }
        traction=MoveTowards(traction,rearSlip>.28f?.38f:1,dt*(rearSlip>.28f?12:3.2f));
        float axle=.5f*(wheels[2].rpm+wheels[3].rpm);
        float torque=r.Shaft(axle)*traction;
        float lsd=Clamp((wheels[2].rpm-wheels[3].rpm)*1.5f,-Abs(torque)*.24f,Abs(torque)*.24f);
        for(int i=0;i<4;i++)
        {
            var w=wheels[i];bool front=i<2;
            float lat=touching[i]?Abs(hit[i].sidewaysSlip):0;
            float lon=touching[i]?Abs(hit[i].forwardSlip):0;
            var side=w.sidewaysFriction;var fwd=w.forwardFriction;
            side.stiffness=mu*(front?1:1.055f)*(1-.39f*Clamp01(lon/.7f))*(r.active&&r.parking&&!front?.46f:1);
            fwd.stiffness=mu*(1-.32f*Clamp01(lat/.37f));
            w.sidewaysFriction=side;w.forwardFriction=fwd;
            w.motorTorque=front?0:.5f*torque+(i==2?-lsd:lsd);
            bool lockup=speed>3&&r.brake>.1f&&lon>.32f;
            absValve[i]=MoveTowards(absValve[i],lockup?.12f:1,dt*(lockup?20:7));
            float demand=r.brake*(front?2250:1380)*absValve[i];
            w.brakeTorque=r.parking&&!front?3100:demand;
            bool slide=touching[i]&&speed>3&&(lat>.25f||lon>.44f);
            var t=trails[i];t.emitting=slide;
            if(slide)t.transform.SetPositionAndRotation(hit[i].point+hit[i].normal*.017f,Quaternion.LookRotation(hit[i].normal,transform.forward));
        }
        AntiRoll(0,16500);AntiRoll(2,11200);
        var velocity=rb.linearVelocity;
        float rolling=r.grounded&&speed>.05f?165:0;
        rb.AddForce(-velocity*(velocity.magnitude*.411f)-transform.forward*(Sign(r.forwardSpeed)*rolling));
        if(r.grounded)rb.AddForce(-transform.up*(speed*speed*.67f));
    }
    void AntiRoll(int l,float stiffness)
    {
        int right=l+1;if(!touching[l]||!touching[right])return;
        Vector3 push=transform.up*((compression[l]-compression[right])*stiffness);
        rb.AddForceAtPosition(push,wheels[l].transform.position);
        rb.AddForceAtPosition(-push,wheels[right].transform.position);
    }
    void LateUpdate()
    {
        for(int i=0;i<4;i++)if(rim[i]){
            wheels[i].GetWorldPose(out var p,out var q);
            rim[i].SetPositionAndRotation(p,q*rest[i]);
        }
    }
}

