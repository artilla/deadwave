using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ARSelectableMenu : MonoBehaviour
{
    [SerializeField] private Canvas canvasComponent;

    private TMP_Text label;
    private Animation pulse;
    private Graphic indicator;

    RectTransform sign;
    Vector3 normalSize;
    public void BindSign(RectTransform face)
    {
        sign = face;
        normalSize = sign.localScale;
    }

    private void Start()
    {
        if (sign) return;
        label = canvasComponent.GetComponentInChildren<TMP_Text>(true);
        if (label)
        {
            var button = label.GetComponentInParent<Button>(true);
            if (button)
            {
                pulse = button.GetComponent<Animation>();
                indicator = button.targetGraphic;
            }
            canvasComponent.transform.localScale *= 0.8f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Center;
            label.outlineColor = new Color32(12, 12, 16, 255);
            label.outlineWidth = 0.16f;
            canvasComponent.gameObject.SetActive(true);
        }
        ToggleCanvas(false);
    }

    public void ToggleCanvas(bool selected)
    {
        if (sign)
        {
            sign.localScale = normalSize * (selected ? 1.045f : 1f);
            return;
        }
        if (!label)
        {
            canvasComponent.gameObject.SetActive(selected);
            return;
        }

        // Keep the original button and its click handler available between gaze changes.
        label.color = selected ? new Color32(255, 203, 78, 255) : Color.white;
        if (indicator && indicator != label) indicator.enabled = selected;
        if (!pulse) return;
        if (selected) pulse.Play();
        else
        {
            pulse.Stop();
            pulse.transform.localScale = Vector3.one;
        }
    }
}
