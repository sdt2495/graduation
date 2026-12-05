
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StatusGaugeRow : MonoBehaviour
{
    [Header("各表示パーツ")]
    public TMP_Text labelText;
    public Image gaugeFill;
    public TMP_Text valueText;
    public TMP_Text changeText;

    [Header("ゲージ設定")]
    public float maxValue = 100f;

    private RectTransform fillRect;
    private RectTransform backgroundRect;

    private void Awake()
    {
        if (gaugeFill != null)
        {
            fillRect = gaugeFill.rectTransform;

            if (gaugeFill.transform.parent != null)
                backgroundRect = gaugeFill.transform.parent
                    .GetComponent<RectTransform>();
        }
    }

    public void SetValues(string statName, float current, float preview)
    {
        if (labelText != null)
            labelText.text = statName;

        // 値に応じてゲージの横幅を変更
        if (gaugeFill != null)
        {
            if (fillRect == null)
                fillRect = gaugeFill.rectTransform;

            if (backgroundRect == null && gaugeFill.transform.parent != null)
                backgroundRect = gaugeFill.transform.parent
                    .GetComponent<RectTransform>();

            if (backgroundRect != null)
            {
                float ratio = Mathf.Clamp01(
                    current / Mathf.Max(1f, maxValue)
                );

                fillRect.anchorMin = new Vector2(0f, fillRect.anchorMin.y);
                fillRect.anchorMax = new Vector2(0f, fillRect.anchorMax.y);
                fillRect.pivot = new Vector2(0f, fillRect.pivot.y);

                fillRect.SetSizeWithCurrentAnchors(
                    RectTransform.Axis.Horizontal,
                    backgroundRect.rect.width * ratio
                );
            }
        }

        if (valueText != null)
            valueText.text = $"{current:0.##} → {preview:0.##}";

        if (changeText != null)
        {
            float difference = preview - current;

            if (difference > 0)
            {
                changeText.text = $"▲ +{difference:0.##}";
                changeText.color = new Color(0.35f, 0.85f, 0.75f);
            }
            else if (difference < 0)
            {
                changeText.text = $"▼ {difference:0.##}";
                changeText.color = new Color(1f, 0.5f, 0.55f);
            }
            else
            {
                changeText.text = "−";
                changeText.color = Color.gray;
            }
        }
    }
}



