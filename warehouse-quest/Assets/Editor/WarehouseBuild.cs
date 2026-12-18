using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using FirstShift;

public static class WarehouseBuild
{
    [MenuItem("First Shift/Build Quest APK")]
    public static void Build()=>BuildFor("../output/quest/First-Shift-Warehouse.apk");
    [MenuItem("First Shift/Build separate simulator APK")]
    public static void BuildSimulator()=>BuildFor("../output/quest/First-Shift-Simulator.apk",simulator:true);
    public static void BuildDeviceCheck()=>BuildFor(Path.Combine(Path.GetTempPath(),"First-Shift-Device-Check.apk"),true);
    public static void BuildMetaCandidate()=>BuildFor(
        System.Environment.GetEnvironmentVariable("FIRST_SHIFT_META_STAGE")
        ?? Path.Combine(Path.GetTempPath(),"First-Shift-Meta-Candidate.apk"));
    static void BuildFor(string outputPath, bool deviceCheck=false,bool simulator=false)
    {
        PlayerSettings.productName="First Shift Warehouse";
        PlayerSettings.companyName="First Shift";
        PlayerSettings.SplashScreen.show=false;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"studio.firstshift.warehouse");
        PlayerSettings.bundleVersion=simulator?"1.41.0":"1.36.0"; PlayerSettings.Android.bundleVersionCode=simulator?50:45;
        PlayerSettings.stripEngineCode=false;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel32;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel34;
        PlayerSettings.Android.preferredInstallLocation=AndroidPreferredInstallLocation.Auto;
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan});
        PlayerSettings.colorSpace=ColorSpace.Gamma;
        QualitySettings.antiAliasing=2;
        File.Copy("../warehouse-first-visit.module.json","Assets/Resources/course.json",true);
        AssetDatabase.ImportAsset("Assets/Resources/course.json");
        foreach(string path in Directory.GetFiles("Assets/Resources/Bay","*.png")){
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            var android=imp.GetPlatformTextureSettings("Android");
            if(android.overridden && android.format==TextureImporterFormat.ASTC_4x4 && android.compressionQuality==100 &&
                imp.mipmapEnabled && imp.anisoLevel==4 && imp.filterMode==FilterMode.Trilinear)continue;
            // Keep the sign lettering at full resolution. Small ASTC blocks preserve its high-contrast edges.
            android.overridden=true;android.format=TextureImporterFormat.ASTC_4x4;android.compressionQuality=100;
            imp.SetPlatformTextureSettings(android);imp.mipmapEnabled=true;imp.anisoLevel=4;
            imp.filterMode=FilterMode.Trilinear;imp.SaveAndReimport();
        }
        foreach(string path in Directory.GetFiles("Assets/Resources/Finishes","*.jpg")){
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            var android=imp.GetPlatformTextureSettings("Android");
            if(!android.overridden || android.format!=TextureImporterFormat.ASTC_6x6 || imp.wrapMode!=TextureWrapMode.Mirror){
                android.overridden=true;android.maxTextureSize=512;android.format=TextureImporterFormat.ASTC_6x6;
                imp.SetPlatformTextureSettings(android);imp.mipmapEnabled=true;imp.anisoLevel=4;
                imp.filterMode=FilterMode.Trilinear;imp.wrapMode=TextureWrapMode.Mirror;imp.SaveAndReimport();
            }
        }
        const string materialPath="Assets/Runtime/BaySurface.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(!material){material=new Material(Shader.Find("FirstShift/BaySurface"));AssetDatabase.CreateAsset(material,materialPath);}
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var runner=new GameObject("First Shift Warehouse").AddComponent<WarehouseTrainer>();runner.surface=material;
        const string fadePath="Assets/Runtime/TeleportFade.mat";
        var fade=AssetDatabase.LoadAssetAtPath<Material>(fadePath);
        if(!fade){fade=new Material(Shader.Find("FirstShift/TeleportFade"));AssetDatabase.CreateAsset(fade,fadePath);}runner.transition=fade;
        const string scenePath="Assets/Warehouse.unity";EditorSceneManager.SaveScene(scene,scenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};
        Directory.CreateDirectory("../output/quest");
        var options=new BuildPlayerOptions{scenes=new[]{scenePath},target=BuildTarget.Android,
            locationPathName=outputPath};
        try{
            if(deviceCheck){
                PlayerSettings.productName="First Shift Device Check";
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"studio.firstshift.warehouse.devicecheck");
                options.extraScriptingDefines=new[]{"FIRST_SHIFT_DEVICE_QA"};
            }
            if(simulator){
                PlayerSettings.productName="First Shift Simulator";
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"studio.firstshift.warehouse.simulator");
            }
            var result=BuildPipeline.BuildPlayer(options);
            if(result.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Warehouse build failed: "+result.summary.result);
            Debug.Log("FIRST_SHIFT_APK "+Path.GetFullPath(options.locationPathName));
        }finally{
            if(deviceCheck||simulator){PlayerSettings.productName="First Shift Warehouse";PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"studio.firstshift.warehouse");}
        }
    }
}
