using System;
using System.IO;
using UnityEngine;

namespace FirstShift
{
    [Serializable] internal sealed class MissionPath
    {
        internal static readonly ShiftMode[] Modes={ShiftMode.Training,ShiftMode.Day,ShiftMode.Scenario,ShiftMode.Extended};
        internal static readonly string[] Titles={"Your first order","Two deliveries","Disrupted shift","Three deliveries"};
        internal static readonly string[] Briefs={
            "Practise the controls, then ship one order.\nPoint at Start. Squeeze and release the trigger.",
            "Match two arrivals at Bay 03.\nShip each order before releasing the next.",
            "Keep two orders moving through disruptions.\nListen for radio calls and check your route.",
            "Process three deliveries at Bay 03.\nCheck the arrivals clock above Stock Control."};
        public int completed;
        public string checkpoint="",lastCompleted="";
        internal bool Finished=>completed==Modes.Length;
        internal int Current=>Finished?0:completed;
        internal bool Resuming=>!string.IsNullOrEmpty(checkpoint);
        internal string Action=>Resuming?"Resume mission "+(Current+1):Finished?"Replay from mission 1":"Start mission "+(Current+1);
        internal WarehouseShift Restore(){
            if(!Resuming)return null;
            var s=JsonUtility.FromJson<WarehouseShift>(checkpoint);
            if(s==null||Finished||s.mission!=Current+1||s.mode!=Modes[Current]||s.Done||s.rehearsal||
                s.orders==null||s.index<0||s.index>=s.orders.Count||s.units==null||s.events==null)
                throw new InvalidDataException("Invalid mission save");
            return s;
        }
        internal bool Capture(WarehouseShift s){
            if(s.mission==0||s.rehearsal||s.id==lastCompleted||s.mission!=Current+1||s.mode!=Modes[Current])return false;
            if(Finished)completed=0;
            if(s.Done){lastCompleted=s.id;completed++;checkpoint="";}
            else checkpoint=JsonUtility.ToJson(s);
            return true;
        }
        internal static MissionPath Read(string file){
            if(!File.Exists(file))return new MissionPath();
            var data=JsonUtility.FromJson<MissionPath>(File.ReadAllText(file));
            if(data==null||data.completed<0||data.completed>Modes.Length)throw new InvalidDataException("Unknown mission");
            data.Restore();return data;
        }
        internal void Write(string file){
            string tmp=file+".tmp";
            File.WriteAllText(tmp,JsonUtility.ToJson(this));
            if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
        }
    }
    public sealed partial class WarehouseShift
    {
        public int mission;
        public string MissionStep=>duty switch {
            Duty.Unload=>"Bay 03",
            Duty.Receive or Duty.PutAway=>"1 / 6   Goods in",
            Duty.Pick=>"2 / 6   Picking",
            Duty.Weigh or Duty.Pack=>"3 / 6   Packing",
            Duty.Print or Duty.Load=>"4 / 6   Labelling",
            Duty.Transit or Duty.Collect or Duty.Deliver=>"5 / 6   Dispatch",
            Duty.Palletize or Duty.Release=>"6 / 6   Loading",
            _=>"Complete"
        };
    }
    public sealed partial class WarehouseTrainer
    {
        internal MissionPath missions=new();
        bool missionSaveFailed;
        string MissionFile=>Path.Combine(Application.persistentDataPath,"warehouse-missions-v1.json");
        void ReadMissions(){
#if !UNITY_EDITOR && !FIRST_SHIFT_DEVICE_QA
            try{missions=MissionPath.Read(MissionFile);}
            catch(Exception e){missionSaveFailed=true;Debug.LogWarning(e.Message);}
#endif
        }
        void SaveMission(){
            if(!missions.Capture(shift)||missionSaveFailed)return;
#if !UNITY_EDITOR && !FIRST_SHIFT_DEVICE_QA
            try{missions.Write(MissionFile);}
            catch(Exception e){missionSaveFailed=true;Debug.LogWarning(e.Message);}
#endif
        }
        bool SideShift=>shift!=null&&!shift.Done&&shift.mission==0;
        void StartMission(){
            if(SideShift){LaunchWork(shift.mode,true);return;}
            int n=missions.Current;
            var saved=missions.Restore();
            if(saved!=null){shift=saved;LaunchWork(saved.mode,true);return;}
            if(n==0){BeginControls();return;}
            LaunchWork(MissionPath.Modes[n],mission:n+1);
        }
    }
}
