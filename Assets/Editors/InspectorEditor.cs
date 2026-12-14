using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

//扩展ToggleTest类在Inspector面板的显示内容
[CustomEditor(typeof(CharacterFootAudioInfo))]
public class InspectorEditor : Editor
{
    //重写OnInspectorGUI类(刷新Inspector面板)
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        CharacterFootAudioInfo tog = (CharacterFootAudioInfo)target; // 获取要执行方法的类
        if (GUILayout.Button("更新地面类别"))
        {
            //执行方法
            tog.UpdateGroundTypes();
        }
    }
}
