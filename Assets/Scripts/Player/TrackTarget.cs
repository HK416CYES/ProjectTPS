using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 可被追踪功能类
/// </summary>
public class TrackTarget : MonoBehaviour
{
    private void Start()
    {
        if (!PlayerController.Instance.targetTrackController.trackTargets.Contains(this)) // 防止重复添加
        {
            PlayerController.Instance.targetTrackController.trackTargets.Add(this);
        }
    }

    //private void OnDestroy()
    //{
    //    //显示类型转换防止列表空引用
    //    if ((PlayerController.Instance.targetTrackController.trackTargets.Contains(this))) // 防止重复移除
    //    {
    //        PlayerController.Instance.targetTrackController.trackTargets.Remove(this);
    //    }
    //}
}
