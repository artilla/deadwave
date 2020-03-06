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
    private int                 _currentDay;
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
            if( _currentDay != _timeController.currentDay && dayText)
            {
                dayText.text = "Day " + _timeController.currentDay.ToString();
                _currentDay = _timeController.currentDay;
            }
            timeText.text = _timeController.TimeOfDay(); //.ToString();
        }
    }
}
