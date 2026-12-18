using System.Collections.Generic;
using UnityEngine;
using static FirstShift.PackingLine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        static readonly Color32 Enamel=new(20,85,76,255), Berry=new(155,49,37,255),
            Ivory=new(255,240,202,255), Gold=new(247,192,98,255), Iron=new(44,52,52,255),
            Brass=new(193,132,57,255), Chestnut=new(124,65,35,255);
        readonly List<Mesh> millMeshes=new();
        readonly Mesh[] biscuits=new Mesh[3];
        readonly Transform[] caseTins=new Transform[3];
        TextMesh caseSpec;
        Transform gradingRack;
        void ReleaseWorks(){
            baker?.Release();porter?.Release();
            foreach(var mesh in millMeshes){
                if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);
            }
        }
        Mesh MillMesh(string title,JoinedBoxes parts,Color c,Transform parent=null,bool lit=true){
            var mesh=parts.Finish(title);
            millMeshes.Add(mesh);
            FixtureMesh(WorkPart(title,Vector3.zero,parent??coverBench),mesh,model.Flat(c,lit));
            return mesh;
        }
        Transform Detail(string title,Vector3 pos,Vector3 size,Color c,Transform parent=null){
            var t=HallBox(title,pos,size,c,false,parent??coverBench);
            t.GetComponent<Renderer>().sharedMaterial=model.Flat(c);
            return t;
        }

        // Chamfered edge, toasted rim, stamped centre and docking holes.
        Mesh RoundMesh(Round type){
            var points=new List<Vector3>();var colours=new List<Color32>();var indices=new List<int>();
            bool burnt=type==Round.Burnt,broken=type==Round.Broken;
            Color32 crust=burnt?new(73,36,23,255):new(182,100,37,255);
            Color32 crumb=burnt?new(107,51,28,255):new(247,182,86,255);
            Color32 fleck=burnt?new(39,24,20,255):new(132,69,31,255);
            const int sides=48;
            void Ring(float radius,float depth,Color32 c){
                int start=points.Count;
                for(int i=0;i<sides;i++){
                    float a=i*2*Mathf.PI/sides;
                    var dir=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                    float r=radius*(1+.026f*Mathf.Cos(16*a));
                    if(broken && dir.x+dir.y>.01f)
                        r=Mathf.Min(r,(.42f+.075f*Mathf.Sin(33*a))/(dir.x+dir.y));
                    points.Add(dir*r+Vector3.forward*depth);
                    colours.Add(c);
                    if(start==0)continue;
                    int j=start+i,k=start+(i+1)%sides;
                    indices.AddRange(new[]{j-sides,k-sides,k,j-sides,k,j});
                }
            }
            Ring(.92f,-.12f,crust);Ring(1,.04f,crust);Ring(.93f,.12f,crumb);
            Ring(.79f,.13f,crumb);Ring(.756f,.13f,crust);Ring(.72f,.13f,crumb);Ring(0,.138f,crumb);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                if(broken && i+j>=1)continue;
                int start=points.Count;
                for(int n=0;n<8;n++){
                    float a=n*Mathf.PI*.25f;
                    points.Add(new(i*.36f+.054f*Mathf.Cos(a),j*.36f+.054f*Mathf.Sin(a),.144f));
                    colours.Add(fleck);
                    if(n>=2)indices.AddRange(new[]{start,start+n-1,start+n});
                }
            }
            var mesh=new Mesh{name=type+" butter round"};
            mesh.SetVertices(points);mesh.SetColors(colours);mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();millMeshes.Add(mesh);return mesh;
        }

        void BuildTins(){
            var body=new JoinedBoxes(fixtureCube);
            body.Add(new(0,-.054f,0),new(.35f,.136f,.274f));
            var band=new JoinedBoxes(fixtureCube);
            foreach(float y in new[]{-.114f,-.101f,.012f})
                band.Add(new(0,y,0),new(.355f,.006f,.28f));
            band.Add(new(0,-.053f,.139f),new(.163f,.063f,.006f));
            var lid=new JoinedBoxes(fixtureCube);
            lid.Add(new(0,.044f,0),new(.36f,.04f,.284f));
            var top=new JoinedBoxes(fixtureCube);
            top.Add(new(0,.067f,0),new(.289f,.007f,.226f));
            top.Add(new(0,.022f,0),new(.362f,.006f,.285f));
            var batch=WorkPart("Tin master",Vector3.zero,coverBench);
            MillMesh("Vermilion tin",body,Berry,batch);
            MillMesh("Rolled edges",band,Gold,batch);
            WorkText(batch,"MILLBROOK",new(0,-.053f,.144f),.034f,.151f,Iron);
            var cap=WorkPart("Lid",Vector3.zero,batch);
            MillMesh("Pressed lid",lid,Berry,cap);
            MillMesh("Gilt border",top,Brass,cap);
            Detail("Tin medallion",new(0,.071f,0),new(.274f,.006f,.213f),Berry,cap);
            for(int i=0;i<biscuits.Length;i++)biscuits[i]=RoundMesh((Round)i);
            var contents=WorkPart("Butter rounds",Vector3.zero,batch);
            // One combined draw for the nine biscuits in each travelling tin.
            var tops=new CombineInstance[9];
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
                tops[3*i+j+4]=new CombineInstance{mesh=biscuits[0],transform=Matrix4x4.TRS(
                    new(i*.107f,.025f,j*.085f),Quaternion.Euler(-90,0,0),Vector3.one*.04f)};
            var packed=new Mesh{name="Nine rounds"};
            packed.CombineMeshes(tops);millMeshes.Add(packed);packed.UploadMeshData(true);
            foreach(var shape in biscuits)shape.UploadMeshData(true);
            FixtureMesh(contents,packed,model.Flat(Color.white));
            Transform Tin(string name,bool closed){
                var t=Instantiate(batch,coverBench,false);t.name=name;
                t.Find("Lid").gameObject.SetActive(closed);
                t.Find("Butter rounds").gameObject.SetActive(!closed);
                return t;
            }
            for(int i=0;i<parcels.Length;i++){
                var t=parcels[i]=Tin("Line tin "+i,i>PackingLine.Bench);
                seals[i]=t.Find("Lid").gameObject;
            }
            feedCarton=Tin("From cooling",false);
            exitCarton=Tin("To the siding",true);
            for(int i=0;i<3;i++)caseTins[i]=Tin("Rail tin "+i,true);
            batch.gameObject.SetActive(false);
        }

        void UpdateCase(){
            int count=line.railTin?3:2;
            SetWorkText(caseSpec,line.railTin?"OBLONG    /    3 PER CASE":"SQUARE    /    2 PER CASE",1.18f,.071f);
            for(int i=0;i<3;i++){
                var t=caseTins[i];
                t.gameObject.SetActive(i<count);
                t.localRotation=Quaternion.Euler(0,-90,0);
                t.localScale=line.railTin?new(1,1,.86f):new(.93f,1,1.18f);
                t.localPosition=new(7.68f+(i-(count-1)*.5f)*(line.railTin?.26f:.37f),1.17f,-13.03f);
            }
        }

        void BuildInspection(){
            float x=CentreX;
            // Brass-edged mechanical sample rack, inclined towards the operator.
            var rack=gradingRack=WorkPart("Grading rack",new(x,1.182f,-12.696f),coverBench);
            rack.localRotation=Quaternion.Euler(-23,0,0);
            Detail("Polished rim",Vector3.zero,new(1.168f,.387f,.064f),Brass,rack);
            Detail("Bakelite",new(0,0,.034f),new(1.14f,.361f,.02f),Iron,rack);
            var ids=new[]{"left","middle","right"};
            for(int i=0;i<3;i++){
                var at=new Vector3((1-i)*.372f,0,.079f);
                var socket=model.Shape(PrimitiveType.Cylinder,"Recess",rack,at-Vector3.forward*.031f,new(.322f,.005f,.322f),new Color32(22,28,28,255));
                socket.transform.localRotation=Quaternion.Euler(90,0,0);
                var sample=WorkPart("Inspection sample "+i,at,rack);
                sample.localScale=Vector3.one*.141f;
                FixtureMesh(sample,biscuits[0],model.Flat(Color.white));
                rounds[i]=sample.GetComponent<MeshFilter>();
                samples[i]=HitZone.Add(rack,"cover",ids[i],at,new(.34f,.342f,.065f),9);
            }
            void Key(string action,string label,float offset,float y,float width){
                var at=new Vector3(x+offset,y,-12.662f);
                Detail("Key bezel",at,new(width+.016f,.214f,.056f),Brass);
                var face=Detail(label,at+Vector3.forward*.029f,new(width,.194f,.025f),Iron);
                keys[action]=face.GetComponent<Renderer>();
                var text=WorkText(coverBench,label,at+Vector3.forward*.045f,.091f,width-.065f,Ivory);
                if(action=="switch")coverSwitchLabel=text;
                if(action=="shape")tinOption=text;
                HitZone.Add(coverBench,"cover",action,at+Vector3.forward*.052f,new(width,.202f,.038f),9);
            }
            Key("shape","Use oblong tins",.975f,.859f,1.01f);
            Key("pack","Pack",0,.859f,.85f);
            Key("seal","Close tin",-.975f,.859f,1.01f);
            Key("switch","Take over",0,.604f,1.10f);
            Key("pause","Pause",-1.037f,.604f,.885f);
            Key("map","Works map",1.037f,.604f,.885f);

            Detail("Millbrook fascia",new(x,2.515f,-13.45f),new(3.38f,.965f,.094f),Brass);
            Detail("Enamel sign",new(x,2.515f,-13.397f),new(3.344f,.93f,.022f),Enamel);
            Detail("Order slip",new(x,2.466f,-13.376f),new(3.282f,.401f,.017f),Iron);
            WorkText(coverBench,"M I L L B R O O K    ·    B I S C U I T   W O R K S",new(x,2.818f,-13.375f),.125f,3.08f,Ivory);
            jobReadout=WorkText(coverBench,"Inspection",new(x,2.54f,-13.354f),.121f,2.92f,Ivory);
            ruleCard=WorkText(coverBench,"Rules",new(x,2.372f,-13.354f),.081f,2.95f,Ivory);
            for(int i=0;i<4;i++){
                metrics[i]=WorkText(coverBench,"--",new(x+(1.5f-i)*.83f,2.156f,-13.37f),.081f,.74f,Ivory);
                if(i<3)Detail("Brass divider",new(x+(1-i)*.83f,2.156f,-13.373f),new(.009f,.118f,.012f),Brass);
            }
            foreach(int side in new[]{-1,1}){
                float sx=x+side*3.48f;
                Detail("Department frame",new(sx,2.51f,-14.25f),new(2.36f,.57f,.096f),Brass);
                Detail("Department enamel",new(sx,2.51f,-14.191f),new(2.323f,.528f,.025f),Enamel);
                WorkText(coverBench,side<0?"01    /    B A K E R Y":"03    /    D E S P A T C H",new(sx,2.611f,-14.17f),.118f,2.09f,Ivory);
                var note=WorkText(coverBench,"--",new(sx,2.393f,-14.17f),.096f,2.07f,Gold);
                if(side<0)bakeNote=note;else caseNote=note;
            }
            Detail("Lid hopper",new(11.92f,1.033f,-13.12f),new(.61f,.076f,.50f),Iron);
            for(int n=0;n<6;n++){
                Detail("Stacked tin lid",new(11.92f,1.092f+.038f*n,-13.12f),new(.37f,.037f,.294f),Berry);
                Detail("Tin lip",new(11.92f,1.08f+.038f*n,-13.12f),new(.372f,.007f,.295f),Brass);
            }
            Detail("Case strip",new(7.83f,.883f,-12.714f),new(1.26f,.17f,.05f),Enamel);
            caseSpec=WorkText(coverBench,"Tin fit",new(7.83f,.883f,-12.683f),.071f,1.18f,Ivory);
        }
    }
}
