using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class BattaleCommandManager : MonoBehaviour
{
    // ===================================
    // バトルコマンドの管理
    // ===================================

    [SerializeField] private CommandUI commandUI;
    [SerializeField] private BattleEnemySpawner spawner;
    [SerializeField] private Player player;
    [SerializeField] private BattleManager battleManager;
    [SerializeField] private GameObject battleCommandUI;
    [SerializeField] private GameObject timerUI;

    [Header("フレーム設定")]
    [SerializeField] private RectTransform selectFrame;
    [SerializeField] private float slideDuration = 0.15f;
    private Vector2 startFramePosition;
    private float slideTimer;
    private bool isSliding;

    [Header("選択ボタン")]
    [SerializeField] private Button[] commandButton;

    [Header("選択時の拡大設定")]
    [SerializeField] private float selectScale = 1.1f;
    private Vector3[] originalButtonScale;
    private Vector3 originalFrameScale;

    private int selectCommandIndex = 0;
    private Vector3 targetFramePosition;

    [Header("入力設定")]
    [SerializeField] private InputActionReference navigateAction;
    [SerializeField] private InputActionReference submitAction;

    [SerializeField] private GameManager gameManager;

    [SerializeField] private BattleCommandSlide commandSlide;

    private void Start()
    {
        // 最初は選択コマンドを非表示にする
        battleCommandUI.SetActive(false);

        // 以下は既存の処理
        selectCommandIndex = 0;

        originalButtonScale = new Vector3[commandButton.Length];

        for (int i = 0; i < commandButton.Length; i++)
        {
            originalButtonScale[i] = commandButton[i].transform.localScale;
        }

        originalFrameScale = selectFrame.localScale;

        UpdateSelectionScale();
    }

    private void Update()
    {
        if (battleCommandUI == null || !battleCommandUI.activeSelf) return;
        if (commandButton == null || commandButton.Length == 0 || selectFrame == null) return;

        if (navigateAction.action.WasPressedThisFrame())
        {
            Vector2 navigate = navigateAction.action.ReadValue<Vector2>();

            if (navigate.y < -0.5f)
            {
                MoveSelection(-1);
            }
            else if (navigate.y > 0.5f)
            {
                MoveSelection(1);
            }
        }

        if (submitAction.action.WasPressedThisFrame())
        {
            commandButton[selectCommandIndex].onClick.Invoke();
        }

        // 選択フレームを目標位置までイージングで移動させる
        if (isSliding)
        {
            slideTimer += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(slideTimer / slideDuration);

            // 最初は速く、終盤はゆっくり
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            selectFrame.anchoredPosition = Vector2.Lerp(startFramePosition, new Vector2(targetFramePosition.x, targetFramePosition.y), easedT);

            if (t >= 1f)
            {
                selectFrame.anchoredPosition = new Vector2(targetFramePosition.x, targetFramePosition.y);

                isSliding = false;
            }
        }
    }

    private void MoveSelection(int direction)
    {
        selectCommandIndex += direction;

        // 端を超えたかどうか
        if (selectCommandIndex < 0)
        {
            selectCommandIndex = commandButton.Length - 1;
        }
        else if (selectCommandIndex >= commandButton.Length)
        {
            selectCommandIndex = 0;
        }

        RectTransform buttonRect =
            commandButton[selectCommandIndex].GetComponent<RectTransform>();

        targetFramePosition = new Vector3(
            buttonRect.anchoredPosition.x,
            buttonRect.anchoredPosition.y,
            selectFrame.localPosition.z
        );

        // 通常移動はカーブをつけてスライド
        startFramePosition = selectFrame.anchoredPosition;
        slideTimer = 0f;
        isSliding = true;

        commandSlide.SetSelectedCommand(selectCommandIndex);
    }

    /// <summary>
    /// 戦闘コマンド選択画面を表示する
    /// </summary>
    public void ShowBattleCommandSelection()
    {
        // 戦闘開始ボタンの画面を表示
        battleCommandUI.SetActive(true);

        // タイマーは非表示
        timerUI.SetActive(false);

        // 矢印UIは非表示
        commandUI.SetCommandUIVisible(false);

        // ボタン選択を初期化
        selectCommandIndex = 0;

        SetInitialFramePosition();

        gameManager.SetHPUIVisible(false, true);

        // 選択コマンドのスライドアニメーション
        commandSlide.ShowCommand();
    }

    /// <summary>
    /// 戦闘ボタンの処理
    /// </summary>
    public void OnFightButton()
    {
        Debug.Log("OnFightButton 呼び出し");

        // 戦闘準備フェーズ以外なら処理を中断
        if (!gameManager.StartBattlePhase())
            return;

        battleCommandUI.SetActive(false);
        timerUI.SetActive(true);

        Enemy battleEnemy = spawner.GetBattleEnemy();

        // Enemyのコマンド位置を初期化
        battleEnemy.ResetCommand();

        // NEXTコマンドを生成
        commandUI.SetInitialNextCommands();

        // 現在のコマンドとNEXTコマンドをUIに反映
        commandUI.UpdateCommanedText(battleEnemy);

        // 矢印UIを表示
        commandUI.SetCommandUIVisible(true);

        gameManager.SetHPUIVisible(true, true);

        // プレイヤーのコマンド入力を有効化
        player.SetCommandInput(true);
    }

    private void UpdateSelectionScale()
    {
        for (int i = 0; i < commandButton.Length; i++)
        {
            // 選択中のボタンだけ大きくする
            float scale = (i == selectCommandIndex) ? selectScale : 1f;

            commandButton[i].transform.localScale = originalButtonScale[i] * scale;
        }

        // 選択フレームも同じ倍率で拡大
        selectFrame.localScale = originalFrameScale * selectScale;
    }

    /// <summary>
    /// 戦闘終了後の処理
    /// </summary>
    public void OnBattleEnded()
    {
        // コマンドUIを非表示
        commandUI.SetCommandUIVisible(false);

        // タイマーUIを非表示
        timerUI.SetActive(false);

        gameManager.SetHPUIVisible(false, true);

        // 次の戦闘開始ボタンを表示
        battleCommandUI.SetActive(true);

        // フレームの初期位置を設定
        SetInitialFramePosition();

        // 選択コマンドのスライドアニメーション
        commandSlide.ShowCommand();
    }

    public void PrepareNextCommands()
    {
        Enemy battleEnemy = spawner.GetBattleEnemy();

        if (battleEnemy == null) return;

        // 新しいコマンド列を生成
        battleEnemy.SetRandomCommands();

        // 新しいコマンド列をUIに反映
        commandUI.UpdateCommanedText(battleEnemy);
    }

    private void SetInitialFramePosition()
    {
        // UIのレイアウトを更新
        Canvas.ForceUpdateCanvases();

        RectTransform buttonRect =
            commandButton[selectCommandIndex].GetComponent<RectTransform>();

        // フレームの位置をボタンに合わせる
        selectFrame.anchoredPosition = buttonRect.anchoredPosition;

        targetFramePosition = new Vector3(
            buttonRect.anchoredPosition.x,
            buttonRect.anchoredPosition.y,
            selectFrame.localPosition.z
        );

        // スライド状態をリセット
        isSliding = false;
    }
}
