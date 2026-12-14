using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Config/Skill")]
public class SkillConfig : ScriptableObject
{
    //技能动画名称
    public string AnimationName;
    [Header("技能动画结束检测比率")] public float AnimationEndCheckRate = 1;
    [Header("技能释放时的数据")] public Skill_ReleaseData ReleaseData;
    [Header("技能命中时的数据")] public Skill_AttackData[] AttackData;
}

/// <summary>
/// 技能释放的数据
/// </summary>
[Serializable]
public class Skill_ReleaseData
{
    [Header("技能释放时的粒子效果（产生的游戏物体）")] public Skill_SpawnObj SpawnObj;
    [Header("技能释放时的音效")] public AudioClipConfig SkillReleaseAudio;
    [Header("技能运行时是否可以旋转")] public bool CanRotate;
    public Skill_AttackData AttackData;
}

/// <summary>
/// 技能攻击的数据
/// </summary>
[Serializable]
public class Skill_AttackData
{
    [Header("技能攻击正式开始时的粒子效果（产生的游戏物体）")] public Skill_SpawnObj SpawnObj;
    [Header("技能攻击正式开始时时的音效")] public AudioClipConfig SkillStartAudio;

    #region 命中数据
    public Skill_HitData HitData;
    //屏幕震动
    public float ScreenImpulseValue;
    //色差效果
    public float ChromaticAberrationValue;
    //卡肉效果
    public float FreezeFrameTime;
    //时停
    public float FreezeGameTime;
    //命中效果配置文件
    public HitEffectConfig skillHitEFConfig;
    #endregion
}

/// <summary>
/// 技能毁伤数据
/// </summary>
[Serializable]
public class Skill_HitData
{
    //伤害数值
    public float DamageValue;
    //硬直时间
    public float HardTime;
    //击飞击退程度
    public Vector3 RepelVelocity;
    //击飞击退时间
    public float RepelTime;
    //是否需要击倒
    public bool Down = false;
    //是否破坏防御
    public bool BreakDefense = false;
}

/// <summary>
/// 技能产生物体
/// </summary>
[Serializable]
public class Skill_SpawnObj
{
    //生成的预制体
    public GameObject Prefab;
    //生成的音效
    [Header("技能特效生成时的音效")] public AudioClipConfig SkillEffectCreateAudio;
    //位置
    public Vector3 Position;
    //旋转
    public Vector3 Rotation;
    //缩放
    public Vector3 Scale = Vector3.one;
    //延迟时间
    public float DelayTime;
}
