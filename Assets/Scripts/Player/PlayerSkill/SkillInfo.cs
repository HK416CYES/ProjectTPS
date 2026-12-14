using System;
using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class SkillInfo
{
    [Header("技能名")] public string SkillName;
    [Header("技能配置文件")] public SkillConfig skillConfig;
    [Header("技能CD时间")] public float CDTime;
    [Header("技能CD遮罩")] public Image CDMaskImage;
    [Header("技能相机位置")] public Transform SkillCameraTransform;
    [Header("技能相机过渡时间")] public float SkillCameraBlendTime;
    [HideInInspector] public float currentTime;
}
