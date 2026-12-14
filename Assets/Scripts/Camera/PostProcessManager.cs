using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PostProcessManager : SingleMonoBase<PostProcessManager>
{
    public Volume volume;
    private ChromaticAberration chromaticAberration;
    [SerializeField] private float speed = 0.3f; // 调整增量和速度

    // Start is called before the first frame update
    void Start()
    {
        volume.profile.TryGet(out chromaticAberration);
    }

    /// <summary>
    /// 色差效果
    /// </summary>
    public void ChromaticAberrationEF(float value)
    {
        StopAllCoroutines(); // 防止多次触发 
        StartCoroutine(StartChromaticAberrationEF(value));
    }

    private IEnumerator StartChromaticAberrationEF(float value)
    {
        //递增到Value
        while (chromaticAberration.intensity.value < value)
        {
            chromaticAberration.intensity.value += Time.deltaTime * speed; // 调整增量和速度
            yield return null;
        }
        //递减到0
        while (chromaticAberration.intensity.value > 0)
        {
            chromaticAberration.intensity.value -= Time.deltaTime * speed; // 调整增量和速度
            yield return null;
        }
    }
}
