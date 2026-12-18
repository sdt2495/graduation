using System.Collections;
using UnityEngine;
using System;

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
    [SerializeField] private RectTransform[] commandItems;
    [SerializeField] private float commandSlideDistance = 500f;
    [SerializeField] private float commandSlideDuration = 0.4f;

    [Header("コマンド登場間隔")]
    [SerializeField] private float commandStaggerDelay = 0.05f;

    [Header("スライド調整")]
    [SerializeField] private float slideEase = 3f;

    [Header("選択フレーム")]
    [SerializeField] private RectTransform selectFrame;

    private Vector2 selectFrameTargetPosition;
    private Vector2 characterTargetPosition;
    private Vector2[] commandTargetPositions;

    private void Start()
    {
        // 選択フレームの最終位置を保存
        selectFrameTargetPosition = selectFrame.anchoredPosition;

        // 選択フレームを左側に移動
        selectFrame.anchoredPosition =
            selectFrameTargetPosition + Vector2.left * commandSlideDistance;

        // キャラクター画像の最終位置を保存
        characterTargetPosition = characterImage.anchoredPosition;

        // 背景画像の最終位置を保存
        backgroundTargetPosition = backgroundImage.anchoredPosition;

        // 背景画像を画面下に移動
        backgroundImage.anchoredPosition =
            backgroundTargetPosition + Vector2.down * backgroundSlideDistance;

        // キャラクター画像を画面下に移動
        characterImage.anchoredPosition =
            characterTargetPosition + Vector2.down * characterSlideDistance;

        // コマンドの最終位置を保存
        commandTargetPositions = new Vector2[commandItems.Length];

        // 各コマンドを左側に移動
        for (int i = 0; i < commandItems.Length; i++)
        {
            commandTargetPositions[i] = commandItems[i].anchoredPosition;

            commandItems[i].anchoredPosition =
                commandTargetPositions[i] + Vector2.left * commandSlideDistance;
        }
    }

    /// <summary>
    /// キャラクター画像とコマンドUIを順番に表示する
    /// </summary>
    public void ShowCommand()
    {
        StopAllCoroutines();

        // キャラクター画像を初期位置に戻す
        characterImage.anchoredPosition =
            characterTargetPosition + Vector2.down * characterSlideDistance;

        // 選択フレームを初期位置に戻す
        selectFrame.anchoredPosition =
            selectFrameTargetPosition + Vector2.left * commandSlideDistance;

        // 背景画像を初期位置に戻す
        backgroundImage.anchoredPosition =
            backgroundTargetPosition + Vector2.down * backgroundSlideDistance;

        // 各コマンドを初期位置に戻す
        for (int i = 0; i < commandItems.Length; i++)
        {
            commandItems[i].anchoredPosition =
                commandTargetPositions[i] + Vector2.left * commandSlideDistance;
        }

        StartCoroutine(ShowSequence());
    }


    private IEnumerator ShowSequence()
    {
        // ① 背景画像を表示開始
        StartCoroutine(
            SlideInWithBounce(
                backgroundImage,
                backgroundTargetPosition,
                backgroundTargetPosition + Vector2.down * backgroundSlideDistance,
                backgroundSlideDuration,
                backgroundBounceHeight
            )
        );

        // ② 少し遅れてキャラクター画像を表示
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
                    // キャラクターが頂点に到達したら1つ目を表示
                    if (commandItems.Length > 0)
                    {
                        StartCoroutine(
                            SlideIn(
                                commandItems[0],
                                commandTargetPositions[0],
                                commandTargetPositions[0] + Vector2.left * commandSlideDistance,
                                commandSlideDuration
                            )
                        );

                        StartCoroutine(
                            SlideIn(
                                selectFrame,
                                selectFrameTargetPosition,
                                selectFrameTargetPosition + Vector2.left * commandSlideDistance,
                                commandSlideDuration
                            )
                        );

                        // 少し遅れて2つ目を表示
                        StartCoroutine(ShowSecondCommand());
                    }
                }
            )
        );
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

        // 元の大きさを保存
        Vector3 originalScale = target.localScale;

        // 目標位置より少し上を一時的な到着地点にする
        Vector2 overshootPosition =
            targetPosition + Vector2.up * bounceHeight;

        target.anchoredPosition = startPosition;

        // ① 下から勢いよく飛び込む
        float moveDuration = duration * 0.8f;

        while (time < moveDuration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / moveDuration);

            // 勢いよく目標位置を通り越す
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            target.anchoredPosition =
                Vector2.Lerp(startPosition, overshootPosition, easedT);

            yield return null;
        }

        target.anchoredPosition = overshootPosition;

        // ★ 頂点に到達したタイミングでコマンドを表示
        onReachTop?.Invoke();

        // ② 少し下がって目標位置に着地
        time = 0f;

        float settleDuration = duration * 0.2f;

        while (time < settleDuration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / settleDuration);

            // 徐々に減速して着地
            t = Mathf.SmoothStep(0f, 1f, t);

            target.anchoredPosition =
                Vector2.Lerp(overshootPosition, targetPosition, t);

            yield return null;
        }

        target.anchoredPosition = targetPosition;

        // ③ 着地後にぽよんと弾む
        time = 0f;

        while (time < popDuration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / popDuration);

            // 一度少し縮んでから元の大きさに戻す
            float scaleOffset =
                -Mathf.Sin(t * Mathf.PI) * popScaleAmount;

            target.localScale = originalScale * (1f + scaleOffset);

            yield return null;
        }

        // 最終状態を元に戻す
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

            // 最初は速く、目標位置に近づくほど遅くする
            t = 1f - Mathf.Pow(1f - t, slideEase);

            target.anchoredPosition =
                Vector2.Lerp(startPosition, targetPosition, t);

            yield return null;
        }

        target.anchoredPosition = targetPosition;
    }

    private IEnumerator ShowSecondCommand()
    {
        yield return new WaitForSeconds(commandStaggerDelay);

        if (commandItems.Length > 1)
        {
            yield return StartCoroutine(
                SlideIn(
                    commandItems[1],
                    commandTargetPositions[1],
                    commandTargetPositions[1] + Vector2.left * commandSlideDistance,
                    commandSlideDuration
                )
            );
        }
    }
}