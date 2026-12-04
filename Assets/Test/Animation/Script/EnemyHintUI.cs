using TMPro;
using UnityEngine;

/// <summary>
/// 敵の攻撃パターンに応じた一言ヒントを表示するUI。
/// セリフはこのコンポーネントが持つので、敵ごとに別の内容を設定できる。
/// </summary>
public class EnemyHintUI : MonoBehaviour
{
	[Header("UI")]
	[SerializeField] private TMP_Text hintText;
	[SerializeField] private Animator animator;

	[Header("通常・3拍のヒント")]
	[SerializeField]
	private string[] normalHints =
	{
		"落ち着いて見ろ",
		"まずは基本だ",
		"目を離すな",
		"よく見ていれば分かる"
	};

	[Header("広範囲・3拍のヒント")]
	[SerializeField]
	private string[] wideHints =
	{
		"逃げ場が少ないぞ",
		"空きを探せ",
		"息をつく間もないぞ",
		"安全な道は細いぞ"
	};

	[Header("フェイント・4拍のヒント")]
	[SerializeField]
	private string[] feintHints =
	{
		"目に見えるものが全てじゃない",
		"最後まで気を抜くな",
		"その判断、本当に正しいか？",
		"揺さぶりに惑わされるな"
	};

	[Header("連続攻撃のヒント")]
	[SerializeField]
	private string[] comboHints =
	{
		"一息つくのはまだ早い",
		"終わりだと思うな",
		"間を置かずに来るぞ",
		"二度目に備えろ"
	};

	[Tooltip("同じセリフが続けて出るのを避ける")]
	[SerializeField] private bool avoidSameHintInRow = true;

	private static readonly int ShowHash =
		Animator.StringToHash("Show");

	private string lastHint;

	// ShowHint で表示を要求している間だけ true。
	// これが false の状態で有効化された（シーン読み込み・親の再有効化など）場合は隠す
	private bool showRequested;

	private void OnEnable()
	{
		if (!showRequested)
		{
			gameObject.SetActive(false);
		}
	}

	/// <summary>
	/// DirectionImageController の onHintShown に接続する。
	/// パターンに対応するセリフをランダムに選んで表示する。
	/// </summary>
	public void ShowHintForPattern(AttackPattern pattern)
	{
		string[] hints;

		switch (pattern)
		{
			case AttackPattern.Wide: hints = wideHints; break;
			case AttackPattern.Feint: hints = feintHints; break;
			case AttackPattern.Combo: hints = comboHints; break;
			default: hints = normalHints; break;
		}

		if (hints == null || hints.Length == 0)
			return;

		string message = PickHint(hints);

		ShowHint(message);
	}

	private string PickHint(string[] hints)
	{
		if (hints.Length == 1 || !avoidSameHintInRow)
		{
			string picked = hints[Random.Range(0, hints.Length)];
			lastHint = picked;
			return picked;
		}

		string result;

		do
		{
			result = hints[Random.Range(0, hints.Length)];
		}
		while (result == lastHint);

		lastHint = result;

		return result;
	}

	/// <summary>
	/// 指定した文をそのまま表示する。
	/// </summary>
	public void ShowHint(string message)
	{
		if (hintText == null || animator == null)
		{
			Debug.LogWarning(
				"EnemyHintUIのTextまたはAnimatorが設定されていません。"
			);

			return;
		}

		// UIを表示
		hintText.text = message;

		showRequested = true;
		gameObject.SetActive(true);

		// Animatorを初期状態に戻してから再生する
		animator.Rebind();
		animator.Update(0f);

		animator.ResetTrigger(ShowHash);
		animator.SetTrigger(ShowHash);
	}

	/// <summary>
	/// ヒントUIを非表示にする。アニメーションの最後のイベントから呼ぶ。
	/// </summary>
	public void HidePanel()
	{
		showRequested = false;
		gameObject.SetActive(false);
	}
}