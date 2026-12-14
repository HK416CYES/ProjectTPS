using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Config/CharacterFootAudioInfo")]
public class CharacterFootAudioInfo : ScriptableObject
{
    public List<FootStepAudioList> footStepAudioLists;

    private void Awake()
    {
        for (int i = 0; i < footStepAudioLists.Count; i++)
        {
            footStepAudioLists[i].groundType = (GroundTypes)i;
        }
    }

    private void OnValidate()
    {
        UpdateGroundTypes();
    }

    /// <summary>
    /// 随机获取音频剪辑
    /// </summary>
    /// <param name="groundType">地面种类 </param>
    /// <returns></returns>
    public AudioClipConfig GetRandomClip(int groundType = 0)
    {
        int ramIndex = UnityEngine.Random.Range(0, footStepAudioLists[groundType].audioList.audioClips.Length);
        AudioClip audioClip = footStepAudioLists[groundType].audioList.audioClips[ramIndex];
        return new AudioClipConfig(audioClip, footStepAudioLists[groundType].audioList.volume);
    }

    public void UpdateGroundTypes()
    {
        if (footStepAudioLists == null) return;

        #region 确保列表长度与枚举长度一致
        int index = footStepAudioLists.Count - Enum.GetValues(typeof(GroundTypes)).Length;
        if (index > 0) // 列表比枚举数量多，去除多余的
        {
            footStepAudioLists.RemoveRange(Enum.GetValues(typeof(GroundTypes)).Length, index);
        }
        else if (index < 0) // 列表比枚举数量少，添加空项
        {
            for (int i = 0; i < -index; i++)
            {
                footStepAudioLists.Add(new FootStepAudioList());
            }
        }
        #endregion

        for (int i = 0; i < Enum.GetValues(typeof(GroundTypes)).Length; i++)
        {
            footStepAudioLists[i].groundType = (GroundTypes)i;
        }

        AudioManager.UpdateGroundTagDict();

#if UNITY_EDITOR
        // 标记资产为脏，以便保存更改
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
}

[Serializable]
public class FootStepAudioList
{
    [Header("音频列表")]
    [DisplayOnly] public GroundTypes groundType;
    public AudioList audioList;
}

