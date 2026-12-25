using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.InputSystem;

/// <summary>
/// ノベルゲーム全体の進行を管理するクラス
/// </summary>
public class NovelManager : MonoBehaviour
{
    #region CSV列番号 (あとでcsvReaderに移動?)
    private const int COL_ID = 0;                // ID
    private const int COL_SPEAKER = 1;           // 発言者
    private const int COL_MESSAGE = 2;           // セリフ

    private const int COL_VOICE = 3;             // VOICE再生
    // 立ち絵
    private const int COL_LEFT = 4;
    private const int COL_RIGHT = 5;
    private const int COL_ACTIVE = 6;

    // オーディオ
    private const int COL_SE = 7;                // SE再生
    private const int COL_BGM = 8;               // BGM再生
    private const int COL_AMBIENT = 9;           // 環境音再生
    // 背景
    private const int COL_BG = 10;               // BG画像
    private const int COL_BG_EFFECT = 11;        // BG演出
    private const int COL_BG_TIME = 12;          // BG時間
    // CG
    private const int COL_CG = 13;               // CG画像
    private const int COL_CG_EFFECT = 14;        // CG演出
    private const int COL_CG_TIME = 15;          // CG時間
    // 画面エフェクト
    private const int COL_SCREEN = 16;           // 画面エフェクト色
    private const int COL_SCREEN_EFFECT = 17;    // 画面エフェクト演出
    private const int COL_SCREEN_TIME = 18;      // 画面エフェクト時間
    // 待機
    private const int COL_WAIT = 19;             // 待機時間
    // 選択肢
    private const int COL_CHOICE1 = 20;          // 選択肢1テキスト
    private const int COL_CHOICE1_ID = 21;       // 選択肢1ジャンプID
    private const int COL_CHOICE2 = 22;          // 選択肢2テキスト
    private const int COL_CHOICE2_ID = 23;       // 選択肢2ジャンプID
    // ジャンプ
    private const int COL_JUMP = 24;             // 選択肢2ジャンプID
    // カットイン (登場)
    private const int COL_CUTIN_IMAGE = 25;      // カットイン画像
    private const int COL_CUTIN_IN_SLIDE = 26;   // カットインスライド方向
    private const int COL_CUTIN_IN_FADE = 27;    // カットインフェード
    private const int COL_CUTIN_IN_TIME = 28;    // カットイン時間
    // メッセージウィンドウ
    private const int COL_MESSAGE_WINDOW = 29;   // メッセージウィンドウ画像
    #endregion

    [Header("csvReader")]
    [SerializeField] private CSVReader csvReader;                            // CSVを読み込むスクリプト
    // ★ テキスト★
    [Header("TextTyper")]
    [SerializeField] private TextTyper textTyper;                            // 一文字ずつ表示するスクリプト

    [Header("NovelSystemSEManager")]
    [SerializeField] private NovelSystemSEManager systemSEManager;           // システムSEを再生するスクリプト

    [Header("BackLogManager")]
    [SerializeField] private BackLogManager backLogManager;                  // ログを遡るスクリプト
    // ★キャラクター ★
    [Header("NovelCharacterManager")]
    [SerializeField] private NovelCharacterManager characterManager;         // 立ち絵を表示するスクリプト
    // ★オーディオ★
    [Header("NovelVoiceManager")]
    [SerializeField] private NovelVoiceManager voiceManager;                 // 音声を再生するスクリプト

    [Header("NovelSEManager")]
    [SerializeField] private NovelSEManager seManager;                       // SEを再生するスクリプト

    [Header("NovelBGMManager")]
    [SerializeField] private NovelBGMManager bgmManager;                     // BGMを再生するスクリプト

    [Header("NovelAmbientManager")]
    [SerializeField] private NovelAmbientManager ambientManager;             // 環境音を再生するスクリプト
    // ★イメージ★
    [Header("NovelBackgroundManager")]
    [SerializeField] private NovelBackgroundManager backgroundManager;       // BGを表示するスクリプト

    [Header("NovelCGManager")]
    [SerializeField] private NovelCGManager cgManager;                       // CGを表示するスクリプト

    [Header("NovelScreenEffectManager")]
    [SerializeField] private NovelScreenEffectManager screenEffectManager;   // スクリーンエフェクトを表示するスクリプト

    [Header("NovelCutInManager")]
    [SerializeField] private NovelCutInManager cutInManager;                 // カットインを表示するスクリプト

    // ★選択肢★
    [Header("ChoiceManager")]
    [SerializeField] private ChoiceManager choiceManager;                    // 選択肢のスクリプト


    [Header("──────────────────────────────")]
    [Header("会話UI (全体)")]
    [SerializeField] private GameObject vnContents;
    [Header("会話全体フェード")]
    [SerializeField] private CanvasGroup conversationCanvasGroup;
    [SerializeField] private float conversationFadeTime = 0.3f;  // フェードイン＆アウト完了時間
    [Space(5)]

    [Header("名前表示")]
    [SerializeField] private TextMeshProUGUI nameText;   // 発言者の名前

    [Header("メッセージUI (全体)")]
    [SerializeField] private GameObject messageUI;   // メッセージUIまとめて

    [Header("ウィンドウの枠")]
    [SerializeField] private Image messageWindowImage;
    [Space(5)]
    [SerializeField] private Image leftTailImage;
    [SerializeField] private Image rightTailImage;
    // ウィンドウ画像
    private const string MESSAGE_WINDOW_PATH = "MessageWindow/";
    private const string DEFAULT_MESSAGE_WINDOW = "Default"; // デフォルトのメッセージウィンドウ画像の名前

    [Header("次へマーク")]
    [SerializeField] private GameObject nextMark;

