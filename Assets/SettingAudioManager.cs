using System.Collections;
using System.Collections.Generic;
using ARZombieShooter;
using UnityEngine;
using UnityEngine.UI;

public class SettingAudioManager : MonoBehaviour
{
	public Slider masterSlider;

	public Slider sfxSlider;

	public Slider musicSlider;

	private GameManager gameManager;

	private void Awake()
	{
		gameManager = Store.Get<GameManager>(Store.GameManager);
	}

	private void OnDestroy()
	{
		gameManager = null;
	}

    private void Start()
    {
		float master, sfx, music;
		gameManager.GetVolumes(out master, out sfx, out music);
        if (masterSlider != null)
        {
            masterSlider.value = master;
        }
        if (sfxSlider != null)
        {
            sfxSlider.value = sfx;
        }
        if (musicSlider != null)
        {
            musicSlider.value = music;
        }
    }

	/// <summary>
	/// Event fired when sliders change
	/// </summary>
	public void UpdateVolumes()
	{
		float masterVolume, sfxVolume, musicVolume;
		GetSliderVolumes(out masterVolume, out sfxVolume, out musicVolume);

		Debug.Log("masterVolume: " + masterVolume + ", sfxVolume: " + sfxVolume + ", musicVolume: " + musicVolume);
        gameManager.SetVolumes(masterVolume, sfxVolume, musicVolume, false);
    }

	/// <summary>
	/// Retrieve values from sliders
	/// </summary>
	void GetSliderVolumes(out float masterVolume, out float sfxVolume, out float musicVolume)
	{
		masterVolume = masterSlider != null ? masterSlider.value : 1;
		sfxVolume = sfxSlider != null ? sfxSlider.value : 1;
		musicVolume = musicSlider != null ? musicSlider.value : 1;
	}
}
