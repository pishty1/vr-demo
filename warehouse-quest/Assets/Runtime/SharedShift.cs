using System;
using System.Linq;
using System.Text;
using UnityEngine;

namespace FirstShift
{
    // The host owns every stock mutation. Relaying the current frame again is
    // safe because each successful or rejected action rotates its revision.
    public enum Station { Host, Picking, Packing, Dispatch }
    [Serializable] public sealed class StationPose {
        public int station;
        public float x,z,yaw;
        public string client;
    }
    [Serializable] public sealed class TeamFrame {
        public string session,revision,request;
        public StationPose sender;
        public bool paused;
        public int owner;
        public StationPose[] crew;
        public WarehouseShift state;
    }
    public sealed partial class WarehouseShift
    {
        public WarehouseShift SharedCopy(){
            var copy=(WarehouseShift)MemberwiseClone();
            copy.events=new();copy.trail=new();
            return copy;
        }
    }
    internal sealed class SharedShift
    {
        public readonly Station local;
        public readonly string client=Guid.NewGuid().ToString("N");
        public string session="",version="",pending="";
        public float lastHost=-100;
        public bool paused;
        public int owner;
        public StationPose[] poses=new StationPose[4];
        readonly float[] lastSeen={-100,-100,-100,-100};
        public bool Host=>local==Station.Host;
        public SharedShift(Station station){local=station;}
        public bool Connected(float now)=>Host||now-lastHost<6;
        public bool Mine(float now)=>Connected(now)&&!paused&&owner==(int)local;
        public static string Encode(TeamFrame data)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonUtility.ToJson(data)));
        public static TeamFrame Decode(string packet){
            if(string.IsNullOrEmpty(packet)||packet.Length>64000)return null;
            try{
                var frame=JsonUtility.FromJson<TeamFrame>(Encoding.UTF8.GetString(Convert.FromBase64String(packet)));
                var p=frame?.sender;
                if(p==null||p.station<0||p.station>3||!Guid.TryParseExact(p.client,"N",out _)||
                    !(Math.Abs(p.x)<30 && Math.Abs(p.z)<30 && Math.Abs(p.yaw)<=361))return null;
                return frame;
            }catch(FormatException){return null;}catch(ArgumentException){return null;}
        }
        public bool Assign(WarehouseShift shift,float now){
            if(!Host)return false;
            int prior=owner;
            int slot=shift.incident!=""?0:shift.duty switch {
                Duty.Pick=>1,Duty.Weigh or Duty.Pack or Duty.Print or Duty.Load=>2,
                Duty.Collect or Duty.Deliver or Duty.Palletize or Duty.Release=>3,_=>0
            };
            for(int i=1;i<=3;i++)if(now-lastSeen[i]>=6)poses[i]=null;
            owner=slot>0 && poses[slot]!=null?slot:0;
            return prior!=owner;
        }
        public TeamFrame MakeFrame(WarehouseShift s,Vector3 pos,float yaw,bool stopped){
            var pose=new StationPose{client=client,station=(int)local,x=pos.x,z=pos.z,yaw=yaw};
            poses[(int)local]=pose;
            return new TeamFrame{sender=pose,session=session,revision=version,request=pending,
                paused=stopped,owner=owner,crew=Host?poses:null,state=Host?s.SharedCopy():null};
        }
        public bool AcceptPeer(TeamFrame f,float now,WarehouseShift s){
            if(!Host||f?.sender==null||f.sender.station<1||f.sender.station>3||f.session!=""&&f.session!=session)return false;
            int n=f.sender.station;
            if(poses[n]!=null && poses[n].client!=f.sender.client && now-lastSeen[n]<6)return false;
            lastSeen[n]=now;poses[n]=f.sender;
            if(f.session!=session||f.revision!=version||n!=owner||paused||s.Done||s.incident!=""||string.IsNullOrEmpty(f.request))return false;
            if(!WarehouseShift.Codes.Contains(f.request) && !new[]{"weigh","Small","Large","print","load","collect","01","02","Pallet A","Pallet B","dispatchLoad","accept","hold"}.Contains(f.request))return false;
            int before=s.events.Count;
            s.Apply(f.request);
            if(before==s.events.Count)return false;
            var e=s.events.Last();e.x=f.sender.x;e.z=f.sender.z;e.located=true;e.actor=((Station)n).ToString();
            version=Guid.NewGuid().ToString("N");
            return true;
        }
        public bool ReceiveHost(TeamFrame f,float now,out bool redraw){
            redraw=false;
            if(Host||f?.sender==null||f.sender.station!=0||f.state==null||f.crew?.Length!=4||
                !Guid.TryParseExact(f.revision,"N",out _)||!Guid.TryParseExact(f.session,"N",out _)||
                f.state.mode!=ShiftMode.Team||f.state.id!=f.session||f.state.index<0||f.state.index>=f.state.orders.Count||
                (session!="" && session!=f.session))return false;
            redraw=!Connected(now)||version!=f.revision||paused!=f.paused||owner!=f.owner;
            if(version!=f.revision)pending="";
            version=f.revision;session=f.session;lastHost=now;paused=f.paused;owner=f.owner;poses=f.crew;
            return true;
        }
    }
}
