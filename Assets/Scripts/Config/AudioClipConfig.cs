using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class AudioClipConfig
{
    public AudioClipConfig(AudioClip audioClip, float volume)
    {
        this.audioClip = audioClip;
        audioVolume = volume;
    }

    [Header("“Ù∆µ◊ ‘¥")] public AudioClip audioClip;
    public float audioVolume = 1;
}
