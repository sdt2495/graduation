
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

    [Header("おすすめ調整画面")]
    public GameObject recommendedPanel;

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
        Debug.Log("アクションボタンが押されました。番号：" + index);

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

        if (recommendedPanel == null)
        {
            Debug.LogError("RecommendedPanel が設定されていません。");
            yield break;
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
                    Vector3.Lerp(
                        startPositions[i],
                        endPositions[i],
                        easedT
                    );

                actionCards[i].localScale =
                    Vector3.Lerp(
                        startScales[i],
                        startScales[i] * smallScale,
                        easedT
                    );
            }

            yield return null;
        }

        for (int i = 0; i < 3; i++)
        {
            actionCards[i].position = endPositions[i];
            actionCards[i].localScale =
                startScales[i] * smallScale;
        }

        // Page1とPage2は閉じておく
        if (pageSwitcher.page1 != null)
            pageSwitcher.page1.SetActive(false);

        if (pageSwitcher.page2 != null)
            pageSwitcher.page2.SetActive(false);

        // おすすめ調整画面を表示
        // IntroPanelは消さない
        recommendedPanel.SetActive(true);

        // 選んだアクション番号を記録
        PlayerPrefs.SetInt("SelectedShopAction", selectedIndex);
        PlayerPrefs.Save();

        hasPlayed = true;
        isPlaying = false;
    }

    private IEnumerator SlidePage1()
    {
        if (page1 == null)
            yield break;

        Vector2 targetPosition = page1.anchoredPosition;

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

            float easedT = t * t * (3f - 2f * t);

            page1.anchoredPosition =
                Vector2.Lerp(startPosition, targetPosition, easedT);

            yield return null;
        }

        page1.anchoredPosition = targetPosition;
    }
}



