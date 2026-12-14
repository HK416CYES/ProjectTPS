using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 技能释放功能接口
/// </summary>
public interface ISkillOwner
{
    /// <summary>
    /// 技能释放者的Transform
    /// </summary>
    Transform ModelTransform { get; }

    /// <summary>
    /// 开始攻击命中检测
    /// </summary>
    void StartSkillHit(int weaponIndex);

    /// <summary>
    /// 停止攻击命中检测
    /// </summary>
    void StopSkillHit(int weaponIndex);

    /// <summary>
    /// 允许技能切换
    /// </summary>
    void SkillCanSwitch();

    void OnHit(IHurt target, Vector3 hitPos);
}
