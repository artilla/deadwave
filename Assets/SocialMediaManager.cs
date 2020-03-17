using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SocialMediaManager : MonoBehaviour
{
    public void OpenFacebook()
    {
        Application.OpenURL("https://www.facebook.com/DeadWave-100813174870655");
    }

    public void OpneInstagram()
    {
        Application.OpenURL("https://www.instagram.com/explore/tags/deadwavear/");
    }

    public void OpenYoutube()
    {
        Application.OpenURL("https://www.youtube.com/playlist?list=PLQFpCO9Mnq9hq58gpoRDUGkhNWrc1rGtG");
    }
}
