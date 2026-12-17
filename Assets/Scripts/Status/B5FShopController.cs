using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// B-5F HTMLショップの機能移植用・簡易UI。
/// 空のGameObjectに追加してPlayすると、標準UIと機能を自動生成します。
/// 見た目は仮。既存のPlayerStats/MoneyManagerとはまだ接続していません。
/// </summary>
public class B5FShopController : MonoBehaviour
{
    [Serializable]
    private class StatDef
    {
        public string id, name, group, description;
        public int value, unit, buy, sell, min, max;
        public StatDef(string id, string name, int value, int unit, int buy, int sell, int min, int max, string desc, string group)
        { this.id = id; this.name = name; this.value = value; this.unit = unit; this.buy = buy; this.sell = sell; this.min = min; this.max = max; description = desc; this.group = group; }
    }

    private class ActionDef
    {
        public string id, jp, condition, description;
        public int price;
        public ActionDef(string id, string jp, int price, string condition, string description)
        { this.id = id; this.jp = jp; this.price = price; this.condition = condition; this.description = description; }
    }

    private class PlanDef
    {
        public string name, description;
        public Dictionary<string, int> changes;
        public PlanDef(string n, string d, params object[] pairs)
        {
            name = n; description = d; changes = new Dictionary<string, int>();
            for (int i = 0; i + 1 < pairs.Length; i += 2) changes[(string)pairs[i]] = (int)pairs[i + 1];
        }
    }

    private readonly List<StatDef> defs = new List<StatDef>();
    private readonly List<ActionDef> actions = new List<ActionDef>();
    private readonly Dictionary<string, int> pending = new Dictionary<string, int>();
    private readonly HashSet<string> owned = new HashSet<string>();
    private readonly List<string> offers = new List<string>();
    private readonly Dictionary<string, Text> statLabels = new Dictionary<string, Text>();
    private readonly Dictionary<string, Text> offerLabels = new Dictionary<string, Text>();
    private readonly Dictionary<string, Button> offerButtons = new Dictionary<string, Button>();

    private Canvas canvas;
    private Font font;
    private Text goldText, statusText, detailText, speechText, projectedText, planText, screenTitle;
    private Transform root;
    private int gold = 300;
    private int visit = 1;
    private string selected = "";
    private string group = "main";
    private string mode = "plans";
    private bool expanded;
    private bool customMode;
    private bool specialMode;
    private string[] sale = new string[2];
    private GameObject modalRoot;
    private GameObject completeRoot;
    private GameObject exitRoot;

