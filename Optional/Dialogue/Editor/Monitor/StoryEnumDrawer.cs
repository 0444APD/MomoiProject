// 열린 목록의 인스펙터 칸(API 문서 '열린 목록'): 곡선 · 선택지 보이는 방식 · 버튼 모양 칸에 프로젝트가 더한 값([StoryEnumValue])도 이름으로 뜨게 한다.
// 새 열린 목록을 만들면 아래에 [CustomPropertyDrawer(typeof(그 enum))]를 한 줄 더한다.
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace GBible.Dialogue
{
    [CustomPropertyDrawer(typeof(Ease))]
    [CustomPropertyDrawer(typeof(ChoicePresentation))]
    [CustomPropertyDrawer(typeof(ChoiceLook))]
    sealed class StoryEnumDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            // 더한 값이 없어도 같은 고르기 칸을 쓴다(이 칸을 다시 PropertyField로 그리면 이 그리기로 되돌아온다).
            var type = fieldInfo.FieldType;
            var values = StoryEnums.All(type).Select(e => e.Value).ToList();
            var current = property.intValue;
            if (!values.Contains(current)) values.Add(current);
            var popup = new PopupField<int>(property.displayName, values, current, v => StoryEnums.NameOf(type, v), v => StoryEnums.NameOf(type, v));
            popup.AddToClassList(BaseField<int>.alignedFieldUssClassName);
            popup.RegisterValueChangedCallback(change =>
            {
                property.intValue = change.newValue;
                property.serializedObject.ApplyModifiedProperties();
            });
            return popup;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var type = fieldInfo.FieldType;
            var entries = StoryEnums.All(type);
            var values = entries.Select(e => e.Value).ToArray();
            var names = entries.Select(e => new GUIContent(e.Name)).ToArray();
            EditorGUI.BeginProperty(position, label, property);
            var next = EditorGUI.IntPopup(position, label, property.intValue, names, values);
            if (next != property.intValue) property.intValue = next;
            EditorGUI.EndProperty();
        }
    }
}
