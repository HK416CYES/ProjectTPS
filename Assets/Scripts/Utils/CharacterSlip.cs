//using System.Collections.Generic;
//using UnityEngine;

//public class CharacterSlip : MonoBehaviour
//{
//    [System.Serializable]
//    public class SlipSettings
//    {
//        [Range(0, 1), Tooltip("水平滑动距离检测百分比，大于胶囊体半径*此值才会滑动")]
//        public float slipCheckPercent = 0.3f;

//        [Range(0, 90), Tooltip("最小滑动角度，小于此值则不滑动")]
//        public float minSlipAngle = 35;

//        [Range(0, 180), Tooltip("平台边缘侧面法平面的最小强制下滑角度，小于此值则不认为处于平台边缘")]
//        public float minEdgeSlipAngle = 90;

//        [Tooltip("平台边缘最小强制下滑距离，离地小于此值不会下滑")]
//        public float minEdgeSlipDistance = 0.3f;

//        [Tooltip("最小推动力，小于此值则不再应用")]
//        public float minVector = 0.05f;

//        [Tooltip("下滑水平推力")]
//        public float slipForce = 5f;

//        [Tooltip("下滑延迟时间，过小可能导致抖动")]
//        public float slipDelayTime = 0.2f;
//    }

//    [System.Serializable]
//    public class DebugSettings
//    {
//        public bool drawDebugRays = true;
//        public Color edgeCheckColor = Color.red;
//        public Color slopeCheckColor = Color.blue;
//    }

//    [SerializeField] private SlipSettings settings = new();
//    [SerializeField] private DebugSettings debugSettings = new();

//    private CharacterController characterController;
//    private List<SlipData> deltaSlipDatas = new();
//    private SlipState currentSlipState = SlipState.None;
//    private float slipDelayTimer = 0f;
//    private bool canUpdateSlipDelayTimer = true;

//#if UNITY_EDITOR
//    private bool debugCooldownReady;
//#endif

//    // 滑落状态枚举
//    private enum SlipState
//    {
//        None,
//        OnSlope, // 在斜坡
//        OnEdge // 在边缘
//    }

//    // 滑落数据类
//    public class SlipData
//    {
//        public GameObject hitObject;
//        public Vector3 pushVector;

//        public SlipData(GameObject hitObject, Vector3 pushVector)
//        {
//            this.hitObject = hitObject;
//            this.pushVector = pushVector;
//        }
//    }

//    private void Awake()
//    {
//        characterController = GetComponent<CharacterController>();
//        settings.minSlipAngle = characterController.slopeLimit;
//        slipDelayTimer = -settings.slipDelayTime; // 确保开始就能够滑动
//    }

//    private void Update()
//    {
//#if UNITY_EDITOR
//        debugCooldownReady = Time.time - slipDelayTimer > settings.slipDelayTime;
//#endif

//        // 使用新的检查方法
//        if (!ShouldApplySlip())
//        {
//            deltaSlipDatas.Clear();
//            return;
//        }

//        ApplySlipMovement();
//    }

//    private void OnControllerColliderHit(ControllerColliderHit hit)
//    {
//        // 检查是否重复计算同一物体
//        if (IsDuplicateHit(hit.gameObject)) return;

//        // 确定当前滑落状态
//        DetermineSlipState(hit);

//        // 根据状态进行相应检测
//        if (currentSlipState == SlipState.None) return;

//        // 检查移动状态
//        if (IsPlayerMoving()) return;

//        // 检查碰撞点位置
//        if (!IsValidCollisionPoint(hit.point)) return;

//        // 检查水平距离
//        if (!IsBeyondSlipThreshold(hit.point)) return;

//        // 添加滑落数据
//        AddSlipData(hit);
//    }

//    #region 状态检测方法

//    private void DetermineSlipState(ControllerColliderHit hit)
//    {
//        // 检查边缘状态
//        bool isOnEdge = CheckEdgeCondition(hit);
//        SlipState previousState = currentSlipState; // 保存之前的状态

//        if (isOnEdge)
//        {
//            currentSlipState = SlipState.OnEdge;

//            // 边缘状态额外检查离地距离
//            if (IsGroundedTooClose())
//            {
//                currentSlipState = SlipState.None;
//                return;
//            }
//        }
//        else
//        {
//            // 检查坡度条件
//            float slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
//            if (slopeAngle >= settings.minSlipAngle)
//            {
//                currentSlipState = SlipState.OnSlope;

