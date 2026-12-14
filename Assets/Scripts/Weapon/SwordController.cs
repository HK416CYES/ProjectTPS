using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SwordController : MonoBehaviour
{
    [SerializeField] private new Collider collider;
    [SerializeField] private MeleeWeaponTrail weaponTrail;
    private List<string> enemyTagList;
    private List<IHurt> enemyList = new(); // 存储已攻击的敌人列表，避免重复攻击
    private Action<IHurt, Vector3> onHitAction;

    public void Init(List<string> enemyTagList, Action<IHurt, Vector3> onHitAction)
    {
        collider.enabled = false;
        this.enemyTagList = enemyTagList;
        this.onHitAction = onHitAction;
        weaponTrail.Emit = false;
    }

    public void StartSkillHit()
    {
        collider.enabled = true;
        weaponTrail.Emit = true;
    }

    public void StopSkillHit()
    {
        collider.enabled = false;
        enemyList.Clear();
        weaponTrail.Emit = false;
    }

    private void OnTriggerStay(Collider other)
    {
        if (enemyTagList.Contains(other.tag))
        {
            IHurt enemy = other.GetComponentInParent<IHurt>();
            //如果此次攻击攻击过此单位，则不再重复攻击
            if (enemy != null && !enemyList.Contains(enemy))
            {
                onHitAction?.Invoke(enemy, other.ClosestPoint(transform.position));
                enemyList.Add(enemy);
            }
        }
    }
}
