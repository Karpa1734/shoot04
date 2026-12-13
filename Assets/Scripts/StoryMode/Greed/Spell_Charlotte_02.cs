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

	public override void Initialize(PlayerStatusManager status) {
		base.Initialize(status);

		_bossExecutor = status != null
			? status.GetComponent<BossDanmakuExecutor>()
			: null;
	}

	public override IEnumerator PrepareRoutine() {
		yield break;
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
	Random.Range(-2f, 2f),
	Random.Range(-2f, 2f),
	0f);

			// この連射セットの狙い角を一度だけ決め、ループ中は固定する
			float burstAngle =
				_bossExecutor.GetAngleToOpponent(bossPosition) + angleOffset;

			for (int shot = 0; shot < shotsPerBurst; shot++) {
				if (!CanAttack())
					break;

				_bossExecutor.FireNWayShot(
					data,
					bossPosition,
					way: wayCount,
					speed: bulletSpeed,
					wideAngle: wideAngle,
					angleOffset: burstAngle);

				if (shot < shotsPerBurst - 1) {
					for (int frame = 0; frame < fixedFramesBetweenShots; frame++)
						yield return new WaitForFixedUpdate();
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