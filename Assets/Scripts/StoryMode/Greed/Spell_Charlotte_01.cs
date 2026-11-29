using KanKikuchi.AudioManager;
using System.Collections;
using UnityEngine;

/// <summary>
/// シャル 第1スペルカード：欲符「ゴールド・ディガー」
/// 画面上部をゆらゆら往復移動しながら、全方位スピン弾と自機狙いN-Wayを交互に放つ複合弾幕
/// </summary>
public class Spell_Charlotte_01 : SpellCardPattern
{
    [Header("弾データアセット")]
    public BulletData mainBulletData;   // 全方位用弾幕アセット
    public BulletData aimedBulletData;  // 自機狙い用弾幕アセット

    [Header("移動・行動パラメーター")]
    public Vector3 targetTopPosition = new Vector3(0f, 2.8f, 0f); // 初期目標位置
    public float moveSpeed = 5.0f;

    private BossDanmakuExecutor _bossExecutor;

    public override void Initialize(PlayerStatusManager status)
    {
        base.Initialize(status);
        _bossExecutor = status.GetComponent<BossDanmakuExecutor>();

        // もし aimedBulletData が未設定なら fallback として mainBulletData を自動代入
        if (aimedBulletData == null)
        {
            aimedBulletData = mainBulletData;
        }
    }
	public float prepareMoveDuration = 1.5f;

	public override IEnumerator PrepareRoutine() {
		Transform bossTransform = bossMove != null
			? bossMove.transform
			: bossStatus != null ? bossStatus.transform : transform;

		Vector3 startPosition = bossTransform.position;
		float duration = Mathf.Max(0f, prepareMoveDuration);

		if (duration <= 0f) {
			bossTransform.position = targetTopPosition;
			yield break;
		}

		float elapsed = 0f;

		while (elapsed < duration) {
			elapsed += Time.unscaledDeltaTime;

			float t = Mathf.Clamp01(elapsed / duration);
			float easedT = Mathf.SmoothStep(0f, 1f, t);

			bossTransform.position =
				Vector3.Lerp(startPosition, targetTopPosition, easedT);

			yield return null;
		}

		bossTransform.position = targetTopPosition;
	}

	public override IEnumerator ExecutePatternRoutine() {
		Transform bossTransform = bossMove != null
			? bossMove.transform
			: bossStatus != null ? bossStatus.transform : transform;

		// 初期位置への移動後を、スペル中の移動基準点にする
		Vector3 origin = targetTopPosition;

		yield return new WaitForSeconds(0.4f);

		float timer = 0f;
		float baseAngle = 0f;
		int attackCycle = 0;

		PlayerHitHandler hitHandler = bossStatus != null
			? bossStatus.GetComponentInChildren<PlayerHitHandler>()
			: null;

		while (true) {
			if (!PlayerMove.CanShoot ||
				(hitHandler != null &&
				 hitHandler.currentState != PlayerHitHandler.PlayerState.Normal)) {
				yield return null;
				continue;
			}

			timer += Time.deltaTime;


			Vector3 firePosition = bossTransform.position;

			if (_bossExecutor != null && mainBulletData != null) {
				if (attackCycle % 3 == 0) {
					_bossExecutor.FireRoundShot(
						mainBulletData,
						firePosition,
						count: 20,
						speed: 4.2f,
						startAngle: baseAngle
					);

					baseAngle += 9f;
				} else {
					_bossExecutor.FireAimedNWayShot(
						aimedBulletData,
						firePosition,
						way: 5,
						speed: 5.5f,
						wideAngle: 35f
					);
				}
			}

			attackCycle++;
			yield return new WaitForSeconds(0.45f);
		}
	}
	public override void OnSpellEnd()
    {
        base.OnSpellEnd();
        // 必要に応じてスペルカード終了時のエフェクト等をここに記述
    }
}