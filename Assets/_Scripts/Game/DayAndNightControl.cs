using UnityEngine;
using System.Collections;
using ARFPS;

public class DayAndNightControl : MonoBehaviour {
	public bool _startDay; //start game as day time
	public int currentDay = 1; //day 8287... still stuck in this grass prison... no esacape... no freedom...
	public float SecondsInAFullDay = 360f; // 120f; //in realtime, this is about two minutes by default. (every 1 minute/60 seconds is day in game)
	[Range(0,1)]
	public float currentTime = 0; //at default when you press play, it will be nightTime. (0 = night, 1 = day)
	[HideInInspector]
	public float timeMultiplier = 1f; //how fast the day goes by regardless of the secondsInAFullDay var. lower values will make the days go by longer, while higher values make it go faster. This may be useful if you're siumulating seasons where daylight and night times are altered.

	public LevelManager levelManager;

	private bool _start = false;

    public bool start
    {
        get { return _start;  }
    }
	// Use this for initialization
	void Start () {
#if UNITY_EDITOR
		SecondsInAFullDay = 120f;
#endif
		if (_startDay) {
			currentTime = 0.3f; //start at morning
		}
	}
	
	// Update is called once per frame
	void Update () {
        if( _start )
        {
			UpdateLight();
			currentTime += (Time.deltaTime / SecondsInAFullDay) * timeMultiplier;
			if (currentTime >= 1)
			{
				currentTime = 0;//once we hit "midnight"; any time after that sunrise will begin.
				_start = false;
                if(levelManager)
                {
					levelManager.OnDayPassed(currentDay);
                }
			}
		}
	}

    public void StartDay()
    {
		_start = true;
	}

	public void StopDay()
	{
		_start = false;
	}

	public override string ToString()
    {
		int scaledTime = (int)(1440.0f * currentTime);
		int hours = scaledTime / 60;
		int minutes = scaledTime - hours * 60;
		return string.Format("{0:00}:{1:00}", hours, minutes);
    }

	void UpdateLight()
	{
		float intensityMultiplier = 1;

		if (currentTime <= 0.23f || currentTime >= 0.75f) 
		{
			intensityMultiplier = 0; //when the sun is below the horizon, or setting, the intensity needs to be 0 or else it'll look weird
		}
		else if (currentTime <= 0.25f) 
		{
			intensityMultiplier = Mathf.Clamp01((currentTime - 0.23f) * (1 / 0.02f));
		}
		else if (currentTime <= 0.73f) 
		{
			intensityMultiplier = Mathf.Clamp01(1 - ((currentTime - 0.73f) * (1 / 0.02f)));
		}


		//change env colors to add mood

		if (currentTime <= 0.2f) { // night
		}
		if (currentTime > 0.2f && currentTime < 0.4f) { // dawn -> morning
		}
		if (currentTime > 0.4f && currentTime < 0.75f) { // day
		}
		if (currentTime > 0.75f) { // day -> evening
		}
	}

    public string timeOfDay
    {
		get
		{
			return DayAndNightControl.TimeOfDay(currentTime);
		}
    }

	public static string TimeOfDay (float time)
	{
	    string dayState = "";
		if (time > 0f && time < 0.1f) {
			dayState = "Midnight";
		}
		if (time < 0.5f && time > 0.1f)
		{
			dayState = "Morning";

		}
		if (time > 0.5f && time < 0.6f)
		{
			dayState = "Mid Noon";
		}
		if (time > 0.6f && time < 0.8f)
		{
			dayState = "Evening";

		}
		if (time > 0.8f && time < 1f)
		{
			dayState = "Night";
		}
		return dayState;
	}

}
