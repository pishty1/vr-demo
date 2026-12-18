using UnityEngine;

namespace FirstShift
{
    // Each pin is attached to the scene location of a saved decision. It has no input collider.
    public sealed class DecisionWalkthrough
    {
        readonly Transform root;
        readonly BayModel model;
        public DecisionWalkthrough(Transform scene,BayModel model)
        {
            this.model=model;root=new GameObject("Decision markers").transform;root.SetParent(scene,false);
        }
        public void Clear()
        {
            for(int i=root.childCount-1;i>=0;i--){
                var item=root.GetChild(i).gameObject;item.SetActive(false);
                if(Application.isPlaying)Object.Destroy(item);else Object.DestroyImmediate(item);
            }
        }
        public void WaitingArea(FloorBounds area,Vector3 eye,Vector3? cone)
        {
            var parent=new GameObject("Waiting area outline").transform;parent.SetParent(root,false);
            var colour=(Color)new Color32(132,226,202,255);
            var nearLeft=new Vector3(area.minX,.043f,area.minZ);
            float width=area.maxX-area.minX,depth=area.maxZ-area.minZ;
            void Stroke(Vector3 from,Vector3 to,float thickness){
                var line=model.Shape(PrimitiveType.Cube,"Area paint",parent,(from+to)*.5f,new(thickness,.006f,Vector3.Distance(from,to)),colour);
                line.transform.localRotation=Quaternion.LookRotation(to-from);
            }
            var across=Vector3.right*width;var along=Vector3.forward*depth;
            Stroke(nearLeft,nearLeft+across,.038f);Stroke(nearLeft+along,nearLeft+along+across,.038f);
            Stroke(nearLeft,nearLeft+along,.038f);Stroke(nearLeft+across,nearLeft+across+along,.038f);
            for(float diagonal=.34f;diagonal<width+depth;diagonal+=.42f){
                float x1=Mathf.Max(0,diagonal-depth),x2=Mathf.Min(width,diagonal);
                Stroke(nearLeft+new Vector3(x1,0,diagonal-x1),nearLeft+new Vector3(x2,0,diagonal-x2),.013f);
            }
            float side=cone.HasValue&&cone.Value.x<(area.minX+area.maxX)*.5f?area.maxX:area.minX;
            Pin(root.TransformPoint(new Vector3(side,0,area.maxZ)),eye,"BRIEFED AREA",true,false);
        }
        public void Pin(Vector3 position,Vector3 eye,string label,bool expected,bool tray)
        {
            var pin=new GameObject(label).transform;pin.SetParent(root,false);
            pin.position=position+Vector3.up*.04f;
            var toward=pin.position-eye;toward.y=0;if(toward.sqrMagnitude>.0001f)pin.rotation=Quaternion.LookRotation(toward);
            float scale=Mathf.Clamp(toward.magnitude*.28f,.72f,1.32f);
            pin.localScale=Vector3.one*scale;
            var colour=expected?(Color)new Color32(132,226,202,255):BayModel.Gold;
            float height=tray?.21f:.56f;
            model.Shape(PrimitiveType.Cube,"Location stem",pin,new(0,height*.5f,0),new(.016f,height,.016f),colour);
            model.Shape(PrimitiveType.Sphere,"Location",pin,Vector3.zero,Vector3.one*.065f,colour);
            model.Shape(PrimitiveType.Cube,"Marker sign",pin,new(0,height,0),new(.70f,.15f,.027f),BayModel.Ink);
            model.Shape(PrimitiveType.Cube,"Marker edge",pin,new(0,height+.069f,-.014f),new(.70f,.012f,.008f),colour);
            model.Text(pin,label,new(0,height,-.020f),.055f,colour,TextAnchor.MiddleCenter);
        }
    }
}
