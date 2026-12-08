using System;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(SubclassPickerAttribute))]
public class SubclassPickerDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUI.GetPropertyHeight(property, label, true);
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.ManagedReference)
        {
            EditorGUI.PropertyField(position, property, label, true);
            return;
        }

        Type baseType = GetBaseType();
        object cur = property.managedReferenceValue;
        string curName = cur != null ? cur.GetType().Name : "(없음)";

        Rect btn = new Rect(
            position.x + EditorGUIUtility.labelWidth,
            position.y,
            position.width - EditorGUIUtility.labelWidth,
            EditorGUIUtility.singleLineHeight);

        if (EditorGUI.DropdownButton(btn, new GUIContent(curName), FocusType.Keyboard))
        {
            var so = property.serializedObject;
            string path = property.propertyPath;
            var menu = new GenericMenu();

            menu.AddItem(new GUIContent("(없음)"), cur == null, () => Set(so, path, null));
            foreach (var t in TypeCache.GetTypesDerivedFrom(baseType))
            {
                if (t.IsAbstract || t.IsGenericType) continue;
                Type tt = t;
                menu.AddItem(new GUIContent(t.Name), cur != null && cur.GetType() == t,
                    () => Set(so, path, Activator.CreateInstance(tt)));
            }
            menu.ShowAsContext();
        }

        EditorGUI.PropertyField(position, property, label, true);
    }

    static void Set(SerializedObject so, string path, object value)
    {
        so.Update();
        var p = so.FindProperty(path);
        if (p == null) return;
        p.managedReferenceValue = value;
        so.ApplyModifiedProperties();
    }

    Type GetBaseType()
    {
        Type t = fieldInfo.FieldType;
        if (t.IsArray) return t.GetElementType();
        if (t.IsGenericType) return t.GetGenericArguments()[0];
        return t;
    }
}
