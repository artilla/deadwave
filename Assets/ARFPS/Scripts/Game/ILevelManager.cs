using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ILevelManager
{
    public delegate void d_OnScoreChanged(float score, int killed);
    public delegate void d_OnLevelFailed();
    public delegate void d_OnLevelCompleted();
    public delegate void d_OnPlayerDied();
    public delegate void d_HanldePlayerScore(int score);

    public GameObject Player
    {
        get
        {
            return m_Player;
        }

        set
        {
            m_Player = value;
        }
    }

    public float LevelTime;
    public int LevelScore;
    public int LevelKilled;

    private GameObject m_Player;

    // subscribe (inbound)
    public d_OnPlayerDied OnPlayerDied;
    public d_HanldePlayerScore HanldePlayerScore;

    // publish (outbound)
    public d_OnScoreChanged OnScoreChanged;
    public d_OnLevelFailed OnLevelFailed;
    public d_OnLevelCompleted OnLevelCompleted;
}
