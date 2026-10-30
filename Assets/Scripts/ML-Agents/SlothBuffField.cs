
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SlothBuffField : MonoBehaviour {
	[Header("Field Settings")]
	[SerializeField] private float _duration = 3.0f;

	[Header("Visual Settings")]
	[SerializeField] private float _fieldRotationSpeed = 45f;

	private GameObject _owner;
	private PlayerStatusManager _statusManager;

	private float _timer = 0f;
	private bool _isInitialized = false;

	private Vector3 _originalFieldScale;

	// このフィールドに接触しているプレイヤーのCollider
	private readonly HashSet<Collider2D> _ownerColliders
		= new HashSet<Collider2D>();

	private bool _isRegistered = false;
	[Header("Contact Detection")]
	private LayerMask _playerLayer;
	[SerializeField] private float _contactCheckInterval = 0.05f;

	private float _contactCheckTimer = 0f;

	private readonly Collider2D[] _contactResults = new Collider2D[16];
	void Awake() {
		_originalFieldScale = transform.localScale;

		if (_originalFieldScale == Vector3.zero)
			_originalFieldScale = Vector3.one;

		// コライダーをトリガーとして機能させる
		PolygonCollider2D poly = GetComponent<PolygonCollider2D>();

		if (poly != null) {
			poly.isTrigger = true;
		} else {
			CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
			circle.isTrigger = true;
			circle.radius = 1.5f;
		}
	}

	public void Initialize(GameObject owner, float overrideDuration = -1f) {
		_owner = owner;

		if (_owner != null) {
			_statusManager = _owner.GetComponent<PlayerStatusManager>();
			if (_statusManager == null)
				_statusManager = _owner.GetComponentInChildren<PlayerStatusManager>();

			// プレイヤーの当たり判定用Colliderからレイヤーを取得
			Collider2D playerCollider = _owner.GetComponentInChildren<Collider2D>();

			if (playerCollider != null) {
				_playerLayer = 1 << playerCollider.gameObject.layer;
			}
		}

		if (overrideDuration > 0f)
			_duration = overrideDuration;

		// スペルカード発動中はフィールドを拡大
		bool isSpellActive =
			(_statusManager != null && _statusManager.isSpellCardActive);

		if (isSpellActive) {
			_originalFieldScale *= 1.5f;
		}

		_timer = 0f;
		_isInitialized = true;

		transform.localScale = Vector3.zero;
	}

	void FixedUpdate() {
		if (!_isInitialized)
			return;

		if (!PlayerMove.CanShoot) {
			CleanupAndDestroy();
			return;
		}

		_timer += Time.fixedDeltaTime;
		_contactCheckTimer += Time.fixedDeltaTime;

		if (_contactCheckTimer >= _contactCheckInterval) {
			_contactCheckTimer = 0f;
			CheckPlayerContact();
		}
		// フィールドを回転
		transform.Rotate(
			0f,
			0f,
			_fieldRotationSpeed * Time.fixedDeltaTime
		);

		// 展開・縮小アニメーション
		if (_timer < 0.1f) {
			transform.localScale = Vector3.Lerp(
				Vector3.zero,
				_originalFieldScale,
				_timer / 0.1f
			);
		} else if (_timer >= _duration) {
			float t = (_timer - _duration) / 0.1f;

			transform.localScale = Vector3.Lerp(
				_originalFieldScale,
				Vector3.zero,
				t
			);

			if (_timer >= _duration + 0.1f) {
				CleanupAndDestroy();
				return;
			}
		} else {
			transform.localScale = _originalFieldScale;
		}
	}

	private void CheckPlayerContact() {
		if (_owner == null || _statusManager == null)
			return;

		ContactFilter2D filter = new ContactFilter2D();
		filter.SetLayerMask(_playerLayer);
		filter.useTriggers = true;

		int hitCount = Physics2D.OverlapCollider(
			GetComponent<Collider2D>(),
			filter,
			_contactResults
		);

		HashSet<Collider2D> currentContacts = new HashSet<Collider2D>();

		for (int i = 0; i < hitCount; i++) {
			Collider2D hit = _contactResults[i];

			if (hit == null)
				continue;

			PlayerStatusManager hitStatus =
				hit.GetComponentInParent<PlayerStatusManager>();

			if (hitStatus != _statusManager)
				continue;

			currentContacts.Add(hit);
		}

		bool wasContacting = _ownerColliders.Count > 0;
		bool isContacting = currentContacts.Count > 0;

		_ownerColliders.Clear();

		foreach (Collider2D col in currentContacts) {
			_ownerColliders.Add(col);
		}

		if (!wasContacting && isContacting) {
			_statusManager.SetSlothBuffFieldContact(this, true);
			_isRegistered = true;

			Debug.Log("[Sloth] 魔方陣に接触しました！");
		} else if (wasContacting && !isContacting) {
			UnregisterFromOwner();

			Debug.Log("[Sloth] 魔方陣から退出しました。");
		}
	}
	private void TryRegisterOwner(Collider2D other) {
		if (other == null || _owner == null || _statusManager == null)
			return;

		// Colliderの親階層からPlayerStatusManagerを探す
		PlayerStatusManager otherStatus =
			other.GetComponentInParent<PlayerStatusManager>();

		// 自分のプレイヤー以外は無視
		if (otherStatus != _statusManager)
			return;

		bool wasContacting = _ownerColliders.Count > 0;

		_ownerColliders.Add(other);

		// 初回接触時のみ登録
		if (!wasContacting && _ownerColliders.Count > 0) {
			_statusManager.SetSlothBuffFieldContact(this, true);
			_isRegistered = true;

			Debug.Log(
				$"[Sloth] 接触開始！ PlayerID={_statusManager.playerId}"
			);
		}
	}

	private void CleanupAndDestroy() {
		UnregisterFromOwner();

		_isInitialized = false;

		Destroy(gameObject);
	}

	private void UnregisterFromOwner() {
		if (_isRegistered && _statusManager != null) {
			_statusManager.SetSlothBuffFieldContact(this, false);
		}

		_isRegistered = false;
		_ownerColliders.Clear();
	}

	private void OnDestroy() {
		UnregisterFromOwner();
	}
}
