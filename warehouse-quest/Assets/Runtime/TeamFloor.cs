using System;
using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        internal SharedShift team;
        float nextTeamTick;
        bool wasConnected;
        readonly Transform[] colleagues=new Transform[4];
        bool TeamGuest=>team!=null&&!team.Host;
        bool AwaitTeam=>team!=null && !team.Mine(Time.unscaledTime);
        string Assignment=>team==null?"":!team.Connected(Time.unscaledTime)?"Waiting for USB host":
            team.paused?"Host paused":team.pending!=""?"Sending scan":((Station)team.owner).ToString()+" on task";
        void StartTeam(Station slot){
            team=new SharedShift(slot);wasConnected=team.Host;
            LaunchWork(ShiftMode.Team);
        }
        void TeamPanel(){
            if(team==null)return;
            if(team.Host){
                team.session=shift.id;team.version=workToken;
                team.Assign(shift,Time.unscaledTime);
            }
            if(Working){
                foreach(var panel in statusLines)
                    SetWorkText(panel,AwaitTeam?Assignment:shift.feedback==""?"Your turn · "+team.local:shift.feedback,2.2f,.08f);
            }
        }
        void EndLink(){
            if(team==null)return;
            foreach(var marker in colleagues)if(marker)marker.gameObject.SetActive(false);
#if UNITY_ANDROID && !UNITY_EDITOR
            supervisor.CallStatic("teamPublish","");
#endif
            team=null;
        }
        void CrewMarkers(){
            for(int n=0;n<4;n++){
                var pose=team.poses[n];
                bool visible=pose!=null && !string.IsNullOrEmpty(pose.client) && n!=(int)team.local && team.Connected(Time.unscaledTime);
                if(!visible){if(colleagues[n])colleagues[n].gameObject.SetActive(false);continue;}
                if(!colleagues[n]){
                    var avatar=colleagues[n]=WorkPart("Peer "+(Station)n,Vector3.zero);
                    Color vest=n==0?Amber:(Color)new Color32(47,153,172,255);
                    model.Shape(PrimitiveType.Capsule,"Vest",avatar,new(0,1.21f,0),new(.41f,.37f,.28f),vest,true);
                    HallBox("Band",new(0,1.14f,0),new(.42f,.065f,.29f),BayModel.Ivory,false,avatar);
                    model.Shape(PrimitiveType.Sphere,"Headset",avatar,new(0,1.65f,0),new(.245f,.27f,.245f),BayModel.Ink,true);
                    HallBox("Visor",new(0,1.65f,.092f),new(.224f,.117f,.113f),BayModel.Ivory,false,avatar);
                    foreach(float side in new[]{-1,1}){
                        model.Shape(PrimitiveType.Capsule,"Leg",avatar,new(side*.107f,.52f,0),new(.155f,.49f,.177f),BayModel.Ink,true);
                        model.Shape(PrimitiveType.Capsule,"Arm",avatar,new(side*.239f,1.22f,.039f),new(.123f,.292f,.138f),Steel,true);
                    }
                    WorkText(avatar,((Station)n).ToString(),new(0,1.98f,0),.1f,.97f,BayModel.Gold);
                }
                var peer=colleagues[n];
                var pos=new Vector3(pose.x,0,pose.z);
                peer.gameObject.SetActive(Vector3.Distance(pos,dispatchHall.InverseTransformPoint(head.position)-Vector3.up*1.65f)>.68f);
                peer.localPosition=pos;peer.localRotation=Quaternion.Euler(0,pose.yaw,0);
                peer.GetComponentInChildren<TextMesh>(true).transform.rotation=Look(peer.position-head.position);
            }
        }
        internal void ReceiveTeam(string packet){
            if(team==null||!OnShift)return;
            var f=SharedShift.Decode(packet);
            if(f==null)return;
            float now=Time.unscaledTime;
            if(team.Host){
                if(!Working||pausedBySystem)return;
                if(team.AcceptPeer(f,now,shift)){AdvanceTeam();return;}
                if(team.Assign(shift,now))Show("work");
            }else if(team.ReceiveHost(f,now,out var redraw)){
                wasConnected=true;
                if(redraw){
                    shift=f.state;Show(shift.Done?"workDone":screen=="workPause"?"workPause":"work");
                }else {
                    shift.seconds=f.state.seconds;shift.beltTime=f.state.beltTime;
                }
            }
            CrewMarkers();
        }
        internal string SendTeam(){
            if(team==null||!OnShift)return "";
            return SharedShift.Encode(team.MakeFrame(shift,dispatchHall.InverseTransformPoint(head.position),
                LevelHeadHeading().eulerAngles.y,pausedBySystem||screen=="workPause"));
        }
        void TickLink(){
            if(team==null||!OnShift)return;
            float now=Time.unscaledTime;
            if(now<nextTeamTick)return;
            nextTeamTick=now+.18f;
#if UNITY_ANDROID && !UNITY_EDITOR
            for(int n=0;n<4;n++){
                string packet=supervisor.CallStatic<string>("teamConsume");
                if(string.IsNullOrEmpty(packet))break;
                ReceiveTeam(packet);
            }
#endif
            if(team.Host && team.Assign(shift,now) && Working)Show("work");
            if(!team.Host && wasConnected && !team.Connected(now)){
                wasConnected=false;team.pending="";if(Working)Show("work");
            }
            CrewMarkers();
#if UNITY_ANDROID && !UNITY_EDITOR
            supervisor.CallStatic("teamPublish",SendTeam());
#endif
        }
    }
}
