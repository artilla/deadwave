using System.Collections;
using System.Collections.Generic;
using ARFPS;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TimeViewModel : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI dayText;
    [SerializeField] private TextMeshProUGUI timeText;

    private LevelManager        _levelManager;
    private DayAndNightControl  _timeController;

    private void Start()
    {
        _levelManager = Store.Get<LevelManager>(Store.LevelManager);
        _timeController = _levelManager.TimeController;
    }

    // Update is called once per frame
    void Update()
    {
        if(_timeController && timeText)
        {
            timeText.text = _timeController.TimeOfDay(); //.ToString();
        }
    }
}
