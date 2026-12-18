using UnityEditor;
using UnityEngine;

static class WarehouseOverview
{
    static SceneView overview;
    static float clipHeight;

    [MenuItem("First Shift/Top Down View %#&t")]
    static void Show()
    {
        overview = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
        overview.Focus();
        // Centre both 28 m halls, leaving room for the Scene view overlays.
        float aspect = overview.camera.aspect;
        bool mill=GameObject.Find("Millbrook Biscuit Works");
        bool tour=GameObject.Find("Millbrook • Great Hall");
        float deck=tour?Mathf.Clamp(Mathf.Round((GameObject.Find("Eyes").transform.position.y-1.65f)/6),0,2)*6:0;
        clipHeight=tour?deck+4.45f:mill?3.6f:4.4f;
        float size = tour?Mathf.Max(40,22*aspect):mill?Mathf.Max(16.3f,11.1f*aspect):15.6f * Mathf.Max(aspect, 1f / aspect);
        overview.LookAt(tour?new Vector3(147.5f,deck,-20):mill?new Vector3(10,0,-17.5f):new Vector3(7, 0, -7), Quaternion.Euler(90, 0, 0), size, true, true);
        Camera.onPreCull -= CutRoof;
        Camera.onPreCull += CutRoof;
        overview.Repaint();
    }

    static void CutRoof(Camera camera)
    {
        if (!overview || !EditorApplication.isPlaying)
        {
            Camera.onPreCull -= CutRoof;
            return;
        }
        if (camera != overview.camera) return;
        if (!camera.orthographic || camera.transform.forward.y > -0.9999f)
        {
            Camera.onPreCull -= CutRoof;
            return;
        }
        // The training roof shares a mesh with the building. Clip only this editor camera.
        camera.nearClipPlane = camera.transform.position.y - clipHeight;
    }
}
