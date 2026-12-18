using UnityEngine;
using System.Collections.Generic;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        const float WorksX=110,DeckHeight=6;
        internal bool touring;
        internal int storey;
        float walkingHeight;
        int flight=-1;
        bool walkBeforeTour;
        internal WorksFlow factory;
        Transform works,train;
        readonly HashSet<Collider> paving=new();
        readonly List<WarehouseCrew> staff=new();
        readonly List<AudioSource> worksSounds=new();
        float nextTourFrame;
        FloorBounds TourBounds=>new(){minX=WorksX,maxX=WorksX+(storey==0?68:75),minZ=-40,maxZ=0};
        void ReleaseTour(){
            foreach(var person in staff)person.Release();
            foreach(var mat in millPaint.Values){if(Application.isPlaying)Destroy(mat);else DestroyImmediate(mat);}
            millPaint.Clear();
        }
        void TourSound(bool play){
            if(!play && Application.isPlaying)StopBeats();
            foreach(var sound in worksSounds){
                if(play && radio.SoundOn && Application.isPlaying && !pausedBySystem){
                    if(!sound.isPlaying)sound.Play();
                }else sound.Pause();
            }
        }
        void StartWorks(){
            lastCutBeat=lastLidBeat=lastWagonBeat=0;
            factory=new WorksFlow();journal=false;PickLot(0);
            if(!works)BuildWorks();else ConnectRoutes();
            dispatchHall.gameObject.SetActive(false);
            works.gameObject.SetActive(true);
            walkBeforeTour=SmoothWalking;touring=true;
            eyes.farClipPlane=96;
            VisitWorks("mixRoom");
            Debug.Log($"MILLBROOK_PRODUCT recipes={WorksFlow.Recipes.Length} batch={trackingLot} sold={factory.shipped} orders={factory.Unfilled}");
            Debug.Log($"MILLBROOK_OPEN departments=10 floors=3 crew={staff.Count} floor=75x40");
        
        }
        void ConnectRoutes(){
            var f=factory;
            var feeds=new[]{f.mill,f.mixer,f.oven,f.down,f.cool,f.chocolate,f.inspect,f.tinshop,f.tinLift,f.tinFeed,f.packing,f.cases,f.warehouse,f.returns};
            for(int i=0;i<feeds.Length;i++){
                transfers[i].route=feeds[i];
                if(transfers[i].printed!=null)System.Array.Clear(transfers[i].printed,0,transfers[i].printed.Length);
            }
        }
        void VisitWorks(string id,Transform target=null){
            journal=false;RequireCenteredSticks();
            (int level,float x,float z,float dx,float dz)=id switch{
                "office"=>(0,21.5f,-26.47f,0,-5),
                "inspectRoom"=>(1,23.8f,-3.55f,-1,-4),"caseRoom"=>(1,24,-26,-1,-4),
                "stores"=>(0,6f,-13.5f,-4f,-6f),"tinRoom"=>(0,10f,-23f,1f,-7f),
                "stockRoom"=>(0,43.6f,-23.2f,-8f,-8f),"railTour"=>(0,61f,-12f,9f,-8f),
                "coolRoom"=>(1,57f,-16f,6f,-4f),"chocRoom"=>(1,46f,-1.5f,-4f,-6f),
                "packTour"=>(1,22f,-16.3f,-4f,2f),"bridge"=>(1,38f,-18f,-13f,0f),
                "millRoom"=>(2,11f,-22.8f,-1f,-8f),"mixRoom"=>(2,19f,-22f,5f,-8f),
                "bake"=>(2,44f,-25.6f,4.7f,-6f),_=>(2,21f,-22f,14f,0f)};
            if(target){
                // Face the selected item from a public aisle. Never track it by moving the user's head.
                var item=target.position;float tx=item.x-WorksX;
                switch(id){
                    case "bake": x=Mathf.Clamp(tx,36,61);z=-26.3f;break;
                    case "mixRoom": x=Mathf.Clamp(tx,10,29);z=-26.3f;break;
                    case "coolRoom": x=57;z=Mathf.Clamp(item.z,-28,-10);break;
                    case "chocRoom": x=Mathf.Clamp(tx,37,59);z=-2;break;
                    case "inspectRoom": x=Mathf.Clamp(tx,18,36);z=-2;break;
                    case "caseRoom": x=Mathf.Clamp(tx,23.7f,45);z=-26;break;
                    case "packTour": x=21.6f;z=Mathf.Clamp(item.z,-26,-10);break;
                    case "stockRoom": x=Mathf.Clamp(tx,46,53);z=-24;break;
                }
                dx=tx-x;dz=item.z-z;
            }
            storey=level;flight=-1;walkingHeight=storey*DeckHeight;
            Move(new(WorksX+x,0,z),new(WorksX+x+dx,0,z+dz),VisitorEyeHeight+walkingHeight);
#if UNITY_EDITOR
            if(previewCover)head.localRotation=Quaternion.Euler(id=="sky"||id=="bridge"?18:1,0,0);
#endif
            Show("cover");
        }
        void TourPanel(){
            bool menu=screen=="coverPause";
            TourSound(!menu);
            nextTourFrame=0;
            refresh=0;
            if(!menu){TickTour(0);return;}
            ui.SetPositionAndRotation(head.position+LevelHeadHeading()*new Vector3(0,-.045f,1.14f),LevelHeadHeading());
            Box(ui,Vector3.zero,new(1.206f,.837f,.022f),Iron);
            if(journal){BatchPanel();return;}
            Text("MILLBROOK    /    FACTORY TOUR",-.55f,.346f,.037f,Gold);
            Button("coverSound",SoundLabel,.364f,.346f,.34f,.072f,false);
            Button("tourWalk",SmoothWalking?"Use teleport":"Enable walking",.353f,.245f,.365f,.076f,false);
            Text(SmoothWalking?"Left stick walks. Right stick teleports.":"Point, push stick up and release to move.",-.55f,.244f,.031f,Ivory);
            string[] ids={"millRoom","mixRoom","bake","sky","coolRoom","chocRoom","packTour","bridge","stores","tinRoom","stockRoom","railTour"};
            string[] labels={"Mill","Mixing","Ovens","Gallery","Cooling","Finishing","Packing","Bridge","Goods in","Tin shop","Stores","Rail yard"};
            for(int i=0;i<12;i++){
                int row=i/4;
                if(i%4==0)Text(new[]{"2","1","G"}[row],-.554f,.115f-row*.121f,.042f,Gold);
                Button(ids[i],labels[i],-.363f+(i%4)*.265f,.115f-row*.121f,.247f,.092f,false);
            }
            Button("resumeCover","Resume",-.417f,-.3f,.258f,.094f,true);
            Button("office","Board",-.139f,-.3f,.258f,.094f,false);
            Button("journal","Batch book",.139f,-.3f,.258f,.094f,false);
            Button("exitCover","Leave",.417f,-.3f,.258f,.094f,false);
            model.DrawControlPanel(ui);
        }
        void TourAction(string id){
            if(screen!="coverPause")return;
            if(id=="journal"||id=="backMap"){journal=id=="journal";Show("coverPause");return;}
            if(id=="goLot"){VisitSelected();return;}
            if(id.StartsWith("pickLot")||id=="tinLot"||id=="failLot"||id=="sentLot"){
                showFlag=false;
                if(id.StartsWith("pickLot"))PickLot(id[id.Length-1]-'0');
                else trackingLot=id=="tinLot"?factory.lastTin:id=="failLot"?factory.lastReject:factory.lastSent;
                Show("coverPause");return;
            }
            if(id=="tourWalk"){SetSmoothWalking(!SmoothWalking);Show("coverPause");return;}
            if(id=="coverSound"){radio.Toggle();soundLabel.text=SoundLabel;return;}
            if(id=="resumeCover"){RequireCenteredSticks();Show("cover");return;}
            showFlag=false;
            if(id!="exitCover"){VisitWorks(id);return;}
            TourSound(false);works.gameObject.SetActive(false);
            SetSmoothWalking(walkBeforeTour);touring=false;flight=-1;storey=0;walkingHeight=0;factory=null;eyes.farClipPlane=80;
            dispatchHall.gameObject.SetActive(true);
#if UNITY_EDITOR
            if(previewCover){head.localRotation=Quaternion.identity;previewCover=false;}
#endif
            RequireCenteredSticks();Move("entry");Show("home");
        }
        void TickTour(float dt){
            if(screen!="cover" || pausedBySystem)return;
#if UNITY_EDITOR
            if(previewCover && UnityEngine.InputSystem.Keyboard.current?.mKey.wasPressedThisFrame==true){Show("coverPause");return;}
#endif
            int departed=factory.departures;
            int sent=factory.shipped;
            factory.Advance(dt);
            if(factory.departures!=departed)Debug.Log($"MILLBROOK_RAIL departure={factory.departures} time={factory.elapsed:F1}");
            if(factory.shipped!=sent){
                var last=factory.Get(factory.lastSent);
                Debug.Log($"MILLBROOK_SHIPPED cases={factory.shipped} order={last.order} batch={last.id} recipe={last.Product.name} customer={WorksFlow.Customer(last.order)}");
            }
            MachineSounds();
            if(factory.elapsed<nextTourFrame)return;
            nextTourFrame=factory.elapsed+.032f;
            MoveWorks();
            TourSound(true);
        }
#if UNITY_EDITOR
        [UnityEditor.MenuItem("First Shift/Preview Factory Tour %#&j")]
        static void PreviewWorks(){
            var t=FindFirstObjectByType<WarehouseTrainer>();
            if(!Application.isPlaying||!t||t.hadTrackedHead||t.screen!="home")return;
            t.previewCover=true;t.StartWorks();
        }
#endif
    }
}
