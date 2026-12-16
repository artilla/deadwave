using ARFPS;
using TMPro;
using UnityEngine;

public class TimeViewModel : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI    dayText;
    [SerializeField] private TextMeshProUGUI    timeText;

    private DayAndNightControl                  _timeController;
    private int                                 _currentDay = -1;

    private int _displayed = -1;

    private void Start()
    {
        _timeController = LevelManager.TimeController;
        if (timeText)
        {
            timeText.enableAutoSizing = true;
            timeText.fontSizeMin = 24;
            timeText.fontSizeMax = 50;
        }

    }

    // Update is called once per frame
    void Update()
    {
        if(_timeController && timeText)
        {
            if (_currentDay != _timeController.currentDay && dayText)
            {
                dayText.text = "Day " + _timeController.currentDay.ToString();
                _currentDay = _timeController.currentDay;
                _displayed = -1;
            }
            if (ARZombieShooter.GameManager.PlayMode == ARZombieShooter.GamePlayMode.Survival)
            {
                string phase = _timeController.timeOfDay;
                if (timeText.text != phase) timeText.text = phase;
                _displayed = -1;
                return;
            }
            var level = LevelManager.instance;
            int value = level.ClockValue;
            if (value != _displayed)
            {
                timeText.text = level.ClockText;
                _displayed = value;
            }
        }
    }

}
