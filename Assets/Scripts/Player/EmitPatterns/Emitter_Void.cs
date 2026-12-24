using KanKikuchi.AudioManager;
using System.Collections;
using UnityEngine;

public class Emitter_Void : PlayerDanmakuEmitter
{
	[SerializeField] private GameObject bulletClearPulseVisualPrefab;
	protected override IEnumerator ExecuteSkillZ(PlayerSkillData.SkillSettings s)
    {
		Debug.Log("Z");
        yield return StartCoroutine(SkillTempleteZ(s));
    }
    protected override IEnumerator ExecuteSkillX(PlayerSkillData.SkillSettings s) {
		Debug.Log("X");
		yield return StartCoroutine(SkillTempleteX(s));
    }

    protected override IEnumerator ExecuteSkillC(PlayerSkillData.SkillSettings s) {
		Debug.Log("C");
		yield return StartCoroutine(SkillTempleteC(s));
    }

    protected override IEnumerator ExecuteSkillV(PlayerSkillData.SkillSettings s) {
		Debug.Log("V");
		yield return StartCoroutine(ChargeAndExecuteBulletClearPulse(s));
    }

    protected override IEnumerator ExecuteSkillEX(PlayerSkillData.SkillSettings s)
    {
        yield return StartCoroutine(SkillTempleteEX(s));
    }


