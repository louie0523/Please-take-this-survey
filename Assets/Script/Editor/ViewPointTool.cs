using System;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ViewPoint))]
public class ViewPointEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var v = (ViewPoint)target;

        EditorGUILayout.Space();
        if (GUILayout.Button("씬뷰 시점 저장", GUILayout.Height(26))) ViewPointTool.SaveFromSceneView(v);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("씬뷰로 보기")) ViewPointTool.LookInSceneView(v);
        if (GUILayout.Button("게임 카메라 미리보기")) ViewPointTool.Preview(v);
        EditorGUILayout.EndHorizontal();
    }
}

public static class ViewPointTool
{
    public static void SaveFromSceneView(ViewPoint v)
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv == null) { Debug.LogWarning("씬뷰 없음"); return; }

        Undo.RecordObject(v.transform, "시점 저장");
        Transform t = sv.camera.transform;
        v.transform.SetPositionAndRotation(t.position, t.rotation);
    }

    public static void LookInSceneView(ViewPoint v)
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv == null) return;
        sv.AlignViewToObject(v.transform);
    }

    public static void Preview(ViewPoint v)
    {
        var rig = UnityEngine.Object.FindFirstObjectByType<ViewCameraController>();
        if (rig == null) { Debug.LogWarning("ViewCameraController 없음"); return; }

        Camera cam = rig.cam != null ? rig.cam : rig.GetComponentInChildren<Camera>();
        Undo.RecordObject(rig.transform, "시점 미리보기");
        rig.transform.SetPositionAndRotation(v.transform.position, v.transform.rotation);
        if (cam != null)
        {
            Undo.RecordObject(cam, "시점 미리보기");
            cam.fieldOfView = v.fov;
        }
    }
}

public class ViewPointWindow : EditorWindow
{
    Vector2 scroll;
    string newName = "VP_";

    [MenuItem("Tools/시점 툴")]
    static void Open()
    {
        GetWindow<ViewPointWindow>("시점 툴");
    }

    void OnHierarchyChange() => Repaint();

    void OnGUI()
    {
        EditorGUILayout.LabelField("새 시점", EditorStyles.boldLabel);
        newName = EditorGUILayout.TextField("이름", newName);
        if (GUILayout.Button("씬뷰 위치에 새 시점 만들기", GUILayout.Height(26))) Create();

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("시점 목록", EditorStyles.boldLabel);

        var list = UnityEngine.Object.FindObjectsByType<ViewPoint>(FindObjectsSortMode.None);
        Array.Sort(list, (a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));

        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (var v in list)
        {
            EditorGUILayout.BeginHorizontal("box");
            if (GUILayout.Button(v.name, EditorStyles.label, GUILayout.MinWidth(80)))
            {
                Selection.activeGameObject = v.gameObject;
                EditorGUIUtility.PingObject(v.gameObject);
            }
            if (GUILayout.Button("보기", GUILayout.Width(44))) ViewPointTool.LookInSceneView(v);
            if (GUILayout.Button("저장", GUILayout.Width(44))) ViewPointTool.SaveFromSceneView(v);
            if (GUILayout.Button("미리보기", GUILayout.Width(64))) ViewPointTool.Preview(v);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
    }

    void Create()
    {
        var go = new GameObject(string.IsNullOrWhiteSpace(newName) ? "VP_" : newName);
        Undo.RegisterCreatedObjectUndo(go, "시점 생성");

        var root = GameObject.Find("ViewPoints");
        if (root != null) go.transform.SetParent(root.transform, true);

        var v = go.AddComponent<ViewPoint>();
        ViewPointTool.SaveFromSceneView(v);
        Selection.activeGameObject = go;
    }
}
