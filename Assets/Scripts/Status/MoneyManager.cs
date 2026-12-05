using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class MoneyManager : MonoBehaviour
{
    public static MoneyManager Instance { get; private set; }

    [Header("ƒQ[ƒ€ŠJn‚ÌŠ‹à")]
    public int initialMoney = 100000000;

    // Œ»İ“o˜^‚³‚ê‚Ä‚¢‚éŠ‹àUI
    private List<TMP_Text> moneyTexts = new List<TMP_Text>();

    public int Money { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Money = initialMoney;

        DontDestroyOnLoad(gameObject);

        UpdateMoneyUI();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // Š‹àUI‚ğ“o˜^
    public void RegisterMoneyText(TMP_Text text)
    {
        if (text == null || moneyTexts.Contains(text))
            return;

        moneyTexts.Add(text);

        // “o˜^‚µ‚½UI‚ÉŒ»İ‚ÌŠ‹à‚ğ•\¦
        UpdateSingleMoneyUI(text);
    }

    // Š‹àUI‚Ì“o˜^‚ğ‰ğœ
    public void UnregisterMoneyText(TMP_Text text)
    {
        if (text == null)
            return;

        moneyTexts.Remove(text);
    }

    public bool CanAfford(int price)
    {
        return price >= 0 && Money >= price;
    }

    public bool Spend(int price)
    {
        if (price < 0 || Money < price)
            return false;

        Money -= price;
        UpdateMoneyUI();
        return true;
    }

    public void Earn(int price)
    {
        if (price <= 0)
            return;

        long newMoney = (long)Money + price;

        Money = (int)Math.Min((long)int.MaxValue, newMoney);

        UpdateMoneyUI();
    }

    // “o˜^‚³‚ê‚Ä‚¢‚é‘SUI‚ğXV
    public void UpdateMoneyUI()
    {
        // ”jŠü‚³‚ê‚½UI‚ğƒŠƒXƒg‚©‚çœ‹
        moneyTexts.RemoveAll(text => text == null);

        foreach (TMP_Text text in moneyTexts)
        {
            UpdateSingleMoneyUI(text);
        }
    }

    // ŒÂ•Ê‚ÌUI‚ğXV
    private void UpdateSingleMoneyUI(TMP_Text text)
    {
        if (text != null)
        {
            text.text = "Š‹àF" + Money.ToString("N0") + " G";
        }
    }
}
