using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        LineRenderer landingRing;
        TextMesh movementLabel;
        int floorHand=-1;
        bool wasValid;
        const float BodyRadius=.21f;
        const float WalkSpeed=.75f;
        Vector2 walkVelocity;
        bool turning;
        internal bool SmoothWalking { get; private set; }
        internal int SnapTurnDegrees { get; private set; } = 15;

        internal void SetSnapTurnDegrees(int degrees){
            if(degrees!=0 && degrees!=15 && degrees!=30)
                throw new System.ArgumentOutOfRangeException(nameof(degrees));
            SnapTurnDegrees=degrees;
        }

        internal void SetSmoothWalking(bool enabled){
            EndFloorAim();
            walkVelocity=Vector2.zero;
            SmoothWalking=enabled;
        }

        void RequireCenteredSticks(){
            EndFloorAim();
            foreach(var hand in hands)hand.stickLatched=true;
            walkVelocity=Vector2.zero;turning=false;
        }

        void BuildFloorTargets(){
            landingRing=new GameObject("Teleport landing").AddComponent<LineRenderer>();
            landingRing.transform.SetParent(transform,false);
            landingRing.useWorldSpace=false;landingRing.loop=true;landingRing.positionCount=40;
            landingRing.startWidth=landingRing.endWidth=.035f;
            landingRing.sharedMaterial=model.Flat(new Color32(95,209,232,255));
            for(int n=0;n<landingRing.positionCount;n++){
                float angle=n*Mathf.PI*2/landingRing.positionCount;
                landingRing.SetPosition(n,new Vector3(Mathf.Cos(angle)*BodyRadius,0,Mathf.Sin(angle)*BodyRadius));
            }
            movementLabel=model.Text(transform,"Release to move",Vector3.zero,.027f,BayModel.Ivory,TextAnchor.MiddleCenter);
            landingRing.gameObject.SetActive(false);movementLabel.gameObject.SetActive(false);
        }

        Vector3 TaskEye(string id){
            if(Record.FreeConeTask||Record.RouteTrial){
                var rule=Record.waitingFloor;
                return transform.TransformPoint(id=="junction"?rule.sideEye:rule.approachEye);
            }
            return BayModel.Point(views[id].eye);
        }

        void EndFloorAim(){
            if(floorHand<0)return;
            floorHand=-1;wasValid=false;
            landingRing.gameObject.SetActive(false);movementLabel.gameObject.SetActive(false);
            if(ui)ui.gameObject.SetActive(screen!="task"||!taskCardHidden);
        }

        // Floor paint carries information. Only the physical bay and solid objects limit travel.
        string LandingRestriction(Vector3 from,Vector3 to){
            var rule=Record.waitingFloor;
            var local=transform.InverseTransformPoint(to);
            var floor=rule.floor;
            floor.minZ=DispatchEnd;
            if(touring)floor=TourBounds;
            if(local.x<floor.minX+BodyRadius||local.x>floor.maxX-BodyRadius||
               local.z<floor.minZ+BodyRadius||local.z>floor.maxZ-BodyRadius)return "Aim inside the warehouse";
            Vector3 bottom=from+Vector3.up*(BodyRadius+.06f),top=from+Vector3.up*1.55f;
            Vector3 step=to-from;
            int mask=1<<WaitingFloor.SurfaceLayer;
            if(Physics.CheckCapsule(bottom+step,top+step,BodyRadius,mask,QueryTriggerInteraction.Ignore)||
               Physics.CapsuleCast(bottom,top,BodyRadius,step.normalized,step.magnitude,mask,QueryTriggerInteraction.Ignore))return "Choose clear floor around the obstacle";
            return null;
        }

        bool AimAtFloor(HandPose pose,out Vector3 end){
            Vector3 direction=pose.aim*Vector3.forward;
            end=pose.origin+direction*3;
            string reason="Point at open floor";
            if(Physics.Raycast(pose.origin,direction,out var hit,24,1<<WaitingFloor.SurfaceLayer)){
                end=hit.point;
                var bounds=Record.waitingFloor.floor;bounds.minZ=DispatchEnd;
                if(touring){
                    if(paving.Contains(hit.collider) && Mathf.Abs(hit.point.y-walkingHeight)<.04f && flight<0 && Vector3.Dot(hit.normal,Vector3.up)>.95f){
                        var start=head.position;start.y=end.y;
                        reason=LandingRestriction(start,end);
                    }
                }else if(Record.waitingFloor.TryPoint(hit,transform,out var floor,bounds)){
                    end=transform.TransformPoint(floor);
                    var from=head.position;from.y=end.y;
                    reason=LandingRestriction(from,end);
                }
            }
            bool valid=reason==null;
            landingRing.gameObject.SetActive(valid);
            if(valid)landingRing.transform.position=end+transform.up*(WaitingFloor.PaintHeight+.016f);
            movementLabel.text=reason??"Release to move";
            var label=movementLabel.transform;
            label.position=Vector3.MoveTowards(pose.origin,end,.85f)+Vector3.up*.07f;
            label.rotation=Quaternion.LookRotation(label.position-head.position,Vector3.up);
            return valid;
        }

        Quaternion LevelHeadHeading(){
            var direction=Vector3.ProjectOnPlane(head.forward,Vector3.up);
            if(direction.sqrMagnitude<.001f)direction=Vector3.Cross(head.right,Vector3.up);
            return Look(direction);
        }

        void TeleportTo(Vector3 point){
            var from=head.position;
            var eye=point;eye.y=from.y;
            Blink();
            rig.position+=eye-from;
            // Keep the rig orientation and seated calibration intact, even looking straight down.
            heading=LevelHeadHeading();
            anchorEye=eye;anchorEye.y=transform.position.y+viewEyeHeight;
            TraceWork(true);
            TrackDispatchTravel(from,head.position);
            if(screen=="task"){
                var spawn=Record.Current.spawn_anchor_id;
                var distanceFromStart=eye-TaskEye(spawn);distanceFromStart.y=0;
                viewpointId=distanceFromStart.sqrMagnitude<.01f?spawn:"floor";
                // Leave the work order where it was. B/Y can call it to the new position.
            }
        }

        bool CanTravel => (screen=="cover" && !atGallery) || Learning && lesson==Lesson.Move || Working || IsDispatch || screen=="home" || screen=="task" || DemoCanMove || screen=="demoResult";
        bool TryWalk(Vector3 step){
            if(step.sqrMagnitude<.0000001f)return false;
            var from=head.position;from.y=transform.position.y+(touring?walkingHeight:0);
            if(touring && StairStep(from,ref step,out bool allowed)){
                if(!allowed)return false;
            }else if(LandingRestriction(from,from+step)!=null)return false;
            rig.position+=step;anchorEye+=step;
            TrackDispatchTravel(from,from+step);
            if(screen=="task")viewpointId="floor";
            return true;
        }
        void Walk(Vector2 stick,float elapsed){
            float magnitude=stick.magnitude;
            if(magnitude<=.20f || elapsed<=0){walkVelocity=Vector2.zero;return;}
            if(Vector2.Dot(stick,walkVelocity)<0)walkVelocity=Vector2.zero;
            var target=stick.normalized*(Mathf.InverseLerp(.20f,1f,magnitude)*WalkSpeed);
            walkVelocity=Vector2.MoveTowards(walkVelocity,target,2f*elapsed);
            Vector3 step=Look(head.forward)*new Vector3(walkVelocity.x,0,walkVelocity.y)*elapsed;
            if(!TryWalk(step)){
                // Slide parallel to a shelf instead of sticking on its corner.
                if(!TryWalk(Vector3.right*step.x))TryWalk(Vector3.forward*step.z);
            }
        }
        bool MovementInput(int i,HandPose p,float elapsed){
            var hand=hands[i];
            elapsed=Mathf.Clamp(elapsed,0,.05f);
            bool neutral=p.stick.sqrMagnitude<=.04f;
            if(neutral){hand.stickLatched=false;if(i==1)turning=false;}
            bool interacting=screen=="coverPause"||WorkModal||owner>=0||(IsDemo&&demoGuide)||(IsDispatch&&dispatchControls)||p.trigger||p.grip||p.menu||p.secondary||p.stickClick||
                hands[0].pressed!=null||hands[1].pressed!=null;
            if(hadTrackedHead&&!continuousHeadPose){
                EndFloorAim();
                if(!neutral)hand.stickLatched=true;
                if(i==0)walkVelocity=Vector2.zero;else turning=false;
                return false;
            }
            if(floorHand>=0&&floorHand!=i){
                if(!neutral)hand.stickLatched=true;
                if(interacting)EndFloorAim();
                if(i==0)walkVelocity=Vector2.zero;else turning=false;
                hand.pressed=null;hand.Paint(p,p.origin,false,false);return true;
            }
            if(floorHand<0){
                if(interacting || hand.stickLatched){
                    if(!neutral)hand.stickLatched=true;
                    if(i==0)walkVelocity=Vector2.zero;else turning=false;
                    return false;
                }
                if(i==0 && SmoothWalking){
                    if(CanTravel)Walk(p.stick,elapsed);else walkVelocity=Vector2.zero;
                    return false;
                }
                if(neutral)return false;
                // A sideways gesture can neither repeat the turn nor arm a teleport
                // until the stick has returned to its centre dead zone.
                float lateral=Mathf.Abs(p.stick.x);
                if(i==1 && (turning || lateral>.30f && lateral>Mathf.Abs(p.stick.y))){
                    turning=true;
                    if(lateral>=.72f && lateral>Mathf.Abs(p.stick.y)*1.3f){
                        hand.stickLatched=true;
                        if(SnapTurnDegrees>0&&(!Learning||lesson==Lesson.Turn)){
                            Blink();
                            rig.RotateAround(head.position,Vector3.up,Mathf.Sign(p.stick.x)*SnapTurnDegrees);
                            if(Learning)Teach(Lesson.Ready);
                        }
                    }
                    hand.Paint(p,p.origin,false,false);return true;
                }
                if(!CanTravel || p.stick.y<=.65f || Mathf.Abs(p.stick.x)>=.55f)return false;
                hand.stickLatched=true;
                floorHand=i;
                // Keep task signs visible while aiming a teleport.
                if(!IsDispatch && screen!="demoReceive" && screen!="demoGate")ui.gameObject.SetActive(false);
                movementLabel.gameObject.SetActive(true);
            }
            if(interacting||p.stick.y<-.5f){
                EndFloorAim();hand.Paint(p,p.origin,false,false);return true;
            }
            bool valid=AimAtFloor(p,out var end);
            if(valid&&!wasValid)hand.Pulse(.14f,.024f);
            wasValid=valid;hand.Paint(p,end,valid,true);
            if(neutral){
                EndFloorAim();
                if(valid){TeleportTo(end);CheckPracticeMove();hand.Pulse(.35f,.04f);}
            }
            return true;
        }

    }
}
