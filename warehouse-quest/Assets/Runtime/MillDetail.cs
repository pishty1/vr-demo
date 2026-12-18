using UnityEngine;
using System.Collections.Generic;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        Transform minuteHand,hourHand;
        void BuildMillDetail(){
            var iron=new JoinedBoxes(fixtureCube);
            var trim=new JoinedBoxes(fixtureCube);
            var brass=new JoinedBoxes(fixtureCube);
            var crates=new JoinedBoxes(fixtureCube);
            var paper=new JoinedBoxes(fixtureCube);
            // Drive shafts, overhead distribution pipes and section joints.
            foreach(float z in new[]{-12.19f,-20.1f}){
                foreach(float h in new[]{6.28f,6.61f}){
                    brass.Add(new(10,h,z),new(29.82f,.106f,.106f));
                    for(int j=-4;j<=4;j++)iron.Add(new(10+j*3.3f,h,z),new(.078f,.181f,.181f));
                }
                for(int j=-3;j<=3;j++){
                    iron.Add(new(10+j*4.35f,7.16f,z),new(.034f,2.04f,.032f));
                    iron.Add(new(10+j*4.35f,6.18f,z),new(.41f,.044f,.24f));
                }
            }
            // Glazed clerestory at each end. Daylight panes stay readable without live lights.
            var panes=new JoinedBoxes(fixtureCube);
            foreach(float x in new[]{-4.86f,24.86f}){
                for(int n=0;n<5;n++){
                    float z=-9.8f-n*3.78f;
                    panes.Add(new(x,6.59f,z),new(.088f,3.44f,2.93f));
                    for(int j=-2;j<=2;j++)iron.Add(new(x,6.59f,z+j*.73f),new(.147f,3.49f,.047f));
                    for(int j=-3;j<=3;j++)iron.Add(new(x,6.59f+j*.57f,z),new(.146f,.049f,2.98f));
                    paper.Add(new(x,4.84f,z),new(.29f,.115f,3.1f));
                }
            }
            // Footings and struts on the open gallery, then a flight up to stores.
            foreach(float x in new[]{4.78f,15.22f}){
                for(int n=0;n<4;n++){
                    float z=n==1?-18.58f:-12.55f-4.58f*n;
                    trim.Add(new(x,3.59f,z),new(.47f,.10f,.47f));
                    if(n!=3)iron.Beam(new(x,2.88f,z),new(x,3.87f,z-1.18f),.083f);
                }
            }
            for(int i=0;i<24;i++){
                float y=.175f*(i+1),x=6.60f+i*.345f;
                crates.Add(new(x,y-.043f,-20.3f),new(.354f,.086f,1.33f));
                if(i%3==0)foreach(float z in new[]{-19.67f,-20.93f})iron.Add(new(x,y+.456f,z),new(.048f,1.06f,.048f));
            }
            foreach(float z in new[]{-19.67f,-20.93f}){
                iron.Beam(new(6.39f,.012f,z),new(14.58f,4.078f,z),.135f);
                brass.Beam(new(6.56f,1.14f,z),new(14.58f,5.21f,z),.068f);
                brass.Add(new(14.91f,5.21f,z),new(.694f,.068f,.068f));
                iron.Add(new(14.59f,4.68f,z),new(.06f,1.04f,.06f));
            }
            crates.Add(new(14.955f,4.10f,-20.3f),new(.53f,.19f,1.33f));
            iron.Add(new(14.73f,2.051f,-20.3f),new(.126f,4.1f,.126f));

            // The overlook extends from the cooling gallery, above the public aisle.
            crates.Add(new(5.38f,4.09f,-10.875f),new(4.9f,.21f,3.15f));
            foreach(float x in new[]{2.98f,7.77f}){
                trim.Add(new(x,3.9f,-10.875f),new(.151f,.227f,3.15f));
                foreach(float z in new[]{-9.37f,-10.88f,-12.42f})
                    iron.Add(new(x,4.715f,z),new(.053f,1.06f,.053f));
                foreach(float y in new[]{4.58f,5.23f})brass.Add(new(x,y,-10.875f),new(.036f,.041f,3.15f));
                iron.Add(new(x,6.02f,-9.37f),new(.059f,4.33f,.059f));
            }
            foreach(float y in new[]{4.58f,5.23f}){
                brass.Add(new(5.38f,y,-9.37f),new(4.83f,.066f,.064f));
                brass.Add(new(6.31f,y,-12.42f),new(2.98f,.041f,.042f));
            }
            foreach(float x in new[]{4.6f,6.25f})iron.Add(new(x,4.715f,-9.37f),new(.053f,1.06f,.053f));
            iron.Add(new(6.31f,4.715f,-12.42f),new(.051f,1.06f,.05f));
            trim.Add(new(6.31f,4.27f,-12.42f),new(2.98f,.15f,.08f));
            MillKey("galleryMap","Works map",6.88f,5.23f,.59f,Enamel,-12.37f);

            // Clock advances with simulation time, including the pause state.
            var centre=new Vector3(12.1f,5.32f,-20.27f);
            iron.Add(new(12.1f,6.87f,-20.35f),new(.075f,2.1f,.074f));
            Turned("Station clock",centre,1.77f,.21f,Iron).localRotation=Quaternion.Euler(90,0,0);
            Turned("Clock rim",centre+Vector3.forward*.11f,1.62f,.057f,Brass).localRotation=Quaternion.Euler(90,0,0);
            Turned("Clock face",centre+Vector3.forward*.15f,1.51f,.046f,Ivory).localRotation=Quaternion.Euler(90,0,0);
            for(int n=0;n<12;n++){
                var dir=Quaternion.Euler(0,0,n*30)*Vector3.up;
                iron.Beam(centre+dir*.596f+Vector3.forward*.19f,centre+dir*.71f+Vector3.forward*.19f,.04f);
            }
            minuteHand=WorkPart("Minute hand",centre+Vector3.forward*.221f,coverBench);
            hourHand=WorkPart("Hour hand",centre+Vector3.forward*.248f,coverBench);
            Detail("Minute",new(0,.257f,0),new(.04f,.638f,.018f),Iron,minuteHand);
            Detail("Hour",new(0,.179f,0),new(.068f,.412f,.019f),Iron,hourHand);
            // Cooling rack beside the baker. One visible slot per available tray.
            foreach(float x in new[]{5.83f,6.77f})iron.Add(new(x,.91f,-15.70f),new(.06f,1.82f,.56f));
            for(int i=0;i<2;i++){
                float y=1.035f+i*.317f;
                trim.Add(new(6.3f,y-.055f,-15.70f),new(1.01f,.078f,.688f));
                coolTrays[i]=WorkPart("Cool tray",new(6.3f,y,-15.70f),coverBench);
                TrayBand(coolTrays[i],2+i,.79f,.29f);
                Detail("Tray",Vector3.zero,new(.82f,.043f,.576f),Aluminium,coolTrays[i]);
                var rounds=new JoinedBoxes(fixtureCube);
                for(int n=0;n<5;n++)for(int j=0;j<3;j++)
                    rounds.Add(new((n-2)*.157f,.057f,(j-1)*.179f),new(.132f,.063f,.136f));
                MillMesh("Cooling rounds",rounds,Gold,coolTrays[i]);
            }
            // Siding loading hoist. Its travel finishes inside the open wagon.
            iron.Add(new(18.1f,3.51f,-20.28f),new(.21f,.186f,6.41f));
            foreach(float z in new[]{-17.43f,-22.13f}){
                iron.Add(new(18.1f,3.77f,z),new(.16f,.51f,.144f));
                brass.Add(new(18.1f,3.41f,z),new(.41f,.078f,.26f));
            }
            caseHook=WorkPart("Hoist carriage",Vector3.zero,coverBench);
            Detail("Load beam",Vector3.zero,new(.96f,.103f,.436f),Brass,caseHook);
            foreach(float x in new[]{-.467f,.467f})
                Detail("Clamping arm",new(x,-.209f,0),new(.04f,.43f,.276f),Iron,caseHook);
            caseRope=Detail("Hoist cable",Vector3.zero,Vector3.one,Iron);
            railDoor=WorkPart("Goods door",Vector3.zero,coverBench);
            var boards=new JoinedBoxes(fixtureCube);
            for(int j=0;j<10;j++)boards.Add(new(0,1.186f+j*.209f,0),new(2.67f,.201f,.087f));
            MillMesh("Plank door",boards,Berry,railDoor);
            WorkText(railDoor,"M   B   W",new(0,2.27f,.054f),.462f,2.22f,Ivory);
            WorkText(railDoor,"BISCUIT   TRAFFIC",new(0,1.75f,.054f),.153f,2.22f,Ivory);
            // Sprung buffers, axles and sleepers ground the wagons against the track.
            for(int n=0;n<37;n++)crates.Add(new(-4.57f+n*.81f,.046f,-24.08f),new(.26f,.088f,2.39f));
            foreach(float x in new[]{1.9f,10f,18.1f}){
                iron.Add(new(x,.776f,-23.34f),new(7.82f,.152f,.52f));
                foreach(float dx in new[]{-2.55f,2.55f}){
                    iron.Add(new(x+dx,.70f,-23.01f),new(.46f,.43f,.33f));
                    brass.Add(new(x+dx,.70f,-22.833f),new(.23f,.23f,.042f));
                }
            }
            // Reserve flour sacks, barrels and delivery crates beside the mixer.
            for(int n=0;n<3;n++){
                float x=.062f+n*.71f;
                Turned("Flour barrel",new(x,.548f,-14.27f),.658f,1.096f,Chestnut);
                foreach(float y in new[]{.143f,.921f})Turned("Iron hoop",new(x,y,-14.27f),.679f,.069f,Iron);
                WorkText(coverBench,"FLOUR",new(x,.61f,-13.934f),.086f,.441f,Ivory);
            }
            for(int k=0;k<2;k++)for(int i=0;i<3;i++){
                var at=new Vector3(-1.74f+1.02f*i,.35f+.695f*k,-15.55f);
                crates.Add(at,new(.951f,.69f,.91f));
                foreach(float x in new[]{-.326f,.326f})iron.Add(at+new Vector3(x,0,0),new(.039f,.692f,.918f));
                paper.Add(at+Vector3.forward*.465f,new(.36f,.216f,.013f));
            }
            for(int i=0;i<2;i++){
                float x=1.98f+i*.99f;
                var sack=model.Shape(PrimitiveType.Sphere,"Sack",coverBench,new(x,.55f,-14.6f),new(.83f,1.05f,.75f),Porcelain,true);
                sack.transform.localRotation=Quaternion.Euler(0,0,i==0?7:-7);
                Turned("Tie",new(x,1.033f,-14.60f),.234f,.081f,Chestnut);
            }
            fixtures.Shadow(coverBench,new(9.98f,.012f,-13.12f),9.61f,1.79f);
            fixtures.Shadow(coverBench,new(10,.015f,-23.7f),26,4.25f);
            fixtures.Shadow(coverBench,new(2.43f,.014f,-17.36f),6,2.64f);
            MillMesh("Dark mill fittings",iron,Iron);
            MillMesh("Rack enamel",trim,Enamel);
            MillMesh("Copper pipework",brass,Copper);
            MillMesh("Joinery",crates,new Color32(160,110,67,255));
            MillMesh("Parcel slips",paper,Porcelain);
            MillMesh("Upper windows",panes,new Color32(201,223,222,255),lit:false);
        }

        // Merge only fixed primitives added by the two stations and the gallery.
        // Keep text, dynamic props, hit areas and physics colliders independent.
        void BatchStationFittings(){
            var groups=new Dictionary<Material,List<MeshFilter>>();
            foreach(Transform t in coverBench){
                if(t.GetSiblingIndex()<stationStart || t==mixture || t==caseRope ||
                   t==mixLamp.transform || t==railLamp.transform || System.Array.IndexOf(stocks,t)>=0)continue;
                if(!t.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh || !filter.sharedMesh.isReadable)continue;
                if(!t.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled)continue;
                if(filter.sharedMesh!=fixtureCube && filter.sharedMesh.name!="Cylinder")continue;
                var material=renderer.sharedMaterial;
                if(!groups.TryGetValue(material,out var list))groups[material]=list=new List<MeshFilter>();
                list.Add(filter);
            }
            foreach(var pair in groups){
                if(pair.Value.Count<2)continue;
                var parts=new List<CombineInstance>();
                foreach(var filter in pair.Value){
                    parts.Add(new CombineInstance{mesh=filter.sharedMesh,
                        transform=coverBench.worldToLocalMatrix*filter.transform.localToWorldMatrix});
                    filter.GetComponent<Renderer>().enabled=false;
                }
                var mesh=new Mesh{name="Mill fittings"};
                mesh.CombineMeshes(parts.ToArray());mesh.UploadMeshData(true);
                millMeshes.Add(mesh);
                FixtureMesh(WorkPart(mesh.name,Vector3.zero,coverBench),mesh,pair.Key);
            }
        }
        int stationStart;

        void MoveMillStations(){
            var b=line.bakery;
            float amount=b.Running?1:(b.measures[0]+b.measures[1]+b.measures[2])*.25f;
            mixerArm.localRotation=Quaternion.Euler(0,-b.mixer*160,0);
            mixture.localScale=new Vector3(.696f,.048f*amount,.696f);
            mixture.localPosition=new(MixX,1.493f+.046f*amount,-13.15f);
            gaugeHand.localRotation=Quaternion.Euler(0,0,112-224*amount);
            minuteHand.localRotation=Quaternion.Euler(0,0,-line.elapsed*6);
            hourHand.localRotation=Quaternion.Euler(0,0,120-line.elapsed*.5f);
            float phase=Mathf.Min(PackingLine.LoadTime,line.elapsed-line.caseReleased);
            float x=Mathf.Lerp(12.68f,18.10f,Travel(0,5.5f,phase));
            float z=-17.4f-6.36f*Travel(6.6f,9.4f,phase);
            float rise=Travel(5.65f,6.6f,phase)-Travel(9.4f,10.1f,phase);
            bool visible=phase<11.91f;
            if(railCase.gameObject.activeSelf!=visible)railCase.gameObject.SetActive(visible);
            railCase.localPosition=new(x,1.24f+.46f*rise+.202f*Travel(9.4f,10.1f,phase),z);
            float cableZ=z+6.36f*Travel(10.6f,12,phase);
            float hookY=2.58f-.994f*Travel(5.03f,5.6f,phase)+.46f*rise+.202f*Travel(9.4f,10.1f,phase)+.792f*Travel(10.1f,10.6f,phase);
            caseHook.localPosition=new(18.1f,hookY,cableZ);
            caseRope.localPosition=new(18.1f,(hookY+3.51f)*.5f,cableZ);
            caseRope.localScale=new(.031f,3.51f-hookY,.031f);
            railDoor.localPosition=new(18.1f+2.74f*(Travel(4.9f,6.56f,phase)-Travel(11.06f,12f,phase)),0,-22.522f);
        }

        void RefreshMillStations(){
            var b=line.bakery;
            for(int i=0;i<3;i++){
                float height=.421f*b.stock/4f;
                var at=stocks[i].localPosition;
                at.y=1.231f+height*.5f;
                stocks[i].localPosition=at;
                stocks[i].localScale=new(.063f,height,.017f);
                SetWorkText(scoopLabels[i],$"{ingredient[i]}    {b.measures[i]} / {Bakehouse.Recipe[i]}",.863f,.086f);
            }
            for(int n=0;n<2;n++)coolTrays[n].gameObject.SetActive(b.Cooled>n);
            for(int i=0;i<trayBands.Length;i++){
                int lot=i==0?b.ovenLot:i==1?b.liftLot:b.CooledLot(i-2);
                trayBands[i].sharedMaterial=model.Flat(lot<0?Berry:Brass);
            }
            SetWorkText(mixAction,b.weighing?"Hand back":b.queued?"Queued":"Take over",1.002f,.086f);
            SetWorkText(mixHead,b.weighing?"Measure a batch":b.queued?"Waiting for mixer space":b.Running?"Mixer turning":"Cover the next mix?",2.97f,.111f);
            SetWorkText(mixJob,"Recipe    /    2 flour     ·     1 sugar     ·     1 butter",2.97f,.082f);
            SetWorkText(mixHint,b.hint!=""?b.hint:b.weighing?"Select an ingredient to add one measure.":"One mix supplies three trays.",2.96f,.076f);
            SetWorkText(mixStock,b.delivery>0?"Refill on the way":$"Stock   {b.stock} / 4 mixes",.85f,.068f);
            mixLamp.sharedMaterial=model.Flat(b.Running?Gold:Iron);
            railLamp.sharedMaterial=model.Flat(line.Transit?Gold:Brass);
            SetWorkText(railHead,line.Transit?"Loading a case":line.complete?"Consignment loaded":"Waiting for a full case",2.9f,.115f);
            SetWorkText(railInfo,$"This shift    /    {line.allSent} tins received     ·     {line.allLoaded} cases loaded",2.90f,.087f);
            SetWorkText(railCount,line.covering?$"Your tins received     {line.delivered} / 6":"Cover packing to start an order",1.85f,.077f);
            SetWorkText(railSummary,line.covering?$"Your cases loaded     {line.loaded} / {PackingLine.Batch/line.Capacity}":"Railway siding   ·   No. 3",1.85f,.077f);
            if(b.mixed>lastMixed)radio.Effect("rubber",mixerArm.position,.16f);
            if(line.allLoaded>lastLoaded)radio.Effect("mill-bell",railLamp.transform.position,.16f);
            lastLoaded=line.allLoaded;lastMixed=b.mixed;
        }
    }
}
