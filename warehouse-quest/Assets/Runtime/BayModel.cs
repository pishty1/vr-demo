using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FirstShift
{
    [Serializable] public class BayView { public string id; public float[] eye, aim; }
    [Serializable] public class BayMark { public string kind,id; public float[] position,sign,view; public float yaw; }
    [Serializable] public class BayLayout { public BayView[] views; public BayMark[] markers; }
    [Serializable] class BakedBatch { public string finish,image,position,normal,uv,color,indices; public bool lit,floorDetail; }
    [Serializable] class BakedPart { public string id; public BakedBatch[] batches; }
    [Serializable] class BakedScene { public BakedPart[] parts; }

    public sealed class BayModel
    {
        public readonly BayLayout layout;
        readonly Dictionary<string,List<(Mesh mesh, Material material, bool floorDetail)>> parts=new();
        readonly Dictionary<string,Material> materials=new();
        public static Vector3 Point(float[] p,int i=0) => new(p[i],p[i+1],-p[i+2]);
        public static Quaternion Facing(float fromThreeYaw) => Quaternion.Euler(0,-fromThreeYaw*Mathf.Rad2Deg,0);
        public static readonly Color Slate=new Color32(41,57,79,255), Gold=new Color32(242,202,111,255), Ink=new Color32(23,30,43,255), Ivory=new Color32(250,244,220,255);
        public static readonly Color FrameSteel=new Color32(86,99,116,255);
        public static readonly Color InboundSign=new Color32(27,88,171,255);
        readonly Material surface,lettering;
        readonly List<Material> panelMaterials=new();
        readonly Dictionary<(Material,int),Material> panelFills=new();
        Material panelLettering;
        public readonly Font font;
        public BayModel(Material template)
        {
            surface=template;font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            font.RequestCharactersInTexture("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,!?-:·/()",80);
            lettering=new Material(Resources.Load<Shader>("BayText"));RefreshFont(font);
            Font.textureRebuilt+=RefreshFont;
            layout=JsonUtility.FromJson<BayLayout>(Resources.Load<TextAsset>("Bay/layout").text);
            var scene=JsonUtility.FromJson<BakedScene>(Resources.Load<TextAsset>("Bay/geometry").text);
            foreach(var part in scene.parts){
                var batches=new List<(Mesh,Material,bool)>();
                foreach(var b in part.batches){
                    var pos=Floats(b.position);var norms=Floats(b.normal);var texcoords=Floats(b.uv);var rgb=Convert.FromBase64String(b.color);
                    int count=pos.Length/3; var vertices=new Vector3[count];var normals=new Vector3[count];var uvs=new Vector2[count];var colors=new Color32[count];
                    for(int i=0;i<count;i++){vertices[i]=new(pos[i*3],pos[i*3+1],pos[i*3+2]);normals[i]=new(norms[i*3],norms[i*3+1],norms[i*3+2]);uvs[i]=new(texcoords[i*2],texcoords[i*2+1]);colors[i]=new(rgb[i*4],rgb[i*4+1],rgb[i*4+2],255);}
                    var bytes=Convert.FromBase64String(b.indices);var indices=new int[bytes.Length/4];Buffer.BlockCopy(bytes,0,indices,0,bytes.Length);
                    var mesh=new Mesh{name=part.id,indexFormat=count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                    mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uvs;mesh.colors32=colors;mesh.triangles=indices;mesh.RecalculateBounds();mesh.UploadMeshData(part.id!="bay");
                    if(!string.IsNullOrEmpty(b.finish)){batches.Add((mesh,Finish(b.finish,Color.white),b.floorDetail));continue;}
                    string key=b.image+"/"+b.lit;
                    if(!materials.TryGetValue(key,out var mat)){mat=new Material(surface);mat.SetFloat("_Lit",b.lit?1:0);
                        if(!string.IsNullOrEmpty(b.image))mat.mainTexture=Resources.Load<Texture2D>("Bay/"+b.image);materials[key]=mat;}
                    batches.Add((mesh,mat,b.floorDetail));
                }
                parts[part.id]=batches;
            }
        }
        void RefreshFont(Font rebuilt){
            if(rebuilt!=font)return;
            lettering.mainTexture=font.material.mainTexture;
            if(panelLettering)panelLettering.mainTexture=lettering.mainTexture;
        }
        public void DrawControlPanel(Transform panel){
            if(!panelLettering){
                panelLettering=new Material(lettering){renderQueue=3800};
                panelLettering.SetInt("_ZTest",(int)CompareFunction.Always);
            }
            foreach(var renderer in panel.GetComponentsInChildren<MeshRenderer>()){
                if(renderer.GetComponent<TextMesh>()){renderer.sharedMaterial=panelLettering;continue;}
                int queue=renderer.transform.parent==panel?3700:3701;
                var key=(renderer.sharedMaterial,queue);
                if(!panelFills.TryGetValue(key,out var fill)){
                    fill=new Material(panelLettering){color=renderer.sharedMaterial.color,mainTexture=Texture2D.whiteTexture,renderQueue=queue};
                    panelFills.Add(key,fill);
                }
                renderer.sharedMaterial=fill;
            }
        }
        public void Release(){
            Font.textureRebuilt-=RefreshFont;
            panelMaterials.AddRange(panelFills.Values);
            if(panelLettering)panelMaterials.Add(panelLettering);
            foreach(var material in panelMaterials){
                if(Application.isPlaying)UnityEngine.Object.Destroy(material);else UnityEngine.Object.DestroyImmediate(material);
            }
        }
        static float[] Floats(string s){var raw=Convert.FromBase64String(s);var f=new float[raw.Length/4];Buffer.BlockCopy(raw,0,f,0,raw.Length);return f;}
#if UNITY_EDITOR
        // The library owns a separate model. Never dispose the live trainer's meshes.
        public IEnumerable<string> PreviewNames => parts.Keys;
        public IEnumerable<(Mesh mesh, Material material, bool floorDetail)> PreviewParts(string id) => parts[id];
        public void DisposePreview(){
            Release();
            foreach(var part in parts.Values)
                foreach(var batch in part) UnityEngine.Object.DestroyImmediate(batch.mesh);
            foreach(var mat in materials.Values) UnityEngine.Object.DestroyImmediate(mat);
            UnityEngine.Object.DestroyImmediate(lettering);
        }
        public static void PosePreview(Transform parent, Material material, string role){
            var worker=new WarehouseCrew(parent,material,0,0,role=="Dispatch",role=="Picker");
            if(role=="Picker")worker.Scan(.3f);
            else worker.Pose(1);
            worker.Base.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        }
#endif
        public GameObject Part(string name,Transform parent=null){
            var root=new GameObject(name);root.transform.SetParent(parent,false);
            foreach(var batch in parts[name]){
                var o=new GameObject(name+" surface");o.transform.SetParent(root.transform,false);
                o.AddComponent<MeshFilter>().sharedMesh=batch.mesh;o.AddComponent<MeshRenderer>().sharedMaterial=batch.material;
                if(name=="bay" && !batch.floorDetail){o.layer=WaitingFloor.SurfaceLayer;o.AddComponent<MeshCollider>().sharedMesh=batch.mesh;}
            }
            return root;
        }
        public Material Finish(string kind,Color tint){
            string key="finish/"+kind+"/"+ColorUtility.ToHtmlStringRGB(tint);
            if(materials.TryGetValue(key,out var material))return material;
            material=new Material(surface){mainTexture=Resources.Load<Texture2D>("Finishes/"+kind),color=tint};
            material.SetFloat("_Lit",1);
            material.SetFloat("_PlaneRepeat",kind=="mill-brick"?.52f:kind=="mill-oak"?1.02f:kind=="concrete"?.44f:kind=="cladding"?.63f:kind=="tread"?2.2f:0);
            materials[key]=material;
            return material;
        }
        public Material Flat(Color color,bool lit=false){
            string key=(lit?"lit/":"flat/")+ColorUtility.ToHtmlStringRGBA(color);
            if(!materials.TryGetValue(key,out var m)){m=new Material(surface);m.color=color;m.SetFloat("_Lit",lit?1:0);materials[key]=m;}return m;
        }
        public GameObject Shape(PrimitiveType type,string name,Transform parent,Vector3 position,Vector3 scale,Color color,bool lit=false){
            var obj=GameObject.CreatePrimitive(type);obj.name=name;obj.transform.SetParent(parent,false);obj.transform.localPosition=position;obj.transform.localScale=scale;
            var col=obj.GetComponent<Collider>();if(col)col.enabled=false;obj.GetComponent<Renderer>().sharedMaterial=Flat(color,lit);return obj;
        }
        public TextMesh Text(Transform parent,string message,Vector3 position,float height,Color color,TextAnchor anchor=TextAnchor.MiddleLeft){
            var g=new GameObject("Text");g.transform.SetParent(parent,false);g.transform.localPosition=position;
            var t=g.AddComponent<TextMesh>();t.font=font;t.GetComponent<MeshRenderer>().sharedMaterial=lettering;t.fontSize=80;t.characterSize=1;t.anchor=anchor;
            t.alignment=anchor==TextAnchor.MiddleCenter?TextAlignment.Center:TextAlignment.Left;t.color=color;t.text="Hg";
            var bounds=t.GetComponent<MeshRenderer>().localBounds;t.transform.localScale=Vector3.one*(height/Mathf.Max(.001f,bounds.size.y));t.text=message;return t;
        }
    }
}
