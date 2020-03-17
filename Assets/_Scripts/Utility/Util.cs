using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Util
{
    public static string DayString(int day )
    {
        if( day > 0 )
        {
            return "Day " + day.ToString();
        } else
        {
            return "--";
        }
        
    }

    public static string DayString(float date)
    {
        if (date > 0f)
        {
            int day = (int)date;
            float time = date - day;
            return "Day " + day.ToString() + " " + DayAndNightControl.TimeOfDay(time);
        }
        else
        {
            return "--";
        }

    }
}
