using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections;
using System.Text.RegularExpressions;

public class BackLogManager : MonoBehaviour
{
    #region 特殊演出タグ (TextTyperと揃えてください)
    private const string WAVY_TAG = "<wavy>";
    private const string WAVY_END_TAG = "</wavy>";

    private const string SHAKY_TAG = "<shaky>";
    private const string SHAKY_END_TAG = "</shaky>";
    #endregion

    [Header("NovelManager")]
    [SerializeField] private NovelManager novelManager;

    [Header("バックログパネル")]
    [SerializeField] private GameObject backLogPanel;

    [Header("Voice")]
    [SerializeField] private NovelVoiceManager voiceManager;

    [Header("1回の入力でスクロールする量")]
    [SerializeField] private float scrollAmount = 0.15f;

    [Header("──────────────────────────────")]
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private Transform content;
    [SerializeField] private BackLogEntry entryPrefab;

    [Header("──────────────────────────────")]
    [Header("Input System")]
    [SerializeField] private InputActionAsset inputActions; // NovelManagerと同じInput Actionsアセット
    private InputActionMap novelActionMap; // ノベル用Action Map


    private List<BackLogData> logs = new();      // バックログ一覧
    public bool IsOpen { get; private set; }     // バックログが開いているか

    private const float BOTTOM_THRESHOLD = 0.001f;     // 一番下にいると判定するための許容値


    #region Start()

    /// <summary>
    /// 初期化
    /// </summary>
    private void Start()
    {
        // NovelManagerと同じInput Actionsアセットからノベル用Action Mapを取得
        novelActionMap = inputActions.FindActionMap("Novel", true);
    }
    #endregion


    #region Update()

    /// <summary>
    /// バックログ操作
    /// </summary>
    /// <summary>
    /// バックログ操作
    /// </summary>
    private void Update()
    {
        // バックログが開いていないなら何もしない
        if (!IsOpen)
            return;

        // 上方向入力
        if (novelActionMap.FindAction("BackLogUp").WasPressedThisFrame())
        {
            // 上へ。
            ScrollUp();
        }
        // 下方向入力
        if (novelActionMap.FindAction("BackLogDown").WasPressedThisFrame())
        {
            // 一番下ならバックログを閉じる
            if (IsAtBottom())
            {
                novelManager.CloseBackLog();
                return;
            }
            // 下へ。
            ScrollDown();
        }

        // マウスホイールによるスクロール
        float wheel = novelActionMap.FindAction("MouseScroll").ReadValue<float>();

        // ホイール上
        if (wheel > 0)
        {
            // 上へ。
            ScrollUp();
        }
        // ホイール下
        else if (wheel < 0)
        {
            // 一番下ならバックログを閉じる
            if (IsAtBottom())
            {
                novelManager.CloseBackLog();
                return;
            }
            // 下へ。
            ScrollDown();
        }
    }
    #endregion


    #region スクロール処理

    /// <summary>
    /// バックログを上へスクロール
    /// </summary>
    private void ScrollUp()
    {
        scrollRect.verticalNormalizedPosition += scrollAmount;
        // 1を超えないようにする
        scrollRect.verticalNormalizedPosition = Mathf.Clamp01(scrollRect.verticalNormalizedPosition);
    }
    /// <summary>
    /// バックログを下へスクロール
    /// </summary>
    private void ScrollDown()
    {
        scrollRect.verticalNormalizedPosition -= scrollAmount;
        // 0を下回らないようにする
        scrollRect.verticalNormalizedPosition = Mathf.Clamp01(scrollRect.verticalNormalizedPosition);
    }

    /// <summary>
    /// バックログが一番下にいるか
    /// </summary>
    private bool IsAtBottom()
    {
        // 誤差を考慮して判定
        return scrollRect.verticalNormalizedPosition <= BOTTOM_THRESHOLD;
    }
    #endregion


    #region ログ追加

    /// <summary>
    /// ログ追加
    /// </summary>
    public void AddLog(string speaker, string message, string voice)
    {
        // バックログでは特殊演出タグを表示しない
        message = RemoveSpecialEffectTags(message);

        logs.Add(new BackLogData(speaker, message, voice));
    }
    #endregion


    #region 特殊演出タグを削除する

    /// <summary>
    /// 特殊演出タグ・ウェイトタグを削除する
    /// </summary>
    private string RemoveSpecialEffectTags(string message)
    {
        // WAVYタグ削除
        message = message.Replace(WAVY_TAG, "");
        message = message.Replace(WAVY_END_TAG, "");

        // SHAKYタグ削除
        message = message.Replace(SHAKY_TAG, "");
        message = message.Replace(SHAKY_END_TAG, "");

        // WAITタグ削除（例：<wait=1.0>）
        message = Regex.Replace(message, @"<wait=[^>]*>", "");

        return message;
    }
    #endregion


    #region ログ取得

    /// <summary>
    /// ログ取得
    /// </summary>
    public List<BackLogData> GetLogs()
    {
        return logs;
    }
    #endregion


    #region バックログの開閉

    /// <summary>
    /// バックログを開く
    /// </summary>
    public void Open()
    {
        if (IsOpen)
            return;

        IsOpen = true;

        // バックログ表示
        backLogPanel.SetActive(true);

        // バックログのログを作成
        CreateEntries();
        // 一番下へスクロール
        StartCoroutine(ScrollToBottom());

        Debug.Log("バックログを開く");
    }

    /// <summary>
    /// バックログを閉じる
    /// </summary>
    public void Close()
    {
        if (!IsOpen)
            return;

        IsOpen = false;

        // バックログ非表示
        backLogPanel.SetActive(false);
        Debug.Log("バックログを閉じる");
    }
    #endregion


    #region ログ一覧を生成

    /// <summary>
    /// ログ一覧を生成
    /// </summary>
    private void CreateEntries()
    {
        // 古いEntryを全部削除
        foreach (Transform child in content)
        {
            Destroy(child.gameObject);
        }

        // ログを表示
        foreach (BackLogData log in logs)
        {
            BackLogEntry entry = Instantiate(entryPrefab, content);
            
            // ログとVoiceManagerを引き渡し
            entry.Set(log, voiceManager);
        }
    }
    #endregion


    #region バックログを一番下へスクロール 

    /// <summary>
    /// バックログを一番下へスクロール 
    /// </summary>
    private IEnumerator ScrollToBottom()
    {
        // レイアウト更新待ち (1f待つ)
        yield return null;

        // 一番下へスクロール
        scrollRect.verticalNormalizedPosition = 0f;
    }
    #endregion
}