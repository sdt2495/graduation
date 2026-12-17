using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// B-5F HTMLショップを参考に、Unity uGUIの画面を実行時に生成する簡易版。
/// 空のGameObjectに追加して使用。TextMeshPro不要。
/// </summary>
public class B5FShopUIBuilder : MonoBehaviour
{
    const float W = 1440f, H = 810f;
    readonly Color bg = new Color32(8, 18, 26, 255);
    readonly Color panel = new Color32(15, 31, 41, 245);
    readonly Color panel2 = new Color32(20, 41, 52, 255);
    readonly Color cyan = new Color32(103, 225, 235, 255);
    readonly Color muted = new Color32(139, 169, 181, 255);
    readonly Color gold = new Color32(244, 194, 92, 255);
    readonly Color white = new Color32(230, 241, 244, 255);
    readonly Color green = new Color32(102, 221, 173, 255);

    Canvas canvas;
    Font font;
    Text goldText, phaseText, speechText, statusGroupText, detailText, previewText;
    Image[] statFills = new Image[6];
    Text[] statTexts = new Text[6];
    readonly string[] statNames = { "HP", "ATK", "DEF", "CRI", "TEC", "SAN" };
    readonly string[] actionNames = { "COUNTER", "FINISHER", "BURST" };
    readonly string[] actionJp = { "反撃態勢", "決着の一撃", "瞬間火力" };
    readonly string[] actionDesc = {
        "敵の攻撃を受け止め、反撃の機会を作る。",
        "隙を見極めて大きなダメージを与える。",
        "短時間だけ攻撃性能を大きく高める。"
    };
    int selected = -1;
    int group = 0;
    int goldValue = 300;
    int[] stats = { 50, 50, 50, 50, 50, 50 };
    int[] pending = new int[6];
    bool expanded;
    bool customMode;
    string[] plans = { "攻撃特化", "安定重視", "クリティカル型" };

    void Start()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildCanvas();
        BuildScreen();
        Refresh();
    }

    void BuildCanvas()
    {
        canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject go = new GameObject("B5FCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(W, H);
            scaler.matchWidthOrHeight = 0.5f;
        }
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    RectTransform Rect(GameObject go) => go.GetComponent<RectTransform>();

    GameObject Panel(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform r = Rect(go);
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return go;
    }

    Text Label(Transform parent, string name, string value, Vector2 pos, Vector2 size, int fontSize, Color color, TextAnchor align = TextAnchor.MiddleLeft)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform r = Rect(go);
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        Text t = go.GetComponent<Text>();
        t.font = font;
        t.text = value;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    Button Btn(Transform parent, string name, string value, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction click, bool primary = false)
    {
        GameObject go = Panel(parent, name, pos, size, primary ? new Color32(31, 91, 102, 255) : new Color32(24, 45, 57, 255));
        Button b = go.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.normalColor = primary ? new Color32(31, 91, 102, 255) : new Color32(24, 45, 57, 255);
        cb.highlightedColor = new Color32(45, 87, 101, 255);
        cb.pressedColor = new Color32(12, 28, 37, 255);
        cb.selectedColor = cb.highlightedColor;
        b.colors = cb;
        b.onClick.AddListener(click);
        Label(go.transform, "Label", value, Vector2.zero, size - new Vector2(12, 6), 15, primary ? cyan : white, TextAnchor.MiddleCenter);
        return b;
    }

    void BuildScreen()
    {
        Transform root = canvas.transform;
        Panel(root, "B5F_Background", Vector2.zero, new Vector2(W, H), bg);
        // Header
        Panel(root, "Header", new Vector2(0, 354), new Vector2(1360, 82), panel);
        Label(root, "FloorMark", "B–5F /", new Vector2(-565, 372), new Vector2(130, 28), 22, cyan, TextAnchor.MiddleCenter);
        Label(root, "ShopTitle", "MAINTENANCE SHOP", new Vector2(-350, 371), new Vector2(300, 26), 21, white);
        phaseText = Label(root, "Phase", "FACILITY SERVICE / 01 — DISCOVER", new Vector2(-350, 393), new Vector2(300, 18), 10, muted);
        Label(root, "Location", "LOCATION   B-4F", new Vector2(290, 372), new Vector2(160, 34), 14, white);
        goldText = Label(root, "Gold", "300 G", new Vector2(470, 370), new Vector2(120, 35), 22, gold, TextAnchor.MiddleCenter);
        Btn(root, "Reset", "↻ リセット", new Vector2(605, 370), new Vector2(115, 40), ResetAll);

        // Intro and action cards
        Label(root, "HeroEyebrow", "01 / CHOOSE A NEW ABILITY", new Vector2(-470, 305), new Vector2(420, 20), 11, cyan);
        Label(root, "HeroTitle", "SELECT ACTION", new Vector2(-470, 274), new Vector2(420, 42), 29, white);
        Label(root, "HeroDesc", "新しい戦い方を見つける。アクションは無料で1つ獲得できます。", new Vector2(-400, 242), new Vector2(560, 25), 13, muted);
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            float x = -405 + i * 250;
            GameObject card = Panel(root, "ActionCard" + i, new Vector2(x, 150), new Vector2(220, 140), panel2);
            Label(card.transform, "Slot", (i == 0 ? "FIXED" : "RANDOM") + " / 0" + (i + 1), new Vector2(0, 48), new Vector2(190, 18), 10, muted, TextAnchor.MiddleCenter);
            Label(card.transform, "Icon", new[] { "◈", "✦", "⚡" }[i], new Vector2(0, 7), new Vector2(150, 55), 38, cyan, TextAnchor.MiddleCenter);
            Label(card.transform, "ActionName", actionJp[i] + "\n" + actionNames[i] + " / FREE", new Vector2(0, -45), new Vector2(190, 38), 12, white, TextAnchor.MiddleCenter);
            Button b = card.AddComponent<Button>();
            b.onClick.AddListener(() => ChooseAction(index));
            ColorBlock cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color32(140, 220, 230, 255); b.colors = cb;
            if (i > 0) Btn(root, "Reroll" + i, "↻ 20 G", new Vector2(x + 70, 67), new Vector2(95, 30), () => Reroll(index));
        }
        Btn(root, "SkipAction", "アクションを選ばずに個別調整  ›", new Vector2(-405, 67), new Vector2(220, 32), Skip, true);

        // Left status panel
        GameObject left = Panel(root, "PlayerStatusPanel", new Vector2(-425, -105), new Vector2(390, 390), panel);
        Label(left.transform, "StatusTitle", "PLAYER STATUS", new Vector2(-95, 164), new Vector2(170, 25), 16, white);
        Btn(left.transform, "MainTab", "MAIN", new Vector2(40, 164), new Vector2(75, 28), () => SetGroup(0), true);
        Btn(left.transform, "SubTab", "SUB", new Vector2(117, 164), new Vector2(65, 28), () => SetGroup(1));
        Btn(left.transform, "ActTab", "ACT", new Vector2(185, 164), new Vector2(60, 28), () => SetGroup(2));
        Label(left.transform, "RadarSymbol", "◈", new Vector2(0, 65), new Vector2(210, 160), 100, new Color32(64, 135, 150, 255), TextAnchor.MiddleCenter);
        Label(left.transform, "RadarCaption", "CURRENT ┄     PROPOSED ━", new Vector2(0, -20), new Vector2(260, 20), 10, muted, TextAnchor.MiddleCenter);
        for (int i = 0; i < 6; i++)
        {
            int index = i;
            float y = -58 - i * 29;
            Label(left.transform, "StatName" + i, statNames[i], new Vector2(-145, y), new Vector2(58, 22), 12, cyan);
            GameObject barBack = Panel(left.transform, "StatBarBack" + i, new Vector2(0, y), new Vector2(160, 10), new Color32(39, 60, 69, 255));
            GameObject fill = Panel(barBack.transform, "Fill", Vector2.zero, new Vector2(80, 10), cyan);
            statFills[i] = fill.GetComponent<Image>();
            statTexts[i] = Label(left.transform, "StatValue" + i, "50", new Vector2(116, y), new Vector2(40, 22), 12, white, TextAnchor.MiddleRight);
        }

        // Right detail and plans
        GameObject right = Panel(root, "ActionDetailPanel", new Vector2(350, -72), new Vector2(670, 430), panel);
        Btn(right.transform, "Back", "‹ 選択画面", new Vector2(-240, 188), new Vector2(130, 30), Back);
        Btn(right.transform, "Custom", "自由調整", new Vector2(240, 188), new Vector2(110, 30), ToggleCustom, true);
        detailText = Label(right.transform, "ActionDetail", "アクションを選択してください", new Vector2(0, 126), new Vector2(590, 75), 18, white, TextAnchor.MiddleCenter);
        Label(right.transform, "PlanHeader", "RECOMMENDED SETUP / おすすめ調整", new Vector2(-95, 68), new Vector2(400, 28), 15, white);
        Btn(right.transform, "Special", "今回の特価", new Vector2(245, 68), new Vector2(110, 30), () => Say("特価商品を確認してください。"));
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            GameObject plan = Panel(right.transform, "Plan" + i, new Vector2(-210 + i * 210, -15), new Vector2(190, 110), panel2);
            Label(plan.transform, "PlanTitle", plans[i], new Vector2(0, 31), new Vector2(170, 25), 16, cyan, TextAnchor.MiddleCenter);
            Label(plan.transform, "PlanDescription", new[] { "ATKを重点強化", "HPとDEFを強化", "CRIとTECを強化" }[i], new Vector2(0, 0), new Vector2(165, 32), 12, muted, TextAnchor.MiddleCenter);
            Btn(plan.transform, "ApplyPlan", "この構成を選ぶ", new Vector2(0, -34), new Vector2(150, 27), () => ApplyPlan(idx), true);
        }
        previewText = Label(right.transform, "Preview", "調整予定：なし", new Vector2(0, -112), new Vector2(570, 24), 12, muted, TextAnchor.MiddleCenter);
        for (int i = 0; i < 6; i++)
        {
            int idx = i;
            float x = -235 + (i % 3) * 235;
            float y = -155 - (i / 3) * 48;
            Label(right.transform, "AdjustName" + i, statNames[i], new Vector2(x - 48, y), new Vector2(48, 24), 12, cyan, TextAnchor.MiddleCenter);
            Btn(right.transform, "Minus" + i, "−", new Vector2(x, y), new Vector2(35, 30), () => Adjust(idx, -10));
            Btn(right.transform, "Plus" + i, "+", new Vector2(x + 42, y), new Vector2(35, 30), () => Adjust(idx, 10), true);
        }

        // NPC dialogue strip and commit
        GameObject npc = Panel(root, "NPCDialogue", new Vector2(-310, -355), new Vector2(600, 72), panel2);
        Label(npc.transform, "NPCName", "ロイド  /  SHOP ATTENDANT", new Vector2(-190, 20), new Vector2(210, 20), 11, gold);
        speechText = Label(npc.transform, "Speech", "お好みの能力をおひとつ、お選びくださいませ。", new Vector2(40, -9), new Vector2(500, 30), 13, white);
        Btn(root, "Commit", "調整を確定する  ›", new Vector2(500, -355), new Vector2(230, 54), Commit, true);
    }

    void ChooseAction(int i)
    {
        selected = i;
        expanded = true;
        detailText.text = actionNames[i] + " / " + actionJp[i] + "\n" + actionDesc[i];
        Say(actionJp[i] + "を選択しました。おすすめ構成を選ぶか、自由調整を行ってください。");
        Refresh();
    }

    void Reroll(int i)
    {
        if (goldValue < 20) { Say("Goldが足りません。"); return; }
        goldValue -= 20;
        int n = Random.Range(0, actionNames.Length);
        actionNames[i] = actionNames[n];
        actionJp[i] = actionJp[n];
        UpdateGold();
        Say("アクション候補をリロールしました。");
    }

    void Skip() { selected = -1; expanded = true; detailText.text = "自由調整モード\nアクションを選ばずに能力を調整します。"; ToggleCustom(); Say("個別調整を開始します。"); }
    void Back() { selected = -1; expanded = false; customMode = false; detailText.text = "アクションを選択してください"; Say("アクション選択に戻りました。"); }
    void ToggleCustom() { customMode = !customMode; Say(customMode ? "自由調整モードです。＋／−で能力を調整できます。" : "おすすめ構成モードです。"); }
    void SetGroup(int value) { group = value; statusGroupText = null; Say(value == 0 ? "メインステータスを表示中。" : value == 1 ? "サブステータスを表示中。" : "所持アクションを表示中。"); }

    void ApplyPlan(int index)
    {
        pending = new int[6];
        if (index == 0) { pending[1] = 20; pending[2] = -10; }
        else if (index == 1) { pending[0] = 20; pending[2] = 10; pending[1] = -10; }
        else { pending[3] = 20; pending[4] = 10; }
        Say(plans[index] + "を調整予定にしました。");
        Refresh();
    }

    void Adjust(int i, int amount)
    {
        if (!customMode && selected < 0) { Say("先にアクションを選ぶか、個別調整を開始してください。"); return; }
        int next = Mathf.Clamp(stats[i] + pending[i] + amount, 0, 100);
        int actual = next - (stats[i] + pending[i]);
        int price = Mathf.Abs(actual) * (actual > 0 ? 2 : 1);
        if (actual > 0 && goldValue < price) { Say("Goldが足りません。"); return; }
        pending[i] += actual;
        previewText.text = "調整予定：" + (NetCost() >= 0 ? "-" : "+") + Mathf.Abs(NetCost()) + " G";
        Refresh();
    }

    int NetCost()
    {
        int total = 0;
        for (int i = 0; i < pending.Length; i++) total += pending[i] > 0 ? pending[i] * 2 : pending[i];
        return total;
    }

    void Commit()
    {
        int cost = NetCost();
        if (cost > goldValue) { Say("Goldが足りないため確定できません。"); return; }
        goldValue -= cost;
        for (int i = 0; i < stats.Length; i++) stats[i] = Mathf.Clamp(stats[i] + pending[i], 0, 100);
        pending = new int[6];
        if (selected >= 0) Say(actionJp[selected] + "を獲得し、調整を確定しました。");
        else Say("ステータス調整を確定しました。");
        Refresh();
    }

    void ResetAll()
    {
        goldValue = 300;
        stats = new int[] { 50, 50, 50, 50, 50, 50 };
        pending = new int[6];
        selected = -1;
        expanded = false;
        customMode = false;
        detailText.text = "アクションを選択してください";
        UpdateGold(); Refresh();
        Say("ショップをリセットしました。");
    }

    void Refresh()
    {
        if (statFills == null || statFills[0] == null) return;
        for (int i = 0; i < 6; i++)
        {
            int v = Mathf.Clamp(stats[i] + pending[i], 0, 100);
            RectTransform r = statFills[i].rectTransform;
            r.sizeDelta = new Vector2(160f * v / 100f, 10f);
            r.anchoredPosition = new Vector2(-80f + r.sizeDelta.x / 2f, 0);
            statTexts[i].text = v.ToString();
        }
        previewText.text = "調整予定：" + (NetCost() >= 0 ? "-" : "+") + Mathf.Abs(NetCost()) + " G";
        UpdateGold();
    }

    void UpdateGold() { if (goldText != null) goldText.text = goldValue + " G"; }
    void Say(string s) { if (speechText != null) speechText.text = s; }
}
