using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using FirstShift;

public static class WarehouseAcceptance
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Warehouse.unity");
        var trainer=UnityEngine.Object.FindFirstObjectByType<WarehouseTrainer>();
        var folder=Path.Combine(Path.GetTempPath(),"firstshift-native-"+Guid.NewGuid().ToString("N"));
        trainer.Initialise();
        var head=GameObject.Find("Eyes").transform;
        var arguments=Environment.GetCommandLineArgs();
        int previewIndex=Array.IndexOf(arguments,"-warehousePreview");
        void Preview(string name){
            if(previewIndex<0||previewIndex+1>=arguments.Length)return;
            var path=arguments[previewIndex+1];Directory.CreateDirectory(path);
            var camera=head.GetComponent<Camera>();var target=RenderTexture.GetTemporary(1280,960,24);
            var previous=RenderTexture.active;var oldTarget=camera.targetTexture;
            var before=camera.stereoTargetEye;var oldFov=camera.fieldOfView;var rotation=head.localRotation;var position=head.localPosition;
            var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try{
                camera.stereoTargetEye=StereoTargetEyeMask.None;camera.fieldOfView=70;
                if(name.StartsWith("cover-") && name!="cover-pause")head.localRotation=Quaternion.Euler(9,0,0);
                if(name=="waiting-position"||name=="ticket-tray"||name=="reception"||name=="walk-wait"||name=="collection"||name=="handover-ticket"||name.StartsWith("bench-b-"))head.localRotation=Quaternion.Euler(14,0,0);
                if(name=="bench-b-sign-front" || name=="bench-b-sign-back"){
                    head.position=new Vector3(1.4f,1.58f,name=="bench-b-sign-back"?5.32f:.92f);
                    head.LookAt(new Vector3(2.56f,2.05f,3.12f));
                }
                if(name.EndsWith("-clock")&&name!="sim-clock"){
                    head.LookAt(new Vector3(10.25f,2.02f,-13.46f));
                }
                if(name=="sim-inbound"){
                    head.LookAt(new Vector3(7.2f,1.5f,-13.32f));camera.fieldOfView=62;
                }
                void Inspect(Vector3 eye,Vector3 subject,float fov){
                    head.position=eye;head.LookAt(subject);camera.fieldOfView=fov;
                }
                if(name=="works-curtain")Inspect(new(160,8.32f,-4.3f),new(157.6f,7.38f,-7),40);
                if(name=="works-filling")Inspect(new(152,8.34f,-4.6f),new(149.8f,7.35f,-7),41);
                if(name=="works-rolling")Inspect(new(144.5f,14.17f,-28.9f),new(142,13.35f,-31),52);
                if(name=="works-mixer")Inspect(new(130.43f,15.2f,-29.27f),new(129,13.57f,-31),53);
                if(name=="works-crumb")Inspect(new(169,14.25f,-29),new(168,13,-31),43);
                if(name=="works-label")Inspect(new(129.7f,7.74f,-17.05f),new(128,7.12f,-17.05f),53);
                if(name=="works-cases")Inspect(new(144,8.4f,-27),new(144,7.36f,-30),65);
                if(name=="works-assortment")Inspect(new(129.07f,1.71f,-29.77f),new(129.07f,1,-31.12f),53);
                if(name=="works-ledger")Inspect(new(128.89f,1.47f,-27.10f),new(128.64f,.98f,-27.81f),52);
                if(name=="works-morning")Inspect(new(134.65f,13.67f,-24.7f),new(144,14.06f,-29.5f),65);
                if(name=="works-samples")Inspect(new(131.5f,1.85f,-29.13f),new(131.5f,.87f,-31.1f),67);
                if(name=="works-tin")Inspect(new(130,8.4f,-12),new(128,7,-12),62);
                if(name=="cover-depth")Inspect(new(9.965f,1.65f,-10.03f),new(9.965f,1.54f,-13.1f),62);
                if(name=="cover-wide")Inspect(new(15.31f,3.15f,-8.4f),new(7.8f,2.46f,-15.4f),73);
                if(name is "cover-mixer" or "cover-mixing" or "cover-office" or "cover-own" or "cover-map")head.localRotation=Quaternion.Euler(2,0,0);
                if(name=="cover-loading")Inspect(new(16f,2f,-13.95f),new(18.1f,1.8f,-20),57);
                if(name=="cover-floor")Inspect(new(21.8f,3.54f,-8.05f),new(8.45f,2.21f,-15.32f),61);
                if(name=="cover-oven")Inspect(new(5.32f,2.72f,-13.60f),new(2.51f,1.44f,-17.4f),64);
                if(name=="cover-gallery")head.localRotation=Quaternion.Euler(21,0,0);
                if(name=="cover-gallery-oven")head.LookAt(new Vector3(2.7f,1.3f,-17.4f));
                if(name=="cover-rail")Inspect(new(12.25f,1.7f,-10.9f),new(10.4f,1.72f,-17.8f),57);
                if(name=="sim-aisle")Inspect(new(16.61f,1.68f,-10.68f),new(16.7f,1.25f,-17.5f),68);
                if(name=="sim-move")Inspect(new(9.98f,1.49f,-13.85f),new(8.5f,1.15f,-14.95f),59);
                if(name=="sim-transit")Inspect(new(16.6f,1.5f,-14.48f),new(15,.99f,-15.47f),48);
                if(name=="sim-controls")Inspect(new(10.32f,1.56f,-7.81f),new(10.32f,.85f,-13.1f),65);
                if(name.EndsWith("-signs"))Inspect(new(10.26f,1.67f,-7.84f),new(10.26f,1.87f,-13.45f),65);
                if(name=="sim-fleet")Inspect(new(16.12f,1.6f,-15.04f),new(18.9f,1.09f,-18.39f),57);
                if(name=="sim-truck")Inspect(new(17.12f,1.57f,-12.04f),new(19.3f,.71f,-14.65f),52);
                if(name=="sim-stock")Inspect(new(13.78f,1.76f,-16.16f),new(10.43f,1.96f,-20.38f),64);
                if(name=="sim-conveyor")Inspect(new(16.78f,1.63f,-11.38f),new(14.9f,.84f,-14.74f),54);
                if(name=="sim-picker")Inspect(new(3.11f,1.57f,1.13f),new(3.87f,1.32f,2.02f),51);
                if(name=="sim-carry"||name=="sim-return")Inspect(new(9.78f,1.39f,-13.74f),new(8.05f,1.09f,-14.82f),60);
                if(name=="sim-outbound")Inspect(new(12.31f,1.55f,-13.86f),new(13.09f,1.42f,-14.94f),47);
                if(name.StartsWith("transfer-")){
                    float x=GameObject.Find("Inbound colleague").transform.position.x;
                    Inspect(new(x+1.35f,1.57f,-13.79f),new(x,1.18f,-14.86f),54);
                }
                if(name.StartsWith("scan-"))Inspect(new(3.11f,1.58f,1.13f),new(3.87f,1.30f,2.02f),53);
                if(name=="sim-uniform")Inspect(new(6.06f,1.56f,-13.89f),new(6.84f,1.38f,-14.94f),49);
                if(name=="sim-pedestal"){
                    head.position=new(3.15f,1.55f,-8.18f);head.LookAt(new Vector3(2.23f,.86f,-9.85f));camera.fieldOfView=62;
                }
                if(name=="sim-dock"){
                    head.position=new(7.54f,1.46f,-12.47f);head.LookAt(new Vector3(7.88f,1.1f,-13.12f));camera.fieldOfView=29;
                }
                if(name=="sim-idle"){
                    head.position=new(10.48f,1.65f,-7.8f);head.LookAt(new Vector3(10.84f,1.55f,-13.44f));camera.fieldOfView=77;
                }
                if(name=="sim-front"){
                    head.LookAt(new Vector3(12.45f,.43f,-11.56f));
                }
                if(name=="sim-detour"){
                    head.LookAt(new Vector3(8,1.23f,-18.94f));camera.fieldOfView=47;
                }
                if(name=="sim-cart"){
                    head.position=new Vector3(11.24f,1.69f,-11.7f);
                    head.LookAt(new Vector3(11.92f,.91f,-10.02f));camera.fieldOfView=53;
                }
                if(name=="sim-crew"){
                    head.position=new Vector3(5.14f,1.64f,-14.76f);
                    head.LookAt(new Vector3(8.3f,1.1f,-15.52f));camera.fieldOfView=52;
                }
                if(name=="sim-freight"){
                    head.position=new Vector3(8.76f,1.68f,-18.96f);
                    head.LookAt(new Vector3(10.21f,1.18f,-15));camera.fieldOfView=59;
                }
                if(name=="open-dispatch")head.LookAt(new Vector3(.6f,1.4f,-12f));
                if(name=="receiving-aisle")head.LookAt(new Vector3(12.8f,.12f,-3.4f));
                if(name=="training-door")head.LookAt(new Vector3(8.4f,.24f,-5.65f));
                if(name=="receiving-task" || name=="crate-confirmed")head.LookAt(new Vector3(11.78f,1.15f,1.4f));
                if(name.StartsWith("wrong-R-"))head.LookAt(new Vector3(11.78f,1.15f,head.position.z));
                if(name=="inbound-stock")head.LookAt(new Vector3(16,1.5f,1));
                if(name=="outbound-staging")head.LookAt(new Vector3(16,1,-16));
                if(name=="dispatch-picking-shelf"){
                    head.position=new Vector3(2.8f,1.85f,-7.72f);
                    head.LookAt(new Vector3(.42f,1.35f,-10.35f));camera.fieldOfView=57;
                }
                // A synchronous editor run has no player-loop skinning pass between poses.
                // Bake the actual bone transforms for this frame, then restore live skinning.
                var skins=trainer.GetComponentsInChildren<SkinnedMeshRenderer>();
                var proxies=new GameObject[skins.Length];
                try{
                    for(int i=0;i<skins.Length;i++){
                        var skin=skins[i];
                        var snapshot=new Mesh();
                        skin.BakeMesh(snapshot);
                        var proxy=proxies[i]=new GameObject("Preview pose");
                        proxy.transform.SetParent(skin.transform,false);
                        proxy.AddComponent<MeshFilter>().sharedMesh=snapshot;
                        proxy.AddComponent<MeshRenderer>().sharedMaterial=skin.sharedMaterial;
                        skin.enabled=false;
                    }
                    camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                }finally{
                    for(int i=0;i<skins.Length;i++){
                        if(!proxies[i])continue;
                        skins[i].enabled=true;
                        UnityEngine.Object.DestroyImmediate(proxies[i].GetComponent<MeshFilter>().sharedMesh);
                        UnityEngine.Object.DestroyImmediate(proxies[i]);
                    }
                }
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
                File.WriteAllBytes(Path.Combine(path,name+".jpg"),image.EncodeToJPG(90));
            }finally{
                head.localPosition=position;head.localRotation=rotation;camera.fieldOfView=oldFov;camera.stereoTargetEye=before;
                camera.targetTexture=oldTarget;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(image);
            }
        }
        if(previewIndex>=0&&Array.IndexOf(arguments,"-crewMotion")>=0){
            const int fps=25;
            for(int frame=0;frame<420;frame++){
                trainer.PreviewCrew(Mathf.Max(0,frame-120)/(float)fps,frame==0?0:1f/fps);
                Preview(frame<120?"scan-"+frame.ToString("D3"):"transfer-"+(frame-120).ToString("D3"));
            }
            return;
        }
        WarehouseScenario.Exercise(trainer,folder,previewIndex>=0?Preview:null);
    }
}
