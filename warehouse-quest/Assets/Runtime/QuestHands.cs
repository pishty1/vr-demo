using UnityEngine;
using UnityEngine.XR;

namespace FirstShift
{
    public struct HandPose {
        public bool tracked,trigger,grip,menu,secondary,stickClick;
        public Vector2 stick;
        public Vector3 origin,position; public Quaternion aim,rotation;
    }
    public class HitZone : MonoBehaviour {
        public string kind,id;
        public static HitZone Add(Transform parent,string kind,string id,Vector3 local,Vector3 size,int layer=8){
            var go=new GameObject(id+" hit");go.transform.SetParent(parent,false);go.transform.localPosition=local;go.layer=layer;
            go.AddComponent<BoxCollider>().size=size;var zone=go.AddComponent<HitZone>();zone.kind=kind;zone.id=id;return zone;
        }
    }
    public sealed class QuestHand {
        static readonly InputFeatureUsage<Vector3> PointerPosition=new("PointerPosition");
        static readonly InputFeatureUsage<Quaternion> PointerRotation=new("PointerRotation");
        public readonly Transform grip; public bool triggerWas, gripWas, menuWas, secondaryWas, stickLatched;
        public bool syncTriggerAndGrip;
        public string pressed,hover; public int pressedRevision;
        readonly XRNode node; readonly LineRenderer line; readonly GameObject tip; readonly Material normal,focus;
        readonly Renderer gripVisual,triggerVisual;
        readonly Material triggerBase;
        readonly GameObject stickCue,primaryCue;
        internal void Highlight(bool trigger,bool stick,bool primary){
            triggerVisual.sharedMaterial=trigger?focus:triggerBase;
            stickCue.SetActive(stick);primaryCue.SetActive(primary);
        }
        internal void ShowController(bool visible){
            if(gripVisual.enabled==visible)return;
            gripVisual.enabled=triggerVisual.enabled=visible;
        }
        public QuestHand(int index,Transform rig,BayModel model){
            node=index==0?XRNode.LeftHand:XRNode.RightHand;grip=new GameObject(node.ToString()).transform;grip.SetParent(rig,false);
            gripVisual=model.Shape(PrimitiveType.Capsule,"Grip",grip,new(0,-.028f,0),new(.052f,.062f,.056f),BayModel.Ivory).GetComponent<Renderer>();
            triggerVisual=model.Shape(PrimitiveType.Sphere,"Trigger",grip,new(0,.008f,.032f),new(.035f,.03f,.03f),BayModel.Ink).GetComponent<Renderer>();
            triggerBase=triggerVisual.sharedMaterial;
            float side=index==0?-1:1;
            stickCue=model.Shape(PrimitiveType.Cylinder,"Thumbstick cue",grip,new(-side*.012f,.036f,.008f),new(.022f,.006f,.022f),BayModel.Gold);
            primaryCue=model.Shape(PrimitiveType.Cylinder,"Primary cue",grip,new(side*.014f,.032f,-.012f),new(.02f,.004f,.02f),BayModel.Gold);
            line=new GameObject(node+" pointer").AddComponent<LineRenderer>();line.transform.SetParent(rig,false);line.useWorldSpace=true;line.positionCount=2;
            normal=model.Flat(new Color32(132,174,164,255));focus=model.Flat(BayModel.Gold);
            line.startWidth=.003f;line.endWidth=.006f;line.sharedMaterial=normal;
            tip=model.Shape(PrimitiveType.Sphere,"Pointer tip",rig,Vector3.zero,Vector3.one*.022f,BayModel.Gold);
            grip.gameObject.SetActive(false);Paint(default,Vector3.zero,false,false);
        }
        public HandPose Read(Transform rig){
            var d=InputDevices.GetDeviceAtXRNode(node);var p=new HandPose();
            if(!d.isValid||!d.TryGetFeatureValue(CommonUsages.devicePosition,out var pos)||!d.TryGetFeatureValue(CommonUsages.deviceRotation,out var rot))return p;
            if(d.TryGetFeatureValue(CommonUsages.isTracked,out var tracked)&&!tracked)return p;
            if(!d.TryGetFeatureValue(PointerPosition,out var origin))origin=pos;
            if(!d.TryGetFeatureValue(PointerRotation,out var aim))aim=rot;
            d.TryGetFeatureValue(CommonUsages.primary2DAxis,out p.stick);
            d.TryGetFeatureValue(CommonUsages.primary2DAxisClick,out p.stickClick);
            d.TryGetFeatureValue(CommonUsages.triggerButton,out bool trigger);d.TryGetFeatureValue(CommonUsages.trigger,out float t);
            d.TryGetFeatureValue(CommonUsages.gripButton,out bool gripDown);d.TryGetFeatureValue(CommonUsages.grip,out float g);
            d.TryGetFeatureValue(CommonUsages.secondaryButton,out p.secondary);
            d.TryGetFeatureValue(CommonUsages.primaryButton,out p.menu);p.tracked=true;p.trigger=trigger||t>.65f;p.grip=gripDown||g>.65f;
            p.position=rig.TransformPoint(pos);p.rotation=rig.rotation*rot;p.origin=rig.TransformPoint(origin);p.aim=rig.rotation*aim;return p;
        }
        public void TrackGrip(HandPose p){
            grip.gameObject.SetActive(p.tracked);
            if(p.tracked)grip.SetPositionAndRotation(p.position,p.rotation);
        }
        public void Paint(HandPose p,Vector3 end,bool over,bool showRay){
            line.enabled=p.tracked&&showRay;tip.SetActive(line.enabled&&over);
            if(!p.tracked)return;
            line.sharedMaterial=over?focus:normal;line.SetPosition(0,p.origin);line.SetPosition(1,end);tip.transform.position=end;
        }
        public void Pulse(float amplitude=.26f,float time=.032f){var device=InputDevices.GetDeviceAtXRNode(node);if(device.isValid&&device.TryGetHapticCapabilities(out var h)&&h.supportsImpulse)device.SendHapticImpulse(0,amplitude,time);}
    }
}
