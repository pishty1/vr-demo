#if UNITY_EDITOR || FIRST_SHIFT_DEVICE_QA
using System;
using System.Linq;
using UnityEngine;
using FirstShift;

public static class TeamChecks
{
    public static void Run(string folder){
        void Check(bool ok,string reason){if(!ok)throw new Exception("Shared shifts: "+reason);}
        var s=WarehouseShift.Create(92,ShiftMode.Team,3);
        var host=new SharedShift(Station.Host){session=s.id,version=Guid.NewGuid().ToString("N")};
        var guests=new[]{new SharedShift(Station.Picking),new SharedShift(Station.Packing),new SharedShift(Station.Dispatch)};
        TeamFrame Wire(TeamFrame f)=>SharedShift.Decode(SharedShift.Encode(f));
        var hostPos=new Vector3(7.2f,1.65f,-11);
        int delivered=0;
        float now=1;
        for(int n=0;n<160 && !s.Done;n++){
            now+=.55f;
            foreach(var g in guests){
                var hello=Wire(g.MakeFrame(s,new Vector3(10,1.65f,-11),180,false));
                host.AcceptPeer(hello,now,s);
            }
            host.Assign(s,now);
            var state=Wire(host.MakeFrame(s,hostPos,180,false));
            foreach(var g in guests){
                Check(g.ReceiveHost(state,now,out _) && g.session==s.id,"guest failed to receive order");
                Check(state.state.duty==s.duty && state.state.Weight==s.Weight,"guest inventory diverged");
            }
            if(s.duty==Duty.Receive||s.duty==Duty.PutAway){
                Check(host.owner==0 && s.Apply(s.Next),"host receive failed");
                host.version=Guid.NewGuid().ToString("N");continue;
            }
            if(s.duty==Duty.Transit){s.Advance(4);host.version=Guid.NewGuid().ToString("N");continue;}
            int expected=s.duty==Duty.Pick?1:s.duty==Duty.Collect||s.duty==Duty.Deliver||s.Loading?3:2;
            Check(host.owner==expected,"missing team handoff");
            var guest=guests[expected-1];guest.pending=s.Next;
            var at=new Vector3(expected==1?10:expected==2?13:3.5f,1.65f,expected==3?-18:-11);
            var request=Wire(guest.MakeFrame(state.state,at,180,false));
#if UNITY_EDITOR
            if(n<100){
                System.IO.File.WriteAllText(System.IO.Path.Combine(folder,"relay-host"),SharedShift.Encode(state));
                System.IO.File.WriteAllText(System.IO.Path.Combine(folder,"relay-peer"),SharedShift.Encode(request));
            }
#endif
            int before=s.events.Count;
            var other=guests[expected%3];
            other.pending=guest.pending;
            Check(!host.AcceptPeer(Wire(other.MakeFrame(state.state,at,180,false)),now,s),"wrong slot committed");
            other.pending="";
            Check(host.AcceptPeer(request,now,s) && !host.AcceptPeer(request,now,s),"duplicate or rejected scan");
            Check(s.events.Count==before+1 && s.events.Last().actor==guest.local.ToString(),"bad ownership");
            delivered=s.Delivered;
        }
        Check(delivered==3 && s.errors==0 && s.units.All(u=>u.location==(u.damaged?StockLocation.Quarantine:StockLocation.Shipped)),"incorrect shared shipment");
        var open=WarehouseShift.Create(23,ShiftMode.Team,1);
        while(open.duty!=Duty.Pick)open.Apply(open.Next);
        host.Assign(open,now);Check(host.owner==1,"picker missing");
        host.Assign(open,now+7);Check(host.owner==0,"role not released after disconnect");
        Check(!guests[0].Connected(now+7),"guest did not time out");
        Check(SharedShift.Decode("broken")==null,"invalid packet");
        Debug.Log("FIRST_SHIFT_TEAM PASS four endpoints, three orders, serialized inventory, repeated and wrong-role commands, disconnect");
    }
}
#endif
