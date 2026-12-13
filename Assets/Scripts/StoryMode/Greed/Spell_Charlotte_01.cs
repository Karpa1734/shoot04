using KanKikuchi.AudioManager;
using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// シャル 第1スペルカード：欲符「ゴールド・ディガー」
/// 画面上部へ移動し、全方位弾とレーザー連射を組み合わせる。
/// </summary>
public class Spell_Charlotte_01 : SpellCardPattern {
	public enum AttackType {
		RoundShot,
		AimedNWay,
		LaserBurst
	}

	[Serializable]
	public class AttackPattern {
		[Header("基本設定")]
		public AttackType attackType;
		public int bulletDataIndex;
		[Min(1)] public int everyAttacks = 1;

		[Header("通常弾設定")]
		public int bulletCount = 20;
		public float speed = 4.2f;
		public float angleStepPerAttack = 9f;
		public float wideAngle = 35f;

		[Header("レーザー連射設定")]
		public int laserShotsPerBurst = 12;
		public float laserShotInterval = 0.05f;
		public float laserAngleStep = 17f;
		public int laserWarningFrame = 30;
		public int laserCount = 20;
		public float laserWideAngle = 0.5f;
	}

	[Header("弾幕データ")]
	[SerializeField] private BulletData[] bulletData;

	[Header("移動・行動パラメーター")]
	public Vector3 targetTopPosition = new Vector3(0f, 2.8f, 0f);
	public float moveSpeed = 5f;
	public float prepareMoveDuration = 1.5f;

	private BossDanmakuExecutor _bossExecutor;

	// 攻撃構成はコード内で指定
	private AttackPattern[] _attackPatterns;

	private bool[] _laserBurstRunning;
	private Coroutine[] _laserBurstCoroutines;
	private float[] _laserAngles;

	public override void Initialize(PlayerStatusManager status) {
		base.Initialize(status);

		_bossExecutor = status != null
			? status.GetComponent<BossDanmakuExecutor>()
			: null;

		_attackPatterns = new AttackPattern[]
		{
			new AttackPattern
			{
				attackType = AttackType.RoundShot,
				bulletDataIndex = 0,
				everyAttacks = 1,
				bulletCount = 6,
				speed = 3.5f,
				angleStepPerAttack = 23f
			},
			new AttackPattern
			{
				attackType = AttackType.LaserBurst,
				bulletDataIndex = 1,
				everyAttacks = 20,
				speed = 2.5f,
				laserShotsPerBurst = 24,
				laserShotInterval = 0.05f,
				laserAngleStep = 17f,
				laserWarningFrame = 30,
				laserCount = 20,
				laserWideAngle = 0.5f
			}
		};

		EnsureAttackState();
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
		EnsureAttackState();

		yield return new WaitForSeconds(0.4f);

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

			Vector3 firePosition = GetBossTransform().position;
			attackCycle++;

			for (int i = 0; i < _attackPatterns.Length; i++) {
				AttackPattern pattern = _attackPatterns[i];

				if (pattern == null ||
					pattern.everyAttacks <= 0 ||
					attackCycle % pattern.everyAttacks != 0) {
					continue;
				}

				BulletData data = GetBulletData(pattern.bulletDataIndex);

				if (_bossExecutor == null || data == null)
					continue;

				switch (pattern.attackType) {
					case AttackType.RoundShot:
						_bossExecutor.FireRoundShot(
							data,
							firePosition,
							count: pattern.bulletCount,
							speed: pattern.speed,
							startAngle: attackCycle * pattern.angleStepPerAttack);
						break;

					case AttackType.AimedNWay:
						_bossExecutor.FireAimedNWayShot(
							data,
							firePosition,
							way: pattern.bulletCount,
							speed: pattern.speed,
							wideAngle: pattern.wideAngle,
							angleOffset: attackCycle * pattern.angleStepPerAttack);
						break;

					case AttackType.LaserBurst:
						// 同じ設定の連射が実行中なら、重ねて開始しない
						if (!_laserBurstRunning[i]) {
							_laserBurstRunning[i] = true;
							_laserBurstCoroutines[i] = StartCoroutine(
								FireLaserBurst(i, pattern, data, firePosition));
						}
						break;
				}
			}

			yield return new WaitForSeconds(0.3f);
		}
	}

	private Transform GetBossTransform() {
		if (bossMove != null)
			return bossMove.transform;

		if (bossStatus != null)
			return bossStatus.transform;

		return transform;
	}

	private BulletData GetBulletData(int index) {
		if (bulletData == null ||
			index < 0 ||
			index >= bulletData.Length) {
			return null;
		}

		return bulletData[index];
	}

	private void EnsureAttackState() {
		int count = _attackPatterns != null
			? _attackPatterns.Length
			: 0;

		if (_laserBurstRunning != null &&
			_laserBurstRunning.Length == count) {
			return;
		}

		_laserBurstRunning = new bool[count];
		_laserBurstCoroutines = new Coroutine[count];
		_laserAngles = new float[count];
	}

	private IEnumerator FireLaserBurst(
		int patternIndex,
		AttackPattern pattern,
		BulletData data,
		Vector3 firePosition) {
		for (int shot = 0; shot < pattern.laserShotsPerBurst; shot++) {
			if (!PlayerMove.CanShoot)
				break;

			if (_bossExecutor == null || data == null)
				break;

			if (SEManager.Instance != null)
				SEManager.Instance.Play(SEPath.LASER2, 0.1f);

			_bossExecutor.FireLaserShot(
				data,
				firePosition,
				speed: pattern.speed,
				count: pattern.laserCount,
				wideAngle: pattern.laserWideAngle,
				warningFrame: pattern.laserWarningFrame,
				isSetupB: true,
				laserAngle: _laserAngles[patternIndex]);

			_laserAngles[patternIndex] = Mathf.Repeat(
				_laserAngles[patternIndex] + pattern.laserAngleStep,
				360f);

			if (shot < pattern.laserShotsPerBurst - 1)
				yield return new WaitForSeconds(pattern.laserShotInterval);
		}

		_laserBurstRunning[patternIndex] = false;
		_laserBurstCoroutines[patternIndex] = null;
	}

	public override void OnSpellEnd() {
		if (_laserBurstCoroutines != null) {
			for (int i = 0; i < _laserBurstCoroutines.Length; i++) {
				if (_laserBurstCoroutines[i] != null) {
					StopCoroutine(_laserBurstCoroutines[i]);
					_laserBurstCoroutines[i] = null;
				}

				if (_laserBurstRunning != null &&
					i < _laserBurstRunning.Length) {
					_laserBurstRunning[i] = false;
				}
			}
		}

		base.OnSpellEnd();
	}
}