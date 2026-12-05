
using UnityEngine;
using TMPro;

public class MoneyUIBinder : MonoBehaviour
{
    [SerializeField] private TMP_Text moneyText;

    private void OnEnable()
    {
        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.RegisterMoneyText(moneyText);
        }
    }

    private void OnDisable()
    {
        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.UnregisterMoneyText(moneyText);
        }
    }
}
