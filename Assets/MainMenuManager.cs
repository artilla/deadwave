using System.Collections;
using System.Collections.Generic;
using ARZombieShooter;
using UnityEngine;

public class MainMenuManager : MonoBehaviour
{
    public void OnPlayGameClicked(int mode)
    {
        GameManager.instance.PlayGame(mode);
    }
}
