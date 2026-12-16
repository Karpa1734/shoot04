using KanKikuchi.AudioManager;
using System.Collections;
using UnityEngine;
using static UnityEditor.PlayerSettings;

/// <summary>
/// GreedのZスキル風に、自機狙いN-way弾を連射するスペルカード。
/// </summary>
public class Spell_Charlotte_02 : SpellCardPattern {
	[Header("弾幕データ")]
	[SerializeField] private BulletData[] bulletData;
	[SerializeField] private int bulletDataIndex = 0;

	[Header("連射設定")]
	[SerializeField, Min(1)] private int shotsPerBurst = 5;
	[SerializeField, Min(1)] private int wayCount = 3;
	[SerializeField, Min(0f)] private float wideAngle = 45f;
	[SerializeField, Min(0f)] private float bulletSpeed = 6.0f;
	[SerializeField, Min(0)] private int fixedFramesBetweenShots = 3;
	[SerializeField, Min(0f)] private float cooldown = 1.0f;
	[SerializeField] private float angleOffset;

	private BossDanmakuExecutor _bossExecutor;
	[Header("移動・行動パラメーター")]
	public Vector3 targetTopPosition = new Vector3(0f, 2.8f, 0f);
	public float moveSpeed = 5f;
	public float prepareMoveDuration = 1.5f;
	public override void Initialize(PlayerStatusManager status) {
		base.Initialize(status);

		_bossExecutor = status != null
			? status.GetComponent<BossDanmakuExecutor>()
			: null;
	}
	private Transform GetBossTransform() {
		if (bossMove != null)
			return bossMove.transform;

		if (bossStatus != null)
			return bossStatus.transform;

		return transform;
	}

	public override IEnumerator PrepareRoutine() {
		Transform bossTransform = GetBossTransform();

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
		yield return new WaitForSeconds(0.4f);

		while (true) {
			if (_bossExecutor == null || !CanAttack()) {
				yield return null;
				continue;
			}

			BulletData data = GetBulletData(bulletDataIndex);
			if (data == null) {
				Debug.LogError(
					$"[{nameof(Spell_Charlotte_02)}] 弾データのインデックス {bulletDataIndex} が未設定、または範囲外です。",
					this);
				yield break;
			}
			Vector3 bossPosition = GetBossPosition() + new Vector3(
	Random.Range(-1f, 1f),
	Random.Range(-4f, 4f),
	0f);

			// この連射セットの狙い角を一度だけ決め、ループ中は固定する
			float burstAngle =
				_bossExecutor.GetAngleToOpponent(bossPosition) + angleOffset;


			SEManager.Instance.Play(SEPath.SHOT1, 0.5f);
			SEManager.Instance.Play(SEPath.SHOT2, 0.5f);
			for (int i = 0; i < shotsPerBurst; i++) {
				_bossExecutor.FireNWayShot(
					data,
					bossPosition,
					way: wayCount,
					speed: bulletSpeed + i*1.0f,
					wideAngle: wideAngle,
					angleOffset: 180,
					5f);
			}

			BulletData randomBulletData = GetBulletData(1);
			if (randomBulletData == null) {
				Debug.LogError(
					$"[{nameof(Spell_Charlotte_02)}] ランダム弾用の bulletData[1] が未設定です。",
					this);
			} else {
				for (int i = 0; i < 3; i++) {
					_bossExecutor.FireNWayShot(
						randomBulletData,
						bossPosition,
						way: 1,
						speed: Random.Range(2f, 6f),
						wideAngle: 0f,
						angleOffset: Random.Range(90f, 270f),
						delay: 5f);
				}
			}
			yield return new WaitForSeconds(cooldown);
		}
	}
	private BulletData GetBulletData(int index)
{
    if (bulletData == null || index < 0 || index >= bulletData.Length)
        return null;

    return bulletData[index];
}

private Vector3 GetBossPosition()
{
    if (bossMove != null)
        return bossMove.transform.position;

    if (bossStatus != null)
        return bossStatus.transform.position;

    return transform.position;
}

private bool CanAttack()
{
    if (!PlayerMove.CanShoot)
        return false;

    PlayerHitHandler hitHandler = bossStatus != null
        ? bossStatus.GetComponentInChildren<PlayerHitHandler>(true)
        : null;

    return hitHandler == null ||
           hitHandler.currentState == PlayerHitHandler.PlayerState.Normal;
}
	public override void OnSpellEnd() {
		StopAllCoroutines();
		base.OnSpellEnd();
	}
}