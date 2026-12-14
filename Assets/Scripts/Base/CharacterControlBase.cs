using System;
using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using UnityEngine;

public class CharacterControlBase : MonoBehaviour, ISkillOwner, IHurt
{
    public ModelBase currentModel; // 当前玩家模型
    public Transform ModelTransform => currentModel.transform;
    private CinemachineImpulseSource ImpulseSource => CameraController.Instance.impulseSource;

    [Tooltip("敌人标签列表")] public List<string> enemyTagList;
    [Tooltip("普攻配置文件列表")] public SkillConfig[] standAttackConfigs;

    public Skill_HitData HitData { get; protected set; } // 受伤数据
    public ISkillOwner HurtSource { get; protected set; } // 受击源

    /// <summary>
    /// 在角色上播放音频
    /// </summary>
    /// <param name="audioClip"></param>
    public void PlayAudio(AudioClip audioClip, float volumeScale = 1)
    {
        if (audioClip != null)
        {
            currentModel.audioSource.PlayOneShot(audioClip, volumeScale);
        }
    }

    public virtual bool Hurt(Skill_HitData hitData, ISkillOwner hurtSource)
    {
        HitData = hitData;
        HurtSource = hurtSource;
        return true;
    }

    /// <summary>
    /// 屏幕震动方法
    /// </summary>
    /// <param name="force">震动力度</param>
    public void ScreenImpulse(float force)
    {
        ImpulseSource.GenerateImpulse(force * 2);
    }

    #region 技能相关
    public SkillConfig CurrentSkillConfig { get; private set; }
    private int currentHitIndex = 0;
    public bool canSwitchSkill = true;
    public bool CanSwitchSkill
    {
        get { return canSwitchSkill; }
        set { canSwitchSkill = value; }
    }
    /// <summary>
    /// 开始攻击
    /// </summary>
    /// <param name="skillConfig">此次攻击配置文件</param>
    public void StartAttack(SkillConfig skillConfig)
    {
        CanSwitchSkill = false; // 防止玩家立刻切换技能

        CurrentSkillConfig = skillConfig;
        currentHitIndex = 0;
        //播放技能动画
        currentModel.PlayStateAnimation(CurrentSkillConfig.AnimationName);
        //释放技能时播放
        PlayAudio(CurrentSkillConfig.ReleaseData.SkillReleaseAudio.audioClip,
            CurrentSkillConfig.ReleaseData.SkillReleaseAudio.audioVolume);
        //技能释放物体(技能释放时)
        SpawnSkillObject(CurrentSkillConfig.ReleaseData.SpawnObj);
    }

    /// <summary>
    /// 动画事件：攻击判定开始时调用
    /// </summary>
    /// <param name="weaponIndex"></param>
    public void StartSkillHit(int weaponIndex)
    {
        Debug.Log(currentHitIndex);
        // 开始挥砍时播放
        PlayAudio(CurrentSkillConfig.AttackData[currentHitIndex].SkillStartAudio.audioClip,
            CurrentSkillConfig.AttackData[currentHitIndex].SkillStartAudio.audioVolume);
        //技能释放物体(攻击判定开始时)
        SpawnSkillObject(CurrentSkillConfig.AttackData[currentHitIndex].SpawnObj);
    }

    /// <summary>
    /// 动画事件：停止攻击判定时调用
    /// </summary>
    /// <param name="weaponIndex"></param>
    public void StopSkillHit(int weaponIndex)
    {
        currentHitIndex++;
    }

    /// <summary>
    /// 动画事件：允许取消攻击后摇
    /// </summary>
    public void SkillCanSwitch()
    {
        CanSwitchSkill = true;
    }

