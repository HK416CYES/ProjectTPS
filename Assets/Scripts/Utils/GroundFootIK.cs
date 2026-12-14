using UnityEngine;

public class AdvancedGroundFootIK : MonoBehaviour
{
    [Header("基础设置")]
    [SerializeField] private LayerMask groundLayer = 1 << 0;
    [SerializeField] private float ikPlacementWeight = 1f;
    [SerializeField] private float ikRotationWeight = 1f;

    [Header("脚部尺寸")]
    [SerializeField] private float footHeight = 0.1f;
    [SerializeField] private float footLength = 0.24f;
    [SerializeField] private float footWidth = 0.085f;

    [Header("检测参数")]
    [SerializeField] private float raycastDistance = 0.5f;
    [SerializeField] private float raycastMargin = 0.05f;
    [SerializeField] private float maxGroundAngle = 45f;

    [Header("平滑参数")]
    [SerializeField] private float positionSmoothTime = 0.1f;
    [SerializeField] private float rotationSmoothTime = 0.1f;
    [SerializeField] private float bodySmoothTime = 0.15f;

    [Header("身体位置设置")]
    [SerializeField] private float bodySinkAmount = 0.7f;
    [SerializeField] private float maxBodySinkDistance = 0.3f;
    [SerializeField] private float bodyBalanceFactor = 0.5f;
    [SerializeField] private float pelvisAdjustmentSpeed = 5f;

    // 内部变量
    private Animator animator;
    private Vector3 leftFootPositionOffset;
    private Vector3 rightFootPositionOffset;
    private Quaternion leftFootRotationOffset;
    private Quaternion rightFootRotationOffset;

    private Vector3 leftFootVelocity;
    private Vector3 rightFootVelocity;
    private float leftFootRotationVelocity;
    private float rightFootRotationVelocity;

    // 身体位置调整相关
    private Vector3 bodyOffset;
    private Vector3 bodyVelocity;
    private float currentBodySinkAmount;

    // 骨盆位置调整
    private Vector3 pelvisOffset;
    private Vector3 targetPelvisOffset;

    // 脚部高度追踪
    private float leftFootHeight;
    private float rightFootHeight;
    private float previousLeftFootHeight;
    private float previousRightFootHeight;

    void Start()
    {
        animator = GetComponent<Animator>();
        currentBodySinkAmount = bodySinkAmount;
    }

    void OnAnimatorIK(int layerIndex)
    {
        if (animator == null) return;

        // 处理左脚IK
        ProcessFootIK(AvatarIKGoal.LeftFoot, HumanBodyBones.LeftFoot, ref leftFootPositionOffset, ref leftFootRotationOffset,
                     ref leftFootVelocity, ref leftFootRotationVelocity, ref leftFootHeight);

        // 处理右脚IK
        ProcessFootIK(AvatarIKGoal.RightFoot, HumanBodyBones.RightFoot, ref rightFootPositionOffset, ref rightFootRotationOffset,
                     ref rightFootVelocity, ref rightFootRotationVelocity, ref rightFootHeight);

        // 计算并应用身体位置调整
        CalculateAndApplyBodyAdjustment();
    }

    void ProcessFootIK(AvatarIKGoal ikGoal, HumanBodyBones footBone, ref Vector3 positionOffset, ref Quaternion rotationOffset,
                      ref Vector3 positionVelocity, ref float rotationVelocity, ref float footHeight)
    {
        // 获取当前脚部位置和旋转
        Vector3 footPosition = animator.GetIKPosition(ikGoal);
        Quaternion footRotation = animator.GetIKRotation(ikGoal);

        // 计算脚底部中心点（用于射线检测）
        Vector3 footBottomCenter = CalculateFootBottomCenter(footPosition, footRotation);

        // 执行射线检测获取地面信息
        if (RaycastGround(footBottomCenter, out RaycastHit hitInfo))
        {
            // 计算目标位置和旋转
            Vector3 targetPosition = CalculateTargetPosition(hitInfo, footPosition, footRotation);
            Quaternion targetRotation = CalculateTargetRotation(hitInfo, footRotation);

            // 记录脚部高度（相对于角色原点）
            footHeight = targetPosition.y - transform.position.y;

            // 平滑过渡到目标位置和旋转
            positionOffset = Vector3.SmoothDamp(positionOffset, targetPosition - footPosition, ref positionVelocity, positionSmoothTime);
            rotationOffset = Quaternion.Slerp(rotationOffset, targetRotation * Quaternion.Inverse(footRotation), rotationSmoothTime * Time.deltaTime);

            // 应用IK
            animator.SetIKPosition(ikGoal, footPosition + positionOffset);
            animator.SetIKRotation(ikGoal, footRotation * rotationOffset);
        }
        else
        {
            // 如果没有检测到地面，重置脚部高度
            footHeight = 0;
        }

        // 设置IK权重
        animator.SetIKPositionWeight(ikGoal, ikPlacementWeight);
        animator.SetIKRotationWeight(ikGoal, ikRotationWeight);
    }

