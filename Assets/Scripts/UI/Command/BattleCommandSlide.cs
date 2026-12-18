
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using System;

[System.Serializable]
public class CommandItemData
{
    public RectTransform rectTransform;

    public Sprite normalSprite;
    public Sprite selectedSprite;

    [HideInInspector]
    public Vector3 originalScale;
}

public class BattleCommandSlide : MonoBehaviour
{
    [Header("キャラクター画像")]
    [SerializeField] private RectTransform characterImage;
    [SerializeField] private float characterSlideDistance = 500f;
    [SerializeField] private float characterSlideDuration = 0.5f;
    [SerializeField] private float characterBounceHeight = 30f;

    [Header("背景画像")]
    [SerializeField] private RectTransform backgroundImage;
    [SerializeField] private float backgroundSlideDistance = 500f;
    [SerializeField] private float backgroundSlideDuration = 0.5f;
    [SerializeField] private float backgroundBounceHeight = 30f;

    [Header("ぽよん演出")]
    [SerializeField] private float popScaleAmount = 0.08f;
    [SerializeField] private float popDuration = 0.2f;

    private Vector2 backgroundTargetPosition;

    [Header("コマンドUI")]
    [SerializeField] private CommandItemData[] commandItems;
    [SerializeField] private float commandSlideDistance = 500f;
    [SerializeField] private float commandSlideDuration = 0.4f;

    [Header("コマンド登場間隔")]
    [SerializeField] private float commandStaggerDelay = 0.05f;

    [Header("選択中の拡大")]
    [SerializeField] private float selectedScaleMultiplier = 1.15f;
    [SerializeField] private float selectionScaleDuration = 0.15f;

    [Header("スライド調整")]
    [SerializeField] private float slideEase = 3f;

    private Vector2 characterTargetPosition;
    private Vector2[] commandTargetPositions;

    private int currentSelectedIndex = -1;
    private Coroutine[] scaleCoroutines;

    private Vector3 characterOriginalScale;
    private Vector3 backgroundOriginalScale;

    private void Start()
    {
        characterTargetPosition = characterImage.anchoredPosition;
        backgroundTargetPosition = backgroundImage.anchoredPosition;

        // Inspectorで設定したスケールを保存
        characterOriginalScale = characterImage.localScale;
        backgroundOriginalScale = backgroundImage.localScale;

        characterTargetPosition = characterImage.anchoredPosition;
        backgroundTargetPosition = backgroundImage.anchoredPosition;

        backgroundImage.anchoredPosition =
            backgroundTargetPosition + Vector2.down * backgroundSlideDistance;

        characterImage.anchoredPosition =
            characterTargetPosition + Vector2.down * characterSlideDistance;

        commandTargetPositions = new Vector2[commandItems.Length];
        scaleCoroutines = new Coroutine[commandItems.Length];

        for (int i = 0; i < commandItems.Length; i++)
        {
            RectTransform rect = commandItems[i].rectTransform;

            commandTargetPositions[i] = rect.anchoredPosition;
            commandItems[i].originalScale = rect.localScale;

            rect.anchoredPosition =
                commandTargetPositions[i] + Vector2.left * commandSlideDistance;

            SetCommandSprite(i, false);
        }
    }

    /// <summary>
    /// キャラクター画像とコマンドUIを順番に表示する
    /// </summary>
    public void ShowCommand()
    {
        StopAllCoroutines();

        currentSelectedIndex = -1;

        characterImage.localScale = characterOriginalScale;
        backgroundImage.localScale = backgroundOriginalScale;

        characterImage.anchoredPosition =
            characterTargetPosition + Vector2.down * characterSlideDistance;

        backgroundImage.anchoredPosition =
            backgroundTargetPosition + Vector2.down * backgroundSlideDistance;

        for (int i = 0; i < commandItems.Length; i++)
        {
            commandItems[i].rectTransform.localScale =
                commandItems[i].originalScale;

            commandItems[i].rectTransform.anchoredPosition =
                commandTargetPositions[i] + Vector2.left * commandSlideDistance;

            SetCommandSprite(i, false);
        }

        StartCoroutine(ShowSequence());
    }

    private IEnumerator ShowSequence()
    {
        StartCoroutine(
            SlideInWithBounce(
                backgroundImage,
                backgroundTargetPosition,
                backgroundTargetPosition + Vector2.down * backgroundSlideDistance,
                backgroundSlideDuration,
                backgroundBounceHeight
            )
        );

        yield return new WaitForSeconds(0.08f);

        yield return StartCoroutine(
            SlideInWithBounce(
                characterImage,
                characterTargetPosition,
                characterTargetPosition + Vector2.down * characterSlideDistance,
                characterSlideDuration,
                characterBounceHeight,
                () =>
                {
                    if (commandItems.Length > 0)
                    {
                        StartCoroutine(
                            SlideIn(
                                commandItems[0].rectTransform,
                                commandTargetPositions[0],
                                commandTargetPositions[0] + Vector2.left * commandSlideDistance,
                                commandSlideDuration
                            )
                        );

                        // 最初のコマンドを選択状態にする
                        SetSelectedCommand(0);

                        StartCoroutine(ShowSecondCommand());
                    }
                }
            )
        );
    }

