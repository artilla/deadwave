using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using UnityEngine.UI;

public class HealthEventHandler : MonoBehaviour
{
    #region GUI Components
    [SerializeField] private string eventName;
    [SerializeField] private Text healthText;
    [SerializeField] private Image healthBar;
    public Gradient HealthColorGradient;
    #endregion

    int maxHealth = 100;
    private Color CurColor = new Color(1, 0, 0, 1);

    #region MonoBehaviour
    private void OnEnable()
    {
        MessageDispatcher.AddListener(eventName, OnHealthUpdated, true);
    }
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnDisable()
    {
        MessageDispatcher.RemoveListener(eventName, OnHealthUpdated, true);
    }
    #endregion

    void OnHealthUpdated(IMessage rMessage)
    {
        Debug.Log("OnHealthUpdated" + rMessage.Data);
        float health = (float)rMessage.Data;
        healthText.text = string.Concat(Mathf.FloorToInt(health), "<size=12>/", maxHealth, "</size>");
        float deci = health * 0.01f;
        //CurColor = HealthColorGradient.Evaluate(deci);
        if (healthBar != null) { healthBar.fillAmount = deci; healthBar.color = CurColor; }
        //bulletCount.text = (string)rMessage.Data.bulletCount;
        //clipCount.text = (string)rMessage.Data.clipCount;
    }

            //    if (m_alpha > 0.0f)
            //{
            //    m_alpha = Mathf.Lerp(m_alpha, 0.0f, Time.deltaTime * m_FadeSpeed);
            //}
            //float deci = health * 0.01f;
            //CurColor = HealthColorGradient.Evaluate(deci);
            //if (HealthTextUI != null)
            //{
            //    //  HealthTextUI.text = Mathf.FloorToInt(health) + "<size=12>/" + maxHealth + "</size>";
            //    HealthTextUI.text = string.Concat(Mathf.FloorToInt(health), "<size=12>/", maxHealth, "</size>");
            //    HealthTextUI.color = CurColor;
            //}
            //if (HealthBar != null) { HealthBar.fillAmount = deci; HealthBar.color = CurColor; }
}