	protected IEnumerator SkillTempleteZ(PlayerSkillData.SkillSettings s) {
		_activeSkillCoroutines++;

		PlayerMove myMove = _rootOwner != null
			? _rootOwner.GetComponent<PlayerMove>()
			: GetComponentInParent<PlayerMove>();

		PlayerHitHandler hitHandler = GetComponentInChildren<PlayerHitHandler>();

		try {
			if (!PlayerMove.CanShoot ||
				(hitHandler != null &&
				 hitHandler.currentState != PlayerHitHandler.PlayerState.Normal)) {
				yield break;
			}

			if (s.bulletData == null)
				yield break;

			if (myMove != null)
				myMove.skillSpeedMultiplier = s.moveSpeedMultiplier;

			PlayerAnimation animation = GetComponentInChildren<PlayerAnimation>();
			if (animation == null && _rootOwner != null)
				animation = _rootOwner.GetComponentInChildren<PlayerAnimation>();

			if (animation != null)
				animation.TriggerSkillAnimation(s.skillName);

			PlaySkillSE(s.sePath);

			// 発射の中心は発動時の自機位置
			Vector3 ringCenter = transform.position;

			// 円環の向きは敵機方向に固定
			float commonLaunchAngle = GetAngleToTarget(ringCenter);

			PlayerStatusManager status = GetComponentInParent<PlayerStatusManager>();
			int bulletCount = 20;
			float ringRadius = status != null && status.isSpellCardActive
				? 1.5f
				: 0.7f;

			float angleStep = 360f / bulletCount;

			for (int i = 0; i < bulletCount; i++) {
				float ringAngle = s.angleOffset + angleStep * i;
				float rad = ringAngle * Mathf.Deg2Rad;

				Vector3 spawnPosition = ringCenter + new Vector3(
					Mathf.Cos(rad) * ringRadius,
					Mathf.Sin(rad) * ringRadius,
					0f);

				// 全弾を同じ敵機方向へ発射することで、円環を保ったまま移動させる
				CreateShot(
					s.bulletData,
					spawnPosition,
					s.speed,
					commonLaunchAngle,
					delay: s.delay);
			}

			yield return new WaitForSeconds(s.cooldown);
		} finally {
			if (myMove != null)
				myMove.skillSpeedMultiplier = 1f;

			_activeSkillCoroutines = Mathf.Max(0, _activeSkillCoroutines - 1);
		}
	}
protected IEnumerator SkillTempleteX(PlayerSkillData.SkillSettings s) {
		_activeSkillCoroutines++;

		try {
			if (!PlayerMove.CanShoot || s.bulletData == null)
				yield break;

			PlayerHitHandler hitHandler = GetComponentInChildren<PlayerHitHandler>();
			if (hitHandler != null &&
				hitHandler.currentState != PlayerHitHandler.PlayerState.Normal) {
				yield break;
			}

			PlayerAnimation animation = GetComponentInChildren<PlayerAnimation>();
			if (animation == null && _rootOwner != null)
				animation = _rootOwner.GetComponentInChildren<PlayerAnimation>();

			if (animation != null)
				animation.TriggerSkillAnimation(s.skillName);

			PlaySkillSE(s.sePath);

			PlayerStatusManager status = GetComponentInParent<PlayerStatusManager>();
			int baseWayCount = Mathf.Max(4, s.count);
			int bulletCount = status != null && status.isSpellCardActive
				? 28
				: 20;

			float angleStep = 360f / bulletCount;
			float targetAngle = GetAngleToTarget(transform.position);

			// 敵機方向が弾と弾の間に来るよう、半ピッチずらす
			float firstAngle = targetAngle + angleStep * 0.5f;

			float baseSpeed = s.speed > 0f ? s.speed : 5f;
			float fastSpeed = baseSpeed * 1.3f;
			Vector3 spawnPosition = transform.position;

			for (int i = 0; i < bulletCount; i++) {
				float angle = firstAngle + angleStep * i;

				// 速度違いの2発を同じ角度で発射
				CreateShot(s.bulletData, spawnPosition, baseSpeed, angle, delay: s.delay);
				CreateShot(s.bulletData, spawnPosition, fastSpeed, angle, delay: s.delay);
			}

			yield return new WaitForSeconds(s.cooldown);
		} finally {
			_activeSkillCoroutines = Mathf.Max(0, _activeSkillCoroutines - 1);
		}
	}
	protected IEnumerator SkillTempleteC(PlayerSkillData.SkillSettings s) {
		_activeSkillCoroutines++; // 実行カウントを増やす



		// --- 既存の生成ロジック ---
		GameObject bitObj = Instantiate(s.bulletData.bulletPrefab, transform.position, Quaternion.identity);
		var myStatus = GetComponentInParent<PlayerStatusManager>();
		int ownerId = (myStatus != null) ? myStatus.playerId : 1;
		string assignedTag = (ownerId == 1) ? "PlayerBullet" : "EnemyBullet";
		string assignedLayer = (ownerId == 1) ? "Player1Bullet" : "Player2Bullet";
		bitObj.tag = assignedTag;
		bitObj.layer = LayerMask.NameToLayer(assignedLayer);
		SetLayerRecursive(bitObj, LayerMask.NameToLayer(assignedLayer));

		VoidStar bit = bitObj.GetComponent<VoidStar>();
		if (bit == null) bit = bitObj.AddComponent<VoidStar>();

		Transform targetTransform = null;
		foreach (var p in PlayerMove.AllPlayers)
			if (p != null && p.gameObject != _rootOwner) targetTransform = p.transform;

		// ビットの初期化
		bit.Initialize(transform, targetTransform, s.bulletData, 3f, this);

		// --- ここがポイント：2秒間待機 ---
		// この間 IsAnySkillActive が true になり、SkillManager 側の回復が止まります
		yield return new WaitForSeconds(2.0f);

		_activeSkillCoroutines--; // 2秒経ったらカウントを減らす
	}
	private IEnumerator ChargeAndExecuteBulletClearPulse(PlayerSkillData.SkillSettings s) {
		_activeSkillCoroutines++;

		PlayerMove myMove = _rootOwner != null
			? _rootOwner.GetComponent<PlayerMove>()
			: GetComponentInParent<PlayerMove>();

		PlayerStatusManager status = GetComponentInParent<PlayerStatusManager>();
		PlayerAnimation animation = GetComponentInChildren<PlayerAnimation>();

		if (animation == null && _rootOwner != null)
			animation = _rootOwner.GetComponentInChildren<PlayerAnimation>();
		GameObject pulseVisual = null;
		float originalSpeed = myMove != null ? myMove.skillSpeedMultiplier : 1f;
		const float chargeTime = 0.2f;
		const float pulseDuration = 1.0f;
		float maxRadius = 25;
		Vector3 pulseVisualBaseScale = Vector3.one;
		float pulseVisualBaseWidth = 1f;
		try {
			if (!PlayerMove.CanShoot)
				yield break;

			PlayerHitHandler hitHandler = GetComponentInChildren<PlayerHitHandler>();
			if (hitHandler != null &&
				hitHandler.currentState != PlayerHitHandler.PlayerState.Normal) {
				yield break;
			}

			if (myMove != null)
				myMove.skillSpeedMultiplier = 0f;

			if (animation != null)
				animation.TriggerSkillAnimation(s.skillName);

			if (s.bulletData != null && BossEffectManager.Instance != null) {
				BossEffectManager.Instance.PlayChargeEffect(
					chargeTime,
					s.bulletData.breakColor,
					transform.position);
			}

			PlaySkillSE(s.sePath);
			yield return new WaitForSeconds(chargeTime);

			if (animation != null) {
				Animator animator = animation.GetComponentInChildren<Animator>();
				if (animator != null)
					animator.SetTrigger("SkillV2");
			}

			if (SEManager.Instance != null)
				SEManager.Instance.Play(SEPath.SLASH, 0.5f);

			int ownerId = status != null ? status.playerId : 1;
			int enemyBulletLayer = LayerMask.NameToLayer(
				ownerId == 1 ? "Player2Bullet" : "Player1Bullet");
			string enemyBulletTag = ownerId == 1 ? "EnemyBullet" : "PlayerBullet";

			float elapsed = 0f;
			if (bulletClearPulseVisualPrefab != null) {
				pulseVisual = Instantiate(
					bulletClearPulseVisualPrefab,
					transform.position,
					Quaternion.identity);

				pulseVisualBaseScale = pulseVisual.transform.localScale;

				SpriteRenderer visualRenderer =
					pulseVisual.GetComponentInChildren<SpriteRenderer>();

				if (visualRenderer != null)
					pulseVisualBaseWidth = visualRenderer.bounds.size.x;

				pulseVisualBaseWidth = Mathf.Max(0.01f, pulseVisualBaseWidth);
				pulseVisual.transform.localScale = Vector3.zero;

				foreach (Collider2D visualCollider in
						 pulseVisual.GetComponentsInChildren<Collider2D>(true)) {
					visualCollider.enabled = false;
				}
			}
			while (elapsed < pulseDuration) {
				elapsed += Time.fixedDeltaTime;

				float radius = Mathf.Lerp(
					0f,
					maxRadius,
					Mathf.Clamp01(elapsed / pulseDuration));

				if (pulseVisual != null) {
					pulseVisual.transform.position = transform.position;

					float scaleFactor = (radius * 2f) / pulseVisualBaseWidth;
					pulseVisual.transform.localScale = pulseVisualBaseScale * scaleFactor;
				}

				Collider2D[] hits = Physics2D.OverlapCircleAll(
					transform.position,
					radius);

				foreach (Collider2D hit in hits) {
					if (hit == null)
						continue;

					DanmakuBullet bullet = hit.GetComponentInParent<DanmakuBullet>();
					if (bullet == null || !bullet.IsBulletActive)
						continue;

					bool isEnemyBullet =
						(enemyBulletLayer >= 0 &&
						 bullet.gameObject.layer == enemyBulletLayer) ||
						bullet.gameObject.CompareTag(enemyBulletTag);

					if (isEnemyBullet && bullet.owner != _rootOwner)
						bullet.Deactivate(true, force: true);
				}

				yield return new WaitForFixedUpdate();
			}

			// 最終半径内に残っている弾も消去
			Collider2D[] finalHits = Physics2D.OverlapCircleAll(
				transform.position,
				maxRadius);

			foreach (Collider2D hit in finalHits) {
				if (hit == null)
					continue;

				DanmakuBullet bullet = hit.GetComponentInParent<DanmakuBullet>();
				if (bullet == null || !bullet.IsBulletActive)
					continue;

				bool isEnemyBullet =
					(enemyBulletLayer >= 0 && bullet.gameObject.layer == enemyBulletLayer) ||
					bullet.gameObject.CompareTag(enemyBulletTag);

				if (isEnemyBullet && bullet.owner != _rootOwner)
					bullet.Deactivate(true, force: true);
			}
		} finally {
			if (pulseVisual != null)
				Destroy(pulseVisual);

			if (myMove != null)
				myMove.skillSpeedMultiplier = originalSpeed;

			_activeSkillCoroutines = Mathf.Max(0, _activeSkillCoroutines - 1);
		}
	}
	protected IEnumerator SkillTempleteEX(PlayerSkillData.SkillSettings s) {
		if (s.bulletData == null)
			yield break;

		PlayerHitHandler hitHandler = GetComponentInChildren<PlayerHitHandler>();
		PlayerAnimation animation = GetComponentInChildren<PlayerAnimation>();
		PlayerStatusManager status = GetComponentInParent<PlayerStatusManager>();

		if (animation == null && _rootOwner != null)
			animation = _rootOwner.GetComponentInChildren<PlayerAnimation>();

		_isEXSkillActive = true;

		try {
			if (animation != null)
				animation.TriggerEXSkillAnimation();

			PlaySkillSE(s.sePath);

			int volleyCount =
				status != null && status.isSpellCardActive ? 12 : 8;

			const int bulletsPerVolley = 72;
			const float volleyInterval = 0.15f;
			const float bulletSpeed = 4.5f;

			float angleStep = 360f / bulletsPerVolley;
			float startAngle = Random.Range(0f, 360f);

			for (int volley = 0; volley < volleyCount; volley++) {
				if (!PlayerMove.CanShoot ||
					(hitHandler != null &&
					 hitHandler.currentState != PlayerHitHandler.PlayerState.Normal)) {
					break;
				}

				Vector3 spawnPosition = transform.position;
				float volleyOffset = (volley % 2) * (angleStep * 0.5f);

				PlaySkillSE(s.sePath);

				for (int i = 0; i < bulletsPerVolley; i++) {
					float angle = startAngle + volleyOffset + angleStep * i;

					CreateShot(
						s.bulletData,
						spawnPosition,
						bulletSpeed,
						angle,
						delay: s.delay);
				}

				if (volley < volleyCount - 1)
					yield return new WaitForSeconds(volleyInterval);
			}
		} finally {
			_isEXSkillActive = false;

			if (status != null && status.isSpellCardActive)
				status.DeactivateSpellCard(false);
		}
	}
}
