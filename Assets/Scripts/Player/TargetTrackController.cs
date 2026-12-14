using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TargetTrackController : MonoBehaviour
{
    private ModelBase PlayerModel => PlayerController.Instance.currentModel;
    public List<TrackTarget> trackTargets; // 需要追踪的目标列表
    public BossModel closestTarget; // 最近的目标
    public bool haveTarget; // 检测范围内是否有目标
    public float horizontalCheckDistance; // 水平检测距离
    public float verticalCheckDistance; // 垂直检测距离

    private float minDistance; // 最小距离储存器

    private void Update()
    {
        //重置最小距离储存器至最大直线检测距离
        minDistance = Mathf.Sqrt(Mathf.Pow(horizontalCheckDistance, 2) + Mathf.Pow(verticalCheckDistance, 2));
        haveTarget = false;

        //遍历出检测范围内直线距离最近的目标
        foreach (var enemy in trackTargets)
        {
            //如果垂直距离超过垂直检测距离，则不判断
            if (Mathf.Abs(enemy.transform.position.y - PlayerModel.transform.position.y) > horizontalCheckDistance) return;
            //如果水平距离超过水平检测距离，则不判断
            if (Vector2.Distance(new Vector2(enemy.transform.position.x, enemy.transform.position.z),
                new Vector2(PlayerModel.transform.position.x, PlayerModel.transform.position.z)) > horizontalCheckDistance)
                return;
            float currentDis = Vector3.Distance(enemy.transform.position, PlayerModel.transform.position);
            if (currentDis < minDistance)
            {
                minDistance = currentDis;
                closestTarget = enemy.gameObject.GetComponent<BossModel>();
                haveTarget = true;
            }
        }
    }
}
