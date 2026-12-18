using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using FirstShift;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

// Editor-only, deterministic footage of a training run. Uses a temporary visitor
// and the same interactions, colliders and recorded decisions as the headset.
public sealed class WarehousePromoCapture
{
    const int Width = 1920, Height = 1080, Fps = 30;
    readonly string destination;
    readonly WarehouseTrainer trainer;
    readonly Transform eyes;
    readonly Camera camera;
    readonly RenderTexture target;
    readonly Texture2D frame;
    readonly Action<float> tick;

    public static void Run()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-warehousePromo");
        if (i < 0 || i + 1 >= args.Length) throw new ArgumentException("Supply -warehousePromo with a takes directory.");
        EditorSceneManager.OpenScene("Assets/Warehouse.unity");
        bool dispatch = args.Contains("-warehouseDispatchFilm");
        var capture = new WarehousePromoCapture(args[i + 1], dispatch);
        try {
            if (dispatch) capture.RecordDispatchFilm();
            else if (args.Contains("-warehouseCourseFilm")) capture.RecordVisit(true);
            else capture.RecordVisit();
        }
        finally {
            capture.camera.targetTexture = null;
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(capture.target);
            Object.DestroyImmediate(capture.frame);
            Object.DestroyImmediate(capture.camera.gameObject);
        }
    }

    WarehousePromoCapture(string directory, bool dispatch)
    {
        destination = Path.GetFullPath(directory);
        Directory.CreateDirectory(destination);
        trainer = Object.FindFirstObjectByType<WarehouseTrainer>();
        trainer.Initialise();
        if (dispatch) {
            // A fictional visitor with an unlocked dispatch run. Every filmed action then goes through the player controls.
            var order = new DispatchCheckpoint { stage="dispatchPick", message="", eye=V(0,1.65f,-7.05f), yaw=180,
                visitor=new DemoVisit { id=Guid.NewGuid().ToString("N"), started=DateTime.UtcNow.ToString("o"),
                    dispatch=new DispatchReceipt {condition="clear"} } };
            trainer.PrepareDispatchCapture(order);
        }
        eyes = GameObject.Find("Eyes").transform;
        camera = new GameObject("Trailer camera").AddComponent<Camera>();
        camera.CopyFrom(eyes.GetComponent<Camera>());
        camera.stereoTargetEye = StereoTargetEyeMask.None;
        camera.enabled = false;
        camera.aspect = (float)Width / Height;
        target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 2);
        camera.targetTexture = target;
        frame = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        var method = typeof(WarehouseTrainer).GetMethod("TickWarehouse", BindingFlags.Instance | BindingFlags.NonPublic);
        tick = (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), trainer, method);
    }

    void Shot(string name, float seconds, Action<float> direct)
    {
        var output = Path.Combine(destination, name + ".mp4");
        var info = new ProcessStartInfo("/opt/homebrew/bin/ffmpeg",
            "-hide_banner -loglevel error -y -f image2pipe -framerate 30 -vcodec mjpeg -i pipe:0 " +
            "-an -c:v libx264 -preset fast -crf 15 -pix_fmt yuv420p -color_primaries bt709 " +
            "-colorspace bt709 -color_trc bt709 -movflags +faststart \"" + output + "\"") {
                UseShellExecute = false, RedirectStandardInput = true
            };
        int count = Mathf.RoundToInt(seconds * Fps);
        using var proc = Process.Start(info);
        using (var pipe = proc.StandardInput.BaseStream) {
            for (int i = 0; i < count; i++) {
                direct((float)i / (count - 1));
                tick(1f / Fps);
                camera.Render();
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                var bytes = frame.EncodeToJPG(97);
                pipe.Write(bytes, 0, bytes.Length);
            }
        }
        proc.WaitForExit();
        if (proc.ExitCode != 0) throw new InvalidOperationException("Encoding failed for " + name);
        Debug.Log("FIRST_SHIFT_TAKE " + name + " " + count);
    }

    void Look(Vector3 position, Vector3 towards, float fov)
    {
        camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(towards - position));
        camera.fieldOfView = fov;
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Ease(float t) => Mathf.SmoothStep(0, 1, t);
    static Transform Part(string name) => GameObject.Find(name).transform;
    Transform Hit(string kind, string id) => Object.FindObjectsByType<HitZone>(FindObjectsSortMode.None)
        .Where(h => h.kind == kind && h.id == id).OrderByDescending(h => h.transform.position.y).First().transform;

    void Hand(Vector3 position, Vector3 towards, bool trigger = false, bool grip = false, bool menu = false)
    {
        var rotation = Quaternion.LookRotation(towards - position);
        trainer.InputFrame(1, new HandPose { tracked = true, position = position, origin = position,
            rotation = rotation, aim = rotation, trigger = trigger, grip = grip, menu = menu });
    }
    void Tap(string kind, string id)
    {
        var from = eyes.position; var to = Hit(kind, id).position;
        Hand(from, to); Hand(from, to, true); Hand(from, to);
    }
    void Button(string id){
        if(GameObject.Find("activities hit")&&(id=="dispatch"||id=="quickShift"||id=="start"))Tap("button","activities");
        Tap("button",id);
    }
    void Lift(string id)
    {
        var p = Part(id).position;
        Hand(p, p + eyes.forward); Hand(p, p + eyes.forward, grip:true);
    }
    void FilePracticeTicket()
    {
        Tap("station", "supervisor_help_point"); Lift("ticket");
        var tray = Part("station-supervisor_help_point");
        var end = tray.position + Vector3.up * .058f - tray.forward * .04f;
        Hand(end, end + tray.forward, grip:true); Hand(end, end + tray.forward);
    }
    void HideHand() => trainer.InputFrame(1, default);
    static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }

    void Approach(float t)
    {
        float move = Ease(t);
        Look(Vector3.Lerp(V(2.52f,1.58f,-2.88f),V(2.57f,1.54f,-2.63f),move),
             Vector3.Lerp(V(2.60f,.88f,.90f),V(2.62f,.87f,1.12f),move), 57);
    }

    void RecordDispatchFilm()
    {
        Button("dispatch"); HideHand();
        DemoFeed Feed() => JsonUtility.FromJson<DemoFeed>(trainer.LiveSnapshot);
        Require(Feed().stage == "dispatchPick","Dispatch pick checkpoint unavailable.");
        var tote = Hit("dispatch","B-17").position;
        // Keep the selection near the cut so its automatic read occurs early in the scanner angle.
        Shot("shelf-pick",5,t=>{
            float e=Ease(t);
            var pos=Vector3.Lerp(V(.49f,1.62f,-7.28f),V(.27f,1.53f,-7.56f),e);
            Look(pos,Vector3.Lerp(V(.14f,1.55f,-9.64f),V(.03f,1.37f,-9.68f),e),45);
            if(t>.46f){
                var from=Vector3.Lerp(V(.61f,.88f,-7.57f),V(.44f,1.24f,-7.78f),Ease((t-.46f)/.30f));
                Hand(from,tote,t>.87f && t<.979f);
            }
        });
        Require(Feed().stage=="dispatchScan","Shelf selection missed B-17.");
        Shot("scanner",5,t=>{
            float e=Ease(t);
            Look(Vector3.Lerp(V(2.72f,1.56f,-7.30f),V(2.63f,1.62f,-7.75f),e),
                 V(2.22f,1.49f,-9.72f),44);
            Hand(V(3.02f,.88f,-7.92f),V(3.32f,.16f,-8.90f));
        });
        Require(Feed().stage=="dispatchRoute" && Feed().visitor.dispatch.scanned,"Automatic barcode read failed.");
        var enter=Hit("dispatch","enter").position;
        Shot("east-walkway",5,t=>{
            float e=Ease(t);
            Look(Vector3.Lerp(V(3.78f,1.58f,-9.52f),V(3.73f,1.60f,-10.06f),e),
                 Vector3.Lerp(V(3.47f,1.50f,-13.34f),V(3.67f,1.46f,-13.15f),e),53);
            var from=Vector3.Lerp(V(4.07f,.89f,-9.99f),V(4.08f,1.16f,-10.21f),Ease((t-.44f)/.31f));
            Hand(from,t<.43f?from+V(.15f,-.2f,-1):enter,t>.76f && t<.87f);
        });
        Require(Feed().stage=="dispatchDrop","East route choice failed.");
        var door=Hit("dispatch","door02").position;
        Shot("door-02",5,t=>{
            float e=Ease(t);
            Look(Vector3.Lerp(V(4.23f,1.66f,-15.73f),V(4.02f,1.57f,-16.54f),e),
                 Vector3.Lerp(V(3.49f,2.01f,-20.0f),V(3.52f,1.63f,-19.72f),e),53);
            var from=Vector3.Lerp(V(4.20f,.92f,-16.45f),V(3.99f,1.29f,-16.54f),Ease((t-.23f)/.36f));
            Hand(from,t<.23f?from+V(-.18f,-.15f,-1):door,t>.53f && t<.60f);
            if(t>.65f)HideHand();
        });
        Require(Feed().stage=="dispatchDone" && Feed().visitor.dispatch.delivered,"No Door 02 delivery.");
        Debug.Log("FIRST_SHIFT_PROMO_DISPATCH_PASS shelf pick, automatic scan, east decision, Door 02 delivery");
    }

    void RecordTaskRadio(){
        void Press(bool secondary){
            var at=eyes.position;
            trainer.InputFrame(1,new HandPose{tracked=true,position=at,origin=at,aim=eyes.rotation,
                rotation=eyes.rotation,menu=!secondary,secondary=secondary});
            Hand(at,at+eyes.forward);
        }
        Press(false);HideHand();
        Require(GameObject.Find("Shift radio controls"),"Task radio did not open.");
        Shot("task-radio",3.5f,t=>{});
        Press(true);HideHand();
    }

    void RecordVisit(bool currentCourse = false)
    {
        Button("quickShift");
        void Travel(Vector3 target){
            var eye=eyes.position;
            Hand(eye,target);
            trainer.InputFrame(1,new HandPose{tracked=true,position=eye,origin=eye,aim=Quaternion.LookRotation(target-eye),stick=Vector2.up});
            Hand(eye,target);
        }
        Travel(V(0,0,-5.65f));Travel(V(10.5f,0,-5.65f));Travel(V(10.5f,0,1.4f));Tap("crate","R-04");
        Travel(V(10.5f,0,-5.65f));Travel(V(0,0,-5.65f));Travel(V(0,0,-4.38f));HideHand();
        if(currentCourse){
            RecordTaskRadio();
            var gate=Hit("gate","route_b").position;
            Shot("short-gate",4.8f,t=>{
                var e=Ease(t);
                var pos=Vector3.Lerp(gate+V(-1.05f,-.44f,-2.90f),gate+V(-.75f,-.46f,-2.58f),e);
                Look(pos,gate+V(.02f,-.24f,.02f),48);
                if(t>.43f)Hand(pos+V(.48f,-.46f,.12f),gate);
            });
        }
        Tap("gate","route_b");Button("demoWait");
        var chosen=V(2.52f,0,-1.14f);
        Hand(eyes.position,chosen);Hand(eyes.position,chosen,true);Hand(eyes.position,chosen);
        Button("demoConfirm");HideHand();
        if(currentCourse){
            var at=eyes.position;
            Shot("short-result",4.5f,t=>Look(at,Vector3.Lerp(chosen,Part("Finish shift").position,Ease(t)),65));
            if(Environment.GetCommandLineArgs().Contains("-warehouseShortOnly"))return;
        }
        Button("finishShort");
        // The second visitor receives the clear-first order in the native module.
        trainer.Record.Begin();
        Button("start"); Button("deskButton"); Button("begin"); Tap("gate","route_a"); Button("next");
        Lift("cone");
        var stand = Part("stand").position; var pad = Hit("zone","stop_and_report").position;
        Hand(stand,pad,grip:true); Hand(stand,pad); Button("next");
        FilePracticeTicket(); Button("next"); Button("begin"); Tap("gate","route_b"); Button("next");
        Require(trainer.Record.Condition == "clear", "Expected the clear dispatch.");
        HideHand();
        Shot("clear", 3.6f, Approach);
        Button("continueRoute"); HideHand();
        var tote = Part("Blue dispatch tote").position;
        bool collected = false;
        Shot("tote", 2.4f, t => {
            var pos = Vector3.Lerp(V(2.85f,1.58f,3.18f), V(2.77f,1.53f,3.34f),Ease(t));
            Look(pos, tote + V(-.018f,.15f,0), 57);
            if(t < .19f || collected) return;
            var from = Vector3.Lerp(V(3.13f,1.07f,3.35f),V(2.88f,1.23f,3.93f),Ease((t-.19f)/.51f));
            Hand(from,tote+Vector3.up*.12f,grip:t>=.76f);
            collected = trainer.Record.data.stage == "feedback";
        });
        Require(collected && trainer.Record.Last.toteCollected, "The tote was not collected.");
        Button("next"); HideHand();
        Require(trainer.Record.Condition == "blocked", "Expected the blocked dispatch.");
        Shot("hook", 3, t => {
            float s=Ease(t);
            Look(Vector3.Lerp(V(1.98f,.71f,-2.44f),V(2.24f,.83f,-2.15f),s),
                 Vector3.Lerp(V(2.70f,.62f,.79f),V(2.74f,.67f,.85f),s),52);
        });
        var button = Hit("button","waitRoute").position;
        Shot("blocked", 3.6f, t => {
            Approach(t);
            if(t>.58f) {
                var from=Vector3.Lerp(V(2.94f,1.07f,-2.3f),V(2.83f,1.29f,-2.24f),Ease((t-.58f)/.34f));
                Hand(from,button);
            }
        });
        Button("waitRoute"); HideHand();
        var tool = Part("cone").position; var spot = V(2.78f,.012f,-.815f);
        bool gripped = false, released = false;
        Shot("cone", 4.2f, t => {
            var s = Ease(t);
            float detail=Ease((t-.64f)/.24f);
            var wideEye=Vector3.Lerp(V(2.91f,1.57f,-2.98f),V(2.92f,1.50f,-2.91f),s);
            var wideAim=Vector3.Lerp(V(2.49f,.98f,-1.75f),V(2.64f,.54f,-1.16f),Ease((t-.23f)/.62f));
            Look(Vector3.Lerp(wideEye,V(3.02f,1.34f,-2.43f),detail),
                 Vector3.Lerp(wideAim,spot+V(0,.14f,.10f),detail),Mathf.Lerp(66,35,detail));
            if (released) return;
            if (t < .28f) {
                var p=Vector3.Lerp(tool+V(.39f,.03f,-.17f),tool,Ease(t/.27f));
                Hand(p,spot); return;
            }
            if (!gripped) { Lift("cone"); gripped=true; }
            var hand=Vector3.Lerp(tool,tool+V(.26f,.10f,.06f),Ease((t-.28f)/.26f));
            var aim=Vector3.Lerp(spot+V(-.65f,0,.13f),spot,Ease((t-.32f)/.42f));
            Hand(hand,aim,grip:t<.78f);
            if(t>=.78f) {released=true; HideHand();}
        });
        Require(GameObject.Find("CONFIRM SPOT"), "No floor placement preview.");
        Button("confirmSpot");
        Require(trainer.Record.Last.correct && trainer.Record.Last.hasPlacement, "Incorrect floor placement.");
        Button("next"); Tap("station","supervisor_help_point"); Button("locB"); Button("sawPallet"); HideHand();
        var ticket=Part("ticket").position;
        var tray=Part("station-supervisor_help_point");
        var drop=tray.position+Vector3.up*.058f-tray.forward*.04f;
        var eye=eyes.position; var forward=eyes.forward; var right=eyes.right;
        bool held=false,filed=false;
        Shot("ticket", 3.6f, t => {
            var s=Ease(t);
            Look(eye + right*(.18f-.04f*s)-forward*.16f+Vector3.up*.025f,
                 Vector3.Lerp(ticket,drop,.28f+.50f*s)+Vector3.up*.035f,65);
            if(filed) return;
            if(t<.22f) {var p=Vector3.Lerp(ticket+right*.18f,ticket,Ease(t/.21f));Hand(p,p+forward);return;}
            if(!held){Lift("ticket");held=true;}
            var k=Ease((t-.22f)/.40f);
            var hand=Vector3.Lerp(ticket,drop,k)+Vector3.up*(Mathf.Sin(Mathf.PI*k)*.075f);
            Hand(hand,hand+tray.forward,grip:t<.65f);
            if(t>=.65f){filed=true;HideHand();}
        });
        Require(trainer.Record.data.stage=="readback" && trainer.Record.Last.correct,"Supervisor did not receive the report.");
        var receipt=Part("Training panel").position;
        Shot("readback",2.1f,t=>{
            var offset=Vector3.Lerp(V(0,0,.015f),V(0,0,.042f),Ease(t));
            Look(eyes.position+eyes.rotation*offset,receipt-eyes.right*.19f+Vector3.up*.052f,26);
        });
        Button("finishReply"); Button("walk"); Button("walkNext"); Button("walkNext"); HideHand();
        Require(GameObject.Find("YOUR CONE") && GameObject.Find("BRIEFED AREA"),"Missing the saved cone in the debrief.");
        Shot("review",3.6f,t=>{
            var e=eyes.position;var s=Ease(t);
            Look(e+V(.12f*s,.06f,-.08f),Vector3.Lerp(V(2.58f,.56f,-.66f),V(2.64f,.52f,-.42f),s),60);
        });
        Debug.Log("FIRST_SHIFT_PROMO_PASS clear collection, blocked wait, confirmed cone, filed report, recorded walkthrough");
    }
}
