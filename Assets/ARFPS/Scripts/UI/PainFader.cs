using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using com.ootii.Messages;

public class PainFader : MonoBehaviour
{
    [Header("DamageHUD")]
    public Image damageImage;
    public float flashSpeed = 1f;
    public Color flashColour = new Color(1f, 0f, 0f, 255.0f);
    [HideInInspector] public bool damaged;
    private float t = 0; // lerp control variable

    private void OnEnable()
    {
        MessageDispatcher.AddListener("PainFader", OnStartFade, true);
    }

    private void OnDisable()
    {
        MessageDispatcher.RemoveListener("PainFader", OnStartFade, true);
    }
    // Start is called before the first frame update
    void Start()
    {
        if (damageImage != null)
        {
            damaged = false;
            damageImage.gameObject.SetActive(false);
            //damageImage.color = flashColour;
            flashColour = damageImage.color;
        }
    }

    // Update is called once per frame
    // CoRoutine으로 하면 안됨 fade 중간에 다시 시작하기 어려움
    void Update()
    {
        if( damaged )
        {
            ShowDamageSprite();
        }
    }

    public void ShowDamageSprite()
    {
        if (damageImage != null)
        {

            damageImage.color = Color.Lerp(flashColour, Color.clear, t);

            if (t < 1)
            { // while t below the end limit...
              // increment it at the desired rate every update:
                t += Time.deltaTime;
            } else
            {
                damaged = false;
                damageImage.gameObject.SetActive(false);
            }
        }
    }

    public void OnStartFade(IMessage rMessage)
    {
        t = 0;
        damaged = true;
        if (damageImage != null)
        {
            if( !damageImage.gameObject.activeSelf )
            {
                damageImage.gameObject.SetActive(true);
            }
            damageImage.color = flashColour;
        }
    }
}
