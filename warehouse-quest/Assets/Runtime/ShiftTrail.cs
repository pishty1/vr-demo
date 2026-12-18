using System;
using System.Collections.Generic;
using UnityEngine;

namespace FirstShift
{
    // Only positions in the simulated warehouse are recorded, in decimetres.
    [Serializable] public struct TrailPoint
    {
        public int t,x,z,heading;
        public bool jump;
    }

    public sealed partial class WarehouseShift
    {
        public List<TrailPoint> trail=new();
        public bool trailTrimmed;
        public void Sample(float x,float z,float yaw,bool jump){
            trail??=new();
            int now=Mathf.RoundToInt(seconds*10);
            var sample=new TrailPoint{t=now,x=Mathf.RoundToInt(10*x),z=Mathf.RoundToInt(10*z),heading=Mathf.RoundToInt(yaw),jump=jump};
            if(trail.Count>0 && !jump){
                var p=trail[trail.Count-1];
                if(now-p.t<3 || (Math.Abs(p.x-sample.x)+Math.Abs(p.z-sample.z)<3 && Mathf.Abs(Mathf.DeltaAngle(p.heading,yaw))<20))return;
            }
            if(trail.Count>=480){trail.RemoveRange(0,80);trailTrimmed=true;}
            trail.Add(sample);
        }
    }
    public sealed partial class WarehouseTrainer
    {
        void TraceWork(bool jump=false){
            if(!Working||TeamGuest)return;
            var p=dispatchHall.InverseTransformPoint(head.position);
            var yaw=Quaternion.Inverse(dispatchHall.rotation)*LevelHeadHeading();
            shift.Sample(p.x,p.z,yaw.eulerAngles.y,jump);
        }
        void LocateDecisions(){
            if(TeamGuest)return;
            var p=dispatchHall.InverseTransformPoint(head.position);
            for(int i=shift.events.Count-1;i>=0;i--){
                var e=shift.events[i];
                if(e.located || e.seconds!=shift.seconds)break;
                if(e.task.StartsWith("Team /",StringComparison.Ordinal))continue;
                if(team!=null)e.actor="Host";
                e.x=Mathf.Round(p.x*10)*.1f;e.z=Mathf.Round(p.z*10)*.1f;e.located=true;
            }
        }
    }
}