    /// <summary>
    /// 選択中のコマンドを変更する
    /// </summary>
    public void SetSelectedCommand(int index)
    {
        if (index < 0 || index >= commandItems.Length)
            return;

        if (currentSelectedIndex == index)
            return;

        // 前の選択を解除
        if (currentSelectedIndex >= 0)
        {
            SetCommandSprite(currentSelectedIndex, false);
            StartScaleAnimation(currentSelectedIndex, false);
        }

        // 新しいコマンドを選択
        currentSelectedIndex = index;

        SetCommandSprite(currentSelectedIndex, true);
        StartScaleAnimation(currentSelectedIndex, true);
    }

    /// <summary>
    /// コマンド画像を切り替える
    /// </summary>
    private void SetCommandSprite(int index, bool selected)
    {
        Image image = commandItems[index].rectTransform.GetComponent<Image>();

        if (image == null)
            return;

        image.sprite = selected
            ? commandItems[index].selectedSprite
            : commandItems[index].normalSprite;
    }

    /// <summary>
    /// 選択状態に応じて拡大・縮小する
    /// </summary>
    private void StartScaleAnimation(int index, bool selected)
    {
        if (scaleCoroutines[index] != null)
        {
            StopCoroutine(scaleCoroutines[index]);
        }

        scaleCoroutines[index] =
            StartCoroutine(ScaleCommand(index, selected));
    }

    private IEnumerator ScaleCommand(int index, bool selected)
    {
        RectTransform rect = commandItems[index].rectTransform;

        Vector3 startScale = rect.localScale;

        Vector3 targetScale = selected
            ? commandItems[index].originalScale * selectedScaleMultiplier
            : commandItems[index].originalScale;

        float time = 0f;

        while (time < selectionScaleDuration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / selectionScaleDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            rect.localScale = Vector3.Lerp(startScale, targetScale, t);

            yield return null;
        }

        rect.localScale = targetScale;
        scaleCoroutines[index] = null;
    }

    private IEnumerator ShowSecondCommand()
    {
        yield return new WaitForSeconds(commandStaggerDelay);

        if (commandItems.Length > 1)
        {
            yield return StartCoroutine(
                SlideIn(
                    commandItems[1].rectTransform,
                    commandTargetPositions[1],
                    commandTargetPositions[1] + Vector2.left * commandSlideDistance,
                    commandSlideDuration
                )
            );
        }
    }

    /// <summary>
    /// ぽよんと跳ねる動きをつけてスライド表示する
    /// </summary>
    private IEnumerator SlideInWithBounce(
        RectTransform target,
        Vector2 targetPosition,
        Vector2 startPosition,
        float duration,
        float bounceHeight,
        Action onReachTop = null)
    {
        float time = 0f;

        Vector3 originalScale = target.localScale;

        Vector2 overshootPosition =
            targetPosition + Vector2.up * bounceHeight;

        target.anchoredPosition = startPosition;

        float moveDuration = duration * 0.8f;

        while (time < moveDuration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / moveDuration);
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            target.anchoredPosition =
                Vector2.Lerp(startPosition, overshootPosition, easedT);

            yield return null;
        }

        target.anchoredPosition = overshootPosition;

        onReachTop?.Invoke();

        time = 0f;

        float settleDuration = duration * 0.2f;

        while (time < settleDuration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / settleDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            target.anchoredPosition =
                Vector2.Lerp(overshootPosition, targetPosition, t);

            yield return null;
        }

        target.anchoredPosition = targetPosition;

        time = 0f;

        while (time < popDuration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / popDuration);

            float scaleOffset =
                -Mathf.Sin(t * Mathf.PI) * popScaleAmount;

            target.localScale = originalScale * (1f + scaleOffset);

            yield return null;
        }

        target.localScale = originalScale;
        target.anchoredPosition = targetPosition;
    }

    /// <summary>
    /// 通常のスライド表示
    /// </summary>
    private IEnumerator SlideIn(
        RectTransform target,
        Vector2 targetPosition,
        Vector2 startPosition,
        float duration)
    {
        float time = 0f;

        target.anchoredPosition = startPosition;

        while (time < duration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / duration);
            t = 1f - Mathf.Pow(1f - t, slideEase);

            target.anchoredPosition =
                Vector2.Lerp(startPosition, targetPosition, t);

            yield return null;
        }

        target.anchoredPosition = targetPosition;
    }
}
