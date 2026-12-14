using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace HoaxGames
{
    public class FootIK : MonoBehaviour
    {
        #region ??¦Ì????????
        [System.Serializable] public class AnimatorStateEntry { public int layer; public string animatorState; }

        [Header("?????????Animator Controller?§Þ???IK pass???????????")]
        [Header("???1??????????????????¨®????0??BoxCollider?????????BoxCast?§¹??")]
        [Header("???2?????????????Avatar Mask??????????ýq??Compute Ik Hint Position Strategy?????????BONE_BASED????")]

        [Header("???????")]
        [SerializeField, Tooltip("????Animator?????????IK pass????????????????§Þ????????OnAnimatorIK???????????????????????????????????????????IK pass????????????")]
        protected int m_animatorIkPassLayerIndex = 0; public int animatorIkPassLayerIndex { get { return m_animatorIkPassLayerIndex; } }
        [SerializeField, Tooltip("????????????????????????")]
        protected LayerMask m_collisionLayerMask = 1 << 0; public LayerMask collisionLayerMask { get { return m_collisionLayerMask; } set { m_collisionLayerMask = value; } }
        [SerializeField, Tooltip("??????????????????????????????????????Ignore???????????")]
        protected QueryTriggerInteraction m_triggerCollisionInteraction = QueryTriggerInteraction.Ignore; public QueryTriggerInteraction triggerCollisionInteraction { get { return m_triggerCollisionInteraction; } set { m_triggerCollisionInteraction = value; } }
        [SerializeField, Range(0.1f, 10.0f), Tooltip("????§¹/?????????§¹/¦Ä??????§Ý????¦Ë?¨²???????????????????")]
        protected float m_resetToDefaultValuesSpeed = 1.0f;
        [SerializeField, Tooltip("?????????????????????????????????????????????????????????")]
        protected bool m_activateCrouchSpecificBehaviour = false;
        [SerializeField, Range(0.0f, 1.0f), Tooltip("?0?????????????IK?????????IK???????????¦Ë??????1?????????????????????????????????")]
        protected float m_crouchCorrectionTolerance = 0.0f;
        [SerializeField, Tooltip("???§Ò??§Ö?Animator???????????????????????????????????????????????????????????Layer???????Animator state???????")]
        protected List<AnimatorStateEntry> m_forceActivateCrouchingBehaviour = new List<AnimatorStateEntry>();
        [SerializeField, Tooltip("???§Ò??§Ö?Animator????????????????§¹????Layer???????Animator state???????")]
        protected List<AnimatorStateEntry> m_forceInvalidOnAnimatorStates = new List<AnimatorStateEntry>();
        [SerializeField, Tooltip("?¨°?????????????Up?????????????????IK¦Ë?¨¢?????????????????????¦Ë????????????????????????????§Ö?Root Transform Position (Y)??Offset??")]
        protected float m_globalCharacterYOffset = 0.0f; public float globalCharacterYOffset { get { return m_globalCharacterYOffset; } set { m_globalCharacterYOffset = value; } }
        [SerializeField, Tooltip("?false????????????????????IK?????Hint IK???true?????Y???????????§»IK????????????????????????????HandIK??????????????????????")]
        protected bool m_applyGlobalCharacterYOffsetToOtherIKsToo = true;

        [Header("???IK????????")]
        [SerializeField, Range(0, 1), Tooltip("§¹??????????")]
        protected float m_ikPlacementWeight = 1;
        [SerializeField, Range(1, 50), Tooltip("??????????IK¦Ë???????????????????????§³????????")]
        protected float m_ikPlacementStiffness = 8.0f;
        [SerializeField, Range(1, 50), Tooltip("??????????IK?????????????????????????§³????????")]
        protected float m_ikRotationStiffness = 8.0f;
        [SerializeField, Tooltip("????????????????????IK?????")]
        protected InterpolationMethod m_ikInterpolationMethod = InterpolationMethod.LERP;
        [SerializeField, Range(0, 5), Tooltip("IK?????????????????????????¦Ë??????????????????????????????????????????")]
        protected float m_ikUpwardsExtrapolation = 1.0f;
        [SerializeField, Range(0, 10), Tooltip("???????????????????????????????????????????????????????????—¨???????????????????????")]
        protected float m_ikUpwardsPullBackDownExtrapolation = 0.0f; public float ikUpwardsPullBackDownExtrapolation { get { return m_ikUpwardsPullBackDownExtrapolation; } set { m_ikUpwardsPullBackDownExtrapolation = value; } }
        [SerializeField, Range(0, 10), Tooltip("IK?????????????????????????¦Ë???????????????????????????????????????????????")]
        protected float m_ikDownwardsExtrapolation = 2.5f;
        [SerializeField, Range(0, 1), Tooltip("?1??????????????????????????????????")]
        protected float m_automaticFootRotationBasedHeightAdaption = 0.7f;
        [SerializeField, Tooltip("???IK???????????")]
        protected float m_ikMaxCorrection = 0.5f; public float ikMaxCorrection { get { return m_ikMaxCorrection; } set { m_ikMaxCorrection = value; } }
        [SerializeField, Tooltip("?????????????IK¦Ë????????")]
        protected float m_ikCorrectionRaycastMargin = 0.05f; public float ikCorrectionRaycastMargin { get { return m_ikCorrectionRaycastMargin; } set { m_ikCorrectionRaycastMargin = value; } }
        [SerializeField, Tooltip("????IK¦Ë???????????????????????????????")]
        protected float m_ikFootHeight = 0.1f;
        [SerializeField, Tooltip("???IK???????????????????????????????")]
        protected float m_ikFootLength = 0.24f;
        [SerializeField, Tooltip("???IK???????????????????????????????")]
        protected float m_ikFootWidth = 0.085f;
        [SerializeField, Tooltip("?????????????????IK¦Ë??????????")]
        protected float m_ikFootForwardBias = 0.065f;
        [SerializeField, Range(0, 90), Tooltip("??????????????????????")]
        protected float m_maxAnkleRotationAdaptionAngle = 90.0f;
        [SerializeField, Range(0, 250), Tooltip("????????????????????????????????????????????µµ")]
        protected float m_antiDownwardsIntersectionStiffness = 50.0f;
        [SerializeField, Range(0, 90), Tooltip("??????????????????????????ÖÎ???????§¹???µµ")]
        protected float m_maxGroundAngleAtWhichTheGroundIsDetectedAsGround = 81.0f; public float maxGroundAngleAtWhichTheGroundIsDetectedAsGround { get { return m_maxGroundAngleAtWhichTheGroundIsDetectedAsGround; } set { m_maxGroundAngleAtWhichTheGroundIsDetectedAsGround = value; } }
        [SerializeField, Range(0, 90), Tooltip("???????????????????????????")]
        protected float m_maxGroundAngleTheFeetsCanAdaptTo = 79.0f; public float maxGroundAngleTheFeetsCanAdaptTo { get { return m_maxGroundAngleTheFeetsCanAdaptTo; } set { m_maxGroundAngleTheFeetsCanAdaptTo = value; } }
        [SerializeField, Range(0, 0.15f), Tooltip("????????IK???????§³????????????????????IK¦Ë?¨¢?")]
        protected float m_minimumMovementThreshold = 0.003f;
        [SerializeField, Tooltip("???????????¨²?iStep???????????????????????????§³????????????????IK¦Ë?¨¢?")]
        protected bool m_accountMinimumMovementThresholdForMovingGroundObjects = true;
        [SerializeField, Range(0.0f, 1.0f), Tooltip("???????????¦Ë????????????????????????—¤????????????????")]
        protected float m_isGluedToGroundNormalizedThreshold = 0.7f;
        [SerializeField, Tooltip("????????????????????????????????—¤????????????????")]
        protected float m_isGluedToGroundDistanceThreshold = 0.055f;
        [SerializeField, Tooltip("?true???¦Ä????????????????????????????????false????????????????µµ???true???????????¨À?")]
        protected bool m_onlyAdaptRotationWhenGluedToGround = true;
        [SerializeField, Tooltip("IK_HINT_POSITION_BASED?????animator.GetIKHintPosition(..)???????????Hint¦Ë?¨¢?BONE_BASED??????¨´???????????????Hint¦Ë?¨¢????+Avatar Mask????BONE_BASED?????Unity????+Mask?Hint?????????")]
        protected IkHintComputationStrategy m_computeIkHintPositionStrategy = IkHintComputationStrategy.IK_HINT_POSITION_BASED; public IkHintComputationStrategy computeIkHintPositionStrategy { get { return m_computeIkHintPositionStrategy; } set { m_computeIkHintPositionStrategy = value; } }

        [Header("????¦Ë??????")]
        [SerializeField, Range(0, 1), Tooltip("§¹??????????")]
        protected float m_bodyPlacementWeight = 1; public float bodyPlacementWeight { get { return m_bodyPlacementWeight; } set { m_bodyPlacementWeight = value; } }
        [SerializeField, Range(1, 50), Tooltip("??????????????¦Ë?¨´????????????????????????§³????????")]
        protected float m_bodyStiffness = 8.0f;
        [SerializeField, Tooltip("??????????????????????¦Ë???????")]
        protected InterpolationMethod m_bodyPositionInterpolationMethod = InterpolationMethod.LERP;
        [SerializeField, Tooltip("????¦Ë?????????????")]
        protected float m_bodyPositionMaxCorrection = 0.7f; public float bodyPositionMaxCorrection { get { return m_bodyPositionMaxCorrection; } set { m_bodyPositionMaxCorrection = value; } }
        [SerializeField, Range(0, 0.3f), Tooltip("?????????????????????????????????????????????????????????????????????????????????????????????")]
        protected float m_bodyPositionMaxCorrectionTolerance = 0.05f;
        [SerializeField, Range(0, 1), Tooltip("??????????????????????????????????????")]
        protected float m_increaseBodyPositionMaxCorrectionWithForwardFootDistance = 0.0f;
        [SerializeField, Tooltip("???¨²???FootIK??????????????????????iStep?????????????¦Ë???????????????????[????true]")]
        protected bool m_canBodyPositionMoveHigherThanGroundedPosition = true;
        [SerializeField, Tooltip("??Up???????????¦Ë?????????????GlobalCharacterYOffset???????????IK????????????§¹???????????????????????????????ActivateCrouchSpecificBehaviour??")]
        protected float m_bodyPositionOffset = 0.0f; public float bodyPositionOffset { get { return m_bodyPositionOffset; } set { m_bodyPositionOffset = value; } }

        [Header("??????")]
        [SerializeField, Tooltip("??????????????????????")]
        protected float m_checkGroundedDistance = 0.7f; public float checkGroundedDistance { get { return m_checkGroundedDistance; } set { m_checkGroundedDistance = value; } }
        [SerializeField, Tooltip("?????????????????????")]
        protected float m_checkGroundedRadius = 0.20f; public float checkGroundedRadius { get { return m_checkGroundedRadius; } set { m_checkGroundedRadius = value; } }
        [SerializeField, Tooltip("???????????????????????????????????<0????-1???????????????????????????????????")]
        protected float m_autoUngroundUpwardsVelocity = -1; public float autoUngroundUpwardsVelocity { get { return m_autoUngroundUpwardsVelocity; } set { m_autoUngroundUpwardsVelocity = value; } }

        [Header("???????????????/??§Ò")]
        [SerializeField, Range(-100, 100), Tooltip("??Animation Rigging?????????§Ò?????????????¨°?????????????????????????")]
        protected float m_slopeBendingUpwardsStrength = 0.0f;
        [SerializeField, Range(-100, 100), Tooltip("??Animation Rigging?????????§Ò?????????????¨°??????????????????????????")]
        protected float m_slopeBendingDownwardsStrength = 0.0f;
        [SerializeField, Range(0.2f, 20.0f), Tooltip("??????????????????????????????????????????§³????????")]
        protected float m_slopeBendingTransitionStiffness = 10.0f;
        [SerializeField, Range(1, 50), Tooltip("?????????????????????????????????FixedUpdate????????50?/??????????20?????0.4??????????????¦Ë???????????????????????????")]
        protected int m_averageSlopeLeaningFixedQueueCount = 20;
        [SerializeField, Range(0, 90), Tooltip("?????????????????????????????????????")]
        protected float m_maxAbsoluteSlopeSpineBending = 90.0f;
        [SerializeField, Tooltip("?????????????????????")]
        protected SlopeLeaningType m_slopeLeaningType = SlopeLeaningType.SURFACE_ANGLE_DETECTED_BY_GROUNDED_CHECK;
        [SerializeField, Tooltip("???¨²?????????????????????????????????HandIK??????????????????????")]
        protected bool m_shouldersCounteractSpineBending = true;
        [SerializeField, Tooltip("???¨²????????5????????????????????§¹?????????")]
        protected bool m_ignoreVelocityDependency = false;
        [SerializeField]
        protected Axis m_relativeSpineRotationAxisAffectedBySlopeLeaning = Axis.X_AXIS;

        [Header("?????????§Ò")]
        [SerializeField, Range(0, 20), Tooltip("??Animation Rigging?????????§Ò?????????????¨°????????????????????????????§Ò??????????????")]
        protected float m_moveLeaningStrength = 0.0f;
        [SerializeField, Range(0, 2), Tooltip("??Animation Rigging?????????§Ò?????????????¨°?????????????????????????????MoveLeaningStrength>0.01??????????§¹??")]
        protected float m_moveLeaningKneelFactor = 0.0f;
        [SerializeField, Range(0, 40), Tooltip("??Animation Rigging?????????§Ò?????????????¨°????????????????????????????§Ò???????????§¹??")]
        protected float m_moveSpineLeaningStrength = 0.0f;
        [SerializeField, Range(1, 100), Tooltip("???????????????§Ò?????????????????????????§³????????")]
        protected float m_moveLeaningStiffness = 12.0f;
        [SerializeField, Range(0, 1), Tooltip("???????§Ò???????????????????????§Ò??")]
        protected float m_moveLeaningIsStartStopPercentage = 0.0f;
        [SerializeField, Range(1, 100), Tooltip("????????§Ò?????????????")]
        protected float m_moveLeaningIsStartStopStartDurationStrength = 20.0f;
        [SerializeField, Range(1, 100), Tooltip("????????§Ò?????????????")]
        protected float m_moveLeaningIsStartStopStopDurationStrength = 15f;
        [SerializeField, Tooltip("?????????????§Ò??????¡¤?????????[????true]")]
        protected bool m_moveLeanWhenGrounded = true;
        [SerializeField, Tooltip("???¦Ä??????????§Ò????????????§µ???[????true]")]
        protected bool m_moveLeanWhenNotGrounded = true;
        [SerializeField, Tooltip("?????????§Ò????[????false]")]
        protected bool m_flipRightMoveLean = false;
        [SerializeField, Tooltip("????????§Ò????[????false]")]
        protected bool m_flipForwardMoveLean = false;

        [Header("??????")]
        [SerializeField, Tooltip("?????????????????????????????????Up????¦Ï?????")]
        protected float m_eventCheckResetDistance = 0.05f; public float eventCheckResetDistance { get { return m_eventCheckResetDistance; } set { m_eventCheckResetDistance = value; } }
        [SerializeField, Tooltip("?????????????????")]
        protected float m_stepLength = 0.7f; public float stepLength { get { return m_stepLength; } set { m_stepLength = value; } }
        [SerializeField, Tooltip("????????????????????????")]
        protected float m_footstepEventDelay = 0.0f; public float footstepEventDelay { get { return m_footstepEventDelay; } set { m_footstepEventDelay = value; } }
        [Space]
        [SerializeField, Tooltip("????????????????")]
        protected IKResultEvent m_onFootstepLeftStart; public IKResultEvent onFootstepLeftStart { get { return m_onFootstepLeftStart; } }
        [SerializeField, Tooltip("????????????????")]
        protected IKResultEvent m_onFootstepRightStart; public IKResultEvent onFootstepRightStart { get { return m_onFootstepRightStart; } }
        [SerializeField, Tooltip("????????????????")]
        protected UnityEvent m_onFootstepLeftStop; public UnityEvent onFootstepLeftStop { get { return m_onFootstepLeftStop; } }
        [SerializeField, Tooltip("????????????????")]
        protected UnityEvent m_onFootstepRightStop; public UnityEvent onFootstepRightStop { get { return m_onFootstepRightStop; } }
        [SerializeField, Tooltip("????????????????????????????????¨¢?")]
        protected GroundedResultEvent m_onGroundedEntered; public GroundedResultEvent onGroundedEntered { get { return m_onGroundedEntered; } }
        [SerializeField, Tooltip("??????????????????????????????¨¢?")]
        protected GroundedResultEvent m_onGroundedExited; public GroundedResultEvent onGroundedExited { get { return m_onGroundedExited; } }

        [Header("????")]
        [SerializeField] protected bool m_isGrounded = false;
        [SerializeField] protected float m_currBodyPositionOffset;
        [SerializeField] protected float m_maxBodyPositionOffset;
        [SerializeField] protected float m_currIkCorrectionOffset;
        [SerializeField] protected float m_maxIkCorrectionOffset;
        [SerializeField] protected float m_upwardsVelocity;
        [SerializeField] protected float m_maxUpwardsVelocity;

        protected bool m_isWaitingForPlayingLeftFootEvent = true;
        protected bool m_isWaitingForPlayingRightFootEvent = true;
        protected Vector3 m_lastRightIKStepEventPos;
        protected Vector3 m_lastLeftIKStepEventPos;

        protected Animator m_animator;
        protected Transform m_transform; public Transform targetTransform { get { return m_transform; } set { m_transform = value; } }

        protected Vector3 m_prevTransformPosition;
        protected Vector3 m_prevBodyPosition;
        protected Vector3 m_bodyOffset; public Vector3 bodyOffset { get { return m_bodyOffset; } }
        public Vector3 fullBodyOffset { get { if (m_transform == null) return Vector3.zero; return m_globalCharacterYOffset * m_transform.up + (m_bodyOffset + m_bodyPositionOffset * m_transform.up) * m_bodyPlacementWeight * m_bodyResetLerp + m_crouchOffset; } }
        protected Vector3 m_rawbodyOffsetVec;
        protected Vector3 m_ikLeftOffset;
        protected Vector3 m_ikRightOffset;
        protected Quaternion m_ikLeftDeltaRotation;
        protected Quaternion m_ikRightDeltaRotation;

        protected Vector3 m_ikLeftOffsetSmoothDampVelocity;
        protected Vector3 m_ikRightOffsetSmoothDampVelocity;
        protected Vector3 m_ikBodyPositionSmoothDampVelocity;

        protected float m_feetResetLerp = 0;
        protected float m_bodyResetLerp = 0;

        protected Vector3 m_rawVelocityPlanarMoveLean = Vector3.zero;
        protected Vector3 m_velocityPlanarMoveLean = Vector3.zero;
        protected Vector3 m_velocityPlanarSlopeLean = Vector3.zero;

        protected Vector3 m_extrapolationLeft = Vector3.zero;
        protected Vector3 m_extrapolationRight = Vector3.zero;

        protected float m_ikFootHeightToUseLeft;
        protected float m_ikFootHeightToUseRight;
        protected float m_ikFootLengthToUseLeft;
        protected float m_ikFootLengthToUseRight;

        protected float m_currSlopeLeaning = 0.0f;
        protected Queue<float> m_averageSlopeLeaningValuesQueue = new Queue<float>();
        protected bool m_updateSlopeLeaning = true;

        protected IKResult m_resultLeft;
        protected IKResult m_resultRight;

        protected Vector3 m_resultLeftLastTransformPosition;
        protected Quaternion m_resultLeftLastTransformRotation;
        protected Vector3 m_resultRightLastTransformPosition;
        protected Quaternion m_resultRightLastTransformRotation;

        protected Vector3 m_leftHandStartPos;
        protected Vector3 m_leftShoulderStartPos;
        protected Vector3 m_rightHandStartPos;
        protected Vector3 m_rightShoulderStartPos;
        protected Vector3 m_leftHandOffsetVec; public Vector3 getLeftHandOffsetVecIncludingLeaning() { return m_leftHandOffsetVec; }
        protected Vector3 m_leftShoulderOffsetVec; public Vector3 getLeftShoulderOffsetVecIncludingLeaning() { return m_leftShoulderOffsetVec; }

        protected Vector3 m_rightHandOffsetVec; public Vector3 getRightHandOffsetVecIncludingLeaning() { return m_rightHandOffsetVec; }
        protected Vector3 m_rightShoulderOffsetVec; public Vector3 getRightShoulderOffsetVecIncludingLeaning() { return m_rightShoulderOffsetVec; }


        protected Transform m_spineTransform;
        protected Transform m_leftShoulderTransform;
        protected Transform m_rightShoulderTransform;
        protected Transform m_leftUpperLeg;
        protected Transform m_rightUpperLeg;
        protected Transform m_leftLowerLeg;
        protected Transform m_rightLowerLeg;
        protected Transform m_leftFoot;
        protected Transform m_rightFoot;
        protected Transform m_rightHandTransform;
        protected Transform m_leftHandTransform;

        protected Vector3 m_crouchOffset; public Vector3 crouchOffset { get { return m_crouchOffset; } }

        protected Vector3 m_prevIkLeft;
        protected Vector3 m_prevIkRight;

        protected Vector3 m_lastFootstepPosLeft;
        protected Vector3 m_lastFootstepPosRight;
        protected float m_elapsedFootstepLeftDistance;
        protected float m_elapsedFootstepRightDistance;
        protected bool m_lastEventFiredWasLeft = true;
        protected bool m_ignoreLastEventFiredWasLeft = true;
        protected bool m_canIgnoreLastEventFiredWasLeft = true;

        protected float m_prevIkFootHeight;
        protected float m_prevIkFootForwardBias;
        protected float m_prevIkMaxCorrection;
        protected float m_prevIkFootLength;
        protected float m_prevIkFootWidth;
        protected float m_prevBodyPositionMaxCorrection;
        protected float m_prevCheckGroundedDistance;
        protected LayerMask m_prevCollisionLayerMask;

        protected GroundedResult m_groundedResult = new GroundedResult(false, false, null, Vector3.zero, Vector3.zero, Vector3.zero); public GroundedResult getGroundedResult() { return m_groundedResult; }
        protected GroundedResult m_lastPotentiallyValidGroundedResult = new GroundedResult(false, false, null, Vector3.zero, Vector3.zero, Vector3.zero);

        protected Transform m_groundedResultLastTransform;
        protected Vector3 m_groundedResultLastTransformPosition;
        protected Quaternion m_groundedResultLastTransformRotation;

        protected ValidationType m_validationType = ValidationType.CHECK_IS_GROUNDED;

        protected Axis m_leftAxisHint;
        protected bool m_isLeftAxisHintNegative;
        protected Axis m_rightAxisHint;
        protected bool m_isRightAxisHintNegative;

        protected List<KeyValuePair<int, int>> m_deactiveOnAnimatorState = new List<KeyValuePair<int, int>>();
        protected List<KeyValuePair<int, int>> m_activateCrouchingOnAnimatorState = new List<KeyValuePair<int, int>>();

        protected Vector3 m_characterExternalMovingPlatformOffsetVec = Vector3.zero; public Vector3 characterExternalMovingPlatformOffsetVec { get { return m_characterExternalMovingPlatformOffsetVec; } set { m_characterExternalMovingPlatformOffsetVec = value; } }

        protected float m_prevFootstepEventDelay = 0;
        protected WaitForSeconds m_footstepEventWaitForSeconds;
        #endregion

        #region ??????
        public enum IkHintComputationStrategy
        {
            IK_HINT_POSITION_BASED,
            BONE_BASED,
            BONE_BASED_WITH_FEET_DIRECTION_INFLUENCE
        }

        public enum InterpolationMethod
        {
            LERP,
            SMOOTH_DAMP
        }

        public enum SlopeLeaningType
        {
            DISABLED,
            SURFACE_ANGLE_DETECTED_BY_GROUNDED_CHECK,
            AVERAGE_SURFACE_ANGLE_DETECTED_BY_FEETS,
            HEIGHT_OFFSET_DETECTED_BY_FEETS
        }

        public enum Axis
        {
            X_AXIS,
            Y_AXIS,
            Z_AXIS
        }

        public enum ValidationType
        {
            CHECK_IS_GROUNDED,
            FORCE_VALID,
            FORCE_INVALID
        }
        #endregion

        #region Get_And_Set
        public virtual InterpolationMethod getIkInterpolationMethod() { return m_ikInterpolationMethod; }
        public virtual void setIkInterpolationMethod(InterpolationMethod method) { m_ikInterpolationMethod = method; }
        public virtual InterpolationMethod getBodyPositionInterpolationMethod() { return m_bodyPositionInterpolationMethod; }
        public virtual void setBodyPositionInterpolationMethod(InterpolationMethod method) { m_bodyPositionInterpolationMethod = method; }

        public virtual void setInterpolationMethod(int method)
        {
            m_ikInterpolationMethod = (InterpolationMethod)method;
            m_bodyPositionInterpolationMethod = (InterpolationMethod)method;
        }

        public virtual float getMinimumMovementThreshold() { return m_minimumMovementThreshold; }

        public virtual void setMinimumMovementThreshold(float value)
        {
            m_minimumMovementThreshold = value;
        }

        public virtual void setBodyAndIkStiffnessAlltogether(float value)
        {
            m_ikPlacementStiffness = value;
            m_ikRotationStiffness = value;
            m_bodyStiffness = value;
        }

        public virtual void setIsGluedToGroundDistanceThreshold(float value)
        {
            m_isGluedToGroundDistanceThreshold = value;
        }

        public virtual float getIsGluedToGroundDistanceThreshold() { return m_isGluedToGroundDistanceThreshold; }

        public virtual void setAntiDownwardsIntersectionStiffness(float value)
        {
            m_antiDownwardsIntersectionStiffness = value;
        }

        public virtual float getAntiDownwardsIntersectionStiffness() { return m_antiDownwardsIntersectionStiffness; }

        public virtual void setIkRotationStiffness(float value)
        {
            m_ikRotationStiffness = value;
        }

        public virtual float getIkRotationStiffness() { return m_ikRotationStiffness; }


        public virtual void setIkPlacementStiffness(float value) => m_ikPlacementStiffness = value;

        public virtual float getIkPlacementStiffness() { return m_ikPlacementStiffness; }

        public virtual void setBodyStiffness(float value) => m_bodyStiffness = value;

        public virtual float getBodyStiffness() { return m_bodyStiffness; }

        public virtual void setActivateCrouchingBehaviour(bool isCrouching) => m_activateCrouchSpecificBehaviour = isCrouching;

        public virtual void setIsValidAndShouldCheckForGrounded(ValidationType validation) => m_validationType = validation;

        public virtual void setMoveLeaningStrength(float value) => m_moveLeaningStrength = value;

        public virtual void setMoveLeaningKneelFactor(float value) => m_moveLeaningKneelFactor = value;

        public virtual void setMoveLeaningKneelFactorWithMultiplier005(float value) => m_moveLeaningKneelFactor = value * 0.05f;

        public virtual void setSlopeBendingUpwardsStrength(float value) => m_slopeBendingUpwardsStrength = value;

        public virtual void setSlopeBendingDownwardsStrength(float value) => m_slopeBendingDownwardsStrength = value;

        public virtual void setShouldersCounteractSpineBending(bool value) => m_shouldersCounteractSpineBending = value;

        public virtual void setBodyPlacementWeight(float weight) => m_bodyPlacementWeight = weight;

        public virtual void setFootPlacementWeight(float weight) => m_ikPlacementWeight = weight;

        public virtual void setBodyPositionOffset(float offset) => m_bodyPositionOffset = offset;

        public virtual void setCanBodyPositionMoveHigherThanGroundedPosition(bool value) => m_canBodyPositionMoveHigherThanGroundedPosition = value;

        public virtual void setIKExtrapolation(float extrapolation)
        {
            m_ikUpwardsExtrapolation = extrapolation;
            m_ikDownwardsExtrapolation = extrapolation * 2.5f;
        }

        public virtual void setIKUpwardsExtrapolation(float extrapolation) => m_ikUpwardsExtrapolation = extrapolation;

        public virtual void setIKDownwardsExtrapolation(float extrapolation) => m_ikDownwardsExtrapolation = extrapolation;
        #endregion

        public virtual void tryAddToForceInvalidOnAnimatorState(AnimatorStateEntry newEntry)
        {
            foreach (var entry in m_forceInvalidOnAnimatorStates) if (entry.animatorState == newEntry.animatorState) return;
            m_forceInvalidOnAnimatorStates.Add(newEntry);

            int hash = Animator.StringToHash(newEntry.animatorState);
            foreach (var entry in m_deactiveOnAnimatorState) if (entry.Value == hash) return;
            m_deactiveOnAnimatorState.Add(new KeyValuePair<int, int>(newEntry.layer, hash));
        }

        protected virtual void Awake()
        {
            m_transform = this.transform;
            m_animator = this.GetComponent<Animator>();

            if (m_animator != null)
            {
                m_spineTransform = m_animator.GetBoneTransform(HumanBodyBones.Spine);
                m_leftShoulderTransform = m_animator.GetBoneTransform(HumanBodyBones.LeftShoulder);
                m_rightShoulderTransform = m_animator.GetBoneTransform(HumanBodyBones.RightShoulder);
                m_prevBodyPosition = m_animator.GetBoneTransform(HumanBodyBones.Hips).position;
                m_leftUpperLeg = m_animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                m_rightUpperLeg = m_animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                m_leftLowerLeg = m_animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                m_rightLowerLeg = m_animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                m_leftFoot = m_animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                m_rightFoot = m_animator.GetBoneTransform(HumanBodyBones.RightFoot);
                m_rightHandTransform = m_animator.GetBoneTransform(HumanBodyBones.RightHand);
                m_leftHandTransform = m_animator.GetBoneTransform(HumanBodyBones.LeftHand);

                findLegsForwardAxes(out m_leftAxisHint, out m_isLeftAxisHintNegative, out m_rightAxisHint, out m_isRightAxisHintNegative);
            }

            m_prevTransformPosition = m_transform.position;
            m_resultLeft = new IKResult(Vector3.zero, Vector3.zero, false, Vector3.zero, Vector3.zero, Vector3.up, null, null);
            m_resultRight = new IKResult(Vector3.zero, Vector3.zero, false, Vector3.zero, Vector3.zero, Vector3.up, null, null);

            foreach (var entry in m_forceInvalidOnAnimatorStates) m_deactiveOnAnimatorState.Add(new KeyValuePair<int, int>(entry.layer, Animator.StringToHash(entry.animatorState)));
            foreach (var entry in m_forceActivateCrouchingBehaviour) m_activateCrouchingOnAnimatorState.Add(new KeyValuePair<int, int>(entry.layer, Animator.StringToHash(entry.animatorState)));

            for (int i = 0; i < m_averageSlopeLeaningFixedQueueCount; i++) m_averageSlopeLeaningValuesQueue.Enqueue(0);

            m_footstepEventWaitForSeconds = new WaitForSeconds(m_footstepEventDelay);
            m_prevFootstepEventDelay = m_footstepEventDelay;
        }

        protected virtual void Start()
        {
            m_prevTransformPosition = m_transform.position;
            m_ikFootHeightToUseLeft = m_ikFootHeight;
            m_ikFootHeightToUseRight = m_ikFootHeight;
            m_ikFootLengthToUseLeft = m_ikFootLength;
            m_ikFootLengthToUseRight = m_ikFootLength;
        }

        public virtual void reinitialize()
        {
            Awake();
            Start();
        }

        protected virtual void FixedUpdate()
        {
            m_updateSlopeLeaning = true;
        }

        //a callback for calculating IK
        protected virtual void OnAnimatorIK(int layerIdx)
        {
            if (layerIdx != m_animatorIkPassLayerIndex) return;

            // clamping values that are not allowed to be zero or smaller zero
            if (m_ikFootHeight < 0.001f) m_ikFootHeight = 0.001f;
            if (m_ikFootLength < 0.001f) m_ikFootLength = 0.001f;
            if (m_ikFootWidth < 0.001f) m_ikFootWidth = 0.001f;

            Vector3 feetZeroPos = m_transform.position;
            isValidAndGrounded(m_groundedResult, feetZeroPos, m_transform.up, m_collisionLayerMask);

            if (m_groundedResult.isGrounded && m_groundedResult.isValid)
            {
                if (m_isGrounded == false)
                {
                    if (m_onGroundedEntered != null) m_onGroundedEntered.Invoke(m_groundedResult);
                    m_isGrounded = true;

                    m_ikLeftOffset = Vector3.Lerp(Vector3.zero, m_ikLeftOffset, m_feetResetLerp);
                    m_ikRightOffset = Vector3.Lerp(Vector3.zero, m_ikRightOffset, m_feetResetLerp);
                    m_extrapolationLeft = Vector3.Lerp(Vector3.zero, m_extrapolationLeft, m_feetResetLerp);
                    m_extrapolationRight = Vector3.Lerp(Vector3.zero, m_extrapolationRight, m_feetResetLerp);
                }

                updateIK(feetZeroPos);

                Vector3 calculatedPlanarTargetVelocity = calculatePlanarVelocity(feetZeroPos);

                if (m_ignoreVelocityDependency) m_velocityPlanarSlopeLean = m_transform.forward * 5;
                else m_velocityPlanarSlopeLean = calculatedPlanarTargetVelocity;

                if (m_moveLeanWhenGrounded)
                {
                    m_rawVelocityPlanarMoveLean = calculatedPlanarTargetVelocity;
                }
                else
                {
                    m_rawVelocityPlanarMoveLean = Vector3.zero;
                }
            }
            else
            {
                if (m_isGrounded)
                {
                    if (m_onGroundedExited != null) m_onGroundedExited.Invoke(m_lastPotentiallyValidGroundedResult);
                    m_isGrounded = false;
                    m_lastPotentiallyValidGroundedResult.init(false, false, null, Vector3.zero, Vector3.zero, Vector3.zero);
                }

                revertUpdateIK();

                if (m_moveLeanWhenNotGrounded)
                {
                    Vector3 calculatedPlanarTargetVelocity = calculatePlanarVelocity(feetZeroPos);
                    m_rawVelocityPlanarMoveLean = calculatedPlanarTargetVelocity;
                }
                else
                {
                    m_rawVelocityPlanarMoveLean = Vector3.zero;
                }
            }

            if (m_rightHandTransform)
            {
                m_rightHandStartPos = m_rightHandTransform.position + fullBodyOffset;
            }

            if (m_leftHandTransform)
            {
                m_leftHandStartPos = m_leftHandTransform.position + fullBodyOffset;
            }

            if (m_rightShoulderTransform)
            {
                m_rightShoulderStartPos = m_rightShoulderTransform.position + fullBodyOffset;
            }

            if (m_leftShoulderTransform)
            {
                m_leftShoulderStartPos = m_leftShoulderTransform.position + fullBodyOffset;
            }

            m_rightHandOffsetVec = Vector3.zero;
            m_leftHandOffsetVec = Vector3.zero;
            m_rightShoulderOffsetVec = Vector3.zero;
            m_leftShoulderOffsetVec = Vector3.zero;

            updateSlopeLeaning(m_groundedResult);
            updateLeaning(feetZeroPos);

            m_rightHandOffsetVec += fullBodyOffset;
            m_leftHandOffsetVec += fullBodyOffset;
            m_rightShoulderOffsetVec += fullBodyOffset;
            m_leftShoulderOffsetVec += fullBodyOffset;

            m_prevTransformPosition = feetZeroPos;
            m_characterExternalMovingPlatformOffsetVec = Vector3.zero;

            if (m_groundedResult.groundedTransform != null)
            {
                m_groundedResultLastTransform = m_groundedResult.groundedTransform;
                m_groundedResultLastTransformPosition = m_groundedResultLastTransform.position;
                m_groundedResultLastTransformRotation = m_groundedResultLastTransform.rotation;
            }
        }

        protected virtual void updateSlopeLeaning(GroundedResult groundedResult)
        {
            if (m_slopeLeaningType == SlopeLeaningType.DISABLED) return;

            if (m_updateSlopeLeaning)
            {
                float slopeLeaning = 0;

                if (groundedResult.isGrounded && groundedResult.isValid)
                {
                    if (m_slopeLeaningType == SlopeLeaningType.SURFACE_ANGLE_DETECTED_BY_GROUNDED_CHECK)
                    {
                        float dot = -Vector3.Dot(groundedResult.groundedNormal, m_transform.forward);

                        if (dot > 0)
                        {
                            slopeLeaning = Mathf.Clamp(dot * m_slopeBendingUpwardsStrength * m_velocityPlanarSlopeLean.magnitude, -m_maxAbsoluteSlopeSpineBending, m_maxAbsoluteSlopeSpineBending);
                        }
                        else
                        {
                            slopeLeaning = Mathf.Clamp(dot * m_slopeBendingDownwardsStrength * m_velocityPlanarSlopeLean.magnitude, -m_maxAbsoluteSlopeSpineBending, m_maxAbsoluteSlopeSpineBending);
                        }
                    }
                    else if (m_slopeLeaningType == SlopeLeaningType.HEIGHT_OFFSET_DETECTED_BY_FEETS)
                    {
                        float dot = -Vector3.Dot(groundedResult.groundedNormal, m_transform.forward);
                        float feetsHeightDiff = (m_ikLeftOffset - m_ikRightOffset).magnitude;

                        if (dot > 0)
                        {
                            slopeLeaning = Mathf.Clamp(feetsHeightDiff * m_slopeBendingUpwardsStrength * m_velocityPlanarSlopeLean.magnitude, -m_maxAbsoluteSlopeSpineBending, m_maxAbsoluteSlopeSpineBending);
                        }
                        else
                        {
                            slopeLeaning = Mathf.Clamp(-feetsHeightDiff * m_slopeBendingDownwardsStrength * m_velocityPlanarSlopeLean.magnitude, -m_maxAbsoluteSlopeSpineBending, m_maxAbsoluteSlopeSpineBending);
                        }
                    }
                    else if (m_slopeLeaningType == SlopeLeaningType.AVERAGE_SURFACE_ANGLE_DETECTED_BY_FEETS)
                    {
                        float dot = -Vector3.Dot((m_resultLeft.normal + m_resultRight.normal) * 0.5f, m_transform.forward);

                        if (dot > 0)
                        {
                            slopeLeaning = Mathf.Clamp(dot * m_slopeBendingUpwardsStrength * m_velocityPlanarSlopeLean.magnitude, -m_maxAbsoluteSlopeSpineBending, m_maxAbsoluteSlopeSpineBending);
                        }
                        else
                        {
                            slopeLeaning = Mathf.Clamp(dot * m_slopeBendingDownwardsStrength * m_velocityPlanarSlopeLean.magnitude, -m_maxAbsoluteSlopeSpineBending, m_maxAbsoluteSlopeSpineBending);
                        }
                    }
                    //else // do nothing
                }
                //else // do nothing

                m_averageSlopeLeaningValuesQueue.Dequeue();
                m_averageSlopeLeaningValuesQueue.Enqueue(slopeLeaning);

                m_updateSlopeLeaning = false;
            }

            float avgSlopeLeaning = 0.0f;

            foreach (var value in m_averageSlopeLeaningValuesQueue) avgSlopeLeaning += value;
            if (m_averageSlopeLeaningValuesQueue.Count > 0) avgSlopeLeaning /= m_averageSlopeLeaningValuesQueue.Count;

            m_currSlopeLeaning = Mathf.Lerp(m_currSlopeLeaning, avgSlopeLeaning, Time.deltaTime * m_slopeBendingTransitionStiffness);

            if (m_relativeSpineRotationAxisAffectedBySlopeLeaning == Axis.X_AXIS)
            {
                m_spineTransform.localRotation = Quaternion.Euler(m_currSlopeLeaning, 0, 0) * m_spineTransform.localRotation;

                if (m_shouldersCounteractSpineBending)
                {
                    m_animator.SetBoneLocalRotation(HumanBodyBones.LeftShoulder, Quaternion.Euler(-m_currSlopeLeaning, 0, 0) * m_leftShoulderTransform.localRotation);
                    m_animator.SetBoneLocalRotation(HumanBodyBones.RightShoulder, Quaternion.Euler(-m_currSlopeLeaning, 0, 0) * m_rightShoulderTransform.localRotation);
                }
            }
            else if (m_relativeSpineRotationAxisAffectedBySlopeLeaning == Axis.Y_AXIS)
            {
                m_spineTransform.localRotation = Quaternion.Euler(0, m_currSlopeLeaning, 0) * m_spineTransform.localRotation;

                if (m_shouldersCounteractSpineBending)
                {
                    m_animator.SetBoneLocalRotation(HumanBodyBones.LeftShoulder, Quaternion.Euler(0, -m_currSlopeLeaning, 0) * m_leftShoulderTransform.localRotation);
                    m_animator.SetBoneLocalRotation(HumanBodyBones.RightShoulder, Quaternion.Euler(0, -m_currSlopeLeaning, 0) * m_rightShoulderTransform.localRotation);
                }
            }
            else
            {
                m_spineTransform.localRotation = Quaternion.Euler(0, 0, m_currSlopeLeaning) * m_spineTransform.localRotation;

                if (m_shouldersCounteractSpineBending)
                {
                    m_animator.SetBoneLocalRotation(HumanBodyBones.LeftShoulder, Quaternion.Euler(0, 0, -m_currSlopeLeaning) * m_leftShoulderTransform.localRotation);
                    m_animator.SetBoneLocalRotation(HumanBodyBones.RightShoulder, Quaternion.Euler(0, 0, -m_currSlopeLeaning) * m_rightShoulderTransform.localRotation);
                }
            }

            m_animator.SetBoneLocalRotation(HumanBodyBones.Spine, m_spineTransform.localRotation);
        }

        protected virtual Vector3 calculatePlanarVelocity(Vector3 feetZeroPos)
        {
            if (m_moveLeaningStrength < 0.001f && m_moveSpineLeaningStrength < 0.001f && m_slopeLeaningType == SlopeLeaningType.DISABLED) return Vector3.zero;

            Vector3 velocity = Vector3.zero;
            if (Time.deltaTime > 0) velocity = (feetZeroPos - (m_prevTransformPosition + m_characterExternalMovingPlatformOffsetVec)) / Time.deltaTime;
            Vector3 velocityUp = Vector3.Project(velocity, m_transform.up);
            return velocity - velocityUp;
        }

        protected Vector3 m_moveLeanChangeVec;
        protected Vector3 m_velocityPlanarMoveLeanChange;

        protected virtual void updateLeaning(Vector3 feetZeroPos)
        {
            if (m_moveLeaningStrength < 0.001f && m_moveSpineLeaningStrength < 0.001f) return;

            Vector3 rotationVec = m_animator.bodyPosition - feetZeroPos;

            m_velocityPlanarMoveLean = Vector3.Lerp(m_velocityPlanarMoveLean, m_rawVelocityPlanarMoveLean, Time.deltaTime * m_moveLeaningStiffness);

            Vector3 velMoveLeanChange = m_rawVelocityPlanarMoveLean - m_velocityPlanarMoveLeanChange;

            if (Vector3.Dot(velMoveLeanChange.normalized, m_rawVelocityPlanarMoveLean.normalized) < 0)
            {
                m_velocityPlanarMoveLeanChange = Vector3.Lerp(m_velocityPlanarMoveLeanChange, m_rawVelocityPlanarMoveLean, Time.deltaTime * 100.0f / Mathf.Max(m_moveLeaningIsStartStopStopDurationStrength, 1));
            }
            else
            {
                m_velocityPlanarMoveLeanChange = Vector3.Lerp(m_velocityPlanarMoveLeanChange, m_rawVelocityPlanarMoveLean, Time.deltaTime * 100.0f / Mathf.Max(m_moveLeaningIsStartStopStartDurationStrength, 1));
            }

            velMoveLeanChange = m_rawVelocityPlanarMoveLean - m_velocityPlanarMoveLeanChange;
            m_moveLeanChangeVec = Vector3.Lerp(m_moveLeanChangeVec, velMoveLeanChange, Time.deltaTime * 10.0f);

            Vector3 leaningVec = Vector3.Lerp(m_velocityPlanarMoveLean, m_moveLeanChangeVec, m_moveLeaningIsStartStopPercentage);


            Vector3 rightLeanVec = Vector3.Project(leaningVec, m_transform.right);
            Vector3 forwardLeanVec = Vector3.Project(leaningVec, m_transform.forward);

            float signRight = 1;
            float signForward = 1;

            if (Vector3.Dot(rightLeanVec, m_transform.right) > 0) signRight = -1;
            if (Vector3.Dot(forwardLeanVec, m_transform.forward) < 0) signForward = -1;

            if (m_flipForwardMoveLean) signForward *= -1;
            if (m_flipRightMoveLean) signRight *= -1;


            // rotation spine
            if (m_moveSpineLeaningStrength >= 0.001f)
            {
                Quaternion rotRightAxisSpine = Quaternion.AngleAxis(forwardLeanVec.magnitude * signForward * m_moveSpineLeaningStrength, m_transform.right);
                Quaternion rotForwardAxisSpine = Quaternion.AngleAxis(rightLeanVec.magnitude * signRight * m_moveSpineLeaningStrength, m_transform.forward);
                Quaternion worldDeltaRotSpine = rotForwardAxisSpine * rotRightAxisSpine;

                m_spineTransform.rotation = worldDeltaRotSpine * m_spineTransform.rotation;
                m_animator.SetBoneLocalRotation(HumanBodyBones.Spine, m_spineTransform.localRotation);
            }


            // rotating full body
            if (m_moveLeaningStrength < 0.001f) return;

            Quaternion rotRightAxis = Quaternion.AngleAxis(forwardLeanVec.magnitude * signForward * m_moveLeaningStrength, m_transform.right);
            Quaternion rotForwardAxis = Quaternion.AngleAxis(rightLeanVec.magnitude * signRight * m_moveLeaningStrength, m_transform.forward);
            Quaternion fullRot = rotForwardAxis * rotRightAxis;

            Vector3 rotationVecRotated = fullRot * rotationVec;
            Vector3 kneelOffset = Mathf.Min(leaningVec.magnitude * m_moveLeaningKneelFactor * 0.25f, 1) * rotationVecRotated;
            m_animator.bodyPosition = feetZeroPos + rotationVecRotated - kneelOffset;
            m_animator.bodyRotation = fullRot * m_animator.bodyRotation;

            // leaning support for hand offsets
            if (m_rightHandTransform)
            {
                Vector3 rotationVecRightHand = m_rightHandStartPos - feetZeroPos;
                Vector3 rotationVecRightHandRotated = fullRot * rotationVecRightHand;
                m_rightHandOffsetVec += rotationVecRightHandRotated - rotationVecRightHand - kneelOffset;
            }

            if (m_leftHandTransform)
            {
                Vector3 rotationVecLeftHand = m_leftHandStartPos - feetZeroPos;
                Vector3 rotationVecLeftHandRotated = fullRot * rotationVecLeftHand;
                m_leftHandOffsetVec += rotationVecLeftHandRotated - rotationVecLeftHand - kneelOffset;
            }

            if (m_rightShoulderTransform)
            {
                Vector3 rotationVecRightShoulder = m_rightShoulderStartPos - feetZeroPos;
                Vector3 rotationVecRightShoulderRotated = fullRot * rotationVecRightShoulder;
                m_rightShoulderOffsetVec += rotationVecRightShoulderRotated - rotationVecRightShoulder - kneelOffset;
            }

            if (m_leftShoulderTransform)
            {
                Vector3 rotationVecLeftShoulder = m_leftShoulderStartPos - feetZeroPos;
                Vector3 rotationVecLeftShoulderRotated = fullRot * rotationVecLeftShoulder;
                m_leftShoulderOffsetVec += rotationVecLeftShoulderRotated - rotationVecLeftShoulder - kneelOffset;
            }

            // fix hints
            if (m_moveLeaningKneelFactor < 0.001f)
            {
                // fix simple
                Vector3 diffVecLeft = m_animator.GetIKHintPosition(AvatarIKHint.LeftKnee) - feetZeroPos;
                Vector3 diffVecRight = m_animator.GetIKHintPosition(AvatarIKHint.RightKnee) - feetZeroPos;

                m_animator.SetIKHintPosition(AvatarIKHint.LeftKnee, feetZeroPos + fullRot * diffVecLeft);
                m_animator.SetIKHintPosition(AvatarIKHint.RightKnee, feetZeroPos + fullRot * diffVecRight);
            }
            else
            {
                // fix advanced
                Vector3 ikLeft = m_animator.GetIKPosition(AvatarIKGoal.LeftFoot);
                Vector3 ikRight = m_animator.GetIKPosition(AvatarIKGoal.RightFoot);
                Vector3 leftHintPos = m_animator.GetIKHintPosition(AvatarIKHint.LeftKnee);
                Vector3 rightHintPos = m_animator.GetIKHintPosition(AvatarIKHint.RightKnee);
                Vector3 leftUpperLegPos = m_leftUpperLeg.position;
                Vector3 rightUpperLegPos = m_rightUpperLeg.position;

                Vector3 ikLeftToBodyPosOriginalVec = leftUpperLegPos - ikLeft;
                Vector3 ikRightToBodyPosOriginalVec = rightUpperLegPos - ikRight;
                Vector3 ikLeftIkHintOriginalVec = leftHintPos - ikLeft;
                Vector3 ikRightIkHintOriginalVec = rightHintPos - ikRight;

                float lowerLeft = ikLeftIkHintOriginalVec.magnitude;
                float upperLeft = (leftHintPos - leftUpperLegPos).magnitude;
                float lowerRight = ikRightIkHintOriginalVec.magnitude;
                float upperRight = (rightHintPos - rightUpperLegPos).magnitude;

                leftUpperLegPos = ikLeft + fullRot * ikLeftToBodyPosOriginalVec;
                rightUpperLegPos = ikRight + fullRot * ikRightToBodyPosOriginalVec;
                leftHintPos = ikLeft + fullRot * ikLeftIkHintOriginalVec;
                rightHintPos = ikRight + fullRot * ikRightIkHintOriginalVec;

                ikLeftToBodyPosOriginalVec = leftUpperLegPos - ikLeft;
                ikRightToBodyPosOriginalVec = rightUpperLegPos - ikRight;
                ikLeftIkHintOriginalVec = leftHintPos - ikLeft;
                ikRightIkHintOriginalVec = rightHintPos - ikRight;

                Vector3 leftHintDirVec = ikLeftIkHintOriginalVec - Vector3.Project(ikLeftIkHintOriginalVec, ikLeftToBodyPosOriginalVec.normalized);
                Vector3 rightHintDirVec = ikRightIkHintOriginalVec - Vector3.Project(ikRightIkHintOriginalVec, ikRightToBodyPosOriginalVec.normalized);

                Vector3 leftHintFinalPos = calculateHintPos(leftUpperLegPos - kneelOffset, ikLeft, lowerLeft, upperLeft, ikLeftToBodyPosOriginalVec, leftHintDirVec);
                Vector3 rightHintFinalPos = calculateHintPos(rightUpperLegPos - kneelOffset, ikRight, lowerRight, upperRight, ikRightToBodyPosOriginalVec, rightHintDirVec);

                m_animator.SetIKHintPosition(AvatarIKHint.LeftKnee, leftHintFinalPos);
                m_animator.SetIKHintPosition(AvatarIKHint.RightKnee, rightHintFinalPos);
            }
        }

        protected virtual bool wasGroundMovingForGrounded()
        {
            if (m_groundedResult.groundedTransform != m_groundedResultLastTransform) return true;
            if (m_groundedResult.groundedTransform == null) return false;
            float deltaPos = (m_groundedResult.groundedTransform.position - m_groundedResultLastTransformPosition).magnitude;
            if (deltaPos > Mathf.Epsilon) return true;
            float deltaAngle = Quaternion.Angle(m_groundedResultLastTransformRotation, m_groundedResult.groundedTransform.rotation);
            if (deltaAngle > Mathf.Epsilon) return true;
            return false;
        }

        protected virtual bool wasGroundMovingForIkLeft()
        {
            if (m_resultLeft.primaryHitTransform == null) return false;
            float deltaPos = (m_resultLeft.primaryHitTransform.position - m_resultLeftLastTransformPosition).magnitude;
            if (deltaPos > Mathf.Epsilon) return true;
            float deltaAngle = Quaternion.Angle(m_resultLeftLastTransformRotation, m_resultLeft.primaryHitTransform.rotation);
            if (deltaAngle > Mathf.Epsilon) return true;
            return false;
        }

        protected virtual bool wasGroundMovingForIkRight()
        {
            if (m_resultRight.primaryHitTransform == null) return false;
            float deltaPos = (m_resultRight.primaryHitTransform.position - m_resultRightLastTransformPosition).magnitude;
            if (deltaPos > Mathf.Epsilon) return true;
            float deltaAngle = Quaternion.Angle(m_resultRightLastTransformRotation, m_resultRight.primaryHitTransform.rotation);
            if (deltaAngle > Mathf.Epsilon) return true;
            return false;
        }

        protected void findLegsForwardAxes(out Axis leftLegAxis, out bool isNegativeLeftLegAxis, out Axis rightLegAxis, out bool isNegativeRightLegAxis)
        {
            Transform rightUpperLeg = m_animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            Transform leftUpperLeg = m_animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);

            Vector3 upVec = m_animator.GetBoneTransform(HumanBodyBones.Head).position - m_animator.GetBoneTransform(HumanBodyBones.Hips).position;
            Vector3 rightVec = rightUpperLeg.position - leftUpperLeg.position;
            upVec.Normalize();
            rightVec.Normalize();
            Vector3 forwardVec = Vector3.Cross(rightVec, upVec).normalized;

            // left
            float dotX = Vector3.Dot(forwardVec, leftUpperLeg.right);
            float dotY = Vector3.Dot(forwardVec, leftUpperLeg.up);
            float dotZ = Vector3.Dot(forwardVec, leftUpperLeg.forward);

            leftLegAxis = Axis.Z_AXIS;
            isNegativeLeftLegAxis = false;

            if (Mathf.Abs(dotX) > Mathf.Abs(dotY) && Mathf.Abs(dotX) > Mathf.Abs(dotZ))
            {
                leftLegAxis = Axis.X_AXIS;
                if (dotX < 0) isNegativeLeftLegAxis = true;
            }
            else if (Mathf.Abs(dotY) > Mathf.Abs(dotX) && Mathf.Abs(dotY) > Mathf.Abs(dotZ))
            {
                leftLegAxis = Axis.Y_AXIS;
                if (dotY < 0) isNegativeLeftLegAxis = true;
            }
            else if (dotZ < 0)
            {
                isNegativeLeftLegAxis = true;
            }

            // right
            dotX = Vector3.Dot(forwardVec, rightUpperLeg.right);
            dotY = Vector3.Dot(forwardVec, rightUpperLeg.up);
            dotZ = Vector3.Dot(forwardVec, rightUpperLeg.forward);

            rightLegAxis = Axis.Z_AXIS;
            isNegativeRightLegAxis = false;

            if (Mathf.Abs(dotX) > Mathf.Abs(dotY) && Mathf.Abs(dotX) > Mathf.Abs(dotZ))
            {
                rightLegAxis = Axis.X_AXIS;
                if (dotX < 0) isNegativeRightLegAxis = true;
            }
            else if (Mathf.Abs(dotY) > Mathf.Abs(dotX) && Mathf.Abs(dotY) > Mathf.Abs(dotZ))
            {
                rightLegAxis = Axis.Y_AXIS;
                if (dotY < 0) isNegativeRightLegAxis = true;
            }
            else if (dotZ < 0)
            {
                isNegativeRightLegAxis = true;
            }
        }

        protected virtual void updateIK(Vector3 feetZeroPos)
        {
            m_feetResetLerp = Mathf.Lerp(m_feetResetLerp, 1, Time.deltaTime * m_ikPlacementStiffness * m_resetToDefaultValuesSpeed);
            m_bodyResetLerp = Mathf.Lerp(m_bodyResetLerp, 1, Time.deltaTime * m_bodyStiffness * m_resetToDefaultValuesSpeed);

            Vector3 bodyPosition = m_animator.bodyPosition;

            Vector3 ikLeft = m_animator.GetIKPosition(AvatarIKGoal.LeftFoot);
            Vector3 ikRight = m_animator.GetIKPosition(AvatarIKGoal.RightFoot);

            // calculate params for hint pos
            Vector3 leftHintPos = m_leftLowerLeg.position;
            Vector3 rightHintPos = m_rightLowerLeg.position;
            if (m_computeIkHintPositionStrategy == IkHintComputationStrategy.IK_HINT_POSITION_BASED)
            {
                leftHintPos = m_animator.GetIKHintPosition(AvatarIKHint.LeftKnee);
                rightHintPos = m_animator.GetIKHintPosition(AvatarIKHint.RightKnee);
            }

            Vector3 leftUpperLegPos = m_leftUpperLeg.position;
            Vector3 rightUpperLegPos = m_rightUpperLeg.position;

            Vector3 ikLeftToBodyPosOriginalVec = leftUpperLegPos - ikLeft;
            Vector3 ikRightToBodyPosOriginalVec = rightUpperLegPos - ikRight;
            Vector3 ikLeftIkHintOriginalVec = leftHintPos - ikLeft;
            Vector3 ikRightIkHintOriginalVec = rightHintPos - ikRight;
            Vector3 leftHintDirVec = ikLeftIkHintOriginalVec - Vector3.Project(ikLeftIkHintOriginalVec, ikLeftToBodyPosOriginalVec.normalized);
            Vector3 rightHintDirVec = ikRightIkHintOriginalVec - Vector3.Project(ikRightIkHintOriginalVec, ikRightToBodyPosOriginalVec.normalized);

            float lowerLeft = ikLeftIkHintOriginalVec.magnitude;
            float upperLeft = (leftHintPos - leftUpperLegPos).magnitude;
            float lowerRight = ikRightIkHintOriginalVec.magnitude;
            float upperRight = (rightHintPos - rightUpperLegPos).magnitude;

            if (m_computeIkHintPositionStrategy == IkHintComputationStrategy.BONE_BASED)
            {
                if (m_leftAxisHint == Axis.X_AXIS) leftHintDirVec = m_leftLowerLeg.right * lowerLeft + m_leftUpperLeg.right * upperLeft;
                else if (m_leftAxisHint == Axis.Y_AXIS) leftHintDirVec = m_leftLowerLeg.up * lowerLeft + m_leftUpperLeg.up * upperLeft;
                else leftHintDirVec = m_leftLowerLeg.forward * lowerLeft + m_leftUpperLeg.forward * upperLeft;
                if (m_isLeftAxisHintNegative) leftHintDirVec *= -1;

                if (m_rightAxisHint == Axis.X_AXIS) rightHintDirVec = m_rightLowerLeg.right * lowerRight + m_rightUpperLeg.right * upperRight;
                else if (m_rightAxisHint == Axis.Y_AXIS) rightHintDirVec = m_rightLowerLeg.up * lowerRight + m_rightUpperLeg.up * upperRight;
                else rightHintDirVec = m_rightLowerLeg.forward * lowerRight + m_rightUpperLeg.forward * upperRight;
                if (m_isRightAxisHintNegative) rightHintDirVec *= -1;
            }
            else if (m_computeIkHintPositionStrategy == IkHintComputationStrategy.BONE_BASED_WITH_FEET_DIRECTION_INFLUENCE)
            {
                if (m_leftAxisHint == Axis.X_AXIS) leftHintDirVec = m_leftLowerLeg.right * lowerLeft + m_leftUpperLeg.right * upperLeft + m_leftFoot.right * lowerLeft;
                else if (m_leftAxisHint == Axis.Y_AXIS) leftHintDirVec = m_leftLowerLeg.up * lowerLeft + m_leftUpperLeg.up * upperLeft + m_leftFoot.up * lowerLeft;
                else leftHintDirVec = m_leftLowerLeg.forward * lowerLeft + m_leftUpperLeg.forward * upperLeft + m_leftFoot.forward * lowerLeft;
                if (m_isLeftAxisHintNegative) leftHintDirVec *= -1;

                if (m_rightAxisHint == Axis.X_AXIS) rightHintDirVec = m_rightLowerLeg.right * lowerRight + m_rightUpperLeg.right * upperRight + m_rightFoot.right * lowerRight;
                else if (m_rightAxisHint == Axis.Y_AXIS) rightHintDirVec = m_rightLowerLeg.up * lowerRight + m_rightUpperLeg.up * upperRight + m_rightFoot.up * lowerRight;
                else rightHintDirVec = m_rightLowerLeg.forward * lowerRight + m_rightUpperLeg.forward * upperRight + m_rightFoot.forward * lowerRight;
                if (m_isRightAxisHintNegative) rightHintDirVec *= -1;
            }

            // apply global offset
            Vector3 globalCharOffsetVec = m_globalCharacterYOffset * m_transform.up;
            if (m_globalCharacterYOffset > 0 || m_globalCharacterYOffset < 0)
            {
                bodyPosition += globalCharOffsetVec;
                ikLeft += globalCharOffsetVec;
                ikRight += globalCharOffsetVec;
                leftUpperLegPos += globalCharOffsetVec;
                rightUpperLegPos += globalCharOffsetVec;

                if (m_applyGlobalCharacterYOffsetToOtherIKsToo)
                {
                    m_animator.SetIKPosition(AvatarIKGoal.LeftHand, m_animator.GetIKPosition(AvatarIKGoal.LeftHand) + globalCharOffsetVec);
                    m_animator.SetIKPosition(AvatarIKGoal.RightHand, m_animator.GetIKPosition(AvatarIKGoal.RightHand) + globalCharOffsetVec);
                    m_animator.SetIKHintPosition(AvatarIKHint.LeftElbow, m_animator.GetIKHintPosition(AvatarIKHint.LeftElbow) + globalCharOffsetVec);
                    m_animator.SetIKHintPosition(AvatarIKHint.RightElbow, m_animator.GetIKHintPosition(AvatarIKHint.RightElbow) + globalCharOffsetVec);
                }
            }

            Vector3 ikLeftMovementDirection = ikLeft - (m_prevIkLeft + m_characterExternalMovingPlatformOffsetVec);
            Vector3 ikRightMovementDirection = ikRight - (m_prevIkRight + m_characterExternalMovingPlatformOffsetVec);
            float ikLeftMovementDistance = ikLeftMovementDirection.magnitude;
            float ikRightMovementDistance = ikRightMovementDirection.magnitude;

            Quaternion currRotLeft = m_animator.GetIKRotation(AvatarIKGoal.LeftFoot);
            Quaternion currRotRight = m_animator.GetIKRotation(AvatarIKGoal.RightFoot);

            // foot height / length automatic improvements
            Vector3 transformMovementVec = m_transform.position - (m_prevTransformPosition + m_characterExternalMovingPlatformOffsetVec);
            Vector3 transformMovementVerticalVec = Vector3.Project(transformMovementVec, m_transform.up);

            Vector3 leftFootForwardVec = currRotLeft * Vector3.forward;
            Vector3 rightFootForwardVec = currRotRight * Vector3.forward;

            float dotIsMovingUpwards = Vector3.Dot(transformMovementVerticalVec.normalized, m_transform.up);
            bool isMovingUpwards = dotIsMovingUpwards >= 0;
            if (isMovingUpwards == false)
            {
                float footForwardOffset = (m_ikFootForwardBias + m_ikFootLength * 0.5f) * m_automaticFootRotationBasedHeightAdaption;
                Vector3 lv = Vector3.Project(leftFootForwardVec * footForwardOffset, m_transform.up);
                Vector3 rv = Vector3.Project(rightFootForwardVec * footForwardOffset, m_transform.up);
                float l = 1.0f;
                float r = 1.0f;
                if (Vector3.Dot(lv.normalized, m_transform.up) >= 0) l = 0.0f;
                if (Vector3.Dot(rv.normalized, m_transform.up) >= 0) r = 0.0f;
                m_ikFootHeightToUseLeft = m_ikFootHeight + l * lv.magnitude;
                m_ikFootHeightToUseRight = m_ikFootHeight + r * rv.magnitude;

                Vector3 lf = Vector3.Project(leftFootForwardVec * m_ikFootLength, m_transform.forward);
                Vector3 rf = Vector3.Project(rightFootForwardVec * m_ikFootLength, m_transform.forward);
                m_ikFootLengthToUseLeft = Mathf.Max(lf.magnitude, m_ikFootHeight);
                m_ikFootLengthToUseRight = Mathf.Max(rf.magnitude, m_ikFootHeight);
            }
            else
            {
                m_ikFootHeightToUseLeft = m_ikFootHeight;
                m_ikFootHeightToUseRight = m_ikFootHeight;
                m_ikFootLengthToUseLeft = m_ikFootLength;
                m_ikFootLengthToUseRight = m_ikFootLength;
            }

            Vector3 ikPosFromOriginLeft = ikLeft - feetZeroPos;
            Vector3 projOnRayDirVecLeft = Vector3.Project(ikPosFromOriginLeft, -m_transform.up);
            Vector3 ikBottomPointLeft = ikLeft - projOnRayDirVecLeft;

            Vector3 ikPosFromOriginRight = ikRight - feetZeroPos;
            Vector3 projOnRayDirVecRight = Vector3.Project(ikPosFromOriginRight, -m_transform.up);
            Vector3 ikBottomPointRight = ikRight - projOnRayDirVecRight;

            float legsPlanarForwardDist = (Vector3.Project(ikBottomPointRight, m_transform.forward) - Vector3.Project(ikBottomPointLeft, m_transform.forward)).magnitude * m_increaseBodyPositionMaxCorrectionWithForwardFootDistance * 0.5f;
            float maxBodyPositionCorrectionToUse = m_bodyPositionMaxCorrection + legsPlanarForwardDist;
            float raycastFeetDistance = Mathf.Max(maxBodyPositionCorrectionToUse, m_checkGroundedDistance + legsPlanarForwardDist);

            // fixing stuttering on edge-case where body position is about the same distance away from the ground as defined by m_bodyPositionMaxCorrection
            float rawbodyoffsetmagnitude = m_rawbodyOffsetVec.magnitude;
            if (rawbodyoffsetmagnitude < 0.01f)
            {
                float toleranceToSubtract = m_bodyPositionMaxCorrectionTolerance * m_bodyPositionMaxCorrection;
                maxBodyPositionCorrectionToUse -= toleranceToSubtract;
                raycastFeetDistance -= toleranceToSubtract;
            }

            bool forceUpdateLeft = false;
            bool forceUpdateRight = false;

            if (m_accountMinimumMovementThresholdForMovingGroundObjects)
            {
                float diffToRawOffset = (m_rawbodyOffsetVec - m_bodyOffset).magnitude;
                bool forceupdateGeneral = wasGroundMovingForGrounded() || (diffToRawOffset > 0.001f && rawbodyoffsetmagnitude > 0.001f);
                forceUpdateLeft = forceupdateGeneral || wasGroundMovingForIkLeft();
                forceUpdateRight = forceupdateGeneral || wasGroundMovingForIkRight();
            }

            if (Mathf.Abs(m_ikFootHeight - m_prevIkFootHeight) > Mathf.Epsilon ||
                Mathf.Abs(m_ikMaxCorrection - m_prevIkMaxCorrection) > Mathf.Epsilon ||
                Mathf.Abs(m_ikFootForwardBias - m_prevIkFootForwardBias) > Mathf.Epsilon ||
                Mathf.Abs(m_ikFootLength - m_prevIkFootLength) > Mathf.Epsilon ||
                Mathf.Abs(m_ikFootWidth - m_prevIkFootWidth) > Mathf.Epsilon ||
                Mathf.Abs(m_bodyPositionMaxCorrection - m_prevBodyPositionMaxCorrection) > Mathf.Epsilon ||
                Mathf.Abs(m_checkGroundedDistance - m_prevCheckGroundedDistance) > Mathf.Epsilon ||
                m_collisionLayerMask.value != m_prevCollisionLayerMask.value)
            {
                forceUpdateLeft = true;
                forceUpdateRight = true;

                m_prevIkFootHeight = m_ikFootHeight;
                m_prevIkMaxCorrection = m_ikMaxCorrection;
                m_prevIkFootForwardBias = m_ikFootForwardBias;
                m_prevIkFootLength = m_ikFootLength;
                m_prevIkFootWidth = m_ikFootWidth;
                m_prevBodyPositionMaxCorrection = m_bodyPositionMaxCorrection;
                m_prevCheckGroundedDistance = m_checkGroundedDistance;
                m_prevCollisionLayerMask.value = m_collisionLayerMask.value;
            }

            if (ikLeftMovementDistance > m_minimumMovementThreshold || forceUpdateLeft)
            {
                m_prevIkLeft = ikLeft;
                findNewIKPos(m_resultLeft, ikLeft, ikBottomPointLeft, m_ikFootHeightToUseLeft, m_ikFootForwardBias, m_transform.forward, m_transform.rotation, feetZeroPos, -m_transform.up, m_ikMaxCorrection, m_ikCorrectionRaycastMargin, maxBodyPositionCorrectionToUse, raycastFeetDistance, m_ikFootLengthToUseLeft, m_ikFootWidth, m_collisionLayerMask);

                if (m_resultLeft.primaryHitTransform != null)
                {
                    m_resultLeftLastTransformPosition = m_resultLeft.primaryHitTransform.position;
                    m_resultLeftLastTransformRotation = m_resultLeft.primaryHitTransform.rotation;
                }
            }

            if (ikRightMovementDistance > m_minimumMovementThreshold || forceUpdateRight)
            {
                m_prevIkRight = ikRight;
                findNewIKPos(m_resultRight, ikRight, ikBottomPointRight, m_ikFootHeightToUseRight, m_ikFootForwardBias, m_transform.forward, m_transform.rotation, feetZeroPos, -m_transform.up, m_ikMaxCorrection, m_ikCorrectionRaycastMargin, maxBodyPositionCorrectionToUse, raycastFeetDistance, m_ikFootLengthToUseRight, m_ikFootWidth, m_collisionLayerMask);

                if (m_resultRight.primaryHitTransform != null)
                {
                    m_resultRightLastTransformPosition = m_resultRight.primaryHitTransform.position;
                    m_resultRightLastTransformRotation = m_resultRight.primaryHitTransform.rotation;
                }
            }

            // handling edge-case when one leg has no detection found and the other has
            if (m_resultLeft.primaryHitTransform == null && m_resultRight.primaryHitTransform != null)
            {
                Vector3 rightOffsetVec = Vector3.Project(m_resultRight.surfacePoint - feetZeroPos, m_transform.up);
                if (Vector3.Dot(rightOffsetVec.normalized, m_transform.up) < 0) m_resultLeft.init(ikLeft, ikLeft + rightOffsetVec, false, ikBottomPointLeft + rightOffsetVec, ikBottomPointLeft + rightOffsetVec, m_transform.up, null, null);
            }
            else if (m_resultLeft.primaryHitTransform != null && m_resultRight.primaryHitTransform == null)
            {
                Vector3 leftOffsetVec = Vector3.Project(m_resultLeft.surfacePoint - feetZeroPos, m_transform.up);
                if (Vector3.Dot(leftOffsetVec.normalized, m_transform.up) < 0) m_resultRight.init(ikRight, ikRight + leftOffsetVec, false, ikBottomPointRight + leftOffsetVec, ikBottomPointRight + leftOffsetVec, m_transform.up, null, null);
            }

            // calculate body offset vector
            Vector3 leftRightBottomDiffVec = m_resultRight.ikPos - m_resultLeft.ikPos;
            Vector3 leftRightBottomDiffProjVec = Vector3.Project(leftRightBottomDiffVec, m_transform.up);

            Vector3 leftBottomVec = m_resultLeft.surfacePoint - feetZeroPos;
            Vector3 leftBottomProjVec = Vector3.Project(leftBottomVec, m_transform.up);

            Vector3 rightBottomVec = m_resultRight.surfacePoint - feetZeroPos;
            Vector3 rightBottomProjVec = Vector3.Project(rightBottomVec, m_transform.up);

            if (leftRightBottomDiffProjVec.magnitude > maxBodyPositionCorrectionToUse)
            {
                if (Vector3.Dot(rightBottomProjVec.normalized, m_transform.up) < 0)
                {
                    m_resultRight.init(ikRight, ikRight, false, ikBottomPointRight, ikBottomPointRight, m_transform.up, null, null);
                    rightBottomProjVec = Vector3.zero;
                }
                else
                {
                    m_resultLeft.init(ikLeft, ikLeft, false, ikBottomPointLeft, ikBottomPointLeft, m_transform.up, null, null);
                    leftBottomProjVec = Vector3.zero;
                }
            }

            m_rawbodyOffsetVec = Vector3.zero;
            Vector3 ikLeftOffsetVec = Vector3.zero;
            Vector3 ikRightOffsetVec = Vector3.zero;

            if (Vector3.Dot(leftBottomProjVec.normalized, m_transform.up) < 0)
            {
                ikLeftOffsetVec = leftBottomProjVec;

                if (Vector3.Dot(rightBottomProjVec.normalized, m_transform.up) < 0)
                {
                    ikRightOffsetVec = rightBottomProjVec;

                    if (rightBottomProjVec.magnitude > leftBottomProjVec.magnitude)
                    {
                        m_rawbodyOffsetVec = rightBottomProjVec;
                    }
                    else
                    {
                        m_rawbodyOffsetVec = leftBottomProjVec;
                    }
                }
                else
                {
                    m_rawbodyOffsetVec = leftBottomProjVec;
                }
            }
            else if (Vector3.Dot(rightBottomProjVec.normalized, m_transform.up) < 0)
            {
                ikRightOffsetVec = rightBottomProjVec;
                m_rawbodyOffsetVec = rightBottomProjVec;
            }
            else if (m_canBodyPositionMoveHigherThanGroundedPosition)
            {
                if (rightBottomProjVec.magnitude < leftBottomProjVec.magnitude)
                {
                    m_rawbodyOffsetVec = rightBottomProjVec;
                }
                else
                {
                    m_rawbodyOffsetVec = leftBottomProjVec;
                }

                // the ik point is not allowed to be lower than the original ik
                Vector3 correctedIkPos = ikLeft + m_rawbodyOffsetVec;
                Vector3 distVec = m_resultLeft.gluedIKPos - correctedIkPos;
                if (Vector3.Dot(distVec.normalized, -m_transform.up) > 0)
                {
                    m_resultLeft.ikPos = correctedIkPos;
                    m_resultLeft.isGlued = false;
                }

                correctedIkPos = ikRight + m_rawbodyOffsetVec;
                distVec = m_resultRight.gluedIKPos - correctedIkPos;
                if (Vector3.Dot(distVec.normalized, -m_transform.up) > 0)
                {
                    m_resultRight.ikPos = correctedIkPos;
                    m_resultRight.isGlued = false;
                }
            }

            if (m_bodyPositionInterpolationMethod == InterpolationMethod.LERP) m_bodyOffset = Vector3.Lerp(m_bodyOffset, m_rawbodyOffsetVec, Time.deltaTime * m_bodyStiffness);
            else m_bodyOffset = Vector3.SmoothDamp(m_bodyOffset, m_rawbodyOffsetVec, ref m_ikBodyPositionSmoothDampVelocity, 1.0f / m_bodyStiffness);
            m_animator.bodyPosition = bodyPosition + (m_bodyOffset + m_bodyPositionOffset * m_transform.up) * m_bodyPlacementWeight * m_bodyResetLerp;

            // set debug params
            m_currBodyPositionOffset = m_bodyOffset.magnitude;
            m_maxBodyPositionOffset = Mathf.Max(m_maxBodyPositionOffset, m_currBodyPositionOffset);

            // calculate ik positions
            // since the findNewIKPos function clamps the positions to not be lower than it's original IK, in the case that the ik algorithm
            // moves the bodyPosition downwards (can't happen on flat surfaces) we want to set the IK position downwards with the exact same value.
            // this makes the animations not being glued to the ground when the feet basically moves up + moves the feet downwards when the body position
            // is moved downwards as well. However, this is not moved by the same body offset vector, but by the respective feet downward vectors that may
            // or may not affect the body position, depending on the above case handling.
            Vector3 ikLeftTargetPos = m_resultLeft.ikPos + ikLeftOffsetVec * m_bodyPlacementWeight;
            Vector3 ikRightTargetPos = m_resultRight.ikPos + ikRightOffsetVec * m_bodyPlacementWeight;

            // fix so that the new ikTargetPos doesn't get lower than the lowest allowed (glued) position.
            Vector3 distVecLeft = ikLeftTargetPos - m_resultLeft.gluedIKPos;
            Vector3 distVecRight = ikRightTargetPos - m_resultRight.gluedIKPos;

            if (Vector3.Dot(distVecLeft.normalized, -m_transform.up) > 0)
            {
                ikLeftTargetPos = m_resultLeft.gluedIKPos;
                m_resultLeft.isGlued = true;
                m_resultLeft.ikPos = ikLeftTargetPos;
            }

            if (Vector3.Dot(distVecRight.normalized, -m_transform.up) > 0)
            {
                ikRightTargetPos = m_resultRight.gluedIKPos;
                m_resultRight.isGlued = true;
                m_resultRight.ikPos = ikRightTargetPos;
            }

            debugDrawPoint(ikLeftTargetPos, Color.magenta);
            debugDrawPoint(ikRightTargetPos, Color.magenta);

            Vector3 ikLeftOffset = ikLeftTargetPos - ikLeft;
            Vector3 ikRightOffset = ikRightTargetPos - ikRight;

            // extrapolation
            Vector3 leftOffsetDiff = ikLeftOffset - m_ikLeftOffset;
            Vector3 rightOffsetDiff = ikRightOffset - m_ikRightOffset;

            if (m_resultLeft.primaryHitTransform != null && leftOffsetDiff.magnitude > 0.01f)
            {
                if (Vector3.Dot(leftOffsetDiff.normalized, m_transform.up) > 0)
                {
                    if (isMovingUpwards) m_extrapolationLeft = leftOffsetDiff * m_ikUpwardsExtrapolation;
                    else m_extrapolationLeft = leftOffsetDiff * m_ikDownwardsExtrapolation;
                }
                else
                {
                    if (dotIsMovingUpwards > 0.01f) m_extrapolationLeft = m_bodyOffset.magnitude * leftOffsetDiff * m_ikUpwardsPullBackDownExtrapolation;
                    else m_extrapolationLeft = Vector3.zero;
                }
            }
            else m_extrapolationLeft = Vector3.zero;

            if (m_resultRight.primaryHitTransform != null && rightOffsetDiff.magnitude > 0.01f)
            {
                if (Vector3.Dot(rightOffsetDiff.normalized, m_transform.up) > 0)
                {
                    if (isMovingUpwards) m_extrapolationRight = rightOffsetDiff * m_ikUpwardsExtrapolation;
                    else m_extrapolationRight = rightOffsetDiff * m_ikDownwardsExtrapolation;
                }
                else
                {
                    if (dotIsMovingUpwards > 0.01f) m_extrapolationRight = m_bodyOffset.magnitude * rightOffsetDiff * m_ikUpwardsPullBackDownExtrapolation;
                    else m_extrapolationRight = Vector3.zero;
                }
            }
            else m_extrapolationRight = Vector3.zero;

            // apply positional offset
            Vector3 targetOffsetLeft = ikLeftOffset + m_extrapolationLeft;
            Vector3 targetOffsetRight = ikRightOffset + m_extrapolationRight;

            if (m_ikInterpolationMethod == InterpolationMethod.LERP)
            {
                float stiffnessLerpValue = Time.deltaTime * m_ikPlacementStiffness;
                m_ikLeftOffset = Vector3.Lerp(m_ikLeftOffset, targetOffsetLeft, stiffnessLerpValue);
                m_ikRightOffset = Vector3.Lerp(m_ikRightOffset, targetOffsetRight, stiffnessLerpValue);
            }
            else
            {
                m_ikLeftOffset = Vector3.SmoothDamp(m_ikLeftOffset, targetOffsetLeft, ref m_ikLeftOffsetSmoothDampVelocity, 1.0f / m_ikPlacementStiffness);
                m_ikRightOffset = Vector3.SmoothDamp(m_ikRightOffset, targetOffsetRight, ref m_ikRightOffsetSmoothDampVelocity, 1.0f / m_ikPlacementStiffness);
            }

            // this is a special case catch (which clamps the offsets), when the final offset length gets bigger than the downwards correction offset length (overshooting when moving feet downwards)
            if (m_antiDownwardsIntersectionStiffness > 0.01f)
            {
                Vector3 changeInBodyPosition = m_animator.bodyPosition - (m_prevBodyPosition + m_characterExternalMovingPlatformOffsetVec);
                if (changeInBodyPosition.magnitude > 0)
                {
                    Vector3 projChangeInBodyPos = Vector3.Project(changeInBodyPosition, -m_transform.up);
                    if (Vector3.Dot(projChangeInBodyPos.normalized, -m_transform.up) > 0)
                    {
                        float clampLerpValue = Mathf.Min(Time.deltaTime * m_antiDownwardsIntersectionStiffness, 1);
                        if (ikLeftOffset.magnitude > 0 && m_ikLeftOffset.magnitude > ikLeftOffset.magnitude && Vector3.Dot(ikLeftOffset.normalized, -m_transform.up) > 0 && Vector3.Dot(m_ikLeftOffset.normalized, -m_transform.up) > 0)
                        {
                            m_ikLeftOffset = Vector3.Lerp(m_ikLeftOffset, ikLeftOffset, clampLerpValue);
                            m_extrapolationLeft = Vector3.Lerp(m_extrapolationLeft, Vector3.zero, clampLerpValue);
                        }

                        if (ikRightOffset.magnitude > 0 && m_ikRightOffset.magnitude > ikRightOffset.magnitude && Vector3.Dot(ikRightOffset.normalized, -m_transform.up) > 0 && Vector3.Dot(m_ikRightOffset.normalized, -m_transform.up) > 0)
                        {
                            m_ikRightOffset = Vector3.Lerp(m_ikRightOffset, ikRightOffset, clampLerpValue);
                            m_extrapolationRight = Vector3.Lerp(m_extrapolationRight, Vector3.zero, clampLerpValue);
                        }
                    }
                }
            }
            m_prevBodyPosition = m_animator.bodyPosition;

            Vector3 nextIkLeft = ikLeft + m_ikLeftOffset;
            Vector3 nextIkRight = ikRight + m_ikRightOffset;

            m_animator.SetIKPosition(AvatarIKGoal.LeftFoot, nextIkLeft);
            m_animator.SetIKPosition(AvatarIKGoal.RightFoot, nextIkRight);

            m_animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, m_ikPlacementWeight * m_feetResetLerp);
            m_animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, m_ikPlacementWeight * m_feetResetLerp);

            // set debug params
            m_currIkCorrectionOffset = m_ikLeftOffset.magnitude;
            m_maxIkCorrectionOffset = Mathf.Max(m_maxIkCorrectionOffset, m_currIkCorrectionOffset);

            // crouching behaviour
            if (isCrouching())
            {
                float crouchOffset = 0.0f;
                if (Vector3.Dot(m_ikLeftOffset, m_transform.up) > 0) crouchOffset = Mathf.Max(crouchOffset, m_ikLeftOffset.magnitude);
                if (Vector2.Dot(m_ikRightOffset, m_transform.up) > 0) crouchOffset = Mathf.Max(crouchOffset, m_ikRightOffset.magnitude);
                m_crouchOffset = Vector3.Lerp(m_crouchOffset, (crouchOffset * m_transform.up - m_bodyOffset) * (1 - m_crouchCorrectionTolerance) * m_bodyPlacementWeight, Time.deltaTime * m_bodyStiffness);
            }
            else m_crouchOffset = Vector3.Lerp(m_crouchOffset, Vector3.zero, Time.deltaTime * m_bodyStiffness);
            m_animator.bodyPosition += m_crouchOffset;

            // calculate hint positions
            leftUpperLegPos += (m_animator.bodyPosition - bodyPosition);
            rightUpperLegPos += (m_animator.bodyPosition - bodyPosition);

            Vector3 leftHintFinalPos = calculateHintPos(leftUpperLegPos, nextIkLeft, lowerLeft, upperLeft, ikLeftToBodyPosOriginalVec, leftHintDirVec);
            Vector3 rightHintFinalPos = calculateHintPos(rightUpperLegPos, nextIkRight, lowerRight, upperRight, ikRightToBodyPosOriginalVec, rightHintDirVec);

            m_animator.SetIKHintPosition(AvatarIKHint.LeftKnee, leftHintFinalPos);
            m_animator.SetIKHintPosition(AvatarIKHint.RightKnee, rightHintFinalPos);

            m_animator.SetIKHintPositionWeight(AvatarIKHint.LeftKnee, m_ikPlacementWeight * m_feetResetLerp);
            m_animator.SetIKHintPositionWeight(AvatarIKHint.RightKnee, m_ikPlacementWeight * m_feetResetLerp);

            // glue fix
            if ((m_ikLeftOffset.magnitude / targetOffsetLeft.magnitude) > m_isGluedToGroundNormalizedThreshold || m_ikLeftOffset.magnitude < m_isGluedToGroundDistanceThreshold) m_resultLeft.isGlued = true;
            if ((m_ikRightOffset.magnitude / targetOffsetRight.magnitude) > m_isGluedToGroundNormalizedThreshold || m_ikRightOffset.magnitude < m_isGluedToGroundDistanceThreshold) m_resultRight.isGlued = true;

            // calculate ik rotations
            float rotationStiffnessSlerpValue = Time.deltaTime * m_ikRotationStiffness;
            if (m_resultLeft.isGlued || m_onlyAdaptRotationWhenGluedToGround == false)
            {
                Vector3 normalLeftFoot = m_resultLeft.normal;
                Vector3 axis = Vector3.Cross(m_transform.up, normalLeftFoot);
                float angle = Vector3.SignedAngle(m_transform.up, normalLeftFoot, axis);
                angle = Mathf.Clamp(angle, -m_maxAnkleRotationAdaptionAngle, m_maxAnkleRotationAdaptionAngle);
                Quaternion deltaLeft = Quaternion.AngleAxis(angle, axis);
                //Quaternion deltaLeft = Quaternion.FromToRotation(m_transform.up, normalLeftFoot);
                m_ikLeftDeltaRotation = Quaternion.Slerp(m_ikLeftDeltaRotation, deltaLeft, rotationStiffnessSlerpValue);
            }
            else
            {
                m_ikLeftDeltaRotation = Quaternion.Slerp(m_ikLeftDeltaRotation, Quaternion.identity, rotationStiffnessSlerpValue);
            }

            if (m_resultRight.isGlued || m_onlyAdaptRotationWhenGluedToGround == false)
            {
                Vector3 normalRightFoot = m_resultRight.normal;
                Vector3 axis = Vector3.Cross(m_transform.up, normalRightFoot);
                float angle = Vector3.SignedAngle(m_transform.up, normalRightFoot, axis);
                angle = Mathf.Clamp(angle, -m_maxAnkleRotationAdaptionAngle, m_maxAnkleRotationAdaptionAngle);
                Quaternion deltaRight = Quaternion.AngleAxis(angle, axis);
                //Quaternion deltaRight = Quaternion.FromToRotation(m_transform.up, normalRightFoot);
                m_ikRightDeltaRotation = Quaternion.Slerp(m_ikRightDeltaRotation, deltaRight, rotationStiffnessSlerpValue);
            }
            else
            {
                m_ikRightDeltaRotation = Quaternion.Slerp(m_ikRightDeltaRotation, Quaternion.identity, rotationStiffnessSlerpValue);
            }

            Quaternion nextRotLeft = m_ikLeftDeltaRotation * currRotLeft;
            Quaternion nextRotRight = m_ikRightDeltaRotation * currRotRight;
            m_animator.SetIKRotation(AvatarIKGoal.LeftFoot, nextRotLeft);
            m_animator.SetIKRotation(AvatarIKGoal.RightFoot, nextRotRight);

            m_animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, m_ikPlacementWeight * m_feetResetLerp);
            m_animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, m_ikPlacementWeight * m_feetResetLerp);

            updateEvents(ikLeftTargetPos, ikRightTargetPos, transformMovementVec - transformMovementVerticalVec);
        }

        protected Vector3 calculateHintPos(Vector3 bodyPos, Vector3 nextIkPos, float lowerLength, float upperLength, Vector3 ikPosToBodyPosOriginalVec, Vector3 hintDirectionVec)
        {
            Vector3 nextIkPosToBodyPosVec = bodyPos - nextIkPos;
            Vector3 nextIkPosToBodyPosVecNormalized = nextIkPosToBodyPosVec.normalized;

            float a = upperLength;
            float b = lowerLength;
            float c = nextIkPosToBodyPosVec.magnitude;

            // to avoid isNan
            if (b > a && b > c) b = Mathf.Min(b, (c + a) * 0.995f);
            else if (a > b && a > c) a = Mathf.Min(a, (c + b) * 0.995f);
            else c = Mathf.Min(c, (a + b) * 0.995f);

            float alphaRad = Mathf.Acos((b * b + c * c - a * a) / (2 * b * c));

            float xFactor = 0.5f;
            float yFactor = 0.5f;

            if (float.IsNaN(alphaRad) == false)
            {
                xFactor = Mathf.Cos(alphaRad) * b;
                yFactor = Mathf.Sin(alphaRad) * b;
            }

            Quaternion rot = Quaternion.FromToRotation(ikPosToBodyPosOriginalVec.normalized, nextIkPosToBodyPosVecNormalized);
            hintDirectionVec = rot * hintDirectionVec;
            Vector3 upwardsDirVec = hintDirectionVec - Vector3.Project(hintDirectionVec, nextIkPosToBodyPosVecNormalized);

            return nextIkPos + xFactor * nextIkPosToBodyPosVecNormalized + yFactor * upwardsDirVec.normalized;

            ////ALTERNATE COMPUTATION - delivers basically the same results
            //Vector3 AC_vec = bodyPos - nextIkPos;
            //float a = upperLength;
            //float b = AC_vec.magnitude;
            //float c = lowerLength;

            //if (b > a && b > c) b = Mathf.Min(b, (c + a) * 0.995f);
            //else if (a > b && a > c) a = Mathf.Min(a, (c + b) * 0.995f);
            //else c = Mathf.Min(c, (a + b) * 0.995f);

            //Vector3 nextIkPosToBodyPosVec = bodyPos - nextIkPos;
            //Vector3 nextIkPosToBodyPosVecNormalized = nextIkPosToBodyPosVec.normalized;
            //Quaternion rot = Quaternion.FromToRotation(ikPosToBodyPosOriginalVec.normalized, nextIkPosToBodyPosVecNormalized);
            //hintDirectionVec = rot * hintDirectionVec;

            //Vector3 rotationAxis = Vector3.Cross(AC_vec.normalized, hintDirectionVec.normalized).normalized;
            //float acosInternal = (b * b + c * c - a * a) / (2 * b * c);
            //float alpha = 45;
            //if (Mathf.Abs(acosInternal) < 1.0f) alpha = Mathf.Acos(acosInternal) * Mathf.Rad2Deg;
            //Vector3 directionVec = Quaternion.AngleAxis(alpha, rotationAxis) * AC_vec.normalized;

            //return nextIkPos + directionVec * c;
        }

        protected virtual bool isCrouching()
        {
            if (m_activateCrouchSpecificBehaviour) return true;

            foreach (var entry in m_activateCrouchingOnAnimatorState)
            {
                if (m_animator.layerCount > entry.Key)
                {
                    var nextAnimState = m_animator.GetNextAnimatorStateInfo(entry.Key);
                    if (nextAnimState.shortNameHash == entry.Value && nextAnimState.normalizedTime > 0) return true;

                    bool hasStartedTransitionToAnotherState = nextAnimState.shortNameHash != entry.Value && nextAnimState.normalizedTime > 0;
                    if (hasStartedTransitionToAnotherState == false && m_animator.GetCurrentAnimatorStateInfo(entry.Key).shortNameHash == entry.Value) return true;
                }
            }

            return false;
        }

        protected virtual void updateEvents(Vector3 ikLeftTargetPos, Vector3 ikRightTargetPos, Vector3 transformMovementPlanarVec)
        {
            float distToGroundLeft = Vector3.Project(m_resultLeft.surfacePoint - ikLeftTargetPos, m_transform.up).magnitude;
            float distToGroundRight = Vector3.Project(m_resultRight.surfacePoint - ikRightTargetPos, m_transform.up).magnitude;

            Vector3 movedLeftVec = m_resultLeft.surfacePoint - (m_lastFootstepPosLeft + m_characterExternalMovingPlatformOffsetVec);
            Vector3 movedRightVec = m_resultRight.surfacePoint - (m_lastFootstepPosRight + m_characterExternalMovingPlatformOffsetVec);
            Vector3 upwardsLeftDirVec = Vector3.Project(movedLeftVec, m_transform.up);
            Vector3 upwardsLRightDirVec = Vector3.Project(movedRightVec, m_transform.up);
            movedLeftVec = movedLeftVec - upwardsLeftDirVec;
            movedRightVec = movedRightVec - upwardsLRightDirVec;
            m_elapsedFootstepLeftDistance += movedLeftVec.magnitude;
            m_elapsedFootstepRightDistance += movedRightVec.magnitude;

            bool isStanding = true;
            if (Time.deltaTime > 0) isStanding = (transformMovementPlanarVec.magnitude / Time.deltaTime) < 0.01f;
            if (m_canIgnoreLastEventFiredWasLeft && m_ignoreLastEventFiredWasLeft == false && isStanding)
            {
                m_ignoreLastEventFiredWasLeft = true;
                m_canIgnoreLastEventFiredWasLeft = false;
                m_elapsedFootstepLeftDistance = 0.0f;
                m_elapsedFootstepRightDistance = 0.0f;
            }
            else if (isStanding == false)
            {
                m_canIgnoreLastEventFiredWasLeft = true;
            }

            // fire for left foot
            if ((m_ignoreLastEventFiredWasLeft || !m_lastEventFiredWasLeft) && distToGroundLeft < (m_ikFootHeight + m_eventCheckResetDistance) && m_elapsedFootstepLeftDistance > m_stepLength)
            {
                if (m_footstepEventDelay > 0.001f)
                {
                    StartCoroutine(playFootstepLeftEventDelayed(m_footstepEventDelay));
                }
                else
                {
                    if (m_onFootstepLeftStart != null) m_onFootstepLeftStart.Invoke(m_resultLeft);
                    if (m_onFootstepRightStop != null) m_onFootstepRightStop.Invoke();
                }

                m_elapsedFootstepLeftDistance = 0.0f;
                m_elapsedFootstepRightDistance = 0.0f;
                m_lastEventFiredWasLeft = true;
                m_ignoreLastEventFiredWasLeft = false;
            }
            // fire for right foot
            else if ((m_ignoreLastEventFiredWasLeft || m_lastEventFiredWasLeft) && distToGroundRight < (m_ikFootHeight + m_eventCheckResetDistance) && m_elapsedFootstepRightDistance > m_stepLength)
            {
                if (m_footstepEventDelay > 0.001f)
                {
                    StartCoroutine(playFootstepRightEventDelayed(m_footstepEventDelay));
                }
                else
                {
                    if (m_onFootstepRightStart != null) m_onFootstepRightStart.Invoke(m_resultRight);
                    if (m_onFootstepLeftStop != null) m_onFootstepLeftStop.Invoke();
                }

                m_elapsedFootstepLeftDistance = 0.0f;
                m_elapsedFootstepRightDistance = 0.0f;
                m_lastEventFiredWasLeft = false;
                m_ignoreLastEventFiredWasLeft = false;
            }

            m_lastFootstepPosLeft = m_resultLeft.surfacePoint;
            m_lastFootstepPosRight = m_resultRight.surfacePoint;
        }

        IEnumerator playFootstepLeftEventDelayed(float delay)
        {
            if (Mathf.Approximately(delay, m_prevFootstepEventDelay) == false)
            {
                m_prevFootstepEventDelay = delay;
                m_footstepEventWaitForSeconds = new WaitForSeconds(delay);
            }

            yield return m_footstepEventWaitForSeconds;

            if (m_onFootstepLeftStart != null) m_onFootstepLeftStart.Invoke(m_resultLeft);
            if (m_onFootstepRightStop != null) m_onFootstepRightStop.Invoke();
        }

        IEnumerator playFootstepRightEventDelayed(float delay)
        {
            if (Mathf.Approximately(delay, m_prevFootstepEventDelay) == false)
            {
                m_prevFootstepEventDelay = delay;
                m_footstepEventWaitForSeconds = new WaitForSeconds(delay);
            }

            yield return m_footstepEventWaitForSeconds;

            if (m_onFootstepRightStart != null) m_onFootstepRightStart.Invoke(m_resultRight);
            if (m_onFootstepLeftStop != null) m_onFootstepLeftStop.Invoke();
        }

        protected virtual void revertUpdateIK()
        {
            // reset to default body center of mass position
            // reset to default IKs and weights
            m_feetResetLerp = Mathf.Lerp(m_feetResetLerp, 0, Time.deltaTime * m_ikPlacementStiffness * m_resetToDefaultValuesSpeed);
            m_bodyResetLerp = Mathf.Lerp(m_bodyResetLerp, 0, Time.deltaTime * m_bodyStiffness * m_resetToDefaultValuesSpeed);

            // body position
            m_animator.bodyPosition = m_animator.bodyPosition + (m_bodyOffset + m_bodyPositionOffset * m_transform.up) * m_bodyPlacementWeight * m_bodyResetLerp;

            // additional crouching body pos
            m_crouchOffset = Vector3.Lerp(m_crouchOffset, Vector3.zero, Time.deltaTime * m_bodyStiffness);
            m_animator.bodyPosition += m_crouchOffset;

            // ik positions
            Vector3 ikLeft = m_animator.GetIKPosition(AvatarIKGoal.LeftFoot);
            Vector3 ikRight = m_animator.GetIKPosition(AvatarIKGoal.RightFoot);

            Vector3 ikLeftOffset = Vector3.Lerp(Vector3.zero, m_ikLeftOffset, m_feetResetLerp);
            Vector3 ikRightOffset = Vector3.Lerp(Vector3.zero, m_ikRightOffset, m_feetResetLerp);
            Vector3 extrapolationLeft = Vector3.Lerp(Vector3.zero, m_extrapolationLeft, m_feetResetLerp);
            Vector3 extrapolationRight = Vector3.Lerp(Vector3.zero, m_extrapolationRight, m_feetResetLerp);

            if (m_globalCharacterYOffset > 0 || m_globalCharacterYOffset < 0)
            {
                Vector3 globalCharOffsetVec = m_globalCharacterYOffset * m_transform.up;
                ikLeft += globalCharOffsetVec;
                ikRight += globalCharOffsetVec;
                m_animator.bodyPosition += globalCharOffsetVec;

                if (m_applyGlobalCharacterYOffsetToOtherIKsToo)
                {
                    m_animator.SetIKPosition(AvatarIKGoal.LeftHand, m_animator.GetIKPosition(AvatarIKGoal.LeftHand) + globalCharOffsetVec);
                    m_animator.SetIKPosition(AvatarIKGoal.RightHand, m_animator.GetIKPosition(AvatarIKGoal.RightHand) + globalCharOffsetVec);
                    m_animator.SetIKHintPosition(AvatarIKHint.LeftElbow, m_animator.GetIKHintPosition(AvatarIKHint.LeftElbow) + globalCharOffsetVec);
                    m_animator.SetIKHintPosition(AvatarIKHint.RightElbow, m_animator.GetIKHintPosition(AvatarIKHint.RightElbow) + globalCharOffsetVec);
                }

                m_animator.SetIKHintPosition(AvatarIKHint.LeftKnee, m_animator.GetIKHintPosition(AvatarIKHint.LeftKnee) + globalCharOffsetVec);
                m_animator.SetIKHintPosition(AvatarIKHint.RightKnee, m_animator.GetIKHintPosition(AvatarIKHint.RightKnee) + globalCharOffsetVec);
            }

            Vector3 nextIkLeft = ikLeft + ikLeftOffset + extrapolationLeft;
            Vector3 nextIkRight = ikRight + ikRightOffset + extrapolationRight;
            m_animator.SetIKPosition(AvatarIKGoal.LeftFoot, nextIkLeft);
            m_animator.SetIKPosition(AvatarIKGoal.RightFoot, nextIkRight);

            m_animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, m_feetResetLerp * m_ikPlacementWeight);
            m_animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, m_feetResetLerp * m_ikPlacementWeight);

            // hint positions
            m_animator.SetIKHintPositionWeight(AvatarIKHint.LeftKnee, m_ikPlacementWeight * m_feetResetLerp);
            m_animator.SetIKHintPositionWeight(AvatarIKHint.RightKnee, m_ikPlacementWeight * m_feetResetLerp);

            // ik rotations
            Quaternion currRotLeft = m_animator.GetIKRotation(AvatarIKGoal.LeftFoot);
            Quaternion currRotRight = m_animator.GetIKRotation(AvatarIKGoal.RightFoot);

            m_ikLeftDeltaRotation = Quaternion.Slerp(Quaternion.identity, m_ikLeftDeltaRotation, m_feetResetLerp);
            m_ikRightDeltaRotation = Quaternion.Slerp(Quaternion.identity, m_ikRightDeltaRotation, m_feetResetLerp);

            m_animator.SetIKRotation(AvatarIKGoal.LeftFoot, m_ikLeftDeltaRotation * currRotLeft);
            m_animator.SetIKRotation(AvatarIKGoal.RightFoot, m_ikRightDeltaRotation * currRotRight);

            m_animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, m_feetResetLerp * m_ikPlacementWeight);
            m_animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, m_feetResetLerp * m_ikPlacementWeight);

            // events
            if (m_isWaitingForPlayingLeftFootEvent == false && m_onFootstepLeftStop != null) m_onFootstepLeftStop.Invoke();
            if (m_isWaitingForPlayingRightFootEvent == false && m_onFootstepRightStop != null) m_onFootstepRightStop.Invoke();
            m_isWaitingForPlayingLeftFootEvent = true;
            m_isWaitingForPlayingRightFootEvent = true;
            m_lastLeftIKStepEventPos = nextIkLeft;
            m_lastRightIKStepEventPos = nextIkRight;
        }

