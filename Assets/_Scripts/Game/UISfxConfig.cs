using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "UISfxConfig", menuName = "ARFPS/Create UI Sfx Config")]
public class UISfxConfig : ScriptableObject
{
    public AudioClip hoverSound;
    public AudioClip clickSound;
    public AudioClip notificationSound;
}