    private void Start()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        SetupData();
        BuildUI();
        InitShop(true);
    }

    private void SetupData()
    {
        defs.Clear();
        defs.Add(new StatDef("HP", "最大体力", 100, 10, 100, 50, 10, 200, "最大HPを増加。現在HPは最大HPを超えない。", "main"));
        defs.Add(new StatDef("ATK", "攻撃力", 30, 5, 100, 50, 0, 150, "通常攻撃の基礎ダメージに関係する。", "main"));
        defs.Add(new StatDef("DEF", "防御力", 20, 5, 100, 50, 0, 150, "敵から受けるダメージの軽減に関係する。", "main"));
        defs.Add(new StatDef("SAN", "精神力", 100, 5, 80, 40, 0, 100, "精神状態に関係する。戦闘効果は検討中。", "main"));
        defs.Add(new StatDef("CRI", "クリティカル率", 5, 5, 100, 50, 0, 100, "クリティカル発生率に関係する。", "main"));
        defs.Add(new StatDef("TEC", "テクニック", 30, 5, 100, 50, 0, 100, "入力列の矢印数に関係する。", "main"));
        defs.Add(new StatDef("CRD", "クリティカル威力", 0, 10, 100, 50, 0, 150, "クリティカル時のダメージ補正。", "sub"));
        defs.Add(new StatDef("EVA", "回避", 0, 5, 100, 50, 0, 100, "回避性能に関係する。", "sub"));
        defs.Add(new StatDef("LUK", "幸運", 0, 5, 80, 40, 0, 100, "幸運に関係する。効果は検討中。", "sub"));
        defs.Add(new StatDef("CMB", "コンボ補正", 0, 5, 100, 50, 0, 100, "コンボによるダメージ補正。", "sub"));
        defs.Add(new StatDef("REV", "逆境強化", 0, 5, 120, 60, 0, 100, "HP減少時の攻撃力上昇に関係する。", "sub"));
        defs.Add(new StatDef("VAM", "吸血", 0, 5, 120, 60, 0, 100, "攻撃終了時のHP回復量に関係する。", "sub"));
        defs.Add(new StatDef("AMP", "増幅", 0, 5, 100, 50, 0, 100, "増幅に関係する。効果は検討中。", "sub"));

        actions.Clear();
        actions.Add(new ActionDef("COUNTER", "カウンター", 150, "敵の攻撃中、指定タイミングで入力。", "敵の攻撃を中断し、カウンター攻撃を行う。"));
        actions.Add(new ActionDef("FINISHER", "フィニッシャー", 120, "入力列の最後の攻撃に関係する。", "最後の一撃を強化する。発動条件・倍率は検討中。"));
        actions.Add(new ActionDef("BURST", "バースト", 120, "コンボなどの条件を満たしたとき。", "連続攻撃に追加ダメージ。詳細は検討中。"));
        actions.Add(new ActionDef("MERCY", "マーシー", 180, "致死ダメージを受けるとき。", "HP1で耐える。発動回数の単位は検討中。"));
        actions.Add(new ActionDef("REROLL", "リロール", 90, "ショップで候補を更新するとき。", "リロール回数に関係する。戦闘外効果は未実装。"));
        actions.Add(new ActionDef("RANDOM", "ランダム", 100, "未確定。", "抽選系アクションの仮商品。効果は未確定。"));
        foreach (var d in defs) pending[d.id] = 0;
    }

    private void BuildUI()
    {
        var existing = GetComponentInChildren<Canvas>();
        if (existing != null) canvas = existing;
        if (canvas == null)
        {
            var cgo = new GameObject("B5F_FunctionCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
        }
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        root = canvas.transform;
        MakeText("ShopTitle", "B-5F メンテナンスショップ", new Vector2(0, 315), new Vector2(650, 42), 26, TextAnchor.MiddleCenter);
        goldText = MakeText("Gold", "", new Vector2(500, 315), new Vector2(180, 36), 20, TextAnchor.MiddleCenter);
        MakeButton("Reset", "リセット", new Vector2(575, 270), new Vector2(120, 34), () => ConfirmReset());
        MakeText("Instructions", "候補を選択 / リロール20G / 能力調整は確定まで保留", new Vector2(0, 270), new Vector2(620, 30), 16, TextAnchor.MiddleCenter);

        for (int i = 0; i < 3; i++)
        {
            int index = i;
            string name = "Offer" + i;
            offerLabels[name] = MakeText(name + "Label", "", new Vector2(-380 + i * 250, 205), new Vector2(220, 64), 18, TextAnchor.MiddleCenter);
            offerButtons[name] = MakeButton(name, "候補を選択", new Vector2(-380 + i * 250, 160), new Vector2(220, 32), () => ChooseOffer(index));
            if (i > 0) MakeButton("Reroll" + i, "リロール 20G", new Vector2(-380 + i * 250, 120), new Vector2(130, 30), () => Reroll(index));
        }
        MakeButton("Skip", "選ばず個別調整", new Vector2(-380, 120), new Vector2(220, 30), FreeEdit);

        MakeText("StatusHeader", "ステータス", new Vector2(-450, 65), new Vector2(260, 30), 20, TextAnchor.MiddleCenter);
        MakeButton("Main", "MAIN", new Vector2(-525, 25), new Vector2(90, 30), () => SetGroup("main"));
        MakeButton("Sub", "SUB", new Vector2(-430, 25), new Vector2(90, 30), () => SetGroup("sub"));
        MakeButton("Actions", "ACT", new Vector2(-335, 25), new Vector2(90, 30), () => SetGroup("act"));
        statusText = MakeText("StatusList", "", new Vector2(-430, -105), new Vector2(390, 220), 15, TextAnchor.UpperLeft);

        detailText = MakeText("ActionDetail", "アクションを選択してください", new Vector2(285, 65), new Vector2(520, 95), 18, TextAnchor.MiddleCenter);
        planText = MakeText("PlanStatus", "おすすめ構成を選択してください", new Vector2(285, 10), new Vector2(520, 28), 15, TextAnchor.MiddleCenter);
        string[] planNames = { "構成1", "構成2", "構成3" };
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            MakeButton("Plan" + i, planNames[i], new Vector2(100 + i * 185, -45), new Vector2(170, 42), () => SelectPlan(index));
        }
        MakeButton("Special", "特価切替", new Vector2(500, -45), new Vector2(120, 34), ToggleSpecial);
        MakeButton("Custom", "自由調整", new Vector2(500, -88), new Vector2(120, 34), FreeEdit);
        MakeButton("Undo", "調整取消", new Vector2(100, -88), new Vector2(130, 34), UndoPending);

        for (int i = 0; i < defs.Count; i++)
        {
            var d = defs[i];
            float x = 100 + (i % 4) * 125;
            float y = -145 - (i / 4) * 52;
            MakeText("StatName" + d.id, d.id, new Vector2(x - 35, y), new Vector2(55, 25), 14, TextAnchor.MiddleCenter);
            MakeButton("Minus" + d.id, "−" + d.unit, new Vector2(x + 15, y), new Vector2(55, 30), () => Adjust(d.id, -d.unit));
            MakeButton("Plus" + d.id, "+" + d.unit, new Vector2(x + 75, y), new Vector2(55, 30), () => Adjust(d.id, d.unit));
        }
        projectedText = MakeText("ProjectedGold", "", new Vector2(330, -255), new Vector2(300, 30), 17, TextAnchor.MiddleCenter);
        MakeButton("Commit", "確定", new Vector2(500, -300), new Vector2(150, 42), Commit);
        MakeButton("Exit", "退出", new Vector2(330, -300), new Vector2(120, 42), RequestExit);
        MakeButton("Next", "次へ", new Vector2(160, -300), new Vector2(120, 42), LeaveShop);
        speechText = MakeText("NPCMessage", "お好みの能力をお選びください。", new Vector2(-360, -300), new Vector2(520, 45), 15, TextAnchor.MiddleCenter);
    }

    private GameObject MakePanel(string name, Vector2 pos, Vector2 size, Transform parent = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent == null ? root : parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(0.08f, 0.13f, 0.17f, 0.94f);
        return go;
    }

    private Text MakeText(string name, string value, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(root, false);
        var rt = go.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f); rt.pivot = new Vector2(.5f, .5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
        var t = go.GetComponent<Text>(); t.font = font; t.text = value; t.fontSize = fontSize; t.color = Color.white; t.alignment = align; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    private Button MakeButton(string name, string label, Vector2 pos, Vector2 size, Action action)
    {
        var go = MakePanel(name, pos, size);
        var b = go.AddComponent<Button>();
        var cb = b.colors; cb.normalColor = new Color(.18f, .29f, .34f, 1); cb.highlightedColor = new Color(.3f, .48f, .53f, 1); cb.pressedColor = new Color(.1f, .2f, .24f, 1); b.colors = cb;
        var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text)); textGo.transform.SetParent(go.transform, false);
        var rt = textGo.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(4, 2); rt.offsetMax = new Vector2(-4, -2);
        var t = textGo.GetComponent<Text>(); t.font = font; t.text = label; t.fontSize = 14; t.color = Color.white; t.alignment = TextAnchor.MiddleCenter; t.horizontalOverflow = HorizontalWrapMode.Wrap;
        b.onClick.AddListener(() => action());
        return b;
    }

    private StatDef Stat(string id) => defs.Find(d => d.id == id);
    private ActionDef Action(string id) => actions.Find(a => a.id == id);
    private int Current(StatDef d) => Mathf.Clamp(d.value + pending[d.id], d.min, d.max);
    private int Cost(StatDef d, int delta)
    {
        if (delta > 0) return Mathf.CeilToInt(delta / (float)d.unit) * d.buy;
        if (delta < 0) return -Mathf.CeilToInt(-delta / (float)d.unit) * d.sell;
        return 0;
    }
    private int NetCost()
    {
        int total = 0;
        foreach (var d in defs) total += Cost(d, pending[d.id]);
        return total;
    }
    private int ProjectedGold() => gold - NetCost();
    private bool Changed() => pending.Values.Any(v => v != 0);

    private void InitShop(bool reset)
    {
        if (reset)
        {
            gold = 300; owned.Clear(); visit = 1;
            foreach (var d in defs) d.value = d.id == "HP" ? 100 : d.id == "ATK" ? 30 : d.id == "DEF" ? 20 : d.id == "SAN" ? 100 : d.id == "CRI" ? 5 : d.id == "TEC" ? 30 : 0;
        }
        foreach (var d in defs) pending[d.id] = 0;
        selected = ""; expanded = false; customMode = false; specialMode = false; group = "main";
        sale = new[] { defs[UnityEngine.Random.Range(0, defs.Count)].id, defs[UnityEngine.Random.Range(0, defs.Count)].id };
        if (sale[0] == sale[1]) sale[1] = sale[1] == "HP" ? "ATK" : "HP";
        offers.Clear();
        offers.Add("COUNTER");
        offers.Add(SampleAvailable());
        offers.Add(SampleAvailable());
        Refresh();
        Say("お好みの能力をお選びください。");
    }
    private string SampleAvailable()
    {
        var pool = actions.Where(a => !owned.Contains(a.id)).Select(a => a.id).ToList();
        return pool.Count == 0 ? "RANDOM" : pool[UnityEngine.Random.Range(0, pool.Count)];
    }
    private void ChooseOffer(int index)
    {
        if (index < 0 || index >= offers.Count) return;
        selected = offers[index]; expanded = true; customMode = false; specialMode = false;
        var a = Action(selected);
        detailText.text = a.id + " / " + a.jp + "\n" + a.description + "\n条件：" + a.condition + "\n獲得費用：0G";
        planText.text = "おすすめ構成を選ぶか、自由調整してください。";
        Say(a.jp + "を選択しました。獲得は無料です。");
        Refresh();
    }
    private void Reroll(int index)
    {
        if (index == 0 || index >= offers.Count) return;
        if (index == IndexOfSelected()) { Say("選択中の候補はリロールできません。"); return; }
        if (gold < 20) { Say("Goldが足りません。"); return; }
        var pool = actions.Where(a => !owned.Contains(a.id) && a.id != offers[index]).Select(a => a.id).ToList();
        if (pool.Count == 0) { Say("変更できる候補がありません。"); return; }
        gold -= 20; offers[index] = pool[UnityEngine.Random.Range(0, pool.Count)];
        Refresh(); Say("新しい候補をご用意しました。更新費用は20Gです。");
    }
    private int IndexOfSelected() => offers.IndexOf(selected);
    private void FreeEdit()
    {
        expanded = true; customMode = true; selected = "";
        detailText.text = "FREE CUSTOMIZE\nアクションを選ばずに能力を調整できます。";
        planText.text = "自由調整：＋で購入、−で売却";
        Say("個別調整を開始しました。");
        Refresh();
    }
    private void SetGroup(string g) { group = g; Refresh(); }
    private void SelectPlan(int index)
    {
        if (!expanded) { Say("先にアクションを選択するか、個別調整を開始してください。"); return; }
        var plans = GetPlans();
        if (index < 0 || index >= plans.Count) return;
        foreach (var d in defs) pending[d.id] = 0;
        foreach (var kv in plans[index].changes)
        {
            var d = Stat(kv.Key); if (d == null) continue;
            int steps = Mathf.RoundToInt(kv.Value / (float)d.unit);
            pending[d.id] = Mathf.Clamp(steps, Mathf.CeilToInt((d.min - d.value) / (float)d.unit), Mathf.FloorToInt((d.max - d.value) / (float)d.unit)) * d.unit;
        }
        Say(plans[index].name + "を調整予定にしました。");
        Refresh();
    }
    private List<PlanDef> GetPlans()
    {
        if (specialMode)
        {
            string a = sale[0], b = sale[1];
            return new List<PlanDef>{
                new PlanDef("特価を活用","特価ステータスを中心に調整",a,Stat(a).unit*2,a=="DEF"?"TEC":"DEF",-10),
                new PlanDef("特殊性能","もう一つの特価を活用",b,Stat(b).unit*2,"HP",-20),
                new PlanDef("両方を活用","2つの特価を組み合わせ",a,Stat(a).unit,b,Stat(b).unit,a=="ATK"?"DEF":"ATK",-10)
            };
        }
        string key = selected;
        if (key == "COUNTER") return new List<PlanDef> { new PlanDef("反撃特化", "反撃の火力を重視", "ATK", 10, "DEF", -10), new PlanDef("堅実反撃", "耐久と反撃の安定性", "DEF", 10, "HP", 10, "TEC", -15), new PlanDef("会心反撃", "クリティカルを狙う", "CRI", 10, "CRD", 10, "HP", -30) };
        if (key == "FINISHER") return new List<PlanDef> { new PlanDef("決定打", "最後の一撃の基礎火力", "ATK", 15, "DEF", -15), new PlanDef("致命の一撃", "会心性能を高める", "CRI", 10, "CRD", 10, "ATK", -10), new PlanDef("精密動作", "入力列を活用", "TEC", 15, "ATK", 5, "HP", -20) };
        if (key == "BURST") return new List<PlanDef> { new PlanDef("連鎖特化", "入力列とコンボ", "TEC", 10, "CMB", 5, "DEF", -15), new PlanDef("持続攻撃", "攻撃と回復", "VAM", 10, "ATK", 5, "HP", -20), new PlanDef("速攻特化", "攻撃を重視", "ATK", 15, "CMB", 5, "DEF", -15) };
        if (key == "MERCY") return new List<PlanDef> { new PlanDef("背水型", "生存能力を攻撃に活かす", "ATK", 15, "HP", -30), new PlanDef("持久型", "耐久と回復", "HP", 20, "VAM", 5, "TEC", -10), new PlanDef("逆境型", "低HPで火力", "REV", 10, "ATK", 5, "HP", -20) };
        if (key == "REROLL") return new List<PlanDef> { new PlanDef("節約火力", "攻撃を優先", "ATK", 5, "DEF", -10), new PlanDef("精密型", "入力技術を中心に", "TEC", 10, "HP", -20), new PlanDef("堅実型", "耐久を重視", "DEF", 10, "ATK", -10) };
        return new List<PlanDef> { new PlanDef("火力型", "攻撃を軸にする", "ATK", 15, "DEF", -10), new PlanDef("会心型", "会心性能を軸にする", "CRI", 10, "CRD", 10, "HP", -20), new PlanDef("連鎖型", "コンボを軸にする", "TEC", 10, "CMB", 10, "DEF", -10) };
    }
    private void ToggleSpecial() { specialMode = !specialMode; planText.text = specialMode ? "特価構成" : "おすすめ構成"; Say(specialMode ? "今回は " + sale[0] + " と " + sale[1] + " が特価です。" : "おすすめ構成に戻しました。"); }
    private void Adjust(string id, int amount)
    {
        if (!expanded) { Say("先にアクションを選ぶか、個別調整を開始してください。"); return; }
        var d = Stat(id); if (d == null) return;
        int old = Current(d); int next = Mathf.Clamp(old + amount, d.min, d.max);
        int actual = next - old;
        if (actual == 0) { Say("これ以上変更できません。"); return; }
        int oldPending = pending[id]; pending[id] += actual;
        if (ProjectedGold() < 0) { pending[id] = oldPending; Say("Goldが足りません。"); return; }
        Say(d.name + "を" + (actual > 0 ? "購入" : "売却") + "予定にしました。まだ確定されていません。");
        Refresh();
    }
    private void UndoPending() { foreach (var d in defs) pending[d.id] = 0; Say("未確定の調整を取り消しました。"); Refresh(); }
    private void Commit()
    {
        if (!expanded) { Say("先にアクションを選択するか、個別調整を開始してください。"); return; }
        if (ProjectedGold() < 0) { Say("Goldが足りません。"); return; }
        if (string.IsNullOrEmpty(selected) && !Changed()) { Say("確定する内容がありません。"); return; }
        gold = ProjectedGold();
        foreach (var d in defs) d.value = Mathf.Clamp(d.value + pending[d.id], d.min, d.max);
        if (!string.IsNullOrEmpty(selected)) owned.Add(selected);
        foreach (var d in defs) pending[d.id] = 0;
        ShowComplete();
        Refresh();
    }
    private void ShowComplete()
    {
        if (completeRoot != null) Destroy(completeRoot);
        completeRoot = MakePanel("CompletePanel", new Vector2(0, 0), new Vector2(480, 260));
        var t = MakeTextChild(completeRoot.transform, "完了\n調整を反映しました。\n残りGold：" + gold + " G", new Vector2(0, 45), new Vector2(430, 130), 22);
        MakeButtonChild(completeRoot.transform, "次へ", new Vector2(-90, -80), new Vector2(130, 40), LeaveShop);
        MakeButtonChild(completeRoot.transform, "閉じる", new Vector2(90, -80), new Vector2(130, 40), () => { Destroy(completeRoot); completeRoot = null; });
    }
    private void RequestExit()
    {
        if (Changed() || !string.IsNullOrEmpty(selected)) ShowConfirm("ショップを退出しますか？\n未確定の調整は破棄されます。リロールのGoldは戻りません。", () => { foreach (var d in defs) pending[d.id] = 0; selected = ""; LeaveShop(); });
        else LeaveShop();
    }
    private void ConfirmReset() => ShowConfirm("初期状態に戻しますか？", () => InitShop(true));
    private void ShowConfirm(string message, Action yes)
    {
        if (modalRoot != null) Destroy(modalRoot);
        modalRoot = MakePanel("ConfirmPanel", Vector2.zero, new Vector2(460, 220));
        MakeTextChild(modalRoot.transform, message, new Vector2(0, 35), new Vector2(410, 100), 18);
        MakeButtonChild(modalRoot.transform, "戻る", new Vector2(-90, -65), new Vector2(120, 38), () => { Destroy(modalRoot); modalRoot = null; });
        MakeButtonChild(modalRoot.transform, "実行", new Vector2(90, -65), new Vector2(120, 38), () => { Destroy(modalRoot); modalRoot = null; yes(); });
    }
    private void LeaveShop()
    {
        if (exitRoot != null) Destroy(exitRoot);
        exitRoot = MakePanel("ShopClosed", Vector2.zero, new Vector2(520, 260));
        MakeTextChild(exitRoot.transform, "SHOP CLOSED\n所持Gold：" + gold + " G\n獲得アクション：" + owned.Count + "\n戦闘への接続は未実装", new Vector2(0, 45), new Vector2(460, 130), 20);
        MakeButtonChild(exitRoot.transform, "次のショップ（+180G）", new Vector2(-100, -80), new Vector2(200, 38), () => { gold += 180; visit++; Destroy(exitRoot); exitRoot = null; InitShop(false); });
        MakeButtonChild(exitRoot.transform, "最初から", new Vector2(120, -80), new Vector2(120, 38), () => { Destroy(exitRoot); exitRoot = null; InitShop(true); });
    }
    private void Refresh()
    {
        if (goldText != null) goldText.text = "所持Gold：" + gold + " G";
        foreach (var kv in offerLabels)
        {
            int i = int.Parse(kv.Key.Replace("Offer", "").Replace("Label", ""));
            if (i >= offers.Count) continue;
            var a = Action(offers[i]); kv.Value.text = a.jp + "\n" + a.id + " / FREE";
        }
        if (statusText != null)
        {
            if (group == "act") statusText.text = "獲得アクション\n" + (owned.Count == 0 ? "まだ獲得していません。" : string.Join("\n", owned.Select(id => Action(id).jp + " / " + id)));
            else statusText.text = string.Join("\n", defs.Where(d => d.group == group).Select(d => d.id + "  " + d.name + "： " + d.value + " → " + Current(d)));
        }
        if (projectedText != null) projectedText.text = "確定後の所持Gold：" + ProjectedGold() + " G\n調整差額：" + NetCost() + " G";
        if (planText != null && !specialMode && !string.IsNullOrEmpty(selected)) planText.text = selected + " のおすすめ構成";
    }
    private void Say(string message) { if (speechText != null) speechText.text = message; }
    private Text MakeTextChild(Transform parent, string value, Vector2 pos, Vector2 size, int fontSize)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f); rt.pivot = new Vector2(.5f, .5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
        var t = go.GetComponent<Text>(); t.font = font; t.text = value; t.fontSize = fontSize; t.color = Color.white; t.alignment = TextAnchor.MiddleCenter; t.horizontalOverflow = HorizontalWrapMode.Wrap; return t;
    }
    private Button MakeButtonChild(Transform parent, string label, Vector2 pos, Vector2 size, Action action)
    {
        var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button)); go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f); rt.pivot = new Vector2(.5f, .5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(.18f, .32f, .37f, 1);
        go.GetComponent<Button>().onClick.AddListener(() => action());
        MakeTextChild(go.transform, label, Vector2.zero, size, 14); return go.GetComponent<Button>();
    }
}
