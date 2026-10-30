
using System.Collections;
using UnityEngine;

/// <summary>
/// Gluttony EX専用の爆発演出。
/// 大弾を拡大して出現させ、指定されたタイミングで縮小・消滅させる。
/// DanmakuBulletの弾プールに対応。
/// </summary>
public class GluttonyEXExplosion : MonoBehaviour
{
    private DanmakuBullet _bullet;
    private Vector3 _originalScale;

    private bool _initialized;
    private bool _isDisappearing;

    /// <summary>
    /// 爆発演出を初期化して出現アニメーションを開始する。
    /// </summary>
    public void Initialize(
        DanmakuBullet bullet,
        float maxScaleMultiplier = 2f,
        float expandTime = 0.2f)
    {
        _bullet = bullet;
        _isDisappearing = false;
        _initialized = true;

        _originalScale = transform.localScale;

        // 再利用された場合も初期状態に戻す
        transform.localScale = Vector3.zero;

        StopAllCoroutines();
        StartCoroutine(AppearRoutine(
            maxScaleMultiplier,
            expandTime
        ));
    }

    private IEnumerator AppearRoutine(
        float maxScaleMultiplier,
        float expandTime)
    {
        float elapsed = 0f;
        Vector3 targetScale = _originalScale * maxScaleMultiplier;

        while (elapsed < expandTime)
        {
            if (!IsBulletAlive())
                yield break;

            elapsed += Time.deltaTime;

            float t = expandTime > 0f
                ? Mathf.Clamp01(elapsed / expandTime)
                : 1f;

            transform.localScale = Vector3.Lerp(
                Vector3.zero,
                targetScale,
                Mathf.SmoothStep(0f, 1f, t)
            );

            yield return null;
        }

        if (IsBulletAlive())
            transform.localScale = targetScale;
    }

    /// <summary>
    /// 爆発を縮小させて消滅させる。
    /// </summary>
    public IEnumerator Disappear(float shrinkTime = 0.5f)
    {
        if (!_initialized || _isDisappearing)
            yield break;

        _isDisappearing = true;

        StopAllCoroutines();

        Vector3 startScale = transform.localScale;
        float elapsed = 0f;

        while (elapsed < shrinkTime)
        {
            if (!IsBulletAlive())
                yield break;

            elapsed += Time.deltaTime;

            float t = shrinkTime > 0f
                ? Mathf.Clamp01(elapsed / shrinkTime)
                : 1f;

            transform.localScale = Vector3.Lerp(
                startScale,
                Vector3.zero,
                Mathf.SmoothStep(0f, 1f, t)
            );

            yield return null;
        }

        if (IsBulletAlive())
        {
            _bullet.Deactivate(true, force: true);
        }
    }

    private bool IsBulletAlive()
    {
        return _bullet != null && gameObject.activeInHierarchy;
    }
}