    void CalculateAndApplyBodyAdjustment()
    {
        // 计算双脚高度差
        float heightDifference = Mathf.Abs(leftFootHeight - rightFootHeight);

        // 计算身体需要下沉的量
        float targetSinkAmount = Mathf.Clamp(heightDifference * bodySinkAmount, 0, maxBodySinkDistance);

        // 平滑过渡身体下沉量
        currentBodySinkAmount = Mathf.Lerp(currentBodySinkAmount, targetSinkAmount, Time.deltaTime * pelvisAdjustmentSpeed);

        // 确定哪只脚更高
        bool leftFootHigher = leftFootHeight > rightFootHeight;
        float higherFootHeight = leftFootHigher ? leftFootHeight : rightFootHeight;

        // 计算身体偏移方向（向更高的脚相反方向偏移以保持平衡）
        Vector3 balanceDirection = leftFootHigher ? -transform.right : transform.right;
        Vector3 balanceOffset = balanceDirection * heightDifference * bodyBalanceFactor;

        // 计算身体下沉偏移
        Vector3 sinkOffset = -transform.up * currentBodySinkAmount;

        // 组合身体偏移
        Vector3 targetBodyOffset = sinkOffset + balanceOffset;

        // 平滑应用身体偏移
        bodyOffset = Vector3.SmoothDamp(bodyOffset, targetBodyOffset, ref bodyVelocity, bodySmoothTime);

        // 调整骨盆位置以适应地形
        AdjustPelvisPosition();

        // 应用最终的身体偏移
        animator.bodyPosition += bodyOffset;
    }

    void AdjustPelvisPosition()
    {
        // 获取骨盆骨骼
        Transform pelvis = animator.GetBoneTransform(HumanBodyBones.Hips);
        if (pelvis == null) return;

        // 计算骨盆应该调整的目标位置
        float averageFootHeight = (leftFootHeight + rightFootHeight) * 0.5f;
        targetPelvisOffset = Vector3.up * averageFootHeight * 0.5f;

        // 平滑过渡骨盆位置
        pelvisOffset = Vector3.Lerp(pelvisOffset, targetPelvisOffset, Time.deltaTime * pelvisAdjustmentSpeed);

        // 应用骨盆位置调整
        pelvis.position += pelvisOffset;
    }

    Vector3 CalculateFootBottomCenter(Vector3 footPosition, Quaternion footRotation)
    {
        // 计算脚底部中心点（考虑脚的高度）
        Vector3 localBottomCenter = new Vector3(0, -footHeight, 0);
        return footPosition + footRotation * localBottomCenter;
    }

    bool RaycastGround(Vector3 origin, out RaycastHit hitInfo)
    {
        // 向下发射射线检测地面
        Vector3 rayDirection = -transform.up;
        float maxDistance = raycastDistance + footHeight;

        // 使用BoxCast更准确地检测脚部下方的地面
        Vector3 halfExtents = new Vector3(footWidth / 2, raycastMargin, footLength / 2);

        if (Physics.BoxCast(origin, halfExtents, rayDirection, out hitInfo, Quaternion.identity, maxDistance, groundLayer))
        {
            // 检查地面角度是否可接受
            float groundAngle = Vector3.Angle(hitInfo.normal, Vector3.up);
            return groundAngle <= maxGroundAngle;
        }

        return false;
    }

