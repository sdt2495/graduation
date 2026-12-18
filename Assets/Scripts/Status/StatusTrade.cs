
using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.Events;

[Serializable]
public class StatusTradeOption
{
    [Header("対象ステータス")]
    public string statusName = "HP";

    [Header("購入設定")]
    [Min(0f)] public float buyAmount = 10f;
    [Min(0)] public int buyPrice = 100;

    [Header("売却設定")]
    [Min(0f)] public float sellAmount = 10f;
    [Min(0)] public int sellPrice = 50;

    [Header("ステータス上限")]
    [Min(0f)] public float maxValue = 100f;
}

public class StatusTrade : MonoBehaviour
{
    [Header("レーダーチャート")]
    public StatusRadar statusRadar;

    [Header("選択・確定UI")]
    public TradeSelectionUI selectionUI;

    [Header("ステータス数値表示")]
    public TMP_Text hpValueText;
    public TMP_Text atkValueText;
    public TMP_Text defValueText;
    public TMP_Text criValueText;
    public TMP_Text sanValueText;
    public TMP_Text tecValueText;

    [Header("ステータスごとの売買設定")]
    public StatusTradeOption[] statusOptions =
    {
        new StatusTradeOption { statusName = "HP",  buyAmount = 10, buyPrice = 100, sellAmount = 10, sellPrice = 50, maxValue = 100 },
        new StatusTradeOption { statusName = "ATK", buyAmount = 10, buyPrice = 100, sellAmount = 10, sellPrice = 50, maxValue = 100 },
        new StatusTradeOption { statusName = "DEF", buyAmount = 10, buyPrice = 100, sellAmount = 10, sellPrice = 50, maxValue = 100 },
        new StatusTradeOption { statusName = "CRI", buyAmount = 10, buyPrice = 100, sellAmount = 10, sellPrice = 50, maxValue = 100 },
        new StatusTradeOption { statusName = "SAN", buyAmount = 10, buyPrice = 100, sellAmount = 10, sellPrice = 50, maxValue = 100 },
        new StatusTradeOption { statusName = "TEC", buyAmount = 10, buyPrice = 100, sellAmount = 10, sellPrice = 50, maxValue = 100 }
    };

    [Header("旧設定（個別設定がない場合の予備）")]
    [Min(0)] public int buyPrice = 100;
    [Min(0)] public int sellPrice = 50;
    [Min(0f)] public float tradeAmount = 10f;

    [Header("メッセージ")]
    public TMP_Text messageText;

    [Header("テスト用初期ステータス")]
    public bool initializeTestStats = true;

    [Range(0f, 100f)]
    public float initialStatValue = 50f;

    private int money =>
        MoneyManager.Instance != null ? MoneyManager.Instance.Money : 0;

    private void Start()
    {
        if (statusRadar == null)
        {
            Debug.LogError("StatusTrade：StatusRadar が設定されていません。", this);
            return;
        }

        PlayerStats playerStats = PlayerStats.Instance;

        if (playerStats == null)
        {
            GameObject manager = new GameObject("PlayerStatsManager");
            playerStats = manager.AddComponent<PlayerStats>();
            Debug.Log("PlayerStatsManager を作成しました。");
        }

        if (initializeTestStats)
            playerStats.InitializeIfNeeded(initialStatValue);
        else
            playerStats.InitializeIfNeeded();

        RefreshRadarFromPlayerStats();

        // 既存のボタン名を使って登録する
        RegisterButton("HP Buy", "HP", true);
        RegisterButton("HP Sell", "HP", false);

        RegisterButton("ATK Buy", "ATK", true);
        RegisterButton("ATK Sell", "ATK", false);

        RegisterButton("DEF Buy", "DEF", true);
        RegisterButton("DEF Sell", "DEF", false);

        RegisterButton("CRI Buy", "CRI", true);
        RegisterButton("CRI Sell", "CRI", false);

        RegisterButton("SAN Buy", "SAN", true);
        RegisterButton("SAN Sell", "SAN", false);

        RegisterButton("TEC Buy", "TEC", true);
        RegisterButton("TEC Sell", "TEC", false);

        UpdateUI();
        RefreshStatusButtonLabels();
        ShowMessage("ボタンにカーソルを乗せると結果を予測できます！");
    }

    // SANはレーダー上ではOtherとして扱う
    private string ToRadarName(string name)
    {
        return NormalizeName(name) == "SAN" ? "Other" : NormalizeName(name);
    }

    private string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "";

        string key = name.Trim().ToUpperInvariant();

        if (key == "CRI")
            key = "CRI";

        if (key == "OTHER")
            key = "SAN";

        return key;
    }

    private StatusTradeOption GetOption(string statusName)
    {
        string key = NormalizeName(statusName);

        if (statusOptions != null)
        {
            foreach (StatusTradeOption option in statusOptions)
            {
                if (option != null &&
                    NormalizeName(option.statusName) == key)
                {
                    return option;
                }
            }
        }

        // 個別設定が見つからない場合は旧設定を使用
        return new StatusTradeOption
        {
            statusName = key,
            buyAmount = tradeAmount,
            sellAmount = tradeAmount,
            buyPrice = buyPrice,
            sellPrice = sellPrice,
            maxValue = 100f
        };
    }

    private void RegisterButton(string objectName, string statusName, bool isBuy)
    {
        Button[] allButtons = Resources.FindObjectsOfTypeAll<Button>();
        Button button = null;

        foreach (Button candidate in allButtons)
        {
            if (candidate.gameObject.name == objectName &&
                candidate.gameObject.scene.IsValid())
            {
                button = candidate;
                break;
            }
        }

        if (button == null)
        {
            Debug.LogWarning("ボタンが見つかりません: " + objectName, this);
            return;
        }

        StatusTradeOption option = GetOption(statusName);

        button.onClick.AddListener(() =>
        {
            if (selectionUI == null)
            {
                Debug.LogWarning("TradeSelectionUI が設定されていません。", this);
                return;
            }

            StatusTradeOption currentOption = GetOption(statusName);
            float amount = isBuy
                ? currentOption.buyAmount
                : currentOption.sellAmount;

            int price = isBuy
                ? currentOption.buyPrice
                : currentOption.sellPrice;

            float maxValue = currentOption.maxValue;

            selectionUI.SelectLive(
                button,
                ToRadarName(statusName),
                isBuy ? "購入" : "売却",
                () =>
                {
                    statusRadar.ClearPreview();

                    if (isBuy)
                        BuyStatus(statusName);
                    else
                        SellStatus(statusName);
                },
                () => GetStatus(statusName),
                amount,
                price,
                statusName + " のステータスを" +
                    (isBuy ? "購入" : "売却") + "します。",
                ToRadarName(statusName),
                maxValue,
                value =>
                {
                    if (float.IsNaN(value))
                        statusRadar.ClearPreview();
                    else
                        ApplyPreview(statusName, value);
                }
            );
        });

        // ホバー時の予測表示
        EventTrigger trigger = button.GetComponent<EventTrigger>();

        if (trigger == null)
            trigger = button.gameObject.AddComponent<EventTrigger>();

        if (trigger.triggers == null)
            trigger.triggers = new System.Collections.Generic.List<EventTrigger.Entry>();

        AddPointerEvent(trigger, EventTriggerType.PointerEnter, () =>
        {
            if (selectionUI != null && selectionUI.HasSelection)
                return;

            PreviewStatus(statusName, isBuy);
        });

        AddPointerEvent(trigger, EventTriggerType.PointerExit, () =>
        {
            if (selectionUI != null && selectionUI.HasSelection)
                return;

            statusRadar.ClearPreview();
        });

        Debug.Log(objectName + " の登録完了");
    }

    private void AddPointerEvent(
        EventTrigger trigger,
        EventTriggerType type,
        UnityAction action)
    {
        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = type;
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }

    private void PreviewStatus(string name, bool isBuy)
    {
        if (statusRadar == null)
            return;

        StatusTradeOption option = GetOption(name);

        float current = GetStatus(name);
        float amount = isBuy ? option.buyAmount : option.sellAmount;
        int price = isBuy ? option.buyPrice : option.sellPrice;
        float maxValue = option.maxValue;

        if (amount <= 0f || price < 0)
        {
            ShowMessage("売買設定を確認してください。");
            return;
        }

        float next;

        if (isBuy)
        {
            if (MoneyManager.Instance == null || money < price ||
                current >= maxValue || price <= 0)
            {
                ShowMessage("購入できません（所持金・上限・価格を確認）");
                return;
            }

            next = Mathf.Min(maxValue, current + amount);
        }
        else
        {
            if (current <= 0f || price <= 0)
            {
                ShowMessage("これ以上売却できません！");
                return;
            }

            next = Mathf.Max(0f, current - amount);
        }

        ApplyPreview(name, next);

        string action = isBuy ? "購入" : "売却";
        long nextMoney = isBuy ? (long)money - price : (long)money + price;

        ShowMessage(
            name + "を" + action + "した場合\n" +
            "ステータス：" + current.ToString("F0") +
            " → " + next.ToString("F0") + "\n" +
            "所持金：" + money.ToString("N0") +
            " → " + nextMoney.ToString("N0") + " G"
        );
    }

    private void ApplyPreview(string name, float value)
    {
        if (statusRadar == null)
            return;

        float hp = statusRadar.HP;
        float atk = statusRadar.ATK;
        float def = statusRadar.DEF;
        float cri = statusRadar.CRI;
        float tec = statusRadar.TEC;
        float san = statusRadar.Other;

        switch (NormalizeName(name))
        {
            case "HP": hp = value; break;
            case "ATK": atk = value; break;
            case "DEF": def = value; break;
            case "CRI": cri = value; break;
            case "TEC": tec = value; break;
            case "SAN": san = value; break;
        }

        statusRadar.SetPreviewStatus(hp, atk, def, cri, tec, san);
    }

    private void BuyStatus(string name)
    {
        if (statusRadar == null)
            return;

        StatusTradeOption option = GetOption(name);
        float current = GetStatus(name);

        if (option.buyAmount <= 0f || option.buyPrice <= 0)
        {
            ShowMessage("購入量と購入価格を確認してください。");
            return;
        }

        if (current >= option.maxValue)
        {
            ShowMessage(name + " は上限に達しています。");
            return;
        }

        if (MoneyManager.Instance == null ||
            !MoneyManager.Instance.CanAfford(option.buyPrice))
        {
            ShowMessage("所持金が足りません！");
            return;
        }

        float amount = Mathf.Min(option.buyAmount, option.maxValue - current);

        if (!MoneyManager.Instance.Spend(option.buyPrice))
        {
            ShowMessage("購入に失敗しました。所持金を確認してください。");
            return;
        }

        SetStatus(name, current + amount);
        UpdateUI();
        RefreshStatusButtonLabels();

        ShowMessage(
            name + "を購入！ +" + amount.ToString("F0") +
            " / -" + option.buyPrice.ToString("N0") + " G"
        );
    }

    private void SellStatus(string name)
    {
        if (statusRadar == null)
            return;

        StatusTradeOption option = GetOption(name);
        float current = GetStatus(name);

        if (option.sellAmount <= 0f || option.sellPrice <= 0)
        {
            ShowMessage("売却量と売却価格を確認してください。");
            return;
        }

        if (current <= 0f)
        {
            ShowMessage(name + " はこれ以上売却できません。");
            return;
        }

        if (MoneyManager.Instance == null)
        {
            ShowMessage("MoneyManager が見つかりません。");
            return;
        }

        float amount = Mathf.Min(option.sellAmount, current);

        MoneyManager.Instance.Earn(option.sellPrice);
        SetStatus(name, current - amount);
        UpdateUI();
        RefreshStatusButtonLabels();

        ShowMessage(
            name + "を売却！ -" + amount.ToString("F0") +
            " / +" + option.sellPrice.ToString("N0") + " G"
        );
    }

    private float GetStatus(string name)
    {
        string key = NormalizeName(name);

        if (PlayerStats.Instance != null &&
            PlayerStats.Instance.IsInitialized)
        {
            return PlayerStats.Instance.GetStat(key);
        }

        if (statusRadar == null)
            return 0f;

        switch (key)
        {
            case "HP": return statusRadar.HP;
            case "ATK": return statusRadar.ATK;
            case "DEF": return statusRadar.DEF;
            case "CRI": return statusRadar.CRI;
            case "TEC": return statusRadar.TEC;
            case "SAN": return statusRadar.Other;
            default: return 0f;
        }
    }

    private void SetStatus(string name, float value)
    {
        if (statusRadar == null)
            return;

        string key = NormalizeName(name);
        StatusTradeOption option = GetOption(key);

        value = Mathf.Clamp(value, 0f, option.maxValue);

        if (PlayerStats.Instance != null)
            PlayerStats.Instance.SetStat(key, value);

        float hp = statusRadar.HP;
        float atk = statusRadar.ATK;
        float def = statusRadar.DEF;
        float cri = statusRadar.CRI;
        float tec = statusRadar.TEC;
        float san = statusRadar.Other;

        switch (key)
        {
            case "HP": hp = value; break;
            case "ATK": atk = value; break;
            case "DEF": def = value; break;
            case "CRI": cri = value; break;
            case "TEC": tec = value; break;
            case "SAN": san = value; break;
        }

        statusRadar.SetStatus(hp, atk, def, cri, tec, san);
    }

    private void RefreshRadarFromPlayerStats()
    {
        if (statusRadar == null || PlayerStats.Instance == null)
            return;

        PlayerStats stats = PlayerStats.Instance;

        statusRadar.SetStatus(
            stats.HP,
            stats.ATK,
            stats.DEF,
            stats.CRI,
            stats.TEC,
            stats.SAN
        );
    }

    private void UpdateUI()
    {
        if (MoneyManager.Instance != null)
            MoneyManager.Instance.UpdateMoneyUI();

        if (statusRadar == null)
            return;

        if (hpValueText != null)
            hpValueText.text = "HP  " + statusRadar.HP.ToString("F0");

        if (atkValueText != null)
            atkValueText.text = "ATK  " + statusRadar.ATK.ToString("F0");

        if (defValueText != null)
            defValueText.text = "DEF  " + statusRadar.DEF.ToString("F0");

        if (criValueText != null)
            criValueText.text = "CRI  " + statusRadar.CRI.ToString("F0");

        if (sanValueText != null)
            sanValueText.text = "SAN  " + statusRadar.Other.ToString("F0");

        if (tecValueText != null)
            tecValueText.text = "TEC  " + statusRadar.TEC.ToString("F0");

        GameStatusUI gameStatusUI = FindFirstObjectByType<GameStatusUI>();

        if (gameStatusUI != null)
            gameStatusUI.RefreshFromPlayerStats();
    }

    private void ShowMessage(string message)
    {
        if (messageText != null)
            messageText.text = message;

        Debug.Log(message);
    }

    private float GetCurrentStatusValue(string statusName)
    {
        return GetStatus(statusName);
    }

    public void RefreshStatusButtonLabels()
    {
        Button[] buttons = FindObjectsByType<Button>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (Button button in buttons)
        {
            string objectName = button.gameObject.name;
            bool isBuy = objectName.EndsWith("Buy");
            bool isSell = objectName.EndsWith("Sell");

            if (!isBuy && !isSell)
                continue;

            string key = objectName
                .Replace(" Buy", "")
                .Replace(" Sell", "");

            key = NormalizeName(key);

            if (key != "HP" && key != "ATK" && key != "DEF" &&
                key != "CRI" && key != "SAN" && key != "TEC")
            {
                continue;
            }

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);

            if (label == null)
                continue;

            StatusTradeOption option = GetOption(key);
            float value = GetCurrentStatusValue(key);

            string displayName = key;
            float amount = isBuy ? option.buyAmount : option.sellAmount;
            int price = isBuy ? option.buyPrice : option.sellPrice;
            string priceText = isBuy
                ? "-" + price.ToString("N0") + "G"
                : "+" + price.ToString("N0") + "G";

            label.text =
                displayName + " " + value.ToString("F0") +
                " (" + (isBuy ? "+" : "-") + amount.ToString("F0") +
                ") " + priceText;
        }
    }
}






