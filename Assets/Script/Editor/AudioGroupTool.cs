using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

//씬의 오디오소스 전부 BGM / SFX 믹서 그룹에 자동으로 꽂기~
public class AudioGroupTool : EditorWindow
{
    AudioMixer mixer;
    AudioMixerGroup bgm, sfx;
    List<AudioSource> extraBgm = new List<AudioSource>();
    Vector2 scroll;

    [MenuItem("Tools/오디오 그룹 자동 지정")]
    static void Open() => GetWindow<AudioGroupTool>("오디오 그룹");

    void OnGUI()
    {
        EditorGUILayout.HelpBox("1. 믹서에 BGM, SFX 그룹 만들기\n2. 각 그룹 Volume 우클릭 → Expose, 이름을 BGM / SFX 로\n3. 아래 넣고 [지금 씬에 적용]\n\nBGM으로 가는거: Ambience 소스, MenuActions의 Bgm Sources, 아래 목록\n나머지는 전부 SFX", MessageType.Info);
        mixer = (AudioMixer)EditorGUILayout.ObjectField("Mixer", mixer, typeof(AudioMixer), false);
        if (mixer != null && (bgm == null || sfx == null))
        {
            var b = mixer.FindMatchingGroups("BGM");
            var s = mixer.FindMatchingGroups("SFX");
            if (bgm == null && b.Length > 0) bgm = b[0];
            if (sfx == null && s.Length > 0) sfx = s[0];
        }
        bgm = (AudioMixerGroup)EditorGUILayout.ObjectField("BGM 그룹", bgm, typeof(AudioMixerGroup), false);
        sfx = (AudioMixerGroup)EditorGUILayout.ObjectField("SFX 그룹", sfx, typeof(AudioMixerGroup), false);

        EditorGUILayout.LabelField("추가로 BGM인 소스 (타이틀 음악 등)");
        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.MaxHeight(120));
        for (int i = 0; i < extraBgm.Count; i++)
            extraBgm[i] = (AudioSource)EditorGUILayout.ObjectField(extraBgm[i], typeof(AudioSource), true);
        EditorGUILayout.EndScrollView();
        if (GUILayout.Button("+ 칸 추가")) extraBgm.Add(null);

        GUI.enabled = bgm != null && sfx != null;
        if (GUILayout.Button("지금 씬에 적용", GUILayout.Height(30))) Apply();
        GUI.enabled = true;
    }

    void Apply()
    {
        var bgmSet = new HashSet<AudioSource>();
        foreach (var a in FindObjectsByType<Ambience>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (a.source != null) bgmSet.Add(a.source);
        foreach (var m in FindObjectsByType<MenuActions>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (m.bgmSources != null) foreach (var s in m.bgmSources) if (s != null) bgmSet.Add(s);
        foreach (var s in extraBgm) if (s != null) bgmSet.Add(s);

        int nb = 0, ns = 0;
        foreach (var src in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(src, "오디오 그룹");
            bool isBgm = bgmSet.Contains(src);
            src.outputAudioMixerGroup = isBgm ? bgm : sfx;
            EditorUtility.SetDirty(src);
            if (isBgm) nb++; else ns++;
        }

        //MenuActions에 믹서 꽂기
        foreach (var m in FindObjectsByType<MenuActions>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(m, "오디오 그룹");
            m.mixer = mixer;
            EditorUtility.SetDirty(m);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[오디오] BGM {nb}개, SFX {ns}개 지정 완료~ 씬마다 한번씩 해주기");
    }
}
