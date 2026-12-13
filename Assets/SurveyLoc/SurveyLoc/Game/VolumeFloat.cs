using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

//볼륨 컴포넌트 float 값 하나 코드로 바꾸기~ (VNTG CRT Settings 비네트 같은거)
public class VolumeFloat : MonoBehaviour
{
    public Volume volume;
    public string componentName = "CRT";            //타입 이름에 이게 들어간 컴포넌트
    public string fieldName = "vignetteOpacity";    //못찾으면 콘솔에 후보 찍어줌

    object param;
    PropertyInfo valueProp;
    PropertyInfo overrideProp;
    bool tried;

    public bool Ready => Find();

    bool Find()
    {
        if (param != null) return true;
        if (tried) return false;
        tried = true;

        if (volume == null) volume = FindFirstObjectByType<Volume>();
        if (volume == null) { Debug.LogWarning("[VolumeFloat] Volume 없음"); return false; }

        //profile 쓰면 런타임 복사본이라 에셋 원본은 안바뀜
        foreach (var comp in volume.profile.components)
        {
            if (comp == null || !comp.GetType().Name.Contains(componentName)) continue;

            var f = comp.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            //이름 살짝 달라도 비슷한거 찾기~ (VignetteOpacity, _vignetteOpacity 같은거)
            if (f == null)
            {
                string want = fieldName.Replace("_", "").ToLower();
                foreach (var ff in comp.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    if (!typeof(VolumeParameter).IsAssignableFrom(ff.FieldType)) continue;
                    if (ff.Name.Replace("_", "").ToLower().Contains(want)) { f = ff; break; }
                }
                if (f != null) Debug.Log($"[VolumeFloat] {fieldName} 대신 {f.Name} 씀");
            }

            if (f == null)
            {
                var names = "";
                foreach (var ff in comp.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                    if (typeof(VolumeParameter).IsAssignableFrom(ff.FieldType)) names += ff.Name + ", ";
                Debug.LogWarning($"[VolumeFloat] {comp.GetType().Name}에 {fieldName} 없음. 후보: {names}");
                return false;
            }

            param = f.GetValue(comp);
            valueProp = param.GetType().GetProperty("value");
            overrideProp = param.GetType().GetProperty("overrideState");
            return valueProp != null;
        }

        var all = "";
        foreach (var comp in volume.profile.components) if (comp != null) all += comp.GetType().Name + ", ";
        Debug.LogWarning($"[VolumeFloat] {volume.name}에 이름에 {componentName} 들어간 컴포넌트 없음. 있는거: {all}", volume);
        return false;
    }

    public float Get()
    {
        if (!Find()) return 0f;
        return (float)valueProp.GetValue(param);
    }

    public void Set(float v)
    {
        if (!Find()) return;
        overrideProp?.SetValue(param, true);
        valueProp.SetValue(param, v);
    }
}