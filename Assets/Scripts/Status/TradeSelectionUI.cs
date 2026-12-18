
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TradeSelectionUI : MonoBehaviour
{
    [Header("ページ切り替え")]
    public PageSwitcher pageSwitcher;

    [Header("一覧の下にある確定ボタン")]
    public Button confirmButton;
    public TMP_Text confirmButtonText;

    [Header("ショップ画面内の取引情報")]
    public GameObject tradeInfoPanel;
    public TMP_Text tradeInfoTitleText;
    public TMP_Text tradeInfoValueText;
    public TMP_Text tradeInfoPriceText;
    public Button tradeInfoConfirmButton;
    public Button tradeInfoCancelButton;

    [Header("背景の取引UI")]
    public CanvasGroup backgroundUI;

    [Header("購入確認パネル")]
    public GameObject purchaseConfirmationPanel;
    public TMP_Text purchaseTitleText;
    public TMP_Text purchaseItemTitleText;
    public TMP_Text purchaseDescriptionText;
    public TMP_Text purchaseValueChangeText;
    public TMP_Text purchasePriceLabelText;
    public TMP_Text purchasePriceText;
    public Button purchaseConfirmButton;
    public Button purchaseCancelButton;
    public Button purchaseCloseButton;

    [Header("売却確認パネル")]
    public GameObject sellConfirmationPanel;
    public TMP_Text sellTitleText;
    public TMP_Text sellItemTitleText;
    public TMP_Text sellDescriptionText;
    public Button sellDecreaseAmountButton;
    public TMP_Text sellAmountText;
    public Button sellIncreaseAmountButton;
    public TMP_Text sellValueChangeText;
    public TMP_Text sellGoldLabelText;
    public TMP_Text sellGoldText;
    public Button sellConfirmButton;
    public Button sellCancelButton;
    public Button sellCloseButton;

    [Header("売却数量設定")]
    [Min(1)] public int initialSellAmount = 2;
    [Min(1)] public int maxSellAmount = 99;

    [Header("選択色")]
    public Color selectedColor = new Color(0.55f, 0.85f, 0.9f, 1f);

    private Button selectedButton;
    private Action selectedAction;

    private string selectedName = "";
    private string selectedType = "";
    private string selectedDescription = "";
    private string selectedDisplayTitle = "";

    private int selectedPrice;
    private int sellAmount;

    private float selectedCurrentValue;
    private float selectedAmountPerTrade = 10f;
    private float selectedMaxValue = 100f;

    private Func<float> selectedValueProvider;
    private Action<float> selectedPreviewUpdater;

    private readonly Dictionary<Button, Color> originalColors =
        new Dictionary<Button, Color>();

    public bool HasSelection => selectedButton != null;
    public static bool HasAnySelection { get; private set; }

    private bool IsPurchase => selectedType == "購入";
    private bool IsSell => selectedType == "売却";

    private void Awake()
    {
        sellAmount = Mathf.Max(1, initialSellAmount);

        if (purchaseConfirmationPanel != null)
            purchaseConfirmationPanel.SetActive(false);

        if (tradeInfoPanel != null)
            tradeInfoPanel.SetActive(false);

        if (sellConfirmationPanel != null)
            sellConfirmationPanel.SetActive(false);

        if (confirmButton != null)
            confirmButton.interactable = false;
    }

    private void Start()
    {
        AddListener(confirmButton, ConfirmTrade);
        AddListener(purchaseConfirmButton, ConfirmTrade);
        AddListener(sellConfirmButton, ConfirmTrade);

        AddListener(purchaseCancelButton, CloseConfirmation);
        AddListener(purchaseCloseButton, CloseConfirmation);
        AddListener(sellCancelButton, CloseConfirmation);
        AddListener(sellCloseButton, CloseConfirmation);

        AddListener(sellDecreaseAmountButton, DecreaseSellAmount);
        AddListener(sellIncreaseAmountButton, IncreaseSellAmount);

        AddListener(tradeInfoConfirmButton, OpenConfirmation);
        AddListener(tradeInfoCancelButton, CancelTradeInfo);
    }

    private void AddListener(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
            return;

        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    // 旧形式との互換性
    public void Select(
        Button button,
        string itemName,
        string tradeType,
        Action action,
        string description = "",
        string valueChange = "",
        int price = 0,
        string displayTitle = "")
    {
        Select(
            button, itemName, tradeType, action,
            description, valueChange, price, displayTitle,
            50f, 10f, 100f
        );
    }

    public void SelectLive(
        Button button,
        string itemName,
        string tradeType,
        Action action,
        Func<float> getCurrentValue,
        float amountPerTrade,
        int price,
        string description = "",
        string displayTitle = "",
        float maxValue = 100f,
        Action<float> previewUpdater = null)
    {
        if (getCurrentValue == null)
            return;

        Select(
            button, itemName, tradeType, action,
            description, "",
            price, displayTitle,
            getCurrentValue(),
            amountPerTrade,
            maxValue
        );

        selectedValueProvider = getCurrentValue;
        selectedPreviewUpdater = previewUpdater;

        RefreshSelectedCurrentValue();
        UpdateTradeInfo();
        UpdatePreview();
    }

    public void Select(
        Button button,
        string itemName,
        string tradeType,
        Action action,
        string description,
        string valueChange,
        int price,
        string displayTitle,
        float currentValue,
        float amountPerTrade,
        float maxValue = 100f)
    {
        if (button == null || action == null)
            return;

        if (selectedButton != null)
            RestoreColor(selectedButton);

        selectedButton = button;
        selectedName = itemName;
        selectedType = tradeType;
        selectedAction = action;
        selectedDescription = description;
        selectedPrice = Mathf.Max(0, price);
        selectedDisplayTitle = displayTitle;

        selectedCurrentValue = Mathf.Clamp(currentValue, 0f, Mathf.Max(0f, maxValue));
        selectedAmountPerTrade = Mathf.Max(0f, amountPerTrade);
        selectedMaxValue = Mathf.Max(0f, maxValue);

        selectedValueProvider = null;
        selectedPreviewUpdater = null;

        sellAmount = Mathf.Clamp(
            initialSellAmount, 1, Mathf.Max(1, maxSellAmount));

        HasAnySelection = true;

        if (pageSwitcher != null)
            pageSwitcher.SwitchToPageContaining(button);

        Graphic graphic = button.targetGraphic;

        if (graphic != null)
        {
            if (!originalColors.ContainsKey(button))
                originalColors.Add(button, graphic.color);

            graphic.color = selectedColor;
        }

        if (confirmButton != null)
            confirmButton.interactable = true;

        UpdateConfirmButtonText();
        UpdateTradeInfo();
    }

    private void RefreshSelectedCurrentValue()
    {
        if (selectedValueProvider == null)
            return;

        selectedCurrentValue = Mathf.Clamp(
            selectedValueProvider(),
            0f,
            selectedMaxValue
        );
    }

    private int GetMaxSellAmount()
    {
        if (selectedAmountPerTrade <= 0f || selectedCurrentValue <= 0f)
            return 0;

        int possible = Mathf.CeilToInt(
            selectedCurrentValue / selectedAmountPerTrade
        );

        return Mathf.Clamp(
            possible, 0, Mathf.Max(1, maxSellAmount));
    }

    private void RestoreColor(Button button)
    {
        if (button == null || button.targetGraphic == null)
            return;

        if (originalColors.TryGetValue(button, out Color color))
            button.targetGraphic.color = color;
    }

    private void UpdateConfirmButtonText()
    {
        if (confirmButtonText == null)
            return;

        confirmButtonText.text =
            selectedName + (IsPurchase ? "を購入する" : "を売却する");
    }

    public void OpenConfirmation()
    {
        if (!HasSelection || selectedAction == null)
            return;

        RefreshSelectedCurrentValue();

        if (purchaseConfirmationPanel != null)
            purchaseConfirmationPanel.SetActive(IsPurchase);

        if (sellConfirmationPanel != null)
            sellConfirmationPanel.SetActive(IsSell);

        if (IsPurchase)
        {
            float after = Mathf.Min(
                selectedMaxValue,
                selectedCurrentValue + selectedAmountPerTrade
            );

            if (purchaseTitleText != null)
                purchaseTitleText.text = "ステータスを購入";

            if (purchaseItemTitleText != null)
                purchaseItemTitleText.text = string.IsNullOrEmpty(selectedDisplayTitle)
                    ? selectedName : selectedDisplayTitle;

            if (purchaseDescriptionText != null)
                purchaseDescriptionText.text = selectedDescription;

            if (purchaseValueChangeText != null)
                purchaseValueChangeText.text =
                    $"{selectedCurrentValue:0.##} → {after:0.##}";

            if (purchasePriceLabelText != null)
                purchasePriceLabelText.text = "必要 Gold";

            if (purchasePriceText != null)
                purchasePriceText.text = selectedPrice.ToString("N0") + " G";

            if (purchaseConfirmButton != null)
                purchaseConfirmButton.interactable =
                    selectedAmountPerTrade > 0f &&
                    selectedCurrentValue < selectedMaxValue;

            UpdatePreview();
        }
        else if (IsSell)
        {
            int maxSell = GetMaxSellAmount();

            if (maxSell <= 0)
            {
                CloseConfirmation();
                return;
            }

            sellAmount = Mathf.Clamp(
                initialSellAmount, 1, maxSell);

            UpdateSellPanel();
        }

        if (backgroundUI != null)
        {
            backgroundUI.interactable = false;
            backgroundUI.blocksRaycasts = false;
        }
    }

    private void UpdateSellPanel()
    {
        RefreshSelectedCurrentValue();

        int maxSell = GetMaxSellAmount();

        if (maxSell <= 0)
        {
            sellAmount = 0;

            if (sellAmountText != null)
                sellAmountText.text = "×0";

            if (sellValueChangeText != null)
                sellValueChangeText.text =
                    $"{selectedCurrentValue:0.##} → {selectedCurrentValue:0.##}";

            if (sellGoldText != null)
                sellGoldText.text = "+ 0 G";

            if (sellConfirmButton != null)
                sellConfirmButton.interactable = false;

            if (sellDecreaseAmountButton != null)
                sellDecreaseAmountButton.interactable = false;

            if (sellIncreaseAmountButton != null)
                sellIncreaseAmountButton.interactable = false;

            UpdatePreview();
            return;
        }

        sellAmount = Mathf.Clamp(sellAmount, 1, maxSell);

        if (sellTitleText != null)
            sellTitleText.text = "SELL / " + selectedName;

        if (sellItemTitleText != null)
            sellItemTitleText.text = string.IsNullOrEmpty(selectedDisplayTitle)
                ? selectedName : selectedDisplayTitle;

        if (sellDescriptionText != null)
            sellDescriptionText.text = selectedDescription;

        if (sellAmountText != null)
            sellAmountText.text = "×" + sellAmount;

        // 最後の売却は、残量が売却量未満なら残量だけ減る
        float after = Mathf.Max(
            0f,
            selectedCurrentValue - selectedAmountPerTrade * sellAmount
        );

        if (sellValueChangeText != null)
            sellValueChangeText.text =
                $"{selectedCurrentValue:0.##} → {after:0.##}";

        long totalGold = (long)selectedPrice * sellAmount;

        if (sellGoldLabelText != null)
            sellGoldLabelText.text = "獲得 Gold";

        if (sellGoldText != null)
            sellGoldText.text = "+ " + totalGold.ToString("N0") + " G";

        if (sellDecreaseAmountButton != null)
            sellDecreaseAmountButton.interactable = sellAmount > 1;

        if (sellIncreaseAmountButton != null)
            sellIncreaseAmountButton.interactable = sellAmount < maxSell;

        if (sellConfirmButton != null)
            sellConfirmButton.interactable = selectedAction != null;

        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (selectedPreviewUpdater == null)
            return;

        RefreshSelectedCurrentValue();

        float after;

        if (IsSell)
        {
            after = Mathf.Max(
                0f,
                selectedCurrentValue - selectedAmountPerTrade * sellAmount
            );
        }
        else if (IsPurchase)
        {
            after = Mathf.Min(
                selectedMaxValue,
                selectedCurrentValue + selectedAmountPerTrade
            );
        }
        else
        {
            return;
        }

        selectedPreviewUpdater(after);
    }

    private void DecreaseSellAmount()
    {
        if (!IsSell || sellAmount <= 1)
            return;

        sellAmount--;
        UpdateSellPanel();
    }

    private void IncreaseSellAmount()
    {
        if (!IsSell)
            return;

        RefreshSelectedCurrentValue();

        int maxSell = GetMaxSellAmount();

        if (sellAmount >= maxSell)
            return;

        sellAmount++;
        UpdateSellPanel();
    }

    public void CloseConfirmation()
    {
        if (purchaseConfirmationPanel != null)
            purchaseConfirmationPanel.SetActive(false);

        if (sellConfirmationPanel != null)
            sellConfirmationPanel.SetActive(false);

        if (backgroundUI != null)
        {
            backgroundUI.interactable = true;
            backgroundUI.blocksRaycasts = true;
        }

        if (selectedPreviewUpdater != null)
            selectedPreviewUpdater(float.NaN);
    }

    public void ConfirmTrade()
    {
        if (selectedAction == null)
            return;

        RefreshSelectedCurrentValue();

        bool isSell = IsSell;

        if (isSell)
        {
            int maxSell = GetMaxSellAmount();

            if (maxSell <= 0)
                return;

            sellAmount = Mathf.Clamp(sellAmount, 1, maxSell);
        }

        Action action = selectedAction;
        int repeatCount = isSell ? sellAmount : 1;

        CloseConfirmation();

        // 購入は1回、売却は選択した回数だけ実行
        for (int i = 0; i < repeatCount; i++)
        {
            action.Invoke();
        }

        ClearSelection();
    }

    public void ClearSelection()
    {
        if (selectedButton != null)
            RestoreColor(selectedButton);

        if (selectedPreviewUpdater != null)
            selectedPreviewUpdater(float.NaN);

        selectedButton = null;
        selectedAction = null;
        selectedValueProvider = null;
        selectedPreviewUpdater = null;

        selectedName = "";
        selectedType = "";
        selectedDescription = "";
        selectedDisplayTitle = "";
        selectedPrice = 0;

        HasAnySelection = false;

        if (confirmButton != null)
            confirmButton.interactable = false;

        if (confirmButtonText != null)
            confirmButtonText.text = "選択してください";

        if (tradeInfoPanel != null)
            tradeInfoPanel.SetActive(false);
    }

    public void CancelTradeInfo()
    {
        if (tradeInfoPanel != null)
            tradeInfoPanel.SetActive(false);

        CloseConfirmation();
        ClearSelection();
    }

    private void UpdateTradeInfo()
    {
        if (tradeInfoPanel != null)
            tradeInfoPanel.SetActive(true);

        if (tradeInfoTitleText != null)
        {
            tradeInfoTitleText.text =
                selectedName + (IsPurchase ? " 購入" : " 売却");
        }

        float amount = selectedAmountPerTrade;

        if (IsSell)
            amount *= sellAmount;

        float afterValue = IsPurchase
            ? Mathf.Min(selectedMaxValue, selectedCurrentValue + amount)
            : Mathf.Max(0f, selectedCurrentValue - amount);

        if (tradeInfoValueText != null)
        {
            tradeInfoValueText.text =
                $"現在値：{selectedCurrentValue:0.##} → {afterValue:0.##}";
        }

        if (tradeInfoPriceText != null)
        {
            long totalPrice = IsSell
                ? (long)selectedPrice * sellAmount
                : selectedPrice;

            string label = IsPurchase ? "必要 Gold：" : "獲得 Gold：";

            tradeInfoPriceText.text =
                label + totalPrice.ToString("N0") + " G";
        }
    }
}






