using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ??????
/// </summary>
public class ModelBase : MonoBehaviour, IStateMachineOwner
{
    [HideInInspector] public Animator animator; // ??????????
    public StateMachine stateMachine; // ???????????

    #region ??????
    [SerializeField] protected CharacterFootAudioInfo footAudioConfig; // ??????????
    [HideInInspector] public AudioSource audioSource; // ????
    [HideInInspector] public AudioSource footStepAudioSource; // ?????????
    #endregion

    //[Tooltip("????")] public float gravity;

    protected virtual void Awake()
    {
        stateMachine = new StateMachine(this);
        animator = GetComponent<Animator>();

        #region ???????????????
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1;
        footStepAudioSource = gameObject.AddComponent<AudioSource>();
        footStepAudioSource.playOnAwake = false;
        footStepAudioSource.spatialBlend = 1;
        #endregion
    }

    /// <summary>
    /// ???????????
    /// </summary>
    /// <param name="stateName">????????</param>
    /// <param name="fixedTransitionDuration">???????</param>
    /// <param name="layer">??????</param>
    public void PlayStateAnimation(string stateName, float fixedTransitionDuration = 0.25f, int layer = 0)
    {
        animator.CrossFadeInFixedTime(stateName, fixedTransitionDuration, layer);
    }

    #region ?????????
    private Action<Vector3, Quaternion> action;

    public void SetRootMotion(Action<Vector3, Quaternion> action)
    {
        this.action = action;
    }

    protected virtual void OnAnimatorMove()
    {
        action?.Invoke(animator.deltaPosition, animator.deltaRotation);
    }
    #endregion

    #region ???????
    private void FootStep()
    {
        footStepAudioSource.Stop();
        Ray ray = new(transform.position, Vector3.down);
        if (Physics.Raycast(ray, out RaycastHit raycastHit, 0.3f, LayerMask.GetMask("Env")))
        {
            string tag = raycastHit.collider.tag;
            if (!AudioManager.groundTagDict.ContainsKey(tag)) tag = "Env_Concrete"; // ????????

            AudioClipConfig audioClipConfig = footAudioConfig.GetRandomClip((
                (int)(AudioManager.groundTagDict[tag])));
            footStepAudioSource.PlayOneShot(audioClipConfig.audioClip, audioClipConfig.audioVolume);
        }
    }
    #endregion

    #region ????????§Õ
    public virtual void SwitchState(PlayerStates state, bool reEnter = false)
    {
        Debug.LogError("¦Ä???¡Â?????");
    }
    public virtual void SwitchState(BossStates state, bool reEnter = false)
    {
        Debug.LogError("¦Ä???¡Â?????");
    }

    public virtual void Init(ISkillOwner skillOwner, List<string> enemyTagList)
    {
        Debug.LogError("¦Ä???¡Â?????");
    }
    #endregion
}
