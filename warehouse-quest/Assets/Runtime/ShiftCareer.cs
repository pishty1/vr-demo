using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace FirstShift
{
    public enum Job { Operative, Receiving, Inspection, Picker, Packer, Dispatcher, Inventory, Supervisor }
    public sealed partial class WarehouseShift
    {
        public Job role;
        public int audits;
        public bool counted;
        public int Stars=>errors==0?3:errors<=2?2:1;
        public int Points=>Done&&!rehearsal?50*Delivered+25*Stars:0;
        public bool PlayerTask=>role switch {
            Job.Receiving=>duty==Duty.Receive||duty==Duty.PutAway,
            Job.Inspection=>duty==Duty.Receive,
            Job.Picker=>duty==Duty.Pick,
            Job.Packer=>duty==Duty.Weigh||duty==Duty.Pack||duty==Duty.Print||duty==Duty.Load,
            Job.Dispatcher=>duty==Duty.Collect||duty==Duty.Deliver||Loading,
            Job.Inventory=>duty==Duty.Count,
            Job.Supervisor=>false,
            _=>true
        };
        public string AuditCode=>Codes[audits%Codes.Length];
        public string[] CountChoices(){
            int n=Available(AuditCode);
            int start=Math.Max(0,n-(audits+Math.Abs(seed%3))%3);
            return new[]{start.ToString(),(start+1).ToString(),(start+2).ToString()};
        }
        // Specialists get an order prepared by the rest of the team. Keep those
        // stock movements in the history and exclude them from individual scoring.
        public void Handoff(){
            for(int i=0;!Done && incident=="" && i<300;i++){
                if(role==Job.Inventory && duty==Duty.Pick && !counted){duty=Duty.Count;return;}
                if((mode==ShiftMode.Scenario||role==Job.Supervisor||mode==ShiftMode.Career||(mode==ShiftMode.Full||Scheduled)) && duty!=Duty.Count){
                    var choices=Options().Where(k=>k!="damage" && !events.Any(e=>e.task=="Radio"&&e.action==k)).ToArray();
                    if(choices.Length>0){
                        string kind=choices[0];
                        if((mode==ShiftMode.Full||Scheduled)||mode==ShiftMode.Career){
                            if(events.Any(e=>e.task=="Radio"&&e.order==Order.number))kind=null;
                            else {
                                var target=new[]{"scanner","missing","belt","dock","route"}[Math.Abs((seed%5+index)%5)];
                                kind=choices.Contains(target)?target:null;
                            }
                        }
                        if(kind!=null&&Inject(kind))return;
                    }
                }
                if(PlayerTask||duty==Duty.Transit)return;
                var prior=correct;
                if(!Apply(Next))throw new InvalidOperationException("Handoff failed at "+duty);
                events.Last().task="Team / "+events.Last().task;
                correct=prior;
            }
        }
    }
    [Serializable] public sealed class ShiftCareer
    {
        public int version=1,xp,completed,bestStars;
        public string checkpoint="",lastPaid="";
        public string Grade=>xp>=500?"Shift lead":xp>=220?"Senior operative":xp>=100?"Operative":"Trainee";
        public int OrderCount=>xp>=220?3:xp>=100?2:1;
        public void Capture(WarehouseShift s){
            if(s.rehearsal||s.mode!=ShiftMode.Career)return;
            if(s.Done && lastPaid!=s.id){
                xp+=s.Points;completed++;bestStars=Math.Max(bestStars,s.Stars);lastPaid=s.id;
            }
            checkpoint=s.Done?"":JsonUtility.ToJson(s);
        }
        public WarehouseShift Restore(){
            if(string.IsNullOrEmpty(checkpoint))return null;
            var saved=JsonUtility.FromJson<WarehouseShift>(checkpoint);
            if(saved==null||saved.mode!=ShiftMode.Career||saved.Done||saved.index<0||saved.index>=saved.orders.Count)
                throw new InvalidDataException("Invalid career checkpoint");
            return saved;
        }
        public static ShiftCareer Read(string path){
            if(!File.Exists(path))return new ShiftCareer();
            var career=JsonUtility.FromJson<ShiftCareer>(File.ReadAllText(path));
            if(career==null||career.version!=1)throw new InvalidDataException("Unknown career version");
            career.Restore();return career;
        }
        public void Write(string path){
            var temp=path+".tmp";
            File.WriteAllText(temp,JsonUtility.ToJson(this));
            if(File.Exists(path))File.Replace(temp,path,null);
            else File.Move(temp,path);
        }
    }
    public sealed partial class WarehouseTrainer
    {
        ShiftCareer career;
        bool careerReadOnly;
        string CareerPath=>Path.Combine(Application.persistentDataPath,"warehouse-career-v1.json");
        void LoadCareer(){
            if(career!=null)return;
            try{career=ShiftCareer.Read(CareerPath);}
            catch(Exception ex){careerReadOnly=true;career=new ShiftCareer();Debug.LogWarning(ex.Message);}
        }
        void SaveCareer(){
            if(shift.rehearsal||shift.mode!=ShiftMode.Career||careerReadOnly)return;
            career.Capture(shift);
            try{career.Write(CareerPath);}
            catch(Exception ex){careerReadOnly=true;Debug.LogWarning(ex.Message);}
        }
        void CountPanel(){
            var face=LevelHeadHeading();
            ui.SetPositionAndRotation(head.position+face*new Vector3(0,.28f,1.12f),face);
            Box(ui,Vector3.zero,new(1.1f,.33f,.024f),BayModel.Slate);
            Text("STOCK CHECK   /   "+shift.AuditCode,-.505f,.118f,.027f,BayModel.Gold);
            Text(shift.feedback.Contains("entered. Recount")?shift.feedback:"How many units are on the rack?",-.505f,.047f,.038f,BayModel.Ivory);
            int n=0;
            foreach(var value in shift.CountChoices())Button("reply-"+value,value,-.34f+.34f*n++,-.075f,.29f,.1f,false);
            model.DrawControlPanel(ui);
        }
    }
}
