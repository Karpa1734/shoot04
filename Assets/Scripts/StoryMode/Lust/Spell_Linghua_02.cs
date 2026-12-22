using KanKikuchi.AudioManager;
using System.Collections;
using UnityEngine;

/// <summary>
/// LustのZスキル風に、狙いを固定して扇形を絞り、自機狙い弾を放つスペルカード。
/// </summary>
public class Spell_Linghua_02 : SpellCardPattern {
	[Header("弾幕データ")]
	[SerializeField] private BulletData[] bulletData;
	[SerializeField, Min(0)] private int bulletDataIndex = 0;

	[Header("Zスキル風チャージ弾幕")]
	[SerializeField, Min(1)] private int wayCount = 5;
	[SerializeField, Min(1)] private int chargeFrames = 45;
	[SerializeField, Min(0f)] private float initialSpread = 120f;
	[SerializeField, Min(0f)] private float finalSpread = 15f;
	[SerializeField, Min(0f)] private float bulletSpeed = 6f;
	[SerializeField] private float angleOffset;
	[SerializeField, Min(0f)] private float cooldown = 1f;
	[SerializeField, Min(0f)] private float indicatorRadius = 2.5f;

	[Header("準備時の移動")]
	public Vector3 targetTopPosition = new Vector3(0f, 2.8f, 0f);
	public float prepareMoveDuration = 1.5f;

	private BossDanmakuExecutor _bossExecutor;
	private PlayerHitHandler _hitHandler;
	private GameObject _chargeIndicatorObject;
	private Mesh _chargeMesh;
	private Material _chargeMaterial;
	public override void Initialize(PlayerStatusManager status) {
		base.Initialize(status);

		_bossExecutor = status != null
			? status.GetComponent<BossDanmakuExecutor>()
			: null;

		_hitHandler = status != null
			? status.GetComponentInChildren<PlayerHitHandler>(true)
			: null;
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

			bossTransform.position = Vector3.Lerp(
				startPosition,
				targetTopPosition,
				Mathf.SmoothStep(0f, 1f, t));

			yield return null;
		}

		bossTransform.position = targetTopPosition;
	}

	public override IEnumerator ExecutePatternRoutine() {
		if (_bossExecutor == null) {
			Debug.LogError("[Spell_Linghua_01] BossDanmakuExecutor が見つかりません。", this);
			yield break;
		}

		BulletData data = GetBulletData(bulletDataIndex);
		if (data == null) {
			Debug.LogError(
				$"[Spell_Linghua_01] bulletData[{bulletDataIndex}] が未設定、または範囲外です。",
				this);
			yield break;
		}

		yield return new WaitForSeconds(0.4f);

		while (true) {
			if (!CanAttack()) {
				yield return null;
				continue;
			}

			Vector3 firePosition = GetBossTransform().position;
			float targetAngle =
				_bossExecutor.GetAngleToOpponent(firePosition) + angleOffset;

			if (SEManager.Instance != null)
				SEManager.Instance.Play(SEPath.SHOT2, 0.4f);

			_bossExecutor.FireWideShot(
				data,
				firePosition,
				way: wayCount,
				speed: bulletSpeed,
				centerAngle: targetAngle,
				wideAngle: finalSpread);

			yield return new WaitForSeconds(cooldown);
		}
	}

	private void CreateFanIndicator() {
		ClearFanIndicator();

		_chargeIndicatorObject = new GameObject("LinghuaChargeFan");
		_chargeMesh = new Mesh();
		_chargeMesh.name = "LinghuaChargeFanMesh";

		MeshFilter meshFilter = _chargeIndicatorObject.AddComponent<MeshFilter>();
		MeshRenderer meshRenderer = _chargeIndicatorObject.AddComponent<MeshRenderer>();

		meshFilter.sharedMesh = _chargeMesh;

		Shader shader = Shader.Find("Sprites/Default");
		if (shader == null) {
			Debug.LogError("[Spell_Linghua_01] Sprites/Default shader が見つかりません。", this);
			ClearFanIndicator();
			return;
		}

		_chargeMaterial = new Material(shader);
		_chargeMaterial.color = new Color(1f, 0.2f, 0.2f, 0.5f);
		meshRenderer.sharedMaterial = _chargeMaterial;
		meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		meshRenderer.sortingOrder = 14900;

		SpriteRenderer bossRenderer = GetBossTransform().GetComponentInChildren<SpriteRenderer>();
		if (bossRenderer != null) {
			meshRenderer.sortingLayerID = bossRenderer.sortingLayerID;
			meshRenderer.sortingOrder = 14900;
		}
	}

	private void DrawFanMesh(
		Mesh mesh,
		float spreadAngle,
		float centerAngle,
		float indicatorRadius) {
		if (mesh == null)
			return;

		const int segments = 24;
		Vector3[] vertices = new Vector3[segments + 2];
		int[] triangles = new int[segments * 3];

		vertices[0] = Vector3.zero;

		float startAngle = centerAngle - spreadAngle * 0.5f;
		float stepAngle = spreadAngle / segments;

		for (int i = 0; i <= segments; i++) {
			float radians = (startAngle + stepAngle * i) * Mathf.Deg2Rad;
			vertices[i + 1] = new Vector3(
				Mathf.Cos(radians),
				Mathf.Sin(radians),
				0f) * indicatorRadius;
		}

		for (int i = 0; i < segments; i++) {
			triangles[i * 3] = 0;
			triangles[i * 3 + 1] = i + 1;
			triangles[i * 3 + 2] = i + 2;
		}

		mesh.Clear();
		mesh.vertices = vertices;
		mesh.triangles = triangles;
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
	}

	private void ClearFanIndicator() {
		if (_chargeIndicatorObject != null) {
			_chargeIndicatorObject.SetActive(false);
			Destroy(_chargeIndicatorObject);
			_chargeIndicatorObject = null;
		}

		if (_chargeMesh != null) {
			Destroy(_chargeMesh);
			_chargeMesh = null;
		}

		if (_chargeMaterial != null) {
			Destroy(_chargeMaterial);
			_chargeMaterial = null;
		}
	}

	private bool CanAttack() {
		return PlayerMove.CanShoot &&
			   (_hitHandler == null ||
				_hitHandler.currentState == PlayerHitHandler.PlayerState.Normal);
	}
	private BulletData GetBulletData(int index) {
		if (bulletData == null ||
			index < 0 ||
			index >= bulletData.Length) {
			return null;
		}

		return bulletData[index];
	}

	private Transform GetBossTransform() {
		if (bossMove != null)
			return bossMove.transform;

		if (bossStatus != null)
			return bossStatus.transform;

		return transform;
	}
	public override void OnSpellEnd() {
		base.OnSpellEnd();
	}
}