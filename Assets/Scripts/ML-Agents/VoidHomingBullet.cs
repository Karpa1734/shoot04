using UnityEngine;

public class VoidHomingBullet : MonoBehaviour {
	private DanmakuBullet _bullet;
	private float _remainingTime;
	private float _turnSpeed;

	public void Initialize(DanmakuBullet bullet, float duration, float turnSpeed) {
		_bullet = bullet;
		_remainingTime = duration;
		_turnSpeed = turnSpeed;
	}

	private void FixedUpdate() {
		if (_bullet == null || !_bullet.IsBulletActive || _remainingTime <= 0f)
			return;

		if (_bullet.DelayFrames > 0)
			return;

		_remainingTime -= Time.fixedDeltaTime;

		GameObject owner = _bullet.owner;
		Transform target = null;

		foreach (PlayerMove player in PlayerMove.AllPlayers) {
			if (player != null && (owner == null || player.gameObject != owner)) {
				target = player.transform;
				break;
			}
		}

		if (target == null)
			return;

		Vector2 direction = target.position - transform.position;
		if (direction.sqrMagnitude < 0.0001f)
			return;

		float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
		float newAngle = Mathf.MoveTowardsAngle(
			_bullet.Angle,
			targetAngle,
			_turnSpeed * Time.fixedDeltaTime);

		_bullet.SetAngle(newAngle);
	}
}