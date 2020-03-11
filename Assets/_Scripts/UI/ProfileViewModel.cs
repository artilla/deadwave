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

    void OnEnable()
    {
        DBManager.updatedDataEvent += UpdateValue;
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
        coinValue.text = funds.ToString();
        score.text = GameManager.PlayerData.score.ToString();
    }
}