    [Header("ボタン")]
    [SerializeField] private UnityEngine.UI.Button autoButton;
    [SerializeField] private UnityEngine.UI.Button skipButton;
    [SerializeField] private UnityEngine.UI.Button backLogButton;
    [SerializeField] private UnityEngine.UI.Button messageButton;

    [Header("ボタン色")]
    [SerializeField] private Color normalButtonColor = Color.white;
    [SerializeField] private Color activeButtonColor = Color.green;

    [Header("──────────────────────────────")]
    [Header("音声の終了を待つか？")]
    [SerializeField] private bool waitVoiceEnd = true;

    [Header("自動「 」追加機能")]
    [SerializeField] private bool useQuotation = false;

    [Header("Skip Settings")]
    [SerializeField] private bool skipWhilePressed = true; // true：スキップは長押し中のみ / false：スキップは切替
    private bool skipButtonToggled = false; // ボクリックによるスキップ切替状態

    [Header("──────────────────────────────")]
    [Header("スキップモード中の待機時間")]
    [SerializeField] private float skipWaitTime = 0.1f;  // スキップモード待機時間
    [Header("スキップモード中の演出時間")]
    [SerializeField] private float SKIP_TRANSITION_TIME = 0.05f;    // スキップ中の演出時間


    [Header("──────────────────────────────")]
    [Header("Input System")]
    [SerializeField] private InputActionAsset inputActions; // Input Actionsアセット

    private InputActionMap novelActionMap; // ノベルパート用のアクションマップ




    private float autoTimer = 0f;            // オートモードタイマー
    private bool autoWaiting = false;        // オートタイマーが動いているか

    private int currentLine = 1;             // 現在読んでいる行番号 (0行目はCSVの項目名なのでスキップ)
    private bool isDisplayingLine = false;   // 表示中の行数

    private bool messageVisible = true;      // ウィンドウの表示
    private float messageWindowAlpha = 1f;   // ウィンドウ不透明度 (設定画面から設定)

    private bool waitingVoice = false;       // 音声待ち

    private int choiceSourceLine = -1;       // 選択肢を表示した元のCSV行

    private bool isConversationActive = false; // イベント？関連


    #region プロパティ
    public bool IsAutoMode => playMode == PlayMode.Auto;
    public bool IsSkipMode => playMode == PlayMode.Skip;
    #endregion

    #region イベント

    // コールバック = 「今回この会話を呼び出した人に、会話が終わったら次の処理をしてもらう」
    private System.Action conversationFinishedCallback;

    #endregion


    #region 指定したCSVで会話を開始する
    /// <summary>
    /// 指定したCSVで会話を開始する
    /// </summary>
    public void StartConversation(string csvName, System.Action onFinished)
    {
        // すでに会話中なら開始しない
        if (isConversationActive)
            return;

        // CSVを読み込む
        csvReader.LoadCSV(csvName);
        // CSVが正常に読み込めなかった場合
        if (csvReader.GetCount() <= 1)
        {
            Debug.LogError($"会話を開始できませんでした : {csvName}");
            return;
        }

        // 会話中にする
        isConversationActive = true;

        // ノベル用の入力を有効化
        novelActionMap.Enable();

        // 会話終了後に実行する処理を保存
        conversationFinishedCallback = onFinished;

        // vnContentsを表示
        vnContents.SetActive(true);

        // フェードイン
        conversationCanvasGroup.alpha = 0f;
        StartCoroutine(FadeInConversation());

        // 最初の行(0を飛ばす)
        currentLine = 1;

        // 選択肢の状態をリセット
        choiceSourceLine = -1;

        // デフォルトのウィンドウ画像に戻す
        SetMessageWindowImage("DEFAULT");
        // メッセージウィンドウを表示
        SetMessageWindow(true);

        // 次へマーク更新
        UpdateNextMark();

        // 会話開始
        AdvanceMessage();
    }
    #endregion


    #region 会話を終了する

    /// <summary>
    /// 会話を終了する
    /// </summary>
    public void EndConversation()
    {
        // 会話中でなければ何もしない
        if (!isConversationActive)
            return;

        // フェードアウトコルーチン開始
        StartCoroutine(EndConversationCoroutine());
    }


    private IEnumerator EndConversationCoroutine()
    {
        // 会話終了状態にする
        isConversationActive = false;

        // ノベル用の入力を無効化
        novelActionMap.Disable();

        // Auto / Skip解除
        skipButtonToggled = false;
        SetAutoMode(false);
        SetSkipMode(false);

        // 選択肢を非表示
        choiceManager?.HideChoices();

        // メッセージウィンドウを非表示
        SetMessageWindow(false);

        // 次へマーク更新
        UpdateNextMark();

        // 立ち絵を画面外へ退場
        if (characterManager != null)
        {
            //立ち絵を退場させる
            yield return characterManager.ExitAllCharactersFast();
        }

        // Canvas全体をフェードアウト
        yield return FadeOutConversation();

        // Canvasを非表示
        vnContents.SetActive(false);

        // 会話終了後の処理
        conversationFinishedCallback?.Invoke();

        // 処理を使い終わったら消す
        conversationFinishedCallback = null;
    }
    #endregion


    #region 会話全体フェード

    /// <summary>
    /// 会話Canvas全体を透明な状態から徐々に表示する
    /// </summary>
    IEnumerator FadeInConversation()
    {
        // CanvasGroupが設定されていない場合は処理しない
        if (conversationCanvasGroup == null)
            yield break;

        // 開始時は完全に透明
        conversationCanvasGroup.alpha = 0f;

        // 経過時間
        float time = 0f;
        // 指定したフェード時間が経過するまで繰り返す
        while (time < conversationFadeTime)
        {
            // 経過時間を加算
            time += Time.deltaTime;
            // 経過時間に応じて透明度を0 → 1へ変化させる
            conversationCanvasGroup.alpha = Mathf.Lerp(0f, 1f, time / conversationFadeTime);

            // 1フレーム待つ
            yield return null;
        }
        // 最後に完全に表示する
        conversationCanvasGroup.alpha = 1f;
    }


