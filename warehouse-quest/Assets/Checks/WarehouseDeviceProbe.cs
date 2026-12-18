#if FIRST_SHIFT_DEVICE_QA && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.XR;
using System.Collections.Generic;
using FirstShift;

// Only the isolated device-check APK contains this behaviour.
[DefaultExecutionOrder(-500)]
public sealed class WarehouseDeviceProbe : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Attach(){new GameObject("Warehouse device check").AddComponent<WarehouseDeviceProbe>();}
    readonly List<XRDisplaySubsystem> displays=new();
    bool RenderPair(Camera camera,out Vector3 midpoint,out float separation){
        SubsystemManager.GetSubsystems(displays);
        midpoint=default;separation=0;
        foreach(var display in displays){
            if(!display.running)continue;
            Vector3 first=default;
            bool found=false;
            for(int i=0;i<display.GetRenderPassCount();i++){
                display.GetRenderPass(i,out var pass);
                for(int j=0;j<pass.GetRenderParameterCount();j++){
                    pass.GetRenderParameter(camera,j,out var eye);
                    Vector3 position=eye.view.inverse.GetColumn(3);
                    if(!found){first=position;found=true;continue;}
                    separation=Vector3.Distance(position,first);
                    if(separation>.02f&&separation<.13f){
                        midpoint=(first+position)*.5f;return true;
                    }
                }
            }
        }
        return false;
    }
    IEnumerator Start()
    {
        var trainer=FindFirstObjectByType<WarehouseTrainer>();
        var folder=Path.Combine(Application.persistentDataPath,"Records");
        while(trainer.Record==null)yield return null;
        var eyes=GameObject.Find("Eyes").transform;
        float stereoDeadline=Time.realtimeSinceStartup+6f;
        var camera=eyes.GetComponent<Camera>();
        bool stereo=false,tracked=false;
        float separation=0;
        do{
            yield return new WaitForEndOfFrame();
            bool pair=RenderPair(camera,out var midpoint,out separation);
            bool cameraPair=trainer.TryGetRenderedEye(out var cameraMidpoint);
            if(!pair)midpoint=cameraMidpoint;
            var device=InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if(!device.isValid)device=InputDevices.GetDeviceAtXRNode(XRNode.Head);
            tracked=device.TryGetFeatureValue(CommonUsages.isTracked,out bool active)&&active;
            stereo=camera.stereoEnabled&&(pair||cameraPair)&&Mathf.Abs(midpoint.y-eyes.position.y)<=.08f;
            if(stereo&&tracked){
                Debug.Log($"FIRST_SHIFT_DEVICE_EYES PASS render pair={pair}, camera pair={cameraPair}, separation={separation:F3}, height={midpoint.y:F3}, tracked={tracked}");
                break;
            }
        }while(Time.realtimeSinceStartup<stereoDeadline);
        if(!stereo||!tracked)
            Debug.LogError($"FIRST_SHIFT_DEVICE_FAIL stereo height check, pair and height={stereo}, separation={separation:F3}, tracked={tracked}");
        if(stereo&&tracked){
            var samples=new float[120];
            for(int i=0;i<samples.Length;i++){
                yield return null;
                samples[i]=Time.unscaledDeltaTime*1000;
            }
            Array.Sort(samples);
            Debug.Log($"FIRST_SHIFT_RECEPTION frames=120 median_ms={samples[59]:F2} p95_ms={samples[113]:F2} allocated_MB={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576}");
        }
        // Hold a stable visitor pose while the exercise supplies both controllers.
        trainer.enabled=false;
        bool assets=true;
        int signs=0;
        foreach(var texture in Resources.FindObjectsOfTypeAll<Texture2D>()){
            if(!texture.name.StartsWith("paint-",StringComparison.Ordinal))continue;
            if(texture.format!=TextureFormat.ASTC_4x4 || texture.mipmapCount<2){
                Debug.LogError($"FIRST_SHIFT_DEVICE_FAIL sign {texture.name} uses {texture.format} with {texture.mipmapCount} mip levels");assets=false;
            }
            signs++;
        }
        if(signs==0){Debug.LogError("FIRST_SHIFT_DEVICE_FAIL no painted signs loaded");assets=false;}
        var source=GameObject.Find("Supervisor radio").GetComponent<AudioSource>();
        source.clip=Resources.Load<AudioClip>("Radio/ack-b-pallet");source.Play();
        var sample=new float[1024];float peak=0;float deadline=Time.realtimeSinceStartup+4f;
        while(Time.realtimeSinceStartup<deadline){
            yield return null;source.GetOutputData(sample,0);
            foreach(float value in sample)peak=Mathf.Max(peak,Mathf.Abs(value));
            if(peak>.001f&&source.timeSamples>0)break;
        }
        bool voice=peak>.001f&&source.timeSamples>0;
        if(!voice)Debug.LogError("FIRST_SHIFT_DEVICE_FAIL no rendered radio signal");
        var scanner=GameObject.Find("Parcel scanner sound").GetComponent<AudioSource>();
        // Reach the scanner trigger using the production animation clock, even during a
        // desk test where the headset can return to standby before a full packing cycle.
        for(int i=0;i<100&&!scanner.isPlaying;i++)trainer.TickWarehouse(.05f);
        bool fired=scanner.isPlaying;
        if(!fired)Debug.LogError("FIRST_SHIFT_DEVICE_FAIL packing cycle did not trigger scanner");
        float scannerPeak=0;deadline=Time.realtimeSinceStartup+1.2f;
        while(Time.realtimeSinceStartup<deadline&&scannerPeak<.0001f){
            yield return null;scanner.GetOutputData(sample,0);
            foreach(float value in sample)scannerPeak=Mathf.Max(scannerPeak,Mathf.Abs(value));
        }
        bool audio=voice&&fired&&scannerPeak>.0001f;
        if(scannerPeak<=.0001f)Debug.LogError("FIRST_SHIFT_DEVICE_FAIL no scanner signal from the animated packing bench");
        if(audio)Debug.Log($"FIRST_SHIFT_DSP PASS radio={peak}, spatial scanner={scannerPeak}");
        if(assets)Debug.Log($"FIRST_SHIFT_SIGNS PASS {signs} ASTC 4x4 with mipmaps");
        // Capture live DSP output before the synchronous controller scenario blocks the render thread.
        try { WarehouseScenario.Exercise(trainer,folder); }
        catch(Exception e){Debug.LogError("FIRST_SHIFT_DEVICE_FAIL "+e);yield break;}
        Debug.Log("FIRST_SHIFT_ANDROID_LOGIC PASS scripted controller inputs");
        if(!stereo||!tracked||!assets||!audio)yield break;
        Debug.Log($"FIRST_SHIFT_DEVICE_PASS native scenario, {signs} ASTC 4x4 signs with mipmaps, radio peak={peak}, spatial scanner peak={scannerPeak}");
    }
}
#endif
