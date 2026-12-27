using System;
using System.Collections;
using System.IO;
using UnityEngine;

public partial class World
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterRoadTests(){ Extended=w=>w.PhysicsCheck(); }

    IEnumerator PhysicsCheck()
    {
        var wait=new WaitForFixedUpdate();
        double deadline=Time.realtimeSinceStartupAsDouble+44;
        bool Ready()=>Time.realtimeSinceStartupAsDouble<deadline;
        float oldScale=Time.timeScale;
        float oldWet=wet;
        GameObject fixture=null;
        using var log=new StreamWriter(Path.Combine(qaDir,"physics.txt"),false){AutoFlush=true};
        void Record(string text){log.WriteLine(text);Debug.Log("Road test "+text);}
        Record($"Unity {Application.unityVersion} | FixedUpdate {Time.fixedDeltaTime:F3} s | 2x timescale. All reported durations are simulated seconds.");
        var start=Coast.At(50,-8); var rotation=Coast.Rot(50);
        Vector3 lateral=rotation*Vector3.right;
        try
        {
            City.freezeTraffic=true;
            foreach(var r in new[]{car,bike})
            {
                if(!Ready())break;
                var other=r==car?bike:car;
                other.ResetTo(Coast.At(27,-2),Coast.Rot(27));
                Mount(r);
                Time.timeScale=2;
                r.testMode=true;
                Record(r.name+" on coastal carriageway, station 50 m, x -8 m.");
                float Kmh()=>Vector3.Dot(r.body.linearVelocity,r.transform.forward)*3.6f;
                float Offset()=>Vector3.Dot(r.body.position-start,lateral);
                float Tilt()=>Vector3.Angle(Vector3.up,r.transform.up);
                IEnumerator Prepare()
                {
                    r.ResetTo(start,rotation);
                    r.brakeInput=1;
                    float end=Time.fixedTime+.45f;
                    while(Time.fixedTime<end&&Ready())yield return wait;
                    r.brakeInput=0;
                }
                wet=0;
                yield return Prepare();
                float t=Time.fixedTime;
                float maxDeviation=0,peakTilt=0,peak=0;
                r.throttleInput=1;
                while(Kmh()<100&&Time.fixedTime-t<10&&Ready())
                {
                    yield return wait;
                    maxDeviation=Mathf.Max(maxDeviation,Mathf.Abs(Offset()));peakTilt=Mathf.Max(peakTilt,Tilt());
                    peak=Mathf.Max(peak,Kmh());
                }
                if(!Ready())break;
                bool reached=Kmh()>=100;
                Record($"Dry acceleration {(reached?"target hit":"100 km/h NOT reached")} in {Time.fixedTime-t:F2} s. Peak {peak:F2} km/h. Peak cross-track drift {maxDeviation:F3} m, chassis tilt {peakTilt:F2} deg. Final gear {r.gear} at {r.rpm:F0} rpm.");
                r.throttleInput=0;r.brakeInput=1;
                float entry=Kmh();var origin=r.body.position;t=Time.fixedTime;
                while(r.body.linearVelocity.magnitude>.14f&&Time.fixedTime-t<7&&Ready())yield return wait;
                if(!Ready())break;
                Record($"Brake {entry:F2} to {r.body.linearVelocity.magnitude*3.6f:F2} km/h in {Time.fixedTime-t:F2} s, displacement {Vector3.Distance(r.body.position,origin):F2} m.");
                yield return Prepare();
                r.throttleInput=-.5f;r.steerInput=1;t=Time.fixedTime;
                while(Time.fixedTime-t<1.95f&&Ready())yield return wait;
                if(!Ready())break;
                var yawChange=Vector3.SignedAngle(rotation*Vector3.forward,Vector3.ProjectOnPlane(r.transform.forward,Vector3.up),Vector3.up);
                float chord=Vector3.Distance(start,r.body.position);
                string radius=Mathf.Abs(yawChange)>2?(chord/(2*Mathf.Sin(Mathf.Abs(yawChange)*Mathf.Deg2Rad*.5f))).ToString("F2")+" m":"unavailable";
                Record($"Reverse with progressive full lock, 1.95 s: {Kmh():F2} km/h, chord {chord:F2} m, heading change {yawChange:F1} deg, equivalent arc radius {radius} (transient).");
                foreach(float water in new[]{0f,1f})
                {
                    wet=water;yield return Prepare();
                    r.throttleInput=.86f;t=Time.fixedTime;
                    while(Kmh()<45&&Time.fixedTime-t<5&&Ready())yield return wait;
                    if(!Ready())break;
                    entry=Kmh();t=Time.fixedTime;r.throttleInput=.1f;
                    float maxOffset=0,maxSlip=0;
                    peakTilt=0;
                    while(Time.fixedTime-t<1.5f&&Ready())
                    {
                        float delta=Time.fixedTime-t;
                        r.steerInput=delta<.46f?1:delta<1.04f?-1:0;
                        yield return wait;
                        peakTilt=Mathf.Max(peakTilt,Tilt());maxSlip=Mathf.Max(maxSlip,r.slip);maxOffset=Mathf.Max(maxOffset,Mathf.Abs(Offset()));
                    }
                    if(!Ready())break;
                    Record($"Emergency steering (wet={water:F0}) {entry:F1} to {Kmh():F1} km/h, peak deviation {maxOffset:F2} m, tilt {peakTilt:F1} deg, controller slip {maxSlip:F2}.");
                }
                if(!Ready())break;
                wet=0;yield return Prepare();
                fixture=new GameObject("QA curb and barrier");
                var step=fixture.AddComponent<BoxCollider>();
                fixture.transform.SetPositionAndRotation(start,rotation);
                step.size=new Vector3(3.4f,.08f,1.3f);step.center=new Vector3(0,.04f,5);
                var wall=fixture.AddComponent<BoxCollider>();
                wall.center=new Vector3(0,.75f,14);wall.size=new Vector3(3.4f,1.5f,.4f);
                Physics.SyncTransforms();
                r.throttleInput=.82f;t=Time.fixedTime;
                float high=0,advance=0,impact=0;
                bool hit=false;
                while(Time.fixedTime-t<4&&Ready())
                {
                    yield return wait;
                    float travel=Vector3.Dot(rotation*Vector3.forward,r.body.position-start);
                    if(travel<10)high=Mathf.Max(high,r.body.position.y-start.y);
                    advance=Mathf.Max(advance,travel);impact=Mathf.Max(impact,Kmh());
                    if(travel>10&&Kmh()<impact*.35f){hit=true;break;}
                }
                if(!Ready())break;
                Record($"Test fixture 80 mm raised slab at 5 m and barrier at 14 m. Advance {advance:F2} m, peak chassis rise before wall {high:F3} m, peak {impact:F2} km/h, abrupt deceleration near barrier {hit}.");
                fixture.SetActive(false);Destroy(fixture);fixture=null;
                yield return Prepare();
                if(!Ready())break;
                Record($"Reset: speed {Kmh():F2} km/h, root offset {Vector3.Distance(start,r.body.position):F3} m, tilt {Tilt():F2} deg, grounded {r.grounded}.");
                r.testMode=false;
            }
            Record(Ready()?"Road tests complete.":"Road test time budget reached; incomplete stages omitted.");
        }
        finally
        {
            City.freezeTraffic=false;
            if(fixture)Destroy(fixture);
            car.testMode=bike.testMode=false;
            Time.timeScale=oldScale;wet=oldWet;
        }
    }
}