#if UNITY_EDITOR
        private HashSet<Collider> m_errorLogged = new HashSet<Collider>();
#endif

        protected virtual void findNewIKPos(IKResult ikResult, Vector3 ikPos, Vector3 ikBottomPoint, float heightOffset, float forwardBias, Vector3 forwardDir, Quaternion rotation, Vector3 origin, Vector3 rayDirection, float maxIKCorrection, float ikCorrectionRaycastMargin, float maxFootCorrection, float maxCenterOfMassCorrection, float raycastLength, float raycastWidth, int raycastLayer)
        {
            float boxCastHeight = Mathf.Max(heightOffset * 0.01f, 0.01f);

            Vector3 rayOriginPoint = ikBottomPoint - rayDirection * (maxIKCorrection + boxCastHeight + ikCorrectionRaycastMargin);
            Vector3 rayOrigin = rayOriginPoint + forwardBias * forwardDir;

            debugDrawPoint(rayOrigin, Color.blue);
            debugDrawPoint(ikPos, Color.yellow);

            Ray ray = new Ray(rayOrigin, rayDirection);
            RaycastHit hit;
            float raycastDistance = maxIKCorrection + maxCenterOfMassCorrection + ikCorrectionRaycastMargin;

            if (Physics.BoxCast(ray.origin, new Vector3(raycastWidth * 0.5f, boxCastHeight, raycastLength * 0.5f), ray.direction, out hit, rotation, raycastDistance, raycastLayer, m_triggerCollisionInteraction))
            {
                Vector3 hitPoint = rayOrigin + hit.distance * rayDirection + boxCastHeight * rayDirection;
                Vector3 foundBottomPoint = hitPoint - forwardDir * forwardBias;
                Vector3 originalFoundIKPoint = foundBottomPoint - rayDirection * heightOffset;

                // normal fix when IsNaN (this breaks BoxCast independently of the fix, however it stops destroying the whole visuals when this happens)
                if (float.IsNaN(hit.normal.x) || float.IsNaN(hit.normal.y) || float.IsNaN(hit.normal.z))
                {
                    hit.normal = -rayDirection;

#if UNITY_EDITOR
                    if (m_errorLogged.Contains(hit.collider) == false)
                    {
                        Debug.LogError("iStep detected a collider (most likely a BoxCollider) with size in an axis near to ~0 which breaks Unity Physics (BoxCast). Please correct the broken collider [GameObject: " + hit.collider.name + "].");
                        m_errorLogged.Add(hit.collider);
                    }
#endif
                }

                // boxcast slope offset fix
                Vector3 normalToUse = hit.normal;
                float alpha = Vector3.Angle(-rayDirection, normalToUse);

                RaycastHit fixHit;
                float radius = heightOffset;
                Vector3 fixOrigin = rayOriginPoint - radius * rayDirection;
                Vector3? ikPointFixHit = null;
                if (Physics.SphereCast(fixOrigin, radius, rayDirection, out fixHit, raycastDistance, raycastLayer, m_triggerCollisionInteraction))
                {
                    ikPointFixHit = fixOrigin + fixHit.distance * rayDirection;

                    float beta = Vector3.Angle(-rayDirection, fixHit.normal);

                    if (Mathf.Abs(beta - alpha) > 1.0f)
                    {
                        Vector3 hitpointsVec = fixHit.point - hit.point;
                        if (hitpointsVec.magnitude > 0.001f)
                        {
                            hitpointsVec.Normalize();
                            Vector3 r = Vector3.Cross(hitpointsVec, -rayDirection).normalized;
                            Vector3 fixNormal = Vector3.Cross(r, hitpointsVec).normalized;
                            float fixAlpha = Vector3.Angle(-rayDirection, fixNormal);

                            if (Mathf.Abs(fixAlpha) < Mathf.Abs(alpha))
                            {
                                normalToUse = fixNormal;
                                alpha = fixAlpha;

                                if (Mathf.Abs(beta) > Mathf.Abs(alpha))
                                {
                                    alpha = beta;
                                    normalToUse = fixHit.normal;
                                }
                            }
                        }
                    }
                }

                if (Mathf.Abs(alpha) > m_maxGroundAngleAtWhichTheGroundIsDetectedAsGround)
                {
                    ikResult.init(ikPos, ikPos, false, ikBottomPoint, ikBottomPoint, -rayDirection, null, null);
                    return;
                }

                alpha = Mathf.Clamp(alpha, -m_maxGroundAngleTheFeetsCanAdaptTo, m_maxGroundAngleTheFeetsCanAdaptTo);

                Vector3 pointsDistVec = foundBottomPoint - hit.point;
                float l = pointsDistVec.magnitude;
                Vector3 c1 = Vector3.Cross(pointsDistVec.normalized, normalToUse).normalized;
                Vector3 c2 = Vector3.Cross(normalToUse, c1).normalized;
                float cosAlpha = Mathf.Cos(alpha * Mathf.Deg2Rad);

                if (cosAlpha > 0 && cosAlpha < 0.01f) cosAlpha = 0.01f;
                else if (cosAlpha < 0 && cosAlpha > -0.01f) cosAlpha = -0.01f;

                float ll = l / cosAlpha;
                Vector3 angleOffset = Vector3.Project(c2 * ll, -rayDirection);
                float realHeightOffset = heightOffset / cosAlpha;

                foundBottomPoint = foundBottomPoint + angleOffset;
                Vector3 foundIKPos = foundBottomPoint - rayDirection * realHeightOffset;
                Vector3 surfacePoint = foundIKPos + rayDirection * heightOffset;

                Vector3 movementDirVec = foundIKPos - originalFoundIKPoint;
                if (ikPointFixHit.HasValue && Vector3.Dot(movementDirVec.normalized, -rayDirection) > 0)
                {
                    Vector3 ikPointsDistVec = ikPointFixHit.Value - foundIKPos;

                    if (Vector3.Dot(ikPointsDistVec.normalized, rayDirection) > 0)
                    {
                        foundIKPos += ikPointsDistVec;
                        surfacePoint += ikPointsDistVec;
                        foundBottomPoint += ikPointsDistVec;
                    }
                }

                // the ik point is not allowed to be lower than the original ik
                bool isGlued = true;
                Vector3 gluedIkPos = foundIKPos;
                Vector3 distVec = foundIKPos - ikPos;
                if (Vector3.Dot(distVec.normalized, rayDirection) > 0)
                {
                    foundIKPos = ikPos;
                    isGlued = false;

                    // surface and bottom point are not allowed to be lower than max allowed lowest
                    if (distVec.magnitude > maxFootCorrection)
                    {
                        Vector3 surfaceOffsetVec = -rayDirection * (distVec.magnitude - maxFootCorrection);
                        surfacePoint = surfacePoint + surfaceOffsetVec;
                        foundBottomPoint = foundBottomPoint + surfaceOffsetVec;
                    }
                }
                else
                {
                    // the ik point is not allowed to be higher than the max correction
                    distVec = foundIKPos - ikBottomPoint;
                    if (distVec.magnitude > (maxIKCorrection + heightOffset))
                    {
                        foundIKPos = ikBottomPoint + distVec.normalized * (maxIKCorrection + heightOffset);
                        gluedIkPos = foundIKPos;
                    }
                }

                debugDrawPoint(hitPoint, Color.blue);
                debugDrawPoint(surfacePoint, Color.black);
                debugDrawPoint(foundBottomPoint, Color.red);
                debugDrawPoint(foundIKPos, Color.cyan);
                debugDrawArrow(rayOrigin, hitPoint, Color.blue);

                ikResult.init(foundIKPos, gluedIkPos, isGlued, foundBottomPoint, surfacePoint, normalToUse, hit.transform, fixHit.transform);
                return;
            }

            ikResult.init(ikPos, ikPos, false, ikBottomPoint, ikBottomPoint, -rayDirection, null, null);
        }

        private void debugDrawPoint(Vector3 point, Color color)
        {
#if UNITY_EDITOR
            Debug.DrawLine(point - Vector3.right * 0.025f, point + Vector3.right * 0.025f, color);
            Debug.DrawLine(point - Vector3.forward * 0.025f, point + Vector3.forward * 0.025f, color);
            Debug.DrawLine(point - Vector3.up * 0.025f, point + Vector3.up * 0.025f, color);
#endif
        }

        private void debugDrawArrow(Vector3 start, Vector3 end, Color color)
        {
#if UNITY_EDITOR
            Debug.DrawLine(start, end, color);
            Debug.DrawLine(end, end + Vector3.up * 0.025f + Vector3.right * 0.025f, color);
            Debug.DrawLine(end, end + Vector3.up * 0.025f - Vector3.right * 0.025f, color);
#endif
        }

        protected virtual void isValidAndGrounded(GroundedResult groundedResult, Vector3 feetZeroPos, Vector3 upVec, int collisionLayer)
        {
            // general false validation
            if (m_animator == null)
            {
                groundedResult.init(false, false, null, Vector3.zero, Vector3.zero, Vector3.zero);
                return;
            }
            if (m_animator.enabled == false)
            {
                groundedResult.init(false, false, null, Vector3.zero, Vector3.zero, Vector3.zero);
                return;
            }

            bool isValid = true;

            if (m_validationType == ValidationType.FORCE_INVALID)
            {
                isValid = false;
            }
            else if (m_validationType == ValidationType.FORCE_VALID)
            {
                groundedResult.init(true, true, m_transform, feetZeroPos, feetZeroPos, upVec);
                m_lastPotentiallyValidGroundedResult.init(true, true, m_transform, feetZeroPos, feetZeroPos, upVec);
                return;
            }
            // else -> Check_Is_Grounded

            foreach (var entry in m_deactiveOnAnimatorState)
            {
                if (m_animator.layerCount > entry.Key)
                {
                    var nextAnimState = m_animator.GetNextAnimatorStateInfo(entry.Key);
                    if (nextAnimState.shortNameHash == entry.Value && nextAnimState.normalizedTime > 0) isValid = false;

                    bool hasStartedTransitionToAnotherState = nextAnimState.shortNameHash != entry.Value && nextAnimState.normalizedTime > 0;
                    if (hasStartedTransitionToAnotherState == false && m_animator.GetCurrentAnimatorStateInfo(entry.Key).shortNameHash == entry.Value) isValid = false;
                }
            }

            // if we moved up, validation can be false
            if (m_autoUngroundUpwardsVelocity > 0)
            {
                Vector3 distVec = Vector3.Project(feetZeroPos - (m_prevTransformPosition + m_characterExternalMovingPlatformOffsetVec), upVec);

                float dot = Vector3.Dot(distVec.normalized, upVec);
                if (dot > 0.975f)
                {
                    m_upwardsVelocity = 0;
                    if (Time.deltaTime > 0) m_upwardsVelocity = distVec.magnitude / Time.deltaTime;
                    m_maxUpwardsVelocity = Mathf.Max(m_upwardsVelocity, m_maxUpwardsVelocity);

                    if (m_upwardsVelocity > m_autoUngroundUpwardsVelocity)
                    {
                        groundedResult.init(isValid, false, null, Vector3.zero, Vector3.zero, Vector3.zero);
                        return;
                    }
                }
            }

            // if we are not grounded validation is false
            float raycastUpwardsOffset = m_checkGroundedRadius + m_checkGroundedDistance;
            float raycastDistance = raycastUpwardsOffset + m_checkGroundedDistance - m_checkGroundedRadius;

            RaycastHit hit;
            Vector3 origin = feetZeroPos + upVec * raycastUpwardsOffset;
            if (Physics.SphereCast(origin, m_checkGroundedRadius, -upVec, out hit, raycastDistance, collisionLayer, m_triggerCollisionInteraction))
            {
                groundedResult.init(isValid, true, hit.transform, hit.point, origin - upVec * (hit.distance + m_checkGroundedRadius), hit.normal);
                m_lastPotentiallyValidGroundedResult.init(isValid, true, hit.transform, hit.point, groundedResult.groundedPosition, hit.normal);
                return;
            }

            groundedResult.init(isValid, false, null, Vector3.zero, Vector3.zero, Vector3.zero);
        }
    }
}