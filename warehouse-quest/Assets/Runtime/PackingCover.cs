using System.Collections.Generic;
using UnityEngine;
using static FirstShift.PackingLine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        const float CentreX=9.965f;
        internal PackingLine line;
        bool Covering=>screen=="cover" || screen=="coverPause";
        Transform coverBench,feedCarton,exitCarton;
        TextMesh ruleCard,jobReadout,coverSwitchLabel,tinOption,caseNote,bakeNote;
        readonly TextMesh[] metrics=new TextMesh[4];
        readonly Transform[] parcels=new Transform[Last+1];
        readonly GameObject[] seals=new GameObject[Last+1];
        readonly Dictionary<string,Renderer> keys=new();
        readonly MeshFilter[] rounds=new MeshFilter[3];
        readonly HitZone[] samples=new HitZone[3];
        WarehouseCrew baker,porter;
        bool savedRailTin;
        float nextPose;
        int lastPacked,lastDelivery;
        int boardVersion=-1;
        AudioSource motors,rollerSound;
        float rollerTail;

        AudioSource Machinery(string clip,Vector3 at){
            var source=WorkPart(clip,at,coverBench).gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.loop=true;
            source.clip=Resources.Load<AudioClip>("Radio/"+clip);
            source.spatialBlend=.87f;
            source.dopplerLevel=0;
            source.minDistance=2;
            source.maxDistance=15;
            source.volume=0;
            return source;
        }
        void StopMachinery(){
            motors.Pause();rollerSound.Pause();mixerMotor.Pause();
            motors.volume=rollerSound.volume=mixerMotor.volume=0;
        }
        void TickMachinery(float dt){
            if(!radio.SoundOn || pausedBySystem || !Application.isPlaying)return;
            if(!motors.isPlaying)motors.Play();
            if(!rollerSound.isPlaying)rollerSound.Play();
            if(!mixerMotor.isPlaying)mixerMotor.Play();
            mixerMotor.volume=Mathf.MoveTowards(mixerMotor.volume,line.bakery.Running?.26f:0,dt*.51f);
            motors.volume=Mathf.MoveTowards(motors.volume,line.bakery.Heating?.28f:.14f,dt*.24f);
            rollerTail=line.Rolling?.45f:Mathf.Max(0,rollerTail-dt);
            rollerSound.volume=Mathf.MoveTowards(rollerSound.volume,rollerTail>0?.25f:0,dt*.62f);
        }

#if UNITY_EDITOR
        bool previewCover;
        [UnityEditor.MenuItem("First Shift/Preview Biscuit Works %#&k")]
        static void PreviewPacking(){
            var trainer=FindFirstObjectByType<WarehouseTrainer>();
            if(!Application.isPlaying || !trainer || trainer.screen!="home" || trainer.hadTrackedHead){
                Debug.Log("Start Play Mode at reception without a headset to preview Millbrook.");
                return;
            }
            trainer.previewCover=true;
            trainer.StartCover();
            trainer.PreviewPosition();
        }

        void PreviewPosition(){
            Move(new(CentreX,VisitorEyeHeight,-10.03f),new(CentreX,1,-13));
            head.localRotation=Quaternion.Euler(2f,0,0);
        }

        // Use the same press and release checks as the right controller.
        HandPose PreviewPointer(){
            var mouse=UnityEngine.InputSystem.Mouse.current;
            if(mouse==null)return default;
            var ray=eyes.ScreenPointToRay(mouse.position.ReadValue());
            return new HandPose { tracked=true,trigger=mouse.leftButton.isPressed,
                position=head.position-head.forward,rotation=head.rotation,
                origin=ray.origin,aim=Quaternion.LookRotation(ray.direction) };
        }
