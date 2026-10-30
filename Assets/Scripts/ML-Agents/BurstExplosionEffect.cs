
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 共通の拡大・維持・縮小演出。
/// 必要に応じて敵プレイヤーへのダメージ判定も行う。
/// 通常のGameObjectとDanmakuBulletの両方に対応。
/// </summary>
[RequireComponent(typeof(CircleCollider2D), typeof(SpriteRenderer))]
public class BurstExplosionEffect : MonoBehaviour
{
    private Transform _owner;
    private int _damage;

    private float _maxScale;
    private float _expandTime;
    private float _duration;
    private float _shrinkTime;

    private CircleCollider2D _collider;
    private SpriteRenderer _renderer;
    private DanmakuBullet _bullet;

    private readonly HashSet<int> _hitPlayers = new HashSet<int>();

    private Vector3 _initialScale;
    private bool _initialized;
    private bool _isDisappearing;
    private bool _damageEnabled;
    private bool _useBulletPool;

    /// <summary>
    /// 通常の円形爆発。敵プレイヤーへのダメージ判定を有効にする。
    /// </summary>
    public void Initialize(
        Transform owner,
        int damage,
        float maxScale = 1.0f,
        float expandTime = 0.08f,
        float duration = 0.6f,
        float shrinkTime = 0.15f,
        bool autoDisappear = true)
    {
        Setup(
            maxScale,
            expandTime,
            duration,
            shrinkTime,
            false
        );

        _owner = owner;
        _damage = damage;
        _damageEnabled = true;

        if (autoDisappear)
        {
            StartCoroutine(ExplosionRoutine());
        }
        else
        {
            StartCoroutine(ExpandRoutine());
        }
    }

    /// <summary>
    /// DanmakuBullet用の演出。
    /// ダメージ判定は行わず、消滅時に弾プールへ返す。
    /// </summary>
    public void InitializeBulletEffect(
        DanmakuBullet bullet,
        float maxScaleMultiplier = 2f,
        float expandTime = 0.2f)
    {
        _bullet = bullet;
        _useBulletPool = true;
        _damageEnabled = false;

        Setup(
            maxScaleMultiplier,
            expandTime,
            0f,
            0.5f,
            true
        );

        StartCoroutine(AppearRoutine());
    }

    private void Setup(
        float maxScale,
        float expandTime,
        float duration,
        float shrinkTime,
        bool useOriginalScale)
    {
        StopAllCoroutines();

        _maxScale = maxScale;
        _expandTime = Mathf.Max(0f, expandTime);
        _duration = Mathf.Max(0f, duration);
        _shrinkTime = Mathf.Max(0f, shrinkTime);

        _collider = GetComponent<CircleCollider2D>();
        _renderer = GetComponent<SpriteRenderer>();

        _collider.isTrigger = true;

        if (!_useBulletPool)
            _collider.radius = 0.9f;

        _initialScale = transform.localScale;
        _hitPlayers.Clear();

        _initialized = true;
        _isDisappearing = false;

        if (useOriginalScale)
            transform.localScale = Vector3.zero;
        else
            transform.localScale = Vector3.zero;
    }

    private IEnumerator ExplosionRoutine()
    {
        yield return ExpandRoutine();

        if (!_initialized)
            yield break;

        if (_duration > 0f)
            yield return new WaitForSeconds(_duration);

        yield return ShrinkRoutine();

        if (!_useBulletPool && this != null)
            Destroy(gameObject);
    }

    private IEnumerator AppearRoutine()
    {
        yield return ExpandRoutine();
    }

    private IEnumerator ExpandRoutine()
    {
        float elapsed = 0f;
        Vector3 targetScale = _initialScale * _maxScale;

        while (elapsed < _expandTime)
        {
            if (!IsEffectAlive())
                yield break;

            elapsed += Time.deltaTime;

            float t = _expandTime > 0f
                ? Mathf.Clamp01(elapsed / _expandTime)
                : 1f;

            transform.localScale = Vector3.Lerp(
                Vector3.zero,
                targetScale,
                Mathf.SmoothStep(0f, 1f, t)
            );

            yield return null;
        }

        if (IsEffectAlive())
            transform.localScale = targetScale;
    }

    private IEnumerator ShrinkRoutine()
    {
        if (_isDisappearing)
            yield break;

        _isDisappearing = true;

        Vector3 startScale = transform.localScale;
        Color startColor = _renderer != null
            ? _renderer.color
            : Color.white;

        float elapsed = 0f;

        while (elapsed < _shrinkTime)
        {
            if (!IsEffectAlive())
                yield break;

            elapsed += Time.deltaTime;

            float t = _shrinkTime > 0f
                ? Mathf.Clamp01(elapsed / _shrinkTime)
                : 1f;

            transform.localScale = Vector3.Lerp(
                startScale,
                Vector3.zero,
                Mathf.SmoothStep(0f, 1f, t)
            );

            if (_renderer != null)
            {
                Color color = startColor;
                color.a = startColor.a * (1f - t);
                _renderer.color = color;
            }

            yield return null;
        }

        FinishEffect();
    }

    /// <summary>
    /// EX大弾の消滅演出を外部から開始する。
    /// </summary>
    public IEnumerator Disappear(float shrinkTime = 0.5f)
    {
        if (!_initialized || _isDisappearing)
            yield break;

        // 自動拡大・縮小のコルーチンを停止
        StopAllCoroutines();

        _shrinkTime = Mathf.Max(0f, shrinkTime);

        // 縮小処理を実行
        yield return StartCoroutine(ShrinkRoutine());
    }
    private void FinishEffect()
    {
        if (_useBulletPool)
        {
            if (_bullet != null)
                _bullet.Deactivate(true, force: true);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private bool IsEffectAlive()
    {
        if (this == null || !gameObject.activeInHierarchy)
            return false;

        if (_useBulletPool && _bullet == null)
            return false;

        return true;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        HandleHit(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        HandleHit(collision);
    }

    private void HandleHit(Collider2D collision)
    {
        if (!_damageEnabled || _owner == null || collision == null)
            return;

        if (!collision.CompareTag("Player"))
            return;

        if (collision.transform == _owner ||
            collision.transform.IsChildOf(_owner))
            return;

        int playerId = collision.transform.root.GetInstanceID();

        if (!_hitPlayers.Add(playerId))
            return;

        collision.SendMessage(
            "OnHit",
            _damage,
            SendMessageOptions.DontRequireReceiver
        );
    }
}
