using System.Collections;
using System.Collections.Generic;
using ARZombieShooter;
using UnityEngine;

public class ILevelManager
{
    public delegate void d_HandlePlayerDied();
    public delegate void d_HanldePlayerScore(int score);

    public delegate void d_OnScoreChanged(float score, int killed);
    public delegate void d_OnLevelFailed();
    public delegate void d_OnLevelCompleted();

    public float LevelTime;
    public int   LevelScore;
    public int   LevelKilled;

    // subscribe (inbound)
    public d_HandlePlayerDied HandlePlayerDeath; // in LevelManager, others call
    public d_HanldePlayerScore HanldePlayerScore;

    // publish (outbound)
    public d_OnScoreChanged OnScoreChanged;
    public d_OnLevelFailed OnLevelFailed;
    public d_OnLevelCompleted OnLevelCompleted; // other register and LevelManager call to notify

    IGameManager gameManager;
    public IGameManager GameManager
    {
        get
        {
            return gameManager;
        }

        set
        {
            gameManager = value;
        }
    }
}