    /// <summary>
    /// 生成技能特效物体
    /// </summary>
    /// <param name="spawnObj"></param>
    public void SpawnSkillObject(Skill_SpawnObj spawnObj)
    {
        if (spawnObj != null && spawnObj.Prefab != null)
        {
            StartCoroutine(DoSpawnObject(spawnObj));
        }
    }
    private IEnumerator DoSpawnObject(Skill_SpawnObj spawnObj)
    {
        yield return new WaitForSeconds(spawnObj.DelayTime); // 延时时间
        GameObject skillObj = Instantiate(spawnObj.Prefab, null);
        skillObj.transform.position = currentModel.transform.position + currentModel.transform.TransformDirection(spawnObj.Position);
        skillObj.transform.eulerAngles = currentModel.transform.eulerAngles + spawnObj.Rotation;
        skillObj.transform.localScale = spawnObj.Scale;
        PlayAudio(spawnObj.SkillEffectCreateAudio.audioClip, spawnObj.SkillEffectCreateAudio.audioVolume); // 技能特效生成后播放
    }
    public void SpawnSkillObject(Skill_SpawnObj spawnObj, out GameObject spawnObject)
    {
        if (spawnObj != null && spawnObj.Prefab != null)
        {
            GameObject skillObj = Instantiate(spawnObj.Prefab, null);
            skillObj.transform.position = currentModel.transform.position + currentModel.transform.TransformDirection(spawnObj.Position);
            skillObj.transform.eulerAngles = currentModel.transform.eulerAngles + spawnObj.Rotation;
            skillObj.transform.localScale = spawnObj.Scale;
            PlayAudio(spawnObj.SkillEffectCreateAudio.audioClip, spawnObj.SkillEffectCreateAudio.audioVolume); // 技能特效生成后播放
            spawnObject = skillObj;
        }
        else
        {
            spawnObject = null;
        }
    }

    /// <summary>
    /// 回调事件：打到目标时调用
    /// </summary>
    /// <param name="target">目标</param>
    /// <param name="hitPos">命中点</param>
    public virtual void OnHit(IHurt target, Vector3 hitPos)
    {
        //拿到这一段技能的攻击数据
        Skill_AttackData attackData = CurrentSkillConfig.AttackData[currentHitIndex];
        PlayAudio(attackData.skillHitEFConfig.CommonHitAudio.audioClip, attackData.skillHitEFConfig.CommonHitAudio.audioVolume);
        // 调用被击中目标的受伤方法，检测是否攻击成功
        if (target.Hurt(attackData.HitData, this))
        {
            //生成基于命中配置的效果
            StartCoroutine(DoSkillHitEF(attackData.skillHitEFConfig.SpawnObj, hitPos));
            StartFreezeFrame(attackData.FreezeFrameTime);
            StartFreezeTime(attackData.FreezeGameTime);
        }
        else
        {
            StartCoroutine(DoSkillHitEF(attackData.skillHitEFConfig.FailSpawnObj, hitPos));
        }
        if (attackData.ScreenImpulseValue != 0) ScreenImpulse(attackData.ScreenImpulseValue);
        if (attackData.ChromaticAberrationValue != 0)
            PostProcessManager.Instance.ChromaticAberrationEF(attackData.ChromaticAberrationValue);
    }

    /// <summary>
    /// 生成命中特效
    /// </summary>
    /// <param name="hitEFConfig">命中特效配置文件</param>
    /// <param name="spawnPoint">命中点</param>
    /// <returns></returns>
    private IEnumerator DoSkillHitEF(Skill_SpawnObj spawnObj, Vector3 spawnPoint)
    {
        if (spawnObj == null) yield break;
        if (spawnObj != null && spawnObj.Prefab != null)
        {
            yield return new WaitForSeconds(spawnObj.DelayTime); // 延时时间

            GameObject temp = GameObject.Instantiate(spawnObj.Prefab);
            temp.transform.position = spawnPoint + spawnObj.Position;
            temp.transform.LookAt(Camera.main.transform);
            temp.transform.eulerAngles += spawnObj.Rotation;
            temp.transform.localScale = spawnObj.Scale;
            PlayAudio(spawnObj.SkillEffectCreateAudio.audioClip, spawnObj.SkillEffectCreateAudio.audioVolume); // 命中特效生成后播放
        }
    }

    /// <summary>
    /// 冻结帧（卡肉效果）
    /// </summary>
    /// <param name="time"></param>
    private void StartFreezeFrame(float time)
    {
        if (time > 0) StartCoroutine(DoFreezeFrame(time));
    }
    private IEnumerator DoFreezeFrame(float time)
    {
        float speed = currentModel.animator.speed;
        currentModel.animator.speed = 0;

        yield return new WaitForSeconds(time);

        currentModel.animator.speed = speed;
    }

    /// <summary>
    /// 时停（卡肉效果）
    /// </summary>
    /// <param name="time"></param>
    private void StartFreezeTime(float time)
    {
        if (time > 0) StartCoroutine(DoFreezeTime(time));
    }
    private IEnumerator DoFreezeTime(float time)
    {
        float timeScale = Time.timeScale;
        Time.timeScale = 0;

        yield return new WaitForSecondsRealtime(time);

        Time.timeScale = timeScale;
    }
    #endregion
}