#endif
        void StartCover(){
            RequireCenteredSticks();
            if(!coverBench)BuildCover();
            dispatchHall.gameObject.SetActive(false);
            coverBench.gameObject.SetActive(true);
            atGallery=false;
            line=new PackingLine(savedRailTin);
            rollerTail=0;
            nextPose=0;
            lastMixed=lastLoaded=lastPacked=lastDelivery=0;
            boardVersion=-1;
            Move(new(CentreX,VisitorEyeHeight,-9.94f),new(CentreX,1,-13));
            Show("cover");
        }

        void LeaveCover(){
            RequireCenteredSticks();
            StopMachinery();
            coverBench.gameObject.SetActive(false);
            savedRailTin=line.railTin;
            dispatchHall.gameObject.SetActive(true);
#if UNITY_EDITOR
            if(previewCover){previewCover=false;head.localRotation=Quaternion.identity;}
#endif
            line=null;
            Move("entry");
            Show("home");
        }

        void CoverPanel(){
            if(touring){TourPanel();return;}
            boardVersion=-1;
            UpdateCover();
            if(screen!="coverPause")return;
            StopMachinery();
            ui.SetPositionAndRotation(head.position+LevelHeadHeading()*new Vector3(0,-.045f,1.14f),LevelHeadHeading());
            Box(ui,Vector3.zero,new(1.206f,.837f,.022f),Iron);
            Text("MILLBROOK    /    PAUSED",-.547f,.352f,.033f,Gold);
            Button("coverSound",SoundLabel,.365f,.352f,.344f,.067f,false);
            Text("Mix two measures of flour, one of sugar and one of butter.",-.547f,.246f,.034f,Ivory);
            Text("Select broken or burnt biscuits. Pack, then close the tin.",-.547f,.173f,.034f,Ivory);
            Text("Choose a tin shape before closing the first lid.",-.547f,.105f,.031f,Ivory);
            Text("VISIT A STATION",-.547f,.014f,.029f,Gold);
            Button("mixCover","Mixing",-.426f,-.079f,.256f,.092f,false);
            Button("benchCover","Packing",-.142f,-.079f,.256f,.092f,false);
            Button("railCover","Railway",.142f,-.079f,.256f,.092f,false);
            Button("galleryCover","Gallery",.426f,-.079f,.256f,.092f,false);
            Text("Time stops here. Leaving the works ends this order.",-.547f,-.192f,.029f,Ivory);
            Button("resumeCover","Resume",-.291f,-.313f,.516f,.094f,true);
            Button("exitCover","Leave shift",.291f,-.313f,.516f,.094f,false);
            model.DrawControlPanel(ui);
        }

        void CoverAction(string id){
            if(touring){TourAction(id);return;}
            if(screen!="coverPause")return;
            if(id=="coverSound"){radio.Toggle();soundLabel.text=SoundLabel;return;}
            if(id=="exitCover"){LeaveCover();return;}
            if(id=="galleryCover")VisitGallery();
            else if(id=="mixCover")VisitMill(MixX);
            else if(id=="railCover")VisitMill(RailX);
            else if(id=="benchCover")VisitMill(CentreX);
            else if(id=="resumeCover"){RequireCenteredSticks();Show("cover");}
        }

        void BuildCover(){
            coverBench=WorkPart("Millbrook Biscuit Works",Vector3.zero,transform);
            BuildPackingHall();
            var cloth=model.Flat(Color.white,true);
            baker=new WarehouseCrew(coverBench,cloth,6.84f,0,false,bakery:true);
            porter=new WarehouseCrew(coverBench,cloth,10.69f,0,true,bakery:true);
            motors=Machinery("packing-motors",new(8.1f,1,-15.2f));
            rollerSound=Machinery("packing-rollers",new(10.32f,1,-13.28f));
            // Match the two crew transfer tables at 852 mm, rising to the existing bench.
            var bed=new JoinedBoxes(fixtureCube);
            var slats=new JoinedBoxes(fixtureCube);
            foreach(float x in new[]{9.24f,10.69f}){
                bed.Add(new(x,.863f,-13.77f),new(.49f,.065f,.515f),-16);
                foreach(float side in new[]{-.235f,.235f})
                    bed.Add(new(x+side,.984f,-13.77f),new(.024f,.065f,.53f),-16);
                for(int j=0;j<16;j++){
                    var at=BeltPoint(j/5f);
                    slats.Add(new(x,at.y-.138f,at.z),new(.435f,.032f,.066f),j>=5 && j<=10?-18:0);
                }
            }
            bed.Add(new(CentreX,.981f,-13.06f),new(1.17f,.04f,.4f));
            for(int j=0;j<11;j++)
                slats.Add(new(CentreX+(j-5)*.098f,1.008f,-13.06f),new(.074f,.022f,.36f));
            MillMesh("Transfer channels",bed,Iron);
            MillMesh("Packing rollers",slats,Aluminium);
            BuildTins();
            BuildInspection();
            stationStart=coverBench.childCount;
            BuildMillStations();
            BuildMillDetail();
            BatchStationFittings();
        }

        static Vector3 BeltPoint(float index){
            float distance=Mathf.Min(index,Last-index);
            float x=index<=3?9.24f:index>=5?10.69f:Mathf.Lerp(9.24f,10.69f,(index-3)*.5f);
            float z=Mathf.Min(3,distance)*.46f-14.44f;
            float height=Mathf.Lerp(.974f,1.142f,Mathf.InverseLerp(1,2,distance));
            return new(x,height,z);
        }

        void TickCover(float dt){
            if(touring){TickTour(dt);return;}
            if(screen!="cover")return;
            float previous=line.incoming;
            line.Advance(dt);
            TickMachinery(dt);
            if(previous<6 && line.incoming>=6)radio.Effect("rubber",BeltPoint(0),.18f);
            if(line.elapsed>=nextPose){
                StageAt(line.elapsed);
                nextPose=line.elapsed+.033f;
            }
            UpdateCover();
        }

        void UpdateCover(){
            TickWorks();
            MoveMillStations();
            void Transfer(Transform obj,float x,float progress){
                bool visible=progress>=0 && progress<=1;
                if(obj.gameObject.activeSelf!=visible)obj.gameObject.SetActive(visible);
                if(visible)obj.localPosition=new(x,.974f,Mathf.SmoothStep(-14.44f,-13.49f,progress));
            }
            Transfer(feedCarton,6.84f,(12-line.incoming)/2);
            Transfer(exitCarton,13.09f,(line.outgoing-6)/2);
            for(int i=0;i<parcels.Length;i++){
                var box=line.belt[i];
                var obj=parcels[i];
                if(obj.gameObject.activeSelf!=(box!=null))obj.gameObject.SetActive(box!=null);
                if(box!=null){
                    obj.localPosition=BeltPoint(box.position);
                    bool narrow=box.step==Step.Sent?box.oblong:line.railTin;
                    obj.localScale=narrow?new(1,1,.86f):new(.88f,1,1.12f);
                    bool sealedBox=box.step==Step.Sent;
                    if(seals[i].activeSelf!=sealedBox)seals[i].SetActive(sealedBox);
                    if(sealedBox)seals[i].transform.localPosition=Vector3.up*(.15f*(1-Mathf.SmoothStep(0,1,(line.elapsed-box.closedAt)/.25f)));
                }
            }
            var current=line.Current;
            // Only update text and materials when the board changes.
            if(boardVersion==line.changes)return;
            boardVersion=line.changes;
            RefreshMillStations();
            if(line.allSent>lastDelivery)radio.Effect("rubber",new(13.09f,1,-14.44f),.16f);
            lastDelivery=line.allSent;
            if(line.packed>lastPacked)radio.Effect("tin-click",BeltPoint(PackingLine.Bench),.17f);
            lastPacked=line.packed;
            bool manual=line.Manual;
            bool demo=!line.covering;
            bool done=line.complete;
            bool open=manual && current!=null && current.step!=Step.Sent;
            gradingRack.gameObject.SetActive(current?.step==Step.Inspect);
            bool inspect=open && current.step==Step.Inspect;
            for(int i=0;i<3;i++){
                rounds[i].gameObject.SetActive(current!=null && current.step==Step.Inspect);
                samples[i].gameObject.SetActive(inspect);
                if(current!=null)rounds[i].sharedMesh=biscuits[(int)current.sample[i]];
            }
            bool choosing=line.packed==0;
            SetWorkText(tinOption,choosing?(line.railTin?"Use square tins":"Use oblong tins"):
                (line.railTin?"Oblong tins":"Square tins"),.90f,.084f);
            SetWorkText(coverSwitchLabel,demo?"Take over":manual?"Butter rounds":"Finish shift",1.01f,.093f);
            SetWorkText(jobReadout,demo?(current?.lot<0?"Your batch   /   Take over to inspect":"Cover six tins for Elsie?"):done?"All six tins have reached the railway.":!manual?"Thank you. Elsie is back on the line.":
                !open?(line.bakery.weighing && line.WaitingForTray?"Mixing needs you. Open Works map.":"Next tin on its way"):
                inspect?(current.lot<0?"Your batch   /   Check the biscuits":"Check the three biscuits"):"Close the tin",2.92f,.121f);
            string hint=demo?"Take over here or visit Mixing on the Works map.":!manual?
                $"{line.firstPass} right first time    /    {line.removed} biscuits replaced    /    {Batch/line.Capacity} cases":
                line.feedback!=""?line.feedback:line.WaitingForTray && line.bakery.weighing && !open?"Finish the mix or hand it back to the crew.":inspect?"Select broken or burnt biscuits. Pack when all are golden.":
                open?"Select Close tin to send it to the railway.":"The bakery is sending another batch.";
            SetWorkText(ruleCard,hint,2.95f,.081f);
            ruleCard.color=line.feedback!=""?Gold:Ivory;
            SetWorkText(metrics[0],$"Queue   {line.Waiting} / 4",.74f,.081f);
            SetWorkText(metrics[1],demo?$"Ready   {line.Ready}":$"Tins   {line.packed} / {Batch}",.74f,.081f);
            SetWorkText(metrics[2],demo?$"Sent   {line.allSent}":line.Quality<0?"First pass   --":$"First pass   {line.Quality}%",.74f,.081f);
            SetWorkText(metrics[3],line.packed<2?$"{line.Capacity} per case":$"{line.PerMinute:0.0} / min",.74f,.081f);
            SetWorkText(caseNote,demo?$"Loaded   {line.allLoaded} cases":$"{line.delivered} tins   /   {line.loaded} cases loaded",2.07f,.096f);
            SetWorkText(bakeNote,line.InputHeld?"Packing queue full":line.bakery.weighing?"Weighing by hand":$"Dough   {line.bakery.Dough}    /    Cooled   {line.bakery.Cooled}",2.07f,.096f);
            UpdateCase();
            foreach(var entry in keys){
                bool available=entry.Key switch {
                    "switch"=>!manual,"pause" or "map"=>true,"shape"=>choosing,
                    "pack"=>inspect,"seal"=>open && current.step==Step.Seal,_=>false
                };
                entry.Value.sharedMaterial=model.Flat(!available?Iron:entry.Key=="switch"||entry.Key=="seal"?Berry:Enamel);
            }
        }

        void CoverInput(HitZone zone,int hand){
            if(touring){Show("coverPause");return;}
            string id=zone.id;
            if(id is "pause" or "map" or "mixMap" or "railMap" or "galleryMap"){Show("coverPause");return;}
            if(id is "weighBatch" or "mix" or "flour" or "sugar" or "butter"){
                if(line.bakery.Weigh(id)){
                    radio.Effect(id=="mix"?"latch":id=="weighBatch"?"paper":"mill-scoop",zone.transform.position,.21f);
                    hands[hand].Pulse(.20f,.035f);
                }
                line.changes++;
            }else
            if(id=="switch"){
                if(line.packed==Batch){LeaveCover();return;}
                if(line.covering)return;
                line.TakeOver();
                radio.Effect("paper",zone.transform.position,.12f);
            }else if(id=="shape"){
                if(!line.ChangeTin())return;
                radio.Effect("tin-click",zone.transform.position,.2f);
            }else{
                if(!line.Manual || line.Current==null)return;
                bool accepted=line.Try(id);
                if(accepted && id!="seal")radio.Effect(id=="pack"?"paper":"rubber",zone.transform.position,.15f);
                if(accepted)hands[hand].Pulse(.23f,.035f);
            }
            revision++;
            UpdateCover();
            Physics.SyncTransforms();
        }
    }
}
