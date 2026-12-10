using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

//Tools → 무전기 소리 굽기~ 웹은 오디오 필터가 안먹어서 파일로 구워버림
public class RadioBaker : EditorWindow
{
    List<AudioClip> clips = new List<AudioClip>();
    Vector2 scroll;

    [Header("무전기")]
    float highPass = 500f;
    float lowPass = 2500f;
    float distortion = 0.3f;
    float noise = 0.015f;

    [Header("울림")]
    float reverbMix = 0.35f;
    float decay = 0.8f;      //0.5 작은방 ~ 0.9 큰 복도
    float tail = 1.5f;       //뒤에 울림 붙는 시간(초)

    float peak = 0.9f;
    string suffix = "_radio";

    [MenuItem("Tools/무전기 소리 굽기")]
    static void Open() => GetWindow<RadioBaker>("무전기 소리 굽기");

    void OnGUI()
    {
        EditorGUILayout.HelpBox("클립 끌어다 놓고 [굽기] → 같은 폴더에 이름" + suffix + ".wav 로 새 파일 생김. 원본은 안 건드림", MessageType.Info);

        //드래그 앤 드롭
        Rect drop = GUILayoutUtility.GetRect(0, 40, GUILayout.ExpandWidth(true));
        GUI.Box(drop, "여기에 오디오 클립 끌어다 놓기");
        var e = Event.current;
        if (drop.Contains(e.mousePosition) && (e.type == EventType.DragUpdated || e.type == EventType.DragPerform))
        {
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (e.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                foreach (var o in DragAndDrop.objectReferences)
                    if (o is AudioClip c && !clips.Contains(c)) clips.Add(c);
            }
            e.Use();
        }

        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.MaxHeight(160));
        for (int i = 0; i < clips.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            clips[i] = (AudioClip)EditorGUILayout.ObjectField(clips[i], typeof(AudioClip), false);
            if (GUILayout.Button("X", GUILayout.Width(22))) { clips.RemoveAt(i); break; }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
        if (clips.Count > 0 && GUILayout.Button("목록 비우기")) clips.Clear();

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("무전기", EditorStyles.boldLabel);
        highPass = EditorGUILayout.Slider("High Pass (Hz)", highPass, 20f, 2000f);
        lowPass = EditorGUILayout.Slider("Low Pass (Hz)", lowPass, 800f, 8000f);
        distortion = EditorGUILayout.Slider("Distortion", distortion, 0f, 1f);
        noise = EditorGUILayout.Slider("지지직 노이즈", noise, 0f, 0.1f);

        EditorGUILayout.LabelField("울림", EditorStyles.boldLabel);
        reverbMix = EditorGUILayout.Slider("울림 양", reverbMix, 0f, 1f);
        decay = EditorGUILayout.Slider("울림 길이", decay, 0.3f, 0.95f);
        tail = EditorGUILayout.Slider("꼬리 (초)", tail, 0f, 4f);

        EditorGUILayout.LabelField("출력", EditorStyles.boldLabel);
        peak = EditorGUILayout.Slider("최대 볼륨", peak, 0.3f, 1f);
        suffix = EditorGUILayout.TextField("파일 뒤에 붙일 이름", suffix);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("무전기만")) { reverbMix = 0f; tail = 0f; }
        if (GUILayout.Button("무전기 + 복도 울림")) { reverbMix = 0.35f; decay = 0.85f; tail = 1.8f; }
        if (GUILayout.Button("방호복 마스크")) { highPass = 80f; lowPass = 1000f; distortion = 0f; noise = 0f; reverbMix = 0.1f; decay = 0.5f; tail = 0.3f; }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6);
        GUI.enabled = clips.Count > 0;
        if (GUILayout.Button("굽기", GUILayout.Height(30))) BakeAll();
        GUI.enabled = true;
    }

    void BakeAll()
    {
        int ok = 0;
        try
        {
            for (int i = 0; i < clips.Count; i++)
            {
                var c = clips[i];
                if (c == null) continue;
                EditorUtility.DisplayProgressBar("무전기 소리 굽기", c.name, (float)i / clips.Count);
                if (Bake(c)) ok++;
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
        AssetDatabase.Refresh();
        ShowNotification(new GUIContent(ok + "개 구움"));
    }

    bool Bake(AudioClip clip)
    {
        string path = AssetDatabase.GetAssetPath(clip);

        //GetData 되게 압축 풀어서 불러오기
        var imp = AssetImporter.GetAtPath(path) as AudioImporter;
        if (imp != null)
        {
            var s = imp.defaultSampleSettings;
            if (s.loadType != AudioClipLoadType.DecompressOnLoad)
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
                clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
        }

        int ch = clip.channels;
        int rate = clip.frequency;
        var src = new float[clip.samples * ch];
        if (!clip.GetData(src, 0))
        {
            Debug.LogWarning("[무전기] 못읽음: " + path);
            return false;
        }

        int frames = clip.samples + Mathf.RoundToInt(tail * rate);
        var outBuf = new float[frames * ch];
        var rng = new System.Random(clip.name.GetHashCode());

        for (int c = 0; c < ch; c++)
        {
            var x = new float[frames];
            for (int i = 0; i < clip.samples; i++) x[i] = src[i * ch + c];

            //지지직 (필터 전에 넣어야 무전기처럼 깎임)
            if (noise > 0f)
                for (int i = 0; i < clip.samples; i++) x[i] += ((float)rng.NextDouble() * 2f - 1f) * noise;

            Biquad(x, rate, highPass, true);
            Biquad(x, rate, highPass, true);
            Biquad(x, rate, lowPass, false);
            Biquad(x, rate, lowPass, false);

            if (distortion > 0f)
            {
                float drive = 1f + distortion * 10f;
                float norm = (float)Math.Tanh(drive);
                for (int i = 0; i < frames; i++) x[i] = (float)Math.Tanh(x[i] * drive) / norm;
            }

            if (reverbMix > 0f) Reverb(x, rate, c);

            for (int i = 0; i < frames; i++) outBuf[i * ch + c] = x[i];
        }

        //최대 볼륨 맞추기
        float max = 0f;
        foreach (var v in outBuf) max = Mathf.Max(max, Mathf.Abs(v));
        if (max > 0.0001f)
        {
            float g = peak / max;
            for (int i = 0; i < outBuf.Length; i++) outBuf[i] *= g;
        }

        string outPath = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + suffix + ".wav");
        WriteWav(outPath, outBuf, ch, rate);
        return true;
    }

    //RBJ 2차 필터
    static void Biquad(float[] x, int rate, float freq, bool high)
    {
        freq = Mathf.Clamp(freq, 10f, rate * 0.45f);
        double w = 2.0 * Math.PI * freq / rate;
        double cos = Math.Cos(w), alpha = Math.Sin(w) / (2.0 * 0.7071);
        double b0, b1, b2;
        if (high) { b0 = (1 + cos) / 2; b1 = -(1 + cos); b2 = (1 + cos) / 2; }
        else { b0 = (1 - cos) / 2; b1 = 1 - cos; b2 = (1 - cos) / 2; }
        double a0 = 1 + alpha, a1 = -2 * cos, a2 = 1 - alpha;
        b0 /= a0; b1 /= a0; b2 /= a0; a1 /= a0; a2 /= a0;

        double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
        for (int i = 0; i < x.Length; i++)
        {
            double x0 = x[i];
            double y0 = b0 * x0 + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x0; y2 = y1; y1 = y0;
            x[i] = (float)y0;
        }
    }

    //슈뢰더 리버브 (콤 4개 + 올패스 2개)
    void Reverb(float[] x, int rate, int chIndex)
    {
        float[] combMs = { 29.7f, 37.1f, 41.1f, 43.7f };
        float[] apMs = { 5.0f, 1.7f };
        float spread = chIndex * 0.8f; //좌우 살짝 다르게

        var wet = new float[x.Length];
        foreach (var ms in combMs)
        {
            int d = Mathf.Max(1, Mathf.RoundToInt((ms + spread) * 0.001f * rate * 2f));
            var buf = new float[d];
            int p = 0;
            for (int i = 0; i < x.Length; i++)
            {
                float y = buf[p];
                buf[p] = x[i] + y * decay;
                wet[i] += y * 0.25f;
                p = (p + 1) % d;
            }
        }
        foreach (var ms in apMs)
        {
            int d = Mathf.Max(1, Mathf.RoundToInt((ms + spread * 0.3f) * 0.001f * rate));
            var buf = new float[d];
            int p = 0;
            for (int i = 0; i < wet.Length; i++)
            {
                float b = buf[p];
                float y = -wet[i] * 0.7f + b;
                buf[p] = wet[i] + b * 0.7f;
                wet[i] = y;
                p = (p + 1) % d;
            }
        }
        for (int i = 0; i < x.Length; i++) x[i] = x[i] * (1f - reverbMix) + wet[i] * reverbMix;
    }

    static void WriteWav(string path, float[] data, int ch, int rate)
    {
        using (var fs = new FileStream(path, FileMode.Create))
        using (var w = new BinaryWriter(fs))
        {
            int bytes = data.Length * 2;
            w.Write(new[] { 'R', 'I', 'F', 'F' });
            w.Write(36 + bytes);
            w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            w.Write(16);
            w.Write((short)1);
            w.Write((short)ch);
            w.Write(rate);
            w.Write(rate * ch * 2);
            w.Write((short)(ch * 2));
            w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' });
            w.Write(bytes);
            foreach (var v in data) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
        }
    }
}
