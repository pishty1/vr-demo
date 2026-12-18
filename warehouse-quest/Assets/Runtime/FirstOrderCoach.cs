using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        enum Lesson { Move, Turn, Ready }
        Lesson lesson;
        bool Learning=>screen=="coach";
        bool NewStarter=>screen=="home"&&!SideShift&&!missions.Resuming&&!missions.Finished&&missions.Current==0;
        bool welcomePlayed;
        Vector3 practiceOrigin,lookStart;
        float lessonTime,quietTime;
        int hintLevel;
        WarehouseShift coached;
        int lastDecision;
        Duty lastDuty;
        Transform pointer,route;
        string ControlCue=>lesson switch {
            Lesson.Move=>SmoothWalking?"coach-walk":"coach-move",
            Lesson.Turn=>SnapTurnDegrees==0?"coach-look":"coach-turn",
            _=>"coach-ready"
        };

        void BeginControls(){
            Move(new(7.2f,1.65f,-8.8f),new(7.2f,1.65f,-13));
            practiceOrigin=rig.position;
            Teach(Lesson.Move);
        }
        void Teach(Lesson step){
            lesson=step;lessonTime=0;lookStart=LevelHeadHeading()*Vector3.forward;
            RequireCenteredSticks();
            Show("coach");
        }
        void CheckPracticeMove(){
            if(Learning&&lesson==Lesson.Move&&Vector3.ProjectOnPlane(rig.position-practiceOrigin,Vector3.up).sqrMagnitude>.0484f)
                Teach(Lesson.Turn);
        }
        void BeginOrder(){
            LaunchWork(MissionPath.Modes[0],mission:1);
        }
        void ControlPanel(){
            var face=LevelHeadHeading();
            ui.SetPositionAndRotation(head.position+face*new Vector3(0,.045f,1.12f),face);
            Box(ui,Vector3.zero,new(1.16f,.58f,.024f),BayModel.Slate);
            Text("CONTROLS   /   "+((int)lesson+1)+" OF 3",-.52f,.238f,.027f,BayModel.Gold);
            Button("coachReplay","Replay",.152f,.23f,.204f,.061f,false);
            Button("sound",SoundLabel,.4f,.23f,.228f,.061f,false);
            Text(lesson==Lesson.Move?"Move a little":lesson==Lesson.Turn?"Turn to look around":"Start your first order",-.52f,.137f,.052f,BayModel.Ivory);
            var lines=Wrap(radio.TaskCaption(ControlCue),48).Split('\n');
            for(int i=0;i<lines.Length;i++)
                FitDispatchText(Text(lines[i],-.52f,.041f-i*.055f,.034f,BayModel.Ivory),1.04f,.035f);
            Button("coachExit","Back to reception",-.266f,-.205f,.50f,.085f,false);
            Button("skipCoach",lesson==Lesson.Ready?"Start with trigger":"Skip controls",.266f,-.205f,.50f,.085f,lesson==Lesson.Ready);
            model.DrawControlPanel(ui);
        }
        void TickCoach(float dt){
            if(NewStarter&&!welcomePlayed&&continuousHeadPose){
                welcomePlayed=true;radio.ReadTask("coach-welcome");
            }
            if(!Learning)return;
            CheckPracticeMove();
            if(lesson==Lesson.Turn&&SnapTurnDegrees==0&&Vector3.Angle(lookStart,LevelHeadHeading()*Vector3.forward)>=12)
                Teach(Lesson.Ready);
            float before=lessonTime;lessonTime+=dt;
            if(before<15&&lessonTime>=15&&floorHand<0)radio.ReadTask(ControlCue);
        }
        bool Guided=>Working&&!WorkModal&&!shift.rehearsal&&shift.mission==1;
        void SetCoach(){
            for(int i=0;i<2;i++){
                bool stick=Learning&&(lesson==Lesson.Move&&i==(SmoothWalking?0:1)||lesson==Lesson.Turn&&SnapTurnDegrees!=0&&i==1);
                hands[i].Highlight(NewStarter,stick,Learning&&lesson==Lesson.Ready);
            }
            if(Learning)radio.ReadTask(ControlCue);
            if(pointer)pointer.gameObject.SetActive(false);
            if(route)route.gameObject.SetActive(false);
            quietTime=0;hintLevel=0;
            if(screen=="workDone"&&shift.mission==1&&!shift.rehearsal&&coached==shift){
                radio.ReadTask("coach-done");coached=null;
            }
            if(!Guided)return;
            if(!pointer){
                pointer=Chevron("Station guide");
                route=Chevron("Aisle guide");
            }
            UpdateDirections();
            // Opening a menu and returning must not replay the same decision.
            if(coached==shift&&lastDuty==shift.duty&&lastDecision==shift.events.Count)return;
            bool wrong=shift.events.Count>0&&!shift.events[shift.events.Count-1].accepted;
            coached=shift;lastDecision=shift.events.Count;lastDuty=shift.duty;
            if(wrong&&shift.duty==Duty.Receive)radio.ReadTask(shift.Incoming.damaged?"coach-split":"coach-intact");
            else radio.ReadTask(TaskLines(shift,false,false));
        }
        Transform Chevron(string name){
            var root=WorkPart(name,Vector3.zero);
            for(int side=-1;side<=1;side+=2){
                var bar=model.Shape(PrimitiveType.Cube,"Guide arm",root,new(.063f*side,.052f,0),new(.196f,.046f,.025f),BayModel.Gold);
                bar.transform.localRotation=Quaternion.Euler(0,0,side*40);
            }
            return root;
        }
        Vector3 StationPoint(){
            switch(shift.duty){
                case Duty.Receive:return new(7.2f,2.43f,-13.33f);
                case Duty.PutAway:case Duty.Pick:return new(9.08f,2.51f,-13.36f);
                case Duty.Weigh:case Duty.Pack:case Duty.Print:return new(13.27f,2.43f,-13.33f);
                case Duty.Load:return new(15,1.4f,-12.62f);
                case Duty.Collect:case Duty.Transit:return new(15,1.6f,-17.68f);
                default:return new(shift.Order.door=="01"?-3.5f:3.5f,1.64f,-19.35f);
            }
        }
        void UpdateDirections(){
            var target=StationPoint();
            pointer.gameObject.SetActive(!shift.Loading);
            pointer.SetPositionAndRotation(target,Look(target-head.position));
            // Follow the open aisles around the belt and reserve racks.
            var p=head.position;
            if(shift.duty==Duty.Transit||shift.duty==Duty.Collect){
                if(p.z> -12.3f&&p.x<16)target=new(16.65f,0,-11.12f);
                else if(p.z> -16)target=new(16.65f,0,-16.4f);
            }else if(shift.duty==Duty.Deliver&&!shift.routeClosed){
                if(p.x>14&&p.z> -18.25f)target=new(16.65f,0,-18.72f);
                else if(p.x>4)target=new(3.5f,0,-18.72f);
            }
            var delta=target-p;delta.y=0;
            bool show=delta.sqrMagnitude>(target.y==0?1.96f:6.25f)&&!shift.Loading&&!shift.routeClosed&&floorHand<0;
            if(route.gameObject.activeSelf!=show)route.gameObject.SetActive(show);
            if(!show)return;
            var at=p+delta.normalized*1.15f;at.y=.038f;
            route.SetPositionAndRotation(at,Look(delta)*Quaternion.Euler(-90,0,0));
        }
        string HintCue(){
            if(!Guided||shift.Loading||shift.routeClosed)return "coach-help";
            var station=StationPoint()-head.position;
            float angle=Vector3.SignedAngle(LevelHeadHeading()*Vector3.forward,Vector3.ProjectOnPlane(station,Vector3.up),Vector3.up);
            if(Mathf.Abs(angle)>55&&SnapTurnDegrees!=0)return angle<0?"coach-left":"coach-right";
            return station.magnitude>3.5f?"coach-near":"coach-aim";
        }
        void TickHints(float dt){
            if(shift.rehearsal||shift.mission<1||shift.mission>2)return;
            if(Guided)UpdateDirections();
            if(shift.duty==Duty.Transit||shift.duty==Duty.Unload&&!shift.AtBay||floorHand>=0||heldStock)return;
            quietTime+=dt;
            if(hintLevel==0&&quietTime>=15){
                hintLevel=1;
                string key=HintCue();
                radio.ReadTask(key);
                if(shift.events.Count>0&&!shift.events[shift.events.Count-1].accepted)return;
                string tip=key switch {
                    "coach-left"=>"Look left for the gold arrow",
                    "coach-right"=>"Look right for the gold arrow",
                    "coach-near"=>"Move closer   /   A or X for task",
                    _=>"A or X for task   /   Trigger to select"
                };
                foreach(var panel in statusLines)SetWorkText(panel,tip,2.2f,.084f);
            }else if(Guided&&hintLevel==1&&quietTime>=30){
                hintLevel=2;radio.ReadTask(TaskLines(shift,false,false));
            }
        }
    }
}