    /// <summary>
    /// 会話Canvas全体を徐々に透明にして非表示にする
    /// </summary>
    IEnumerator FadeOutConversation()
    {
        // CanvasGroupが設定されていない場合は処理しない
        if (conversationCanvasGroup == null)
            yield break;

        // フェード開始時の透明度を取得
        float startAlpha = conversationCanvasGroup.alpha;

        // 経過時間
        float time = 0f;
        // 指定したフェード時間が経過するまで繰り返す
        while (time < conversationFadeTime)
        {
            // 経過時間を加算
            time += Time.deltaTime;
            // 経過時間に応じて現在の透明度 → 0へ変化させる
            conversationCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, time / conversationFadeTime);

            // 1フレーム待つ
            yield return null;
        }
        // 最後に完全に透明にする
        conversationCanvasGroup.alpha = 0f;
    }
    #endregion


    #region 状態遷移

    /// <summary>
    /// 現在の画面状態 (状態遷移)
    /// </summary>
    private enum NovelState
    {
        Normal,    // 通常
        BackLog    // バックログ表示中       
    }
    private NovelState state = NovelState.Normal;    // 現在の状態

    /// <summary>
    /// メッセージ送りモード
    /// </summary>
    private enum PlayMode
    {
        Normal,
        Auto,
        Skip
    }
    private PlayMode playMode = PlayMode.Normal;     // 現在のモード
    #endregion


    #region 初期設定とイベント登録
    void Start()
    {
        // メッセージウィンドウ透明度設定
        SetMessageWindowAlpha();
        // 設定変更イベント登録
        if (TextSettingsManager.Instance != null)
        {
            TextSettingsManager.Instance.OnMessageWindowOpacityChanged += OnMessageWindowOpacityChanged;
        }


        // Input Actionsが設定されているか確認
        if (inputActions == null)
        {
            Debug.LogError("Input Actionsが設定されていません。");
            return;
        }

        // ノベル用のAction Mapを取得
        novelActionMap = inputActions.FindActionMap("Novel", true);


        // イベント登録 (TextTyperの終了イベントを受け取る)
        textTyper.OnTypingFinished += OnTypingFinished;

        // イベント登録 (ChoiceManagerの終了イベントを受け取る)
        choiceManager.OnChoiceSelected += OnChoiceSelected;

        // ボタン表示更新
        UpdateButtonView();

        //「次へ」アイコン
        UpdateNextMark();


        // 会話開始前はVNCanvasを非表示
        vnContents.SetActive(false);
    }

    void OnDestroy()
    {
        // イベント登録解除
        textTyper.OnTypingFinished -= OnTypingFinished; // 文字が表示し終わった

        choiceManager.OnChoiceSelected -= OnChoiceSelected; // 選択肢を選んだ

        if (TextSettingsManager.Instance != null)
        {
            TextSettingsManager.Instance.OnMessageWindowOpacityChanged -= OnMessageWindowOpacityChanged; // ウィンドウ不透明度
        }

        // ノベル用のAction Mapを無効化
        if (novelActionMap != null)
            novelActionMap.Disable();
    }
    #endregion


    #region 文字送り終了時

    /// <summary>
    /// 文字送り終了時
    /// </summary>
    void OnTypingFinished()
    {
        // 現在表示した行
        int displayedLine = currentLine - 1;

        string[] line = csvReader.GetLine(displayedLine);
        // 選択肢がある場合
        if (!string.IsNullOrEmpty(line[COL_CHOICE1]) ||
            !string.IsNullOrEmpty(line[COL_CHOICE2]))
        {
            ShowChoices(line);
            return;
        }

        // 通常

        //「次へ」アイコン
        UpdateNextMark();
        // 待機開始
        BeginNextLineWait();
    }
    #endregion


    #region 選択肢
    /// <summary>
    /// 選択肢を画面に表示する
    /// </summary>
    void ShowChoices(string[] line)
    {
        // オート・スキップ解除
        SetAutoMode(false);
        SetSkipMode(false);

        choiceManager.ShowChoices(
            line[COL_CHOICE1],
            line[COL_CHOICE1_ID],
            line[COL_CHOICE2],
            line[COL_CHOICE2_ID]
        );
        //「次へ」アイコン
        UpdateNextMark();
    }

    /// <summary>
    /// 選択肢が選ばれたときに、指定されたIDの行へジャンプする
    /// </summary>
    public void OnChoiceSelected(string jumpID)
    {
        // 選択肢を非表示にする
        choiceManager.HideChoices();

        int nextLine = -1;

        // 優先順位1：選択された選択肢のジャンプ先ID
        if (!string.IsNullOrEmpty(jumpID))
        {
            nextLine = FindLineByID(jumpID);
        }

        // 優先順位2：選択肢のジャンプ先がない場合、Jump列を確認
        if (nextLine == -1 && choiceSourceLine >= 1)
        {
            string[] sourceLine = csvReader.GetLine(choiceSourceLine);

            if (sourceLine != null &&
                sourceLine.Length > COL_JUMP &&
                !string.IsNullOrEmpty(sourceLine[COL_JUMP]))
            {
                nextLine = FindLineByID(sourceLine[COL_JUMP]);
            }
        }

        // 優先順位3：どちらにも有効なジャンプ先がなければ次の行へ
        if (nextLine == -1)
        {
            nextLine = choiceSourceLine + 1;
        }

        // ジャンプ先を設定
        currentLine = nextLine;

        // 元の行番号をリセット
        choiceSourceLine = -1;

        // ジャンプ先の行からシナリオを再開する
        AdvanceMessage();
    }
    #endregion


    #region Update()
    void Update()
    {
        // 会話中でなければ何もしない
        if (!isConversationActive)
            return;

        // 設定画面が開いている間は処理を停止
        if (ConfigSceneController.IsConfigOpen)
            return;

        // 状態遷移
        switch (state)
        {
            case NovelState.Normal:

                // 通常時の入力処理
                UpdateInput();
                // オート・スキップの更新
                UpdateAutoMode();

                break;

            case NovelState.BackLog:

                // バックログ中の操作
                UpdateBackLogInput();

                break;
        }
    }
    #endregion


    #region Updateを分割

    /// <summary>
    /// プレイヤーからの入力を処理する
    /// </summary>
    /// <summary>
    /// ノベルパートの入力処理
    /// </summary>
    void UpdateInput()
    {
        // マウス左クリックでメッセージ送り
        // UIボタン上でのクリックは除外する
        if (novelActionMap.FindAction("ClickAdvance").WasPressedThisFrame())
        {
            if (!choiceManager.IsShowing && !IsPointerOverButton())
            {
                HandleAdvanceInput();
            }
        }

        // キーボード・コントローラーでメッセージ送り
        if (!choiceManager.IsShowing &&
            novelActionMap.FindAction("Advance").WasPressedThisFrame())
        {
            HandleAdvanceInput();
        }

        // オートモード切替
        if (novelActionMap.FindAction("Auto").WasPressedThisFrame())
        {
            OnClickAutoButton();
        }

        // スキップモード
        if (skipWhilePressed)
        {
            // キー入力は押している間だけ有効
            bool isSkipKeyPressed = novelActionMap.FindAction("Skip").IsPressed();

            // ボタン切替がON、またはキーを押している間はスキップ
            SetSkipMode(skipButtonToggled || isSkipKeyPressed);
        }
        else
        {
            // キー入力も切替式
            if (novelActionMap.FindAction("Skip").WasPressedThisFrame())
            {
                OnClickSkipButton();
            }
        }

        // メッセージウィンドウ表示切替
        if (novelActionMap.FindAction("ToggleMessage").WasPressedThisFrame())
        {
            OnClickMessageWindowButton();
        }

        // バックログ表示
        if (novelActionMap.FindAction("BackLog").WasPressedThisFrame())
        {
            OnClickBackLogButton();
        }

        // マウスホイールによる操作
        float scroll = novelActionMap.FindAction("MouseScroll").ReadValue<float>();

        if (!choiceManager.IsShowing)
        {
            if (scroll < 0)
            {
                HandleAdvanceInput();
            }
            else if (scroll > 0)
            {
                OnClickBackLogButton();
            }
        }
    }

    /// <summary>
    /// メッセージ送り入力の共通処理
    /// </summary>
    void HandleAdvanceInput()
    {
        // メッセージウィンドウが非表示なら表示する
        if (!messageVisible)
        {
            SetMessageWindow(true);
            return;
        }

        // メッセージを進める
        AdvanceMessage();
    }

    /// <summary>
    /// オートモードのタイマーを更新する
    /// </summary>
    void UpdateAutoMode()
    {
        // ウィンドウ非表示中はオート進行しない
        if (!messageVisible)
            return;
        // 「オートでもスキップでもない」または「待機中でない」ならreturn
        if ((!IsAutoMode && !IsSkipMode) || !autoWaiting)
            return;

        // Auto時のみボイス待ち
        if (IsAutoMode && waitVoiceEnd)
        {
            if (voiceManager != null && voiceManager.IsPlayingVoice)
            {
                waitingVoice = true;
                return;
            }

            // ボイス終了した瞬間
            if (waitingVoice)
            {
                waitingVoice = false;
                autoTimer = 0f;
            }
        }

        // タイマーを進める
        autoTimer += Time.deltaTime;

        // スキップモード中なら skipWaitTime、falseならautoWaitTime (条件 ? 条件がtrueの場合 : 条件がfalseの場合)
        float waitTime = playMode == PlayMode.Skip ? skipWaitTime : TextSettingsManager.Instance.GetAutoSpeed();

        // 待機時間を超えたら
        if (autoTimer >= waitTime)
        {
            // 待機終了
            autoWaiting = false;
            autoTimer = 0f;

            // メッセージを進める
            AdvanceMessage();
        }
    }


    /// <summary>
    /// マウスカーソルの位置にButtonがあるか確認
    /// </summary>
    bool IsPointerOverButton()
    {
        // EventSystemが存在しない場合
        if (EventSystem.current == null)
            return false;

        // マウス位置を取得
        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition
        };

        // Raycast結果を格納するリスト
        var results = new System.Collections.Generic.List<RaycastResult>();

        // マウス位置にあるUIをすべて取得
        EventSystem.current.RaycastAll(pointerData, results);

        // RaycastされたUIを確認
        foreach (RaycastResult result in results)
        {
            // 自分自身または親にButtonがあるか確認
            Button button = result.gameObject.GetComponentInParent<Button>();

            // Buttonが見つかった
            if (button != null)
            {
                return true;
            }
        }

        // Buttonはなかった
        return false;
    }
    #endregion


    #region 次のメッセージへ進む

    /// <summary>
    /// メッセージを進める
    /// </summary>
    void AdvanceMessage()
    {
        // 演出処理中なら進めない
        if (isDisplayingLine)
            return;
        // 選択肢表示中は通常のメッセージ送りをしない
        if (choiceManager != null && choiceManager.IsShowing)
            return;

        //「次へ」アイコン
        UpdateNextMark();

        // 文字送り中なら全文表示
        if (textTyper.IsTyping)
        {
            textTyper.Skip();
            return;
        }

        // CSVの最後まで読んだら終了
        if (currentLine >= csvReader.GetCount())
        {
            Debug.Log("CSVの最後まで読みました。");

            // 会話を終了
            EndConversation();
            return;
        }

        // 次の文章へ進むSE
        systemSEManager?.PlayNextLineSE();

        // 現在の行を表示
        StartCoroutine(DisplayCurrentLine());
    }


    /// <summary>
    /// CSVのIDから行番号を探す
    /// </summary>
    private int FindLineByID(string id)
    {
        if (string.IsNullOrEmpty(id))
            return -1;

        for (int i = 1; i < csvReader.GetCount(); i++)
        {
            string[] line = csvReader.GetLine(i);

            if (line[COL_ID] == id)
            {
                return i;
            }
        }

        Debug.LogWarning("指定されたIDが見つかりません: " + id);

        return -1;
    }


    /// <summary>
    /// 現在の行を表示する
    /// </summary>
    IEnumerator DisplayCurrentLine()
    {
        isDisplayingLine = true;

        // 現在の行を取得
        string[] line = csvReader.GetLine(currentLine);

        // メッセージウィンドウ画像を変更
        if (!string.IsNullOrEmpty(line[COL_MESSAGE_WINDOW]))
        {
            SetMessageWindowImage(line[COL_MESSAGE_WINDOW]);
        }

        // 演出前のメッセージUI表示状態を保存
        bool messageWasVisible = messageVisible;


        // BG表示の方法を取得 (誤字ならInstance表示)
        if (!System.Enum.TryParse(line[COL_BG_EFFECT], true, out TransitionType bgTransition))
        {
            bgTransition = TransitionType.Instant;
        }
        // BG演出時間が0秒ならInstant
        CheckInstantTransition(line[COL_BG_TIME], ref bgTransition);

        // CG表示の方法を取得 (誤字ならInstance表示)
        if (!System.Enum.TryParse(line[COL_CG_EFFECT], true, out TransitionType cgTransition))
        {
            cgTransition = TransitionType.Instant;
        }
        // CG演出時間が0秒ならInstant
        CheckInstantTransition(line[COL_CG_TIME], ref cgTransition);


        // 画面エフェクト表示の方法を取得 (誤字ならInstance表示)
        if (!System.Enum.TryParse(line[COL_SCREEN_EFFECT], true, out TransitionType screenTransition))
        {
            screenTransition = TransitionType.Instant;
        }
        // 画面エフェクト時間が0秒ならInstant
        CheckInstantTransition(line[COL_SCREEN_TIME], ref screenTransition);


        // 演出があるか確認 (Instantの場合はUIを非表示にしない)
        bool hasEffect =
            (!string.IsNullOrEmpty(line[COL_BG]) && bgTransition != TransitionType.Instant) ||
            (!string.IsNullOrEmpty(line[COL_CG]) && cgTransition != TransitionType.Instant) ||
            (!string.IsNullOrEmpty(line[COL_SCREEN]) && screenTransition != TransitionType.Instant);
        // 演出中はメッセージUIを非表示
        if (hasEffect)
        {
            messageUI.SetActive(false);
        }


        // ボイス再生 (スキップモード中は音声を再生しない)
        if (!IsSkipMode)
        {
            voiceManager?.PlayVoice(line[COL_VOICE]);
        }
        // SE再生
        seManager?.PlaySE(line[COL_SE]);
        // BGM再生
        bgmManager?.PlayBGM(line[COL_BGM]);
        // 環境音再生
        ambientManager?.PlayAmbient(line[COL_AMBIENT]);


        // BG演出時間を取得 (スキップ中でも、もともとInstantならInstantのまま)
        float? bgTime = GetTransitionTime(line[COL_BG_TIME], bgTransition);
        // BG表示 (演出が終わるまで待つ)
        if (!string.IsNullOrEmpty(line[COL_BG]))
        {
            // 背景変更開始前は、現在の立ち絵をそのまま表示しておく。
            // 新しい背景が前面に出てくることで、背景変更中に立ち絵が背景の下へ隠れていく。
            yield return backgroundManager?.ChangeBackground(line[COL_BG], bgTransition, bgTime);
        }

        // 立ち絵表示
        if (characterManager != null)
        {
            // 左・右の立ち絵とActiveを渡す
            yield return characterManager.UpdateCharacters(line[COL_LEFT], line[COL_RIGHT], line[COL_ACTIVE]);
        }

        // カットイン表示・退場
        yield return ShowCutInFromCSV(line);

        // CG演出時間を取得 (スキップ中でも、もともとInstantならInstantのまま)
        float? cgTime = GetTransitionTime(line[COL_CG_TIME], cgTransition);
        // CG表示
        if (line[COL_CG] == "NONE")
        {
            if (cgManager != null)
            {
                // CG非表示
                yield return cgManager.HideCG(cgTransition, cgTime);
            }
        }
        else if (!string.IsNullOrEmpty(line[COL_CG]))
        {
            if (cgManager != null)
            {
                // CG表示
                yield return cgManager.ShowCG(line[COL_CG], cgTransition, cgTime);
            }
        }

        // 画面エフェクト時間を取得 (スキップ中でも、もともとInstantならInstantのまま)
        float? screenTime = GetTransitionTime(line[COL_SCREEN_TIME], screenTransition);
        // 画面エフェクト
        switch (line[COL_SCREEN])
        {
            case "BLACK":
                // 暗転
                if (screenEffectManager != null)
                {
                    yield return screenEffectManager.Show(Color.black, screenTransition, screenTime);
                }
                break;

            case "WHITE":
                // ホワイトアウト
                if (screenEffectManager != null)
                {
                    yield return screenEffectManager.Show(Color.white, screenTransition, screenTime);
                }
                break;

            case "NONE":
                // 暗転解除
                if (screenEffectManager != null)
                {
                    yield return screenEffectManager.Hide(screenTransition, screenTime);
                }
                break;
        }

        // 演出後に待機 (待機時間の指定があれば待機)
        if (!string.IsNullOrEmpty(line[COL_WAIT]))
        {
            float waitTime = float.Parse(line[COL_WAIT]);
            if (IsSkipMode)
            {
                waitTime = SKIP_TRANSITION_TIME;
            }

            yield return new WaitForSeconds(waitTime);
        }


        // 演出終了後、演出前の状態に戻す
        if (hasEffect && messageWasVisible)
        {
            messageUI.SetActive(true);
        }

        // デバッグを表示
        Debug.Log(line[COL_ID] + " : " + line[COL_SPEAKER] + " : " + line[COL_MESSAGE]);

        // 現在の行にセリフがあるか確認
        bool hasMessage = !string.IsNullOrEmpty(line[COL_MESSAGE]);
        // セリフがある場合
        if (hasMessage)
        {
            // 発言者を表示
            ShowSpeaker(line[COL_SPEAKER]);

            // CSVから元のセリフを取得
            string message = line[COL_MESSAGE];

            // useQuotationがtrueなら、従来通り「 」や空白を追加
            if (useQuotation)
            {
                // 発言者がいる場合は「 」を付ける
                if (!string.IsNullOrEmpty(line[COL_SPEAKER]))
                {
                    //「セリフ」
                    message = "「" + message + "」";
                }
                else
                {
                    //　セリフ
                    message = "　" + message;
                }
            }
            // セリフを表示
            ShowMessage(message);

            // バックログにログを追加
            backLogManager.AddLog(line[COL_SPEAKER], message, line[COL_VOICE]);
        }



        // 選択肢があるか確認
        bool hasChoice =
            !string.IsNullOrEmpty(line[COL_CHOICE1]) ||
            !string.IsNullOrEmpty(line[COL_CHOICE2]);

        // 選択肢がある場合
        if (hasChoice)
        {
            // 選択肢を表示した元の行を記録
            choiceSourceLine = currentLine;

            // 選択肢を表示する
            // ジャンプ先の決定は選択時に行う
            isDisplayingLine = false;
            ShowChoices(line);
        }
        else
        {
            // 選択肢がない場合はJump列を確認
            if (!string.IsNullOrEmpty(line[COL_JUMP]))
            {
                int jumpLine = FindLineByID(line[COL_JUMP]);

                if (jumpLine != -1)
                {
                    currentLine = jumpLine;
                }
                else
                {
                    currentLine++;
                }
            }
            else
            {
                // ジャンプ先がなければ1行進む
                currentLine++;
            }

            // 演出処理終了
            isDisplayingLine = false;

            // セリフも選択肢もない行なら自動的に次の行へ
            if (!hasMessage)
            {
                AdvanceMessage();
            }
        }
    }
    #endregion


    #region カットイン

    /// <summary>
    /// CSVの設定に従ってカットインを登場・退場させる
    /// </summary>
    IEnumerator ShowCutInFromCSV(string[] line)
    {
        if (cutInManager == null)
            yield break;

        // カットイン画像名を取得
        string imageName = line[COL_CUTIN_IMAGE];

        // HIDEなら退場処理
        if (imageName == "HIDE")
        {
            // 登場用の列を退場設定として読み込む

            // 退場スライド方向
            if (!System.Enum.TryParse(line[COL_CUTIN_IN_SLIDE], true, out NovelCutInManager.SlideDirection outDirection))
            {
                outDirection = NovelCutInManager.SlideDirection.NONE;
            }

            // 退場フェード
            bool useFadeOut = bool.TryParse(line[COL_CUTIN_IN_FADE], out bool fadeOut) && fadeOut;
            // 退場時間
            float.TryParse(line[COL_CUTIN_IN_TIME], out float outTime);
            // カットイン退場
            cutInManager.HideCutIn(outDirection, useFadeOut, outTime);

            if (outTime > 0f)
            {
                yield return new WaitForSeconds(outTime);
            }
            yield break;
        }

        // 画像名が空欄なら何もしない
        if (string.IsNullOrEmpty(imageName))
            yield break;

        // 登場スライド方向
        if (!System.Enum.TryParse(line[COL_CUTIN_IN_SLIDE], true, out NovelCutInManager.SlideDirection inDirection))
        {
            inDirection = NovelCutInManager.SlideDirection.NONE;
        }
        // 登場フェード
        bool useFadeIn = bool.TryParse(line[COL_CUTIN_IN_FADE], out bool fadeIn) && fadeIn;
        // 登場時間
        float.TryParse(line[COL_CUTIN_IN_TIME], out float inTime);

        // カットイン登場
        cutInManager.ShowCutIn(imageName, inDirection, useFadeIn, inTime);

        // アニメーション終了まで待機
        if (inTime > 0f)
        {
            yield return new WaitForSeconds(inTime);
        }
    }
    #endregion


    #region 演出時間を取得する

    /// <summary>
    /// スキップモード中の演出時間を取得
    /// スキップ中は高速演出にする (Instantの場合は上書きしない)
    /// </summary>
    float? GetTransitionTime(string timeValue, TransitionType transition)
    {
        // もともとInstantなら、スキップ中でもそのまま
        if (transition == TransitionType.Instant)
        {
            return ParseTransitionTime(timeValue);
        }

        // スキップモード中
        if (IsSkipMode)
        {
            // 完全なInstantにはせず「演出があった」と分かる程度の短い時間にする
            return SKIP_TRANSITION_TIME;
        }
        // 通常時はCSVから取得
        return ParseTransitionTime(timeValue);
    }


    /// <summary>
    /// CSVから演出時間を取得 (空欄・不正な値ならnullを返す)
    /// </summary>
    float? ParseTransitionTime(string value)
    {
        // 空欄ならデフォルト値を使用
        if (string.IsNullOrEmpty(value))
            return null;
        // 数値に変換できた場合
        if (float.TryParse(value, out float time))
        {
            // 0秒未満は不正なのでデフォルト値を使用
            if (time >= 0f)
            {
                return time;
            }
        }
        // 不正な値
        Debug.LogWarning("演出時間が不正です : " + value);
        return null;
    }


    /// <summary>
    /// 演出時間が0秒なら即時表示(Instant)に変更
    /// </summary>
    void CheckInstantTransition(string timeValue, ref TransitionType transition)
    {
        // 時間が空欄なら何もしない
        if (string.IsNullOrEmpty(timeValue))
            return;
        // 数値に変換できないなら何もしない
        if (!float.TryParse(timeValue, out float time))
            return;

        // 0秒なら即時表示
        if (time == 0f)
        {
            transition = TransitionType.Instant;
        }
    }
    #endregion


    #region テキストを表示する

    /// <summary>
    /// 発言者を表示する
    /// </summary>
    void ShowSpeaker(string speaker)
    {
        // 名前が空欄なら地の文
        if (string.IsNullOrEmpty(speaker))
        {
            nameText.gameObject.SetActive(false);    // 名前欄を非表示
        }
        else
        {
            nameText.gameObject.SetActive(true);     // 名前欄を表示
            nameText.text = speaker;                 // 名前を表示
        }
    }

    /// <summary>
    /// セリフを表示する
    /// </summary>
    void ShowMessage(string message)
    {
        // スキップモード
        if (IsSkipMode)
        {
            // セリフを一気に表示
            textTyper.ShowInstant(message);  // csvの3列目を読んでる
        }
        else
        {
            // セリフを一文字ずつ表示
            textTyper.StartTyping(message);  // csvの3列目を読んでる
        }
        //「次へ」アイコン更新
        UpdateNextMark();
    }
    #endregion


    #region オートモード と スキップモード

    /// <summary>
    /// オートモードを設定する
    /// </summary>
    void SetAutoMode(bool enable)
    {
        // すでに同じ状態なら何もしない
        if (IsAutoMode == enable)
            return;

        // AutoをONにする場合はNormal状態でしかONにできない
        if (enable && playMode != PlayMode.Normal)
            return;

        // モード変更
        ChangePlayMode(enable ? PlayMode.Auto : PlayMode.Normal);

        // ボタン表示更新
        UpdateButtonView();

        //「次へ」アイコン
        UpdateNextMark();

        // Auto切替SE
        systemSEManager?.PlayAutoSE(enable);

        // オートON時かつ、すでに文字送り終了
        if (enable && !textTyper.IsTyping)
        {
            BeginNextLineWait();
        }
    }

    /// <summary>
    /// スキップモードを設定する
    /// </summary>
    void SetSkipMode(bool enable)
    {
        // すでに同じ状態なら何もしない
        if (IsSkipMode == enable)
            return;

        // SkipをONにする場合はNormal状態でしかONにできない
        if (enable && playMode != PlayMode.Normal)
            return;

        // モード変更
        ChangePlayMode(enable ? PlayMode.Skip : PlayMode.Normal);

        // TextTyperにもSkipモードの状態を伝える
        textTyper.SetSkipMode(enable);

        // ボタン表示更新
        UpdateButtonView();

        //「次へ」アイコン
        UpdateNextMark();

        // Skip切替SE
        systemSEManager?.PlaySkipSE(enable);

        if (enable)
        {
            // 現在再生中のボイスを停止
            voiceManager?.StopVoice();

            // 立ち絵アニメーションを高速化
            characterManager?.SetSkipMode(true);

            // 文字送り中なら全文表示
            if (textTyper.IsTyping)
            {
                textTyper.Skip();
            }
            // 待機中なら即次へ
            else
            {
                BeginNextLineWait();
            }
        }
        else
        {
            // 立ち絵アニメーションを通常速度に戻す
            characterManager?.SetSkipMode(false);
        }
    }

    /// <summary>
    /// プレイモード変更
    /// </summary>
    void ChangePlayMode(PlayMode mode)
    {
        playMode = mode;

        autoWaiting = false;
        autoTimer = 0f;

        Debug.Log(playMode);
    }


    /// <summary>
    /// 待機を開始
    /// </summary>
    void BeginNextLineWait()
    {
        // オートモード・スキップモードOFFなら何もしない
        if (playMode == PlayMode.Normal)
            return;

        // タイマー開始
        autoWaiting = true;
        autoTimer = 0f;
    }

    /// <summary>
    /// Auto / Skip解除
    /// </summary>
    void CancelAutoSkip()
    {
        switch (playMode)
        {
            case PlayMode.Auto:
                SetAutoMode(false);
                break;

            case PlayMode.Skip:
                SetSkipMode(false);
                break;
        }
    }
    #endregion


    #region メッセージUIの表示切替

    /// <summary>
    /// メッセージUI表示切替入力処理
    /// </summary>
    void HandleMessageInput()
    {
        // ウィンドウ非表示中
        if (!messageVisible)
        {
            // ウィンドウ表示
            SetMessageWindow(true);
        }
        // 文字送り中
        else if (textTyper.IsTyping)
        {
            // 全文表示
            textTyper.Skip(false);
        }
        // ウィンドウ表示中 かつ 全文表示済み
        else
        {
            // ウィンドウ非表示
            SetMessageWindow(false);
        }
    }


    /// <summary>
    /// Messageウィンドウの表示切替
    /// </summary>
    void SetMessageWindow(bool enable)
    {
        messageVisible = enable;

        // ウィンドウ非表示
        if (messageUI != null)
        {
            messageUI.SetActive(enable);
        }

        //「次へ」アイコン (一応)
        UpdateNextMark();

        // SE再生
        if (systemSEManager != null)
        {
            if (enable)
            {
                systemSEManager.PlayMessageShowSE();
            }
            else
            {
                systemSEManager.PlayMessageHideSE();
            }
        }

        // 表示した時はオート待機をリセット
        if (enable)
        {
            autoTimer = 0f;
        }
    }


    /// <summary>
    /// メッセージウィンドウの透明度設定
    /// </summary>
    void SetMessageWindowAlpha()
    {
        // 設定から不透明度を取得
        if (TextSettingsManager.Instance != null)
        {
            messageWindowAlpha = TextSettingsManager.Instance.GetMessageWindowOpacity();
        }

        // メッセージウィンドウ背景の透明度
        SetImageAlpha(messageWindowImage);

        // 左右のしっぽの透明度
        SetImageAlpha(leftTailImage);
        SetImageAlpha(rightTailImage);
    }


    /// <summary>
    /// Imageの透明度を設定
    /// </summary>
    void SetImageAlpha(Image image)
    {
        if (image == null)
            return;

        Color color = image.color;
        color.a = messageWindowAlpha;
        image.color = color;
    }


    /// <summary>
    /// 設定変更時に透明度を更新
    /// </summary>
    void OnMessageWindowOpacityChanged(float opacity)
    {
        messageWindowAlpha = Mathf.Clamp01(opacity);
        // ウィンドウと一緒に吹き出し口にも反映
        SetImageAlpha(messageWindowImage);
        SetImageAlpha(leftTailImage);
        SetImageAlpha(rightTailImage);
    }


    /// <summary>
    /// メッセージウィンドウの画像を変更する
    /// </summary>
    void SetMessageWindowImage(string imageName)
    {
        // Imageが設定されていない場合
        if (messageWindowImage == null)
            return;

        // 画像名が空欄、またはDEFAULTならデフォルト画像にする
        if (string.IsNullOrEmpty(imageName) || imageName == "DEFAULT")
        {
            imageName = DEFAULT_MESSAGE_WINDOW;
        }
        // Resourcesから画像を読み込む
        Sprite sprite = Resources.Load<Sprite>(MESSAGE_WINDOW_PATH + imageName);

        // 画像が見つからなかった場合
        if (sprite == null)
        {
            Debug.LogWarning("メッセージウィンドウ画像が見つかりません: " + imageName);
            return;
        }
        // ウィンドウ画像を変更
        messageWindowImage.sprite = sprite;
    }
    #endregion


    #region「次へ」アイコン(NextMark)の表示切替

    /// <summary>
    ///「次へ」アイコンの表示更新
    /// </summary>
    void UpdateNextMark()
    {
        if (nextMark == null)
            return;

        // 表示する条件 (全てtrueなら表示)
        bool visible =
            !textTyper.IsTyping &&   // 文字送り終了
            !IsAutoMode &&           // Autoじゃない
            !IsSkipMode &&           // Skipじゃない
            messageVisible;          // メッセージウィンドウ表示中

        //「次へ」アイコンの表示
        nextMark.SetActive(visible);
    }
    #endregion


    #region バックログでの入力操作

    /// <summary>
    /// バックログを開く
    /// </summary>
    void OpenBackLog()
    {
        // 状態変更
        state = NovelState.BackLog;

        // メッセージUIを非表示
        messageUI.SetActive(false);

        // SE再生
        systemSEManager?.PlayBackLogOpenSE();

        // バックログを開く
        backLogManager.Open();
    }

    /// <summary>
    /// バックログを閉じる
    /// </summary>
    public void CloseBackLog()
    {
        // 状態変更
        state = NovelState.Normal;

        // メッセージUIを表示
        messageUI.SetActive(true);

        // SE再生
        systemSEManager?.PlayBackLogCloseSE();

        // バックログを閉じる
        backLogManager.Close();
    }

    /// <summary>
    /// バックログでの入力操作
    /// </summary>
    void UpdateBackLogInput()
    {
        // メッセージウィンドウ切替キー・ボタンでバックログを閉じる
        if (novelActionMap.FindAction("ToggleMessage").WasPressedThisFrame())
        {
            CloseBackLog();
        }
    }
    #endregion


    #region UIボタン

    /// <summary>
    /// ボタンの見た目を更新
    /// </summary>
    void UpdateButtonView()
    {
        // ボタンの色
        autoButton.image.color = IsAutoMode ? activeButtonColor : normalButtonColor;
        skipButton.image.color = IsSkipMode ? activeButtonColor : normalButtonColor;

        // 押せるかどうか
        autoButton.interactable = !IsSkipMode;
        skipButton.interactable = !IsAutoMode;
    }

    // ────────────────────

    /// <summary>
    /// Autoボタン
    /// </summary>
    public void OnClickAutoButton()
    {
        SetAutoMode(!IsAutoMode);
    }

    /// <summary>
    /// Skipボタン
    /// </summary>
    public void OnClickSkipButton()
    {
        skipButtonToggled = !IsSkipMode;
        SetSkipMode(skipButtonToggled);
    }

    /// <summary>
    /// メッセージウィンドウ表示切替ボタン
    /// </summary>
    public void OnClickMessageWindowButton()
    {
        CancelAutoSkip();
        HandleMessageInput();
    }

    /// <summary>
    /// BackLogボタン
    /// </summary>
    public void OnClickBackLogButton()
    {
        // Auto・Skip中は開けない
        if (playMode != PlayMode.Normal)
            return;

        OpenBackLog();
    }

    /// <summary>
    /// BackLogを閉じるボタン
    /// </summary>
    public void OnClickCloseBackLogButton()
    {
        CloseBackLog();
    }


    /// <summary>
    /// 設定画面 (ConfigScene)
    /// </summary>
    public void OnClickConfigButton()
    {
        // Auto・Skip中は開けない
        if (playMode != PlayMode.Normal)
            return;

        ConfigSceneController.OpenFromGame();
    }

    #endregion
}