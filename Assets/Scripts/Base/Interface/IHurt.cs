using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 受伤功能接口
/// </summary>
public interface IHurt
{
    /// <summary>
    /// 受击方法
    /// </summary>
    /// <param name="hitData">受击伤害数据</param>
    /// <param name="hurtSource">攻击来源</param>
    bool Hurt(Skill_HitData hitData, ISkillOwner hurtSource);
}