//                // 只有从非滑落状态进入滑落状态时才允许更新计时器
//                if (previousState != SlipState.OnSlope && previousState != SlipState.OnEdge)
//                {
//                    canUpdateSlipDelayTimer = true;
//                }
//            }
//            else
//            {
//                currentSlipState = SlipState.None;
//                // 当离开滑落状态时，重置标志以便下次进入时可以更新计时器
//                canUpdateSlipDelayTimer = true;
//            }
//        }
//    }

//    private bool CheckEdgeCondition(ControllerColliderHit hit)
//    {
//        Vector3 characterToHitPoint = hit.point - transform.position;
//        Vector3 horizontalDirection = new Vector3(characterToHitPoint.x, 0, characterToHitPoint.z).normalized;

//        // 绘制调试射线
//        if (debugSettings.drawDebugRays)
//        {
//            Debug.DrawLine(
//                transform.position,
//                transform.position + horizontalDirection * characterController.radius,
//                debugSettings.edgeCheckColor);
//        }

//        // 射线检测边缘
//        if (Physics.Raycast(transform.position, horizontalDirection, out RaycastHit edgeHit, characterController.radius))
//        {
//            float edgeAngle = Vector3.Angle(edgeHit.normal, Vector3.up);
//            return edgeAngle >= settings.minEdgeSlipAngle;
//        }

//        return true; // 没有检测到碰撞，视为在边缘
//    }

//    private bool IsGroundedTooClose()
//    {
//        return Physics.Raycast(
//            transform.position + Vector3.up * 0.1f,
//            Vector3.down,
//            settings.minEdgeSlipDistance + 0.1f);
//    }

//    #endregion

//    #region 通用检测方法

//    /// <summary>
//    /// 是否重复计算同一物体
//    /// </summary>
//    /// <param name="hitObject">碰撞到的物体</param>
//    /// <returns></returns>
//    private bool IsDuplicateHit(GameObject hitObject)
//    {
//        foreach (var data in deltaSlipDatas)
//        {
//            if (hitObject == data.hitObject)
//                return true;
//        }
//        return false;
//    }

//    private bool IsPlayerMoving()
//    {
//        return PlayerController.Instance.moveInput != Vector2.zero;
//    }

//    private bool IsValidCollisionPoint(Vector3 hitPoint)
//    {
//        float bottomHeight = transform.position.y + characterController.center.y - (characterController.height / 2) + characterController.radius;
//        return hitPoint.y < bottomHeight;
//    }

//    private bool IsBeyondSlipThreshold(Vector3 hitPoint)
//    {
//        Vector3 horizontalHitPoint = new Vector3(hitPoint.x, transform.position.y, hitPoint.z);
//        float distance = Vector3.Distance(horizontalHitPoint, transform.position);
//        return distance >= characterController.radius * settings.slipCheckPercent;
//    }

//    /// <summary>
//    /// 是否在CD时间内
//    /// </summary>
//    /// <returns>True在，False不在</returns>
//    private bool IsInCooldown()
//    {
//        return Time.time - slipDelayTimer <= settings.slipDelayTime;
//    }

//    private bool ShouldApplySlip()
//    {
//        // 如果在冷却中且不在边缘，则不应用滑落
//        if (IsInCooldown() && currentSlipState != SlipState.OnEdge)
//        {
//            return false;
//        }

//        return currentSlipState != SlipState.None;
//    }

//    #endregion

//    #region 滑落应用方法

//    private void AddSlipData(ControllerColliderHit hit)
//    {
//        Vector3 horizontalHitPoint = new Vector3(hit.point.x, transform.position.y, hit.point.z);
//        Vector3 pushDirection = transform.position - horizontalHitPoint;

//        // 推动距离过小则不推动
//        if (pushDirection.magnitude < settings.minVector) return;

//        // 更新滑落计时器 - 只有在允许更新且确实需要更新时才执行
//        if (canUpdateSlipDelayTimer && (currentSlipState == SlipState.OnSlope || currentSlipState == SlipState.OnEdge))
//        {
//            slipDelayTimer = Time.time;
//            canUpdateSlipDelayTimer = false; // 重置标志，等待下次状态变化
//        }

//        // 绘制调试射线
//        if (debugSettings.drawDebugRays)
//        {
//            Debug.DrawLine(
//                new Vector3(transform.position.x, hit.point.y, transform.position.z),
//                hit.point,
//                debugSettings.slopeCheckColor);
//        }

//        // 添加滑落数据
//        deltaSlipDatas.Add(new SlipData(hit.gameObject, pushDirection));
//    }

//    /// <summary>
//    /// 应用本帧滑落移动力
//    /// </summary>
//    private void ApplySlipMovement()
//    {
//        if (deltaSlipDatas.Count == 0) return;

//        // 计算平均推动向量
//        Vector3 totalPushVector = Vector3.zero;
//        foreach (var slipData in deltaSlipDatas)
//        {
//            totalPushVector += slipData.pushVector;
//        }
//        totalPushVector /= deltaSlipDatas.Count;

//        // 应用滑落移动
//        characterController.Move(settings.slipForce * Time.deltaTime * totalPushVector);
//        deltaSlipDatas.Clear();
//    }

//    #endregion
//}

using System.Collections.Generic;
using UnityEngine;

public class CharacterSlip : MonoBehaviour
{
    [System.Serializable]
    public class SlipSettings
    {
        [Range(0, 1), Tooltip("水平滑动距离检测百分比，大于胶囊体半径*此值才会滑动")]
        public float slipCheckPercent = 0.3f;

        [Range(0, 90), Tooltip("最小滑动角度，小于此值则不滑动")]
        public float minSlipAngle = 35;

        [Range(0, 180), Tooltip("平台边缘侧面法平面的最小强制下滑角度，小于此值则不认为处于平台边缘")]
        public float minEdgeSlipAngle = 90;

        [Tooltip("平台边缘最小强制下滑距离，离地小于此值不会下滑")]
        public float minEdgeSlipDistance = 0.3f;

        [Tooltip("最小推动力，小于此值则不再应用")]
        public float minVector = 0.05f;

        [Tooltip("下滑水平推力")]
        public float slipForce = 10;

        [Tooltip("下滑延迟时间，过小可能导致抖动")]
        public float slipDelayTime = 0.2f;

        [Tooltip("力平滑时间，值越大移动越平滑但响应越慢")]
        public float forceSmoothTime = 0.5f;
    }

    [System.Serializable]
    public class DebugSettings
    {
        public bool drawDebugRays = true;
        public Color edgeCheckColor = Color.red;
        public Color slopeCheckColor = Color.blue;
    }

    [SerializeField] private SlipSettings settings = new SlipSettings();
    [SerializeField] private DebugSettings debugSettings = new DebugSettings();

    private CharacterController characterController;
    private SlipState currentSlipState = SlipState.None;
    private float slipDelayTimer = 0f;
    private bool canUpdateSlipDelayTimer = true;

    // 力平滑相关变量
    private Vector3 smoothedPushVector;
    private Vector3 pushVelocity;
    private HashSet<GameObject> processedHitsThisFrame = new HashSet<GameObject>();

#if UNITY_EDITOR
    private bool debugCooldownReady;
#endif

