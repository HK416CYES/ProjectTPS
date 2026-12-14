using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[CreateAssetMenu(menuName = "Config/AudioList")]
public class AudioList : ScriptableObject
{
    [Header("“Ù∆µ¡–±Ì")]
    public float volume = 1;
    public AudioClip[] audioClips;
}
