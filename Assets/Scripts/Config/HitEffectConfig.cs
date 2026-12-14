using UnityEngine;

/// <summary>
/// 命中效果配置类
/// </summary>
[CreateAssetMenu(menuName = "Config/HitEffectConfig")]
public class HitEffectConfig : ScriptableObject
{
    [Header("通用命中音效")] public AudioClipConfig CommonHitAudio;
    [Header("命中特效物体-未被格挡")] public Skill_SpawnObj SpawnObj;
    [Header("命中特效物体-被格挡")] public Skill_SpawnObj FailSpawnObj;
}
