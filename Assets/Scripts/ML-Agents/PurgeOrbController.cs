
using System.Collections;
using UnityEngine;

public class PurgeOrbController : MonoBehaviour
{
    private Transform _owner;
    private Vector3 _moveDir;

    private float _speed;
    private float _lifeTime;
    private float _clearRadius;
    private float _damage;
    private float _hitCooldown;
    private float _nextHitTime;
    private float _spinSpeed;

    private CircleCollider2D _collider;
    private SpriteRenderer _sr;

    private float _effectiveRadius;
    private float _expandTime = 0.12f;
    private float _currentExpandRatio = 0f;

    private float _angleOffset = 0f;

    public void SetAngleOffset(float angle)
    {
        _angleOffset = angle;
    }

    public void Initialize(
        Transform owner,
        Transform target,
        BulletData data,
        float speed,
        float clearRadius,
        float lifeTime,
        float damage = 0f,
        float spinSpeed = 120f)
    {
        _owner = owner;
        _speed = speed;
        _clearRadius = clearRadius;
        _lifeTime = lifeTime;
        _damage = damage;
        _hitCooldown = 0.2f;
        _nextHitTime = 0f;
        _spinSpeed = spinSpeed;

        _effectiveRadius = Mathf.Max(0.7f, clearRadius);

        _collider = GetComponent<CircleCollider2D>();
        if (_collider == null)
            _collider = gameObject.AddComponent<CircleCollider2D>();

        _collider.isTrigger = true;
        _collider.radius = 0.01f;

        _sr = GetComponent<SpriteRenderer>();
        if (_sr == null)
            _sr = gameObject.AddComponent<SpriteRenderer>();

        if (data != null)
        {
            if (data.bulletSprite != null)
                _sr.sprite = data.bulletSprite;

            if (data.material != null)
                _sr.material = data.material;
        }

        if (target != null)
        {
            // ターゲット方向を基準に角度をずらす
            Vector3 targetDir = (target.position - transform.position).normalized;
            _moveDir = Quaternion.Euler(0f, 0f, _angleOffset) * targetDir;
            _moveDir.Normalize();
        }
        else
        {
            _moveDir = Quaternion.Euler(0f, 0f, _angleOffset) * transform.up;
            _moveDir.Normalize();
        }

        transform.localScale = Vector3.zero;
        transform.rotation = Quaternion.Euler(
            0f,
            0f,
            Mathf.Atan2(_moveDir.y, _moveDir.x) * Mathf.Rad2Deg - 90f
        );

        StartCoroutine(ExpandRoutine());
        StartCoroutine(LifeRoutine());
    }

    private IEnumerator ExpandRoutine()
    {
        float elapsed = 0f;

        while (elapsed < _expandTime)
        {
            elapsed += Time.deltaTime;
            _currentExpandRatio = Mathf.Clamp01(elapsed / _expandTime);

            float eased = Mathf.SmoothStep(0f, 1f, _currentExpandRatio);

            transform.localScale = Vector3.one * (_effectiveRadius * 1.6f * eased);
            _collider.radius = _effectiveRadius * eased;

            yield return null;
        }

        _currentExpandRatio = 1f;
        transform.localScale = Vector3.one * (_effectiveRadius * 1.6f);
        _collider.radius = _effectiveRadius;
    }

    private IEnumerator LifeRoutine()
    {
        float elapsed = 0f;

        while (elapsed < _lifeTime)
        {
            elapsed += Time.deltaTime;

            transform.position += _moveDir * _speed * Time.deltaTime;
            transform.rotation *= Quaternion.Euler(
                0f, 0f, _spinSpeed * Time.deltaTime * 2f
            );

            ClearEnemyBulletsInRadius();
            yield return null;
        }

        Destroy(gameObject);
    }

	private void ClearEnemyBulletsInRadius() {
		if (_owner == null)
			return;

		Collider2D[] hits = Physics2D.OverlapCircleAll(
			transform.position,
			_effectiveRadius * _currentExpandRatio
		);

		foreach (var c in hits) {
			if (!IsOpponentBullet(c))
				continue;

			DanmakuBullet bullet = c.GetComponent<DanmakuBullet>();

			if (bullet != null)
				bullet.Deactivate(true, force: true);
		}
	}
	private void OnTriggerEnter2D(Collider2D collision)
    {
        HandleCollision(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        HandleCollision(collision);
    }

    private void HandleCollision(Collider2D collision)
    {
        if (_owner == null || collision == null)
            return;

		if (IsOpponentBullet(collision)) {
			DanmakuBullet bullet = collision.GetComponent<DanmakuBullet>();

			if (bullet != null)
				bullet.Deactivate(true, force: true);

			return;
		}
		if (collision.CompareTag("Player") &&
            collision.transform != _owner &&
            collision.gameObject != _owner.gameObject &&
            Time.time >= _nextHitTime)
        {
            _nextHitTime = Time.time + _hitCooldown;

            collision.SendMessage(
                "OnHit",
                (int)_damage,
                SendMessageOptions.DontRequireReceiver
            );
        }
    }
	private bool IsOpponentBullet(Collider2D c) {
		if (c == null)
			return false;

		DanmakuBullet bullet = c.GetComponent<DanmakuBullet>();

		if (bullet == null || !bullet.IsBulletActive)
			return false;

		// 自分自身が発射した弾は対象外
		if (bullet.owner == _owner.gameObject)
			return false;

		// 相手プレイヤーが発射した弾のみ対象
		PlayerStatusManager ownerStatus =
			_owner.GetComponent<PlayerStatusManager>();

		PlayerStatusManager bulletOwnerStatus =
			bullet.owner != null
				? bullet.owner.GetComponent<PlayerStatusManager>()
				: null;

		if (ownerStatus == null || bulletOwnerStatus == null)
			return false;

		return ownerStatus.playerId != bulletOwnerStatus.playerId;
	}
}
