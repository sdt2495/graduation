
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

    /// <summary>
    /// 現在値と比較用の値を表示する
    /// </summary>
    public void SetValues(string statName, float current, float preview)
    {
        if (labelText != null)
            labelText.text = statName;

        if (gaugeFill != null)
            gaugeFill.fillAmount =
                Mathf.Clamp01(current / Mathf.Max(1f, maxValue));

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


