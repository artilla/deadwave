using System.Collections;
using System.Collections.Generic;
using ARZombieShooter;
using UnityEngine;
using UnityEngine.UI;

[ExecuteInEditMode]
public class ImageCofing : MonoBehaviour
{
    public string   _imageName;
    private Image   _image;

    private void Awake()
    {
        _image = GetComponent<Image>();
        if(!string.IsNullOrEmpty(_imageName))
        {
            _image.sprite = Config.UIConfig.Get(_imageName);
        }
    }
}