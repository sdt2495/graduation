
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ShopActionTransition : MonoBehaviour
{
    [Header("最初の画面")]
    public GameObject introPanel;

    [Header("移動する3つのボタン")]
    public RectTransform[] actionCards = new RectTransform[3];

    [Header("ボタンの移動先")]
    public RectTransform[] endPoints = new RectTransform[3];

    [Header("既存のページ切り替え")]
    public PageSwitcher pageSwitcher;

    [Header("表示するショップページ")]
    public int targetPage = 1;

    [Header("アニメーション")]
    public float duration = 0.3f;

    [Range(0.01f, 1f)]
    public float smallScale = 0.28f;

    [Header("ページ①のスライド")]
    public RectTransform page1;
    public float pageSlideDuration = 0.4f;
    public float slideOffset = 1200f;

    private bool isPlaying;
    private bool hasPlayed;

    public void SelectAction(int index)
    {
        if (isPlaying || hasPlayed)
            return;

        if (index < 0 || index >= 3)
            return;

        StartCoroutine(AnimateCards(index));
    }

    private IEnumerator AnimateCards(int selectedIndex)
    {
        if (pageSwitcher == null)
        {
            Debug.LogError("PageSwitcher が設定されていません。");
            yield break;
        }

        for (int i = 0; i < 3; i++)
        {
            if (actionCards[i] == null || endPoints[i] == null)
            {
                Debug.LogError(
                    "ActionCard または EndPoint の " + i +
                    " 番目が設定されていません。");
                yield break;
            }
        }

        isPlaying = true;

        Vector3[] startPositions = new Vector3[3];
        Vector3[] endPositions = new Vector3[3];
        Vector3[] startScales = new Vector3[3];

        for (int i = 0; i < 3; i++)
        {
            startPositions[i] = actionCards[i].position;
            endPositions[i] = endPoints[i].position;
            startScales[i] = actionCards[i].localScale;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = duration > 0f
                ? Mathf.Clamp01(elapsed / duration)
                : 1f;

            float easedT = 1f - Mathf.Pow(2f, -10f * t);

            for (int i = 0; i < 3; i++)
            {
                actionCards[i].position =
                    Vector3.Lerp(startPositions[i],
                                 endPositions[i], easedT);

                actionCards[i].localScale =
                    Vector3.Lerp(startScales[i],
                                 startScales[i] * smallScale,
                                 easedT);
            }

            yield return null;
        }

        for (int i = 0; i < 3; i++)
        {
            actionCards[i].position = endPositions[i];
            actionCards[i].localScale =
                startScales[i] * smallScale;
        }

        // 最初の画面の背景やタイトルだけ消す
        if (introPanel != null)
            introPanel.SetActive(false);

        // ショップページを表示
        if (targetPage == 2)
            pageSwitcher.ShowPage2();
        else
            pageSwitcher.ShowPage1();

        // Page1を左側からスライドイン
        if (targetPage != 2 && page1 != null)
        {
            yield return StartCoroutine(SlidePage1());
        }

        // 選んだアクション番号を記録
        PlayerPrefs.SetInt("SelectedShopAction", selectedIndex);
        PlayerPrefs.Save();

        hasPlayed = true;
        isPlaying = false;
    }

    private IEnumerator SlidePage1()
    {
        // 本来の表示位置を保存
        Vector2 targetPosition = page1.anchoredPosition;

        // 画面左側へ移動
        Vector2 startPosition =
            targetPosition + Vector2.left * slideOffset;

        page1.anchoredPosition = startPosition;

        float elapsed = 0f;

        while (elapsed < pageSlideDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = pageSlideDuration > 0f
                ? Mathf.Clamp01(elapsed / pageSlideDuration)
                : 1f;

            // 滑らかに停止する動き
            float easedT = t * t * (3f - 2f * t);

            page1.anchoredPosition =
                Vector2.Lerp(startPosition, targetPosition, easedT);

            yield return null;
        }

        page1.anchoredPosition = targetPosition;
    }
}


