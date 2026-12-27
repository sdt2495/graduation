
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SubStatusTrade : MonoBehaviour
{
    [System.Serializable]
    public class SubStatus
    {
        public string statusName;

        [Range(0, 100)]
        public float value = 50f;

        public TMP_Text valueText;
        public Button buyButton;
        public Button sellButton;
    }

    [Header("選択・確定UI")]
    public TradeSelectionUI selectionUI;

    [Header("レーダー")]
    public StatusRadar statusRadar;

    [Header("サブステータス6個")]
    public SubStatus[] statuses = new SubStatus[6];

    [Header("売買設定")]
    public float tradeAmount = 10f;
    public int buyPrice = 100;
    public int sellPrice = 50;

    [Header("所持金・メッセージ")]
    public TMP_Text messageText;

    private int money =>
        MoneyManager.Instance != null
            ? MoneyManager.Instance.Money
            : 0;

    private readonly string[] defaultNames =
{
    "CRD", "LUK", "CMB",
    "REV", "VAM", "AMP"
};

    private void Start()
    {
        for (int i = 0; i < statuses.Length; i++)
        {
            if (statuses[i] == null)
                statuses[i] = new SubStatus();

            SubStatus s = statuses[i];

            if (string.IsNullOrEmpty(s.statusName))
            {
                s.statusName = i < defaultNames.Length
                    ? defaultNames[i]
                    : "SubStatus" + i;
            }

            int index = i;

            if (s.buyButton != null)
            {
                s.buyButton.onClick.AddListener(() =>
                {
                    if (selectionUI == null)
                    {
                        Debug.LogWarning(
                            "TradeSelectionUI が設定されていません。");
                        return;
                    }

                    SubStatus current = statuses[index];
                    ShowMessage(current.statusName + " の購入を選択しました。");

                    selectionUI.SelectLive(
    current.buyButton,
    current.statusName,
    "購入",
    () => Buy(index),
    () => statuses[index].value,
    tradeAmount,
    buyPrice,
    "",
    current.statusName
);
                });
            }

            if (s.sellButton != null)
            {
                s.sellButton.onClick.AddListener(() =>
                {
                    if (selectionUI == null)
                    {
                        Debug.LogWarning(
                            "TradeSelectionUI が設定されていません。");
                        return;
                    }

                    SubStatus current = statuses[index];
                    ShowMessage(current.statusName + " の売却を選択しました。");

                    selectionUI.SelectLive(
     current.sellButton,
     current.statusName,
     "売却",
     () => Sell(index),
     () => statuses[index].value,
     tradeAmount,
     sellPrice,
     "",
     current.statusName
 );
                });
            }
        }

        // 起動時から現在値と価格を表示
        UpdateUI();
    }

    // 購入処理
    private void Buy(int index)
    {
        if (index < 0 || index >= statuses.Length) return;

        SubStatus s = statuses[index];

        if (s.value >= 100f)
        {
            ShowMessage(s.statusName + " は最大値です！");
            return;
        }

        if (buyPrice <= 0 || tradeAmount <= 0f)
        {
            ShowMessage("購入価格と売買量を確認してください。");
            return;
        }

        if (MoneyManager.Instance == null)
        {
            ShowMessage("MoneyManager が見つかりません！");
            return;
        }

        if (money < buyPrice)
        {
            ShowMessage("お金が足りません！");
            return;
        }

        if (!MoneyManager.Instance.Spend(buyPrice))
        {
            ShowMessage("お金が足りません！");
            return;
        }

        s.value = Mathf.Min(100f, s.value + tradeAmount);

        UpdateUI();
        ShowMessage(s.statusName + " を購入しました！");
    }

    // 売却処理
    private void Sell(int index)
    {
        if (index < 0 || index >= statuses.Length) return;

        SubStatus s = statuses[index];

        if (s.value <= 0f)
        {
            ShowMessage(s.statusName + " はこれ以上売却できません！");
            return;
        }

        if (sellPrice <= 0 || tradeAmount <= 0f)
        {
            ShowMessage("売却価格と売買量を確認してください。");
            return;
        }

        if (MoneyManager.Instance == null)
        {
            ShowMessage("MoneyManager が見つかりません！");
            return;
        }

        s.value = Mathf.Max(0f, s.value - tradeAmount);

        MoneyManager.Instance.Earn(sellPrice);

        UpdateUI();
        ShowMessage(s.statusName + " を売却しました！");
    }

    // ステータスとボタン表示をまとめて更新
    private void UpdateUI()
    {
        if (statuses == null) return;

        foreach (SubStatus s in statuses)
        {
            if (s == null) continue;

            // 別表示の数値テキスト（設定されている場合）
            if (s.valueText != null)
            {
                s.valueText.text =
                    s.statusName + "  " + s.value.ToString("0.##");
            }

            // 購入ボタン：名前 + 現在値 + 購入価格
            UpdateButtonLabel(
                s.buyButton,
                s.statusName,
                s.value,
                "-" + buyPrice + "G"
            );

            // 売却ボタン：名前 + 現在値 + 売却価格
            UpdateButtonLabel(
                s.sellButton,
                s.statusName,
                s.value,
                "+" + sellPrice + "G"
            );
        }

        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.UpdateMoneyUI();
        }
        UpdateRadarFromSubStatuses();
    }

    private void UpdateRadarFromSubStatuses()
    {
        if (statusRadar == null || statuses == null || statuses.Length < 6)
            return;

        statusRadar.SetStatus(
            statuses[0].value, // CRD
            statuses[1].value, // LUK
            statuses[2].value, // CMB
            statuses[3].value, // REV
            statuses[5].value, // AMP
            statuses[4].value  // VAM
        );
    }

    // ボタンにステータス名・値・価格を表示
    private void UpdateButtonLabel(
        Button button,
        string statusName,
        float value,
        string priceText)
    {
        if (button == null) return;

        TMP_Text label =
            button.GetComponentInChildren<TMP_Text>(true);

        if (label == null) return;

        label.text =
            $"{statusName} {value:0.##}  {priceText}";
    }

    // 他のスクリプトから呼び出す更新処理
    public void RefreshSubStatusButtonLabels()
    {
        UpdateUI();
    }

    private void ShowMessage(string message)
    {
        if (messageText != null)
        {
            messageText.text = message;
        }

        Debug.Log(message);
    }
}


