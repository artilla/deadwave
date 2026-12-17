using System.Collections;
using System.Collections.Generic;
using ARZombieShooter;
using SIS;
using TMPro;
using UnityEngine;

public class ProfileViewModel : MonoBehaviour
{
    public TextMeshProUGUI profileName;
    public TextMeshProUGUI score;
    public TextMeshProUGUI coinValue;

    [Header("Campain")]
    public TextMeshProUGUI campainDay;
    public TextMeshProUGUI campainKilled;
    [Header("Survival")]
    public TextMeshProUGUI survivalDay;
    public TextMeshProUGUI survivalKilled;

    void OnEnable()
    {
        DBManager.updatedDataEvent += UpdateValue;
        if (DBManager.Ready) WaveBadge.Apply(profileName);
    }

    void OnDisable()
    {
        DBManager.updatedDataEvent -= UpdateValue;
    }

    void Start()
    {
        if (!DBManager.GetInstance()) return;
        UpdateValue(null);
    }

    // Update is called once per frame
    void UpdateValue(string s)
    {
        int funds = DBManager.GetFunds("coins");
        WaveBadge.Apply(profileName);
        coinValue.text = funds.ToString();
        score.text = GameManager.PlayerData.score.ToString();

        campainDay.text = Util.DayString(GameManager.PlayerData.storyDay);
        campainKilled.text = GameManager.PlayerData.storyKilled.ToString();

        survivalDay.text = Util.DayString(GameManager.PlayerData.survivalDay);
        survivalKilled.text = GameManager.PlayerData.survivalKilled.ToString();
    }
}