    // 滑落状态枚举
    private enum SlipState
    {
        None,
        OnSlope,
        OnEdge
    }

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        settings.minSlipAngle = characterController.slopeLimit;
        slipDelayTimer = -settings.slipDelayTime;
    }

    private void Update()
    {
#if UNITY_EDITOR
        debugCooldownReady = Time.time - slipDelayTimer > settings.slipDelayTime;
#endif

        // 清空本帧已处理的碰撞
        processedHitsThisFrame.Clear();

        // 检查是否应该应用滑落
        if (!ShouldApplySlip())
        {
            smoothedPushVector = Vector3.zero;
            return;
        }

        ApplySlipMovement();
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // 检查是否已处理过此物体的碰撞
        if (processedHitsThisFrame.Contains(hit.gameObject)) return;
        processedHitsThisFrame.Add(hit.gameObject);

        // 确定当前滑落状态
        DetermineSlipState(hit);

        // 根据状态进行相应检测
        if (currentSlipState == SlipState.None) return;

        // 检查移动状态
        if (IsPlayerMoving()) return;

        // 检查碰撞点位置
        if (!IsValidCollisionPoint(hit.point)) return;

        // 检查水平距离
        if (!IsBeyondSlipThreshold(hit.point)) return;

        // 计算并应用推动向量
        CalculateAndApplyPushVector(hit);
    }

    #region 状态检测方法

    private void DetermineSlipState(ControllerColliderHit hit)
    {
        // 检查边缘状态
        bool isOnEdge = CheckEdgeCondition(hit);
        SlipState previousState = currentSlipState;

        if (isOnEdge)
        {
            currentSlipState = SlipState.OnEdge;

            // 边缘状态额外检查离地距离
            if (IsGroundedTooClose())
            {
                currentSlipState = SlipState.None;
                return;
            }
        }
        else
        {
            // 检查坡度条件
            float slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
            if (slopeAngle >= settings.minSlipAngle)
            {
                currentSlipState = SlipState.OnSlope;

                // 只有从非滑落状态进入滑落状态时才允许更新计时器
                if (previousState != SlipState.OnSlope && previousState != SlipState.OnEdge)
                {
                    canUpdateSlipDelayTimer = true;
                }
            }
            else
            {
                currentSlipState = SlipState.None;
                // 当离开滑落状态时，重置标志以便下次进入时可以更新计时器
                canUpdateSlipDelayTimer = true;
            }
        }
    }

    private bool CheckEdgeCondition(ControllerColliderHit hit)
    {
        Vector3 characterToHitPoint = hit.point - transform.position;
        Vector3 horizontalDirection = new Vector3(characterToHitPoint.x, 0, characterToHitPoint.z).normalized;

        // 绘制调试射线
        if (debugSettings.drawDebugRays)
        {
            Debug.DrawLine(
                transform.position,
                transform.position + horizontalDirection * characterController.radius,
                debugSettings.edgeCheckColor);
        }

        // 射线检测边缘
        if (Physics.Raycast(transform.position, horizontalDirection, out RaycastHit edgeHit, characterController.radius))
        {
            float edgeAngle = Vector3.Angle(edgeHit.normal, Vector3.up);
            return edgeAngle >= settings.minEdgeSlipAngle;
        }

        return true;
    }

    private bool IsGroundedTooClose()
    {
        return Physics.Raycast(
            transform.position + Vector3.up * 0.1f,
            Vector3.down,
            settings.minEdgeSlipDistance + 0.1f);
    }

    #endregion

    #region 通用检测方法

    private bool IsPlayerMoving()
    {
        return PlayerController.Instance.moveInput != Vector2.zero;
    }

    private bool IsValidCollisionPoint(Vector3 hitPoint)
    {
        float bottomHeight = transform.position.y + characterController.center.y - (characterController.height / 2) + characterController.radius;
        return hitPoint.y < bottomHeight;
    }

    private bool IsBeyondSlipThreshold(Vector3 hitPoint)
    {
        Vector3 horizontalHitPoint = new Vector3(hitPoint.x, transform.position.y, hitPoint.z);
        float distance = Vector3.Distance(horizontalHitPoint, transform.position);
        return distance >= characterController.radius * settings.slipCheckPercent;
    }

    private bool IsInCooldown()
    {
        return Time.time - slipDelayTimer <= settings.slipDelayTime;
    }

    private bool ShouldApplySlip()
    {
        // 如果在冷却中且不在边缘，则不应用滑落
        if (IsInCooldown() && currentSlipState != SlipState.OnEdge)
        {
            return false;
        }

        return currentSlipState != SlipState.None;
    }

    #endregion

    #region 滑落应用方法

    private void CalculateAndApplyPushVector(ControllerColliderHit hit)
    {
        Vector3 horizontalHitPoint = new Vector3(hit.point.x, transform.position.y, hit.point.z);
        Vector3 pushDirection = transform.position - horizontalHitPoint;

        // 推动距离过小则不推动
        if (pushDirection.magnitude < settings.minVector) return;

        // 更新滑落计时器
        if (canUpdateSlipDelayTimer && (currentSlipState == SlipState.OnSlope || currentSlipState == SlipState.OnEdge))
        {
            slipDelayTimer = Time.time;
            canUpdateSlipDelayTimer = false;
        }

        // 绘制调试射线
        if (debugSettings.drawDebugRays)
        {
            Debug.DrawLine(
                new Vector3(transform.position.x, hit.point.y, transform.position.z),
                hit.point,
                debugSettings.slopeCheckColor);
        }

        // 计算归一化的推动方向
        Vector3 normalizedPush = pushDirection.normalized;

        // 使用平滑阻尼平滑推动向量
        smoothedPushVector = Vector3.SmoothDamp(
            smoothedPushVector,
            normalizedPush * settings.slipForce,
            ref pushVelocity,
            settings.forceSmoothTime);
    }

    private void ApplySlipMovement()
    {
        // 应用滑落移动
        characterController.Move(smoothedPushVector * Time.deltaTime);
    }

    #endregion
}