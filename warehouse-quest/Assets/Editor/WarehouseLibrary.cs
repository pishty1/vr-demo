using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FirstShift;
using UnityEditor;
using UnityEngine;

public sealed class WarehouseLibrary : EditorWindow
{
    [MenuItem("First Shift/Asset Library %#&l")]
    static void Open()
    {
        var window = GetWindow<WarehouseLibrary>(true, "Warehouse Asset Library", true);
        window.minSize = new Vector2(780, 530);
        if (window.position.width < 780 || window.position.height < 530)
            window.position = new Rect(100, 110, 1060, 710);
        window.Show();
        window.Focus();
    }

    [Serializable] class ScriptLines { public Line[] lines = null; }
    [Serializable] class Line { public string id = "", text = ""; }
    class Item
    {
        public string name, group, path, caption;
        public Texture2D image, thumb;
        public AudioClip audio;
        public List<(Mesh mesh, Material mat, Matrix4x4 transform)> parts = new();
        public Bounds bounds;
        public void Add(Mesh mesh, Material mat, Matrix4x4 transform)
        {
            var b = new Bounds(transform.MultiplyPoint(mesh.bounds.center),
                Vector3.Scale(mesh.bounds.size, transform.lossyScale));
            if (parts.Count == 0) bounds = b;
            else bounds.Encapsulate(b);
            parts.Add((mesh, mat, transform));
        }
    }

    const string Root = "Assets/Resources/";
    static readonly string[] Groups = {"All", "Equipment", "Crew", "Bay", "Finishes", "Signs", "Radio", "Task voice"};
    readonly List<Item> items = new();
    readonly List<Mesh> baked = new();
    PreviewRenderUtility preview;
    BayModel bay;
    Item selected;
    Vector2 scroll, angle;
    float zoom;
    string query = "";
    int group;
    bool playing;
    static readonly Color Back = new(.12f,.15f,.19f);
    static readonly Color Gold = new(1,.76f,.32f);

    void OnDisable() => Clear();
    void Clear()
    {
        Stop();
        preview?.Cleanup();
        preview = null;
        bay?.DisposePreview();
        bay = null;
        foreach (var m in baked) DestroyImmediate(m);
        foreach (var i in items) if (i.thumb) DestroyImmediate(i.thumb);
        baked.Clear();
        items.Clear();
        selected = null;
    }

    void Load()
    {
        preview = new PreviewRenderUtility();
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Runtime/BaySurface.mat");
        var paths = AssetDatabase.FindAssets("", new[]{"Assets/Resources"})
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p).ToArray();
        foreach (var path in paths.Where(p=>p.EndsWith(".wmesh")))
        {
            string id = Path.GetFileNameWithoutExtension(path);
            var i = new Item {group="Equipment",path=path,name=id switch {
                "Reader"=>"Barcode scanner","Cradle"=>"Scanner cradle","PumpTruck"=>"Pallet jack",
                "Reserve"=>"Pallet rack","Cabinet"=>"Electrical cabinet","Helmet"=>"Hard hat",_=>id }};
            i.Add(AssetDatabase.LoadAssetAtPath<Mesh>(path),mat,Matrix4x4.identity);
            items.Add(i);
        }
        foreach (var role in new[]{"Receiving","Dispatch","Picker"})
        {
            var i = new Item {name=role+" worker",group="Crew",path=Root+"Crew/"+role+".bytes",
                caption=role=="Picker"?"Picker workwear and helmet":"Workwear, helmet and parcel"};
            var root = new GameObject("Crew preview"){hideFlags=HideFlags.HideAndDontSave};
            preview.AddSingleGO(root);
            BayModel.PosePreview(root.transform,mat,role);
            var skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh = new Mesh();
            skin.BakeMesh(mesh);
            baked.Add(mesh);
            i.Add(mesh,mat,Matrix4x4.identity);
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
                i.Add(filter.sharedMesh,mat,filter.transform.localToWorldMatrix);
            DestroyImmediate(skin.sharedMesh);
            root.SetActive(false);
            items.Add(i);
        }
        bay = new BayModel(mat);
        foreach (var id in bay.PreviewNames)
        {
            var i = new Item {name=id=="bay"?"Training hall":ObjectNames.NicifyVariableName(id.Replace('-',' ').Replace('_',' ')),
                group="Bay",path=Root+"Bay/geometry.json",caption="Part of geometry.json   /   "+id};
            foreach (var part in bay.PreviewParts(id)) i.Add(part.mesh,part.material,Matrix4x4.identity);
            items.Add(i);
        }
        foreach (var path in paths.Where(p=>p.EndsWith(".jpg") || p.EndsWith(".png")))
            items.Add(new Item {name=ObjectNames.NicifyVariableName(Path.GetFileNameWithoutExtension(path)),
                group=path.Contains("/Bay/")?"Signs":"Finishes",path=path,image=AssetDatabase.LoadAssetAtPath<Texture2D>(path)});
        foreach (var folder in new[]{"Radio","TaskVoice"})
        {
            string dir = Root+folder+"/";
            var lines = JsonUtility.FromJson<ScriptLines>(File.ReadAllText(dir+"lines.json")).lines;
            foreach (var path in paths.Where(p=>p.StartsWith(dir) && p.EndsWith(".wav")))
            {
                string id = Path.GetFileNameWithoutExtension(path);
                items.Add(new Item {name=ObjectNames.NicifyVariableName(id.Replace('-',' ')),path=path,
                    group=folder=="Radio"?"Radio":"Task voice",audio=AssetDatabase.LoadAssetAtPath<AudioClip>(path),
                    caption=lines.FirstOrDefault(l=>l.id==id)?.text});
            }
        }
        Select(items.FirstOrDefault(i=>i.name=="Forklift") ?? items.First());
    }

    void Select(Item item)
    {
        Stop();
        selected=item;
        angle=new Vector2(32,item.group=="Crew"?7:26);
        zoom=1;
        Repaint();
    }

    Texture Render(Item i, Rect rect, bool thumbnail)
    {
        if (thumbnail) preview.BeginStaticPreview(new Rect(0,0,192,144));
        else preview.BeginPreview(rect,GUIStyle.none);
        var c = preview.camera;
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=Back;
        c.orthographic=true;
        float r=Mathf.Max(.01f,i.bounds.extents.magnitude);
        var a=thumbnail?new Vector2(32,i.group=="Crew"?7:26):angle;
        var rot=Quaternion.Euler(a.y,180+a.x,0);
        c.transform.SetPositionAndRotation(i.bounds.center-rot*Vector3.forward*r*3,rot);
        c.nearClipPlane=r*.01f;
        c.farClipPlane=r*6;
        c.orthographicSize=r*Mathf.Max(1,rect.height/rect.width)/(thumbnail?1:zoom);
        foreach(var p in i.parts) preview.DrawMesh(p.mesh,p.transform,p.mat,0);
        preview.Render();
        if(thumbnail) return preview.EndStaticPreview();
        return preview.EndPreview();
    }

    // Use Unity's clip preview transport so listening never adds a scene AudioSource.
    static readonly Type AudioUtil = typeof(Editor).Assembly.GetType("UnityEditor.AudioUtil");
    void Stop()
    {
        if(playing) AudioUtil?.GetMethod("StopAllPreviewClips",Type.EmptyTypes)?.Invoke(null,null);
        playing=false;
    }
    void Listen()
    {
        Stop();
        var play=AudioUtil?.GetMethod("PlayPreviewClip",new[]{typeof(AudioClip),typeof(int),typeof(bool)});
        if(play==null){ ShowNotification(new GUIContent("Audio preview unavailable")); return; }
        play.Invoke(null,new object[]{selected.audio,0,false});
        playing=true;
    }

    void OnGUI()
    {
        if(preview==null) Load();
        float w=position.width,h=position.height,left=Mathf.Round(w*.56f);
        EditorGUI.DrawRect(new Rect(0,0,w,88),Back);
        var title=new GUIStyle(EditorStyles.boldLabel){fontSize=19,normal={textColor=Color.white}};
        var small=new GUIStyle(EditorStyles.miniLabel){normal={textColor=new Color(.73f,.79f,.85f)}};
        GUI.Label(new Rect(16,11,240,30),"Warehouse assets",title);
        var term=EditorGUI.TextField(new Rect(245,16,w-345,21),query,EditorStyles.toolbarSearchField);
        if(GUI.Button(new Rect(w-87,14,72,23),"Refresh")){ Clear(); Load(); }
        int tab=GUI.Toolbar(new Rect(16,53,w-32,24),group,Groups);
        bool changed=tab!=group || term!=query;
        group=tab; query=term;
        var matches=items.Where(i=>(group==0 || i.group==Groups[group]) &&
            (i.name+" "+i.group+" "+i.path+" "+i.caption).IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0).ToList();
        if(changed){scroll=Vector2.zero;Select(matches.FirstOrDefault()??selected);}
        GUI.Label(new Rect(16,95,left-24,20),matches.Count+" of "+items.Count+" assets",EditorStyles.boldLabel);
        if(matches.Count==0){GUI.Label(new Rect(16,134,400,26),"No matches. Try another category or search term.");return;}
        if(!matches.Contains(selected)) Select(matches[0]);
        int cols=Mathf.Max(2,(int)((left-28)/137));
        float width=Mathf.Floor((left-28)/cols);
        const float row=148;
        scroll=GUI.BeginScrollView(new Rect(10,120,left-10,h-124),scroll,
            new Rect(0,0,width*cols,Mathf.CeilToInt((float)matches.Count/cols)*row));
        for(int n=0;n<matches.Count;n++)
        {
            var i=matches[n];
            float x=n%cols*width,y=n/cols*row;
            if(y+row<scroll.y || y>scroll.y+h-120)continue;
            var card=new Rect(x,y,width-8,row-8);
            if(GUI.Button(card,new GUIContent("",i.name+"\n"+i.path),GUIStyle.none)) Select(i);
            EditorGUI.DrawRect(card,i==selected?Gold:card.Contains(Event.current.mousePosition)?Color.gray:Back);
            EditorGUI.DrawRect(new Rect(x+2,y+2,width-12,row-12),Back);
            var area=new Rect(x+6,y+5,width-20,91);
            if(i.parts.Count>0 && !i.thumb && Event.current.type==EventType.Repaint)
                i.thumb=(Texture2D)Render(i,area,true);
            Texture tex=i.image?i.image:i.thumb;
            if(tex) GUI.DrawTexture(area,tex,ScaleMode.ScaleToFit);
            if(i.audio){
                GUI.Label(new Rect(area.center.x-16,y+24,32,32),EditorGUIUtility.IconContent("AudioClip Icon"));
                GUI.Label(new Rect(x+9,y+66,width-22,20),i.audio.length.ToString("0.0")+" s",small);
            }
            GUI.Label(new Rect(x+9,y+96,width-23,21),i.name,new GUIStyle(EditorStyles.boldLabel){normal={textColor=Color.white},clipping=TextClipping.Ellipsis});
            GUI.Label(new Rect(x+9,y+116,width-23,18),i.group,small);
        }
        GUI.EndScrollView();
        Details(new Rect(left+8,101,w-left-24,h-117),title);
    }

    void Details(Rect r,GUIStyle title)
    {
        var i=selected;
        var area=new Rect(r.x,r.y+44,r.width,r.height-199);
        EditorGUI.DrawRect(r,Back);
        GUI.Label(new Rect(r.x+14,r.y+7,r.width-26,30),i.name,title);
        if(i.parts.Count>0)
        {
            var e=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive,area);
            EditorGUIUtility.AddCursorRect(area,MouseCursor.Orbit);
            if(e.type==EventType.MouseDown && area.Contains(e.mousePosition) && e.button==0){
                GUIUtility.hotControl=id;
                GUIUtility.keyboardControl=0;
                e.Use();
            }
            if(GUIUtility.hotControl==id && e.type==EventType.MouseDrag){
                angle.x-=e.delta.x;
                angle.y=Mathf.Clamp(angle.y+e.delta.y,-90,90);
                e.Use();
                Repaint();
            }
            if(GUIUtility.hotControl==id && e.type==EventType.MouseUp){
                GUIUtility.hotControl=0;
                e.Use();
            }
            if(area.Contains(e.mousePosition) && e.type==EventType.ScrollWheel){
                zoom=Mathf.Clamp(zoom*Mathf.Pow(1.08f,-e.delta.y),.35f,6);
                e.Use();
                Repaint();
            }
            if(e.type==EventType.Repaint) GUI.DrawTexture(area,Render(i,area,false),ScaleMode.StretchToFill,false);
        }
        if(i.image) GUI.DrawTexture(area,i.image,ScaleMode.ScaleToFit);
        var body=new GUIStyle(EditorStyles.wordWrappedLabel){normal={textColor=Color.white}};
        if(i.audio){
            GUI.Label(new Rect(r.x+18,area.y+28,r.width-36,area.height-40),i.caption??"Sound effect",body);
            if(GUI.Button(new Rect(r.x+14,area.yMax+4,100,26),"Play clip")) Listen();
            if(GUI.Button(new Rect(r.x+121,area.yMax+4,72,26),"Stop")) Stop();
        }else if(i.parts.Count>0){
            GUI.Label(new Rect(r.x+14,area.yMax+6,r.width-174,36),"Drag to rotate  ·  Scroll to zoom",body);
            if(GUI.Button(new Rect(r.xMax-148,area.yMax+4,66,24),"Turn 45°")){angle.x+=45;Repaint();}
            if(GUI.Button(new Rect(r.xMax-76,area.yMax+4,62,24),"Reset")) Select(i);
        }
        string info=i.audio?$"{i.audio.length:0.0} s   /   {i.audio.frequency} Hz":
            i.image?$"{i.image.width} × {i.image.height} px":
            $"{i.parts.Sum(p=>(long)p.mesh.GetIndexCount(0)/3):N0} triangles";
        GUI.Label(new Rect(r.x+14,r.yMax-109,r.width-28,23),i.group+"   /   "+info,body);
        GUI.Label(new Rect(r.x+14,r.yMax-82,r.width-28,42),i.path,body);
        if(GUI.Button(new Rect(r.x+14,r.yMax-38,r.width-28,26),"Show in Project"))
            EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(i.path));
    }
}
