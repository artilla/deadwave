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
}