    Vector3 CalculateTargetPosition(RaycastHit hitInfo, Vector3 footPosition, Quaternion footRotation)
    {
        // 计算脚部应该放置的位置
        // 考虑地面高度和脚部高度
        Vector3 targetPosition = hitInfo.point;

        // 调整位置以确保脚部与地面接触
        targetPosition += transform.up * footHeight;

        // 考虑脚部旋转对位置的影响
        Vector3 footForward = footRotation * Vector3.forward;
        Vector3 footRight = footRotation * Vector3.right;

        // 轻微调整位置以更好地适应斜坡
        float slopeFactor = Vector3.Dot(hitInfo.normal, transform.up);
        targetPosition += footForward * (1 - slopeFactor) * 0.1f;

        return targetPosition;
    }

    Quaternion CalculateTargetRotation(RaycastHit hitInfo, Quaternion footRotation)
    {
        // 计算脚部应该具有的旋转
        // 使脚部与地面对齐

        // 获取当前脚部的前向和右侧方向
        Vector3 footForward = footRotation * Vector3.forward;
        Vector3 footRight = footRotation * Vector3.right;

        // 投影到地面平面上
        Vector3 projectedForward = Vector3.ProjectOnPlane(footForward, hitInfo.normal).normalized;
        Vector3 projectedRight = Vector3.ProjectOnPlane(footRight, hitInfo.normal).normalized;

        // 创建基于地面法线的旋转
        if (projectedForward.magnitude > 0.01f && projectedRight.magnitude > 0.01f)
        {
            return Quaternion.LookRotation(projectedForward, hitInfo.normal);
        }

        // 如果投影失败，回退到基于法线的简单旋转
        return Quaternion.FromToRotation(Vector3.up, hitInfo.normal) * footRotation;
    }

    // 可视化辅助
    void OnDrawGizmosSelected()
    {
        if (animator == null) return;

        // 绘制左脚检测区域
        DrawFootGizmos(HumanBodyBones.LeftFoot, Color.blue);

        // 绘制右脚检测区域
        DrawFootGizmos(HumanBodyBones.RightFoot, Color.red);

        // 绘制身体偏移
        Gizmos.color = Color.green;
        Gizmos.DrawLine(animator.bodyPosition, animator.bodyPosition + bodyOffset);
        Gizmos.DrawWireSphere(animator.bodyPosition + bodyOffset, 0.05f);
    }

    void DrawFootGizmos(HumanBodyBones footBone, Color color)
    {
        Transform footTransform = animator.GetBoneTransform(footBone);
        if (footTransform == null) return;

        Vector3 footPosition = footTransform.position;
        Quaternion footRotation = footTransform.rotation;

        // 计算脚底部中心点
        Vector3 footBottomCenter = CalculateFootBottomCenter(footPosition, footRotation);

        // 绘制脚部轮廓
        Vector3 forwardOffset = footRotation * Vector3.forward * footLength / 2;
        Vector3 rightOffset = footRotation * Vector3.right * footWidth / 2;

        Vector3 frontLeft = footBottomCenter + forwardOffset - rightOffset;
        Vector3 frontRight = footBottomCenter + forwardOffset + rightOffset;
        Vector3 backLeft = footBottomCenter - forwardOffset - rightOffset;
        Vector3 backRight = footBottomCenter - forwardOffset + rightOffset;

        Gizmos.color = color;
        Gizmos.DrawLine(frontLeft, frontRight);
        Gizmos.DrawLine(frontRight, backRight);
        Gizmos.DrawLine(backRight, backLeft);
        Gizmos.DrawLine(backLeft, frontLeft);

        // 绘制检测射线
        Gizmos.DrawLine(footBottomCenter, footBottomCenter - transform.up * (raycastDistance + footHeight));

        // 绘制脚部高度
        float footHeightValue = footBone == HumanBodyBones.LeftFoot ? leftFootHeight : rightFootHeight;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(footPosition, footPosition - transform.up * footHeightValue);
    }
}