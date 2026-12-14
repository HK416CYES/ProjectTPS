using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditorInternal;
using UnityEngine;

public class AudioManager : SingleMonoBase<AudioManager>
{
    public static readonly Dictionary<string, GroundTypes> groundTagDict = new();

    /// <summary>
    /// 更新游戏地面标签与地面类型对照字典
    /// </summary>
    public static void UpdateGroundTagDict()
    {
        for (int i = 0; i < Enum.GetValues(typeof(GroundTypes)).Length; i++)
        {
            string tag = $"Env_{(GroundTypes)i}";

            if (!InternalEditorUtility.tags.Contains(tag))
            {
                //Debug.LogError($"标签表中没有该标签：{tag}");
                continue;
            }

            if (!groundTagDict.ContainsKey(tag))
            {
                groundTagDict.Add(tag, (GroundTypes)i);
            }
            else
            {
                groundTagDict[tag] = (GroundTypes)i;
            }
        }
    }
}
