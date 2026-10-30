using KanKikuchi.AudioManager;
using System.Collections;
using System.Collections.Generic;
using Unity.AppUI.UI;
using UnityEngine;

public class Emitter_Gluttony : PlayerDanmakuEmitter
{
    private const int OPEN_SETTLE_FRAMES = 20;

    private float _gluttonyZChargeTime = 0f;
    private Vector3 _fangCenter;
    private float _fangAxisAngle;
    private float _fangHalfWidth = 1.5f;

    private float _leftWallAngle = 0f;
    private float _rightWallAngle = 0f;

    private readonly List<DanmakuBullet> _preparedJawBullets = new List<DanmakuBullet>();
    private bool _jawSetupBuilt = false;
    private bool _jawReleased = false;
    private int _openSettleFrameCounter = 0;

    protected override IEnumerator ExecuteSkillZ(PlayerSkillData.SkillSettings s)
    {
        _activeSkillCoroutines++;

        PlayerStatusManager myStatus = GetComponentInParent<PlayerStatusManager>();
        PlayerMove myMove = _rootOwner != null ? _rootOwner.GetComponent<PlayerMove>() : GetComponentInParent<PlayerMove>();


        if (myMove != null && !_isEXSkillActive)
            myMove.skillSpeedMultiplier = s.moveSpeedMultiplier;

        if (myStatus == null)
        {
            _activeSkillCoroutines--;
            yield break;
        }

        PlayerAnimation pAnim = GetComponentInChildren<PlayerAnimation>();
        if (pAnim == null && _rootOwner != null) pAnim = _rootOwner.GetComponentInChildren<PlayerAnimation>();
        _preparedJawBullets.Clear();
        _jawSetupBuilt = false;
        _jawReleased = false;
        _openSettleFrameCounter = 0;

        _fangCenter = ResolveMouthCenter();
        _fangAxisAngle = Random.Range(0f, 360f);
        _fangHalfWidth = Random.Range(1.5f, 2.3f);

        bool isSpellActive = myStatus != null && myStatus.isSpellCardActive;

        // スペル中は設置幅を広げる
        ComputeFixedJawAngles(isSpellActive);


        float maxCharge = 0.9f;

        PlaySkillSE(SEPath.SHOT1);
        try
        {
            if (pAnim != null)
            {
                Animator anim = pAnim.GetComponentInChildren<Animator>();

                if (anim != null)
                {
                    anim.ResetTrigger("SkillZ2");
                    anim.ResetTrigger("SkillZ");
                    anim.SetTrigger("SkillZ");
                }
            }
            while (true)
            {
                if (!PlayerMove.CanShoot)
                    break;

                if (IsZButtonPressed(myStatus))
                {
                    _gluttonyZChargeTime += Time.deltaTime;
                    _gluttonyZChargeTime = Mathf.Min(_gluttonyZChargeTime, maxCharge);

                    if (!_jawSetupBuilt)
                    {
                        BuildJawSetup(s, isSpellActive);
                        _jawSetupBuilt = true;
                    }

                    UpdateJawSetupDuringCharge();
                    yield return null;

                    break;
                }

                break;
            }

            if (!_jawSetupBuilt)
                yield break;

            while (_openSettleFrameCounter < OPEN_SETTLE_FRAMES)
            {
                _openSettleFrameCounter++;
                UpdateJawSetupDuringCharge();
                yield return null;
            }

            float chargeRatio = Mathf.Clamp01(_gluttonyZChargeTime / maxCharge);



            // 弾幕を動かし始める
            ReleaseJawBullets(s, chargeRatio);
            _jawReleased = true;
        }
        finally
        {
            if (!_jawReleased)
            {
                CleanupPreparedBullets();
            }

            _preparedJawBullets.Clear();
            _gluttonyZChargeTime = 0f;
            _openSettleFrameCounter = 0;

            if (myMove != null && !_isEXSkillActive)
                myMove.skillSpeedMultiplier = 1.0f;

            _activeSkillCoroutines--;
            if (_activeSkillCoroutines < 0) _activeSkillCoroutines = 0;
        }
    }

    protected override IEnumerator ExecuteSkillX(PlayerSkillData.SkillSettings s)
    {
        _activeSkillCoroutines++;

        PlayerMove myMove = _rootOwner != null
            ? _rootOwner.GetComponent<PlayerMove>()
            : GetComponentInParent<PlayerMove>();
        PlayerStatusManager myStatus = GetComponentInParent<PlayerStatusManager>();

        PlayerAnimation pAnim = GetComponentInChildren<PlayerAnimation>();
        if (pAnim == null && _rootOwner != null) pAnim = _rootOwner.GetComponentInChildren<PlayerAnimation>();
        if (myMove != null && !_isEXSkillActive)
            myMove.skillSpeedMultiplier = s.moveSpeedMultiplier;

        bool isSpellActive = myStatus != null && myStatus.isSpellCardActive;

        // スペル中は Multi[0]、通常時は bulletData を使用
        BulletData shotBulletData = s.bulletData;
        if (isSpellActive &&
            s.multiBulletDatas != null &&
            s.multiBulletDatas.Length > 0 &&
            s.multiBulletDatas[0] != null)
        {
            shotBulletData = s.multiBulletDatas[0];
        }

        if (myStatus == null)
        {
            _activeSkillCoroutines--;
            yield break;
        }

        float fireInterval = 0.08f;

        try
        {
            if (pAnim != null)
            {
                Animator anim = pAnim.GetComponentInChildren<Animator>();

                if (anim != null)
                {
                    anim.ResetTrigger("SkillX");
                    anim.ResetTrigger("SkillX2");
                    anim.SetTrigger("SkillX");
                }
            }

            while (true)
            {
                if (!PlayerMove.CanShoot)
                    break;

                if (myMove != null && myMove.currentEnergy < s.cost)
                    break;

                if (!IsXButtonPressed(myStatus))
                    break;

                int shotCount = 6;
                float baseSpeed = 6.0f;

                Vector3 targetCenter = GetOpponentCenterOrFallback(myMove);

                SEManager.Instance.Play(SEPath.SHOT2,0.2f);
                for (int i = 0; i < shotCount; i++)
                {
                    Vector3 spawn = GetRandomTopSpawnPoint(targetCenter, 1.8f);
                    float dirAngle = -90f + Random.Range(-3f, 3f);
                    float speed = baseSpeed + Random.Range(-1.8f, 1.8f);

                    DanmakuBullet bullet = CreateShot(
                        shotBulletData,
                        spawn,
                        speed,
                        dirAngle,
                        delay: 0f
                    );

                    if (bullet != null)
                    {
                        bullet.SetVisualSpin(120f);
                    }
                }

                if (myMove != null)
                {
                    myMove.currentEnergy -= s.cost;
                    myMove.AddUltimateEnergy(s.ultimateGain * 0.15f);
                }

                float elapsed = 0f;
                while (elapsed < fireInterval)
                {
                    elapsed += Time.deltaTime;

                    if (!IsXButtonPressed(myStatus))
                        yield break;

                    yield return null;
                }
            }
        }
        finally
        {
            if (myMove != null && !_isEXSkillActive)
                myMove.skillSpeedMultiplier = 1.0f;
            if (pAnim != null)
            {
                Animator anim = pAnim.GetComponentInChildren<Animator>();

                if (anim != null)
                {
                    anim.ResetTrigger("SkillX");
                    anim.ResetTrigger("SkillX2");
                    anim.SetTrigger("SkillX2");
                }
            }
            _activeSkillCoroutines--;
            if (_activeSkillCoroutines < 0)
                _activeSkillCoroutines = 0;
        }
    }

    protected override IEnumerator ExecuteSkillC(PlayerSkillData.SkillSettings s)
    {
        _activeSkillCoroutines++;

        PlayerMove myMove = _rootOwner != null ? _rootOwner.GetComponent<PlayerMove>() : GetComponentInParent<PlayerMove>();
        PlayerStatusManager myStatus = GetComponentInParent<PlayerStatusManager>();
        if (myStatus == null && _rootOwner != null) myStatus = _rootOwner.GetComponent<PlayerStatusManager>();

        PlayerAnimation pAnim = GetComponentInChildren<PlayerAnimation>();
        if (pAnim == null && _rootOwner != null) pAnim = _rootOwner.GetComponentInChildren<PlayerAnimation>();
        if (myMove == null)
        {
            _activeSkillCoroutines--;
            if (_activeSkillCoroutines < 0) _activeSkillCoroutines = 0;
            yield break;
        }

        if (myMove.currentEnergy < s.cost)
        {
            _activeSkillCoroutines--;
            if (_activeSkillCoroutines < 0) _activeSkillCoroutines = 0;
            yield break;
        }

        BulletData initialData = s.bulletData;
        BulletData burstData = (s.multiBulletDatas != null && s.multiBulletDatas.Length > 0 && s.multiBulletDatas[0] != null)
            ? s.multiBulletDatas[0]
            : s.bulletData;

        if (initialData == null || burstData == null)
        {
            _activeSkillCoroutines--;
            if (_activeSkillCoroutines < 0) _activeSkillCoroutines = 0;
            yield break;
        }

        PlaySkillSE(SEPath.SHOT1);
        bool isSpellActive = myStatus != null && myStatus.isSpellCardActive;
        try
        {
            if (pAnim != null)
            {
                Animator anim = pAnim.GetComponentInChildren<Animator>();

                if (anim != null)
                {
                    anim.ResetTrigger("SkillC");
                    anim.SetTrigger("SkillC");
                }
            }


            if (myMove != null && !_isEXSkillActive)
                myMove.skillSpeedMultiplier = s.moveSpeedMultiplier;

            float randomAngle = Random.Range(0f, 360f);
            float shotSpeed = s.speed > 0f ? s.speed : 6f;

            DanmakuBullet bullet = CreateShot(
                initialData,
                transform.position,
                shotSpeed + Random.Range(-2.0f,2.0f),
                randomAngle,
                delay: 0f
            );

            if (bullet == null)
                yield break;

            bullet.SetRuntimeSpeedAndAngle(shotSpeed, randomAngle);

            StartCoroutine(DelayedBurstAfterStop(bullet, burstData, s, isSpellActive));

            yield return new WaitForSeconds(0.5f);
        }
        finally
        {
            if (myMove != null && !_isEXSkillActive)
                myMove.skillSpeedMultiplier = 1.0f;

            _activeSkillCoroutines--;
            if (_activeSkillCoroutines < 0) _activeSkillCoroutines = 0;
        }
    }

    private IEnumerator DelayedBurstAfterStop(
    DanmakuBullet bullet,
    BulletData burstData,
    PlayerSkillData.SkillSettings s,
    bool isSpellActive)
    {
        if (bullet == null || burstData == null)
            yield break;

        float startSpeed = Mathf.Max(1f, bullet.CurrentSpeed);
        float stopDelay = 0.8f;

        while (bullet != null && bullet.CurrentSpeed > 0.05f)
        {
            float nextSpeed = Mathf.Max(
                0f,
                bullet.CurrentSpeed - (startSpeed * Time.deltaTime / stopDelay)
            );

            bullet.SetRuntimeSpeedAndAngle(nextSpeed, bullet.Angle);
            yield return null;
        }

        if (bullet == null)
            yield break;

        float wait = 1.0f;
        while (bullet != null && wait > 0f)
        {
            wait -= Time.deltaTime;
            yield return null;
        }

        if (bullet == null)
            yield break;

        Vector3 burstPos = bullet.transform.position;

        // 爆発半径：通常1.2、スペル中1.8
        float explosionMaxScale = isSpellActive ? 3.6f : 2.4f;

        if (s.multiBulletDatas != null &&
            s.multiBulletDatas.Length > 1 &&
            s.multiBulletDatas[1] != null &&
            s.multiBulletDatas[1].bulletPrefab != null)
        {
            BulletData effectData = s.multiBulletDatas[1];

            GameObject effectObj = Instantiate(
                effectData.bulletPrefab,
                burstPos,
                Quaternion.identity
            );

            BurstExplosionEffect effect =
                effectObj.GetComponent<BurstExplosionEffect>();

            PlaySkillSE(SEPath.STARS);
            if (effect != null)
            {
                Transform ownerTransform =
                    _rootOwner != null ? _rootOwner.transform : transform;

                int damage = burstData.damage;

                effect.Initialize(
                    ownerTransform,
                    damage,
                    explosionMaxScale,
                    0.12f,
                    0.6f,
                    0.12f
                );
            }
        }

        // 元の弾を消す
        bullet.Deactivate(true, force: true);

        // 小弾数：通常8～11発、スペル中12～16発
        int burstCount = isSpellActive
            ? Random.Range(17, 22)
            : Random.Range(12, 17);

        for (int i = 0; i < burstCount; i++)
        {
            float angle = Random.Range(0f, 360f);
            float speed = Random.Range(2.5f, 5.5f);

            CreateShot(
                burstData,
                burstPos,
                speed,
                angle,
                delay: 0f
            );
        }
    }

    private void ComputeFixedJawAngles(bool isSpellActive)
    {
        Vector3 axisDir =
            Quaternion.Euler(0f, 0f, _fangAxisAngle) * Vector3.right;

        Vector3 normalDir = new Vector3(-axisDir.y, axisDir.x, 0f);

        // 通常時：2.4、スペル中：3.2
        float jawHalfWidth = isSpellActive ? 3.2f : 2.4f;

        Vector3 leftWallCenter =
            _fangCenter + normalDir * jawHalfWidth * 1.1f;

        Vector3 rightWallCenter =
            _fangCenter - normalDir * jawHalfWidth * 1.1f;

        Vector3 leftMoveDir =
            (_fangCenter - leftWallCenter).normalized;

        Vector3 rightMoveDir =
            (_fangCenter - rightWallCenter).normalized;

        _leftWallAngle =
            Mathf.Atan2(leftMoveDir.y, leftMoveDir.x) * Mathf.Rad2Deg;

        _rightWallAngle =
            Mathf.Atan2(rightMoveDir.y, rightMoveDir.x) * Mathf.Rad2Deg;
    }

    private void BuildJawSetup(
     PlayerSkillData.SkillSettings s,
     bool isSpellActive)
    {
        Vector3 axisDir =
            Quaternion.Euler(0f, 0f, _fangAxisAngle) * Vector3.right;

        Vector3 normalDir = new Vector3(-axisDir.y, axisDir.x, 0f);

        // 通常時とスペル中のパラメータ
        int count = isSpellActive ? 24 : 16;
        float alongSpan = isSpellActive ? 2.0f : 1.2f;
        float jawHalfWidth = 2.4f;

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / Mathf.Max(1, count - 1);
            float along = Mathf.Lerp(-alongSpan, alongSpan, t);

            Vector3 leftSource =
                _fangCenter + axisDir * along + normalDir * jawHalfWidth;

            Vector3 rightSource =
                _fangCenter + axisDir * along - normalDir * jawHalfWidth;

            DanmakuBullet leftBullet = CreateShot(
                s.bulletData, leftSource, 0f, _leftWallAngle, delay: 0f);

            DanmakuBullet rightBullet = CreateShot(
                s.bulletData, rightSource, 0f, _rightWallAngle, delay: 0f);

            if (leftBullet != null)
            {
                leftBullet.SetAngle(_leftWallAngle);
                leftBullet.BeginChargeDrift(1.8f, _leftWallAngle + 180f);
                leftBullet.transform.rotation =
                    Quaternion.Euler(0f, 0f, _leftWallAngle - 90f);

                _preparedJawBullets.Add(leftBullet);
            }

            if (rightBullet != null)
            {
                rightBullet.SetAngle(_rightWallAngle);
                rightBullet.BeginChargeDrift(1.8f, _rightWallAngle + 180f);
                rightBullet.transform.rotation =
                    Quaternion.Euler(0f, 0f, _rightWallAngle - 90f);

                _preparedJawBullets.Add(rightBullet);
            }
        }
    }

    private void UpdateJawSetupDuringCharge()
    {
        float chargeT = Mathf.Clamp01(_gluttonyZChargeTime / 0.5f);
        float driftSpeed = Mathf.Lerp(1.8f, 0f, chargeT);

        for (int i = 0; i < _preparedJawBullets.Count; i++)
        {
            var bullet = _preparedJawBullets[i];
            if (bullet == null) continue;

            bool isLeft = (i % 2 == 0);
            float angle = isLeft ? (_leftWallAngle + 180f) : (_rightWallAngle + 180f);

            bullet.SetRuntimeSpeedAndAngle(driftSpeed, angle);

            if (driftSpeed <= 0.02f)
                bullet.StopAtZero();
        }
    }

    private void ReleaseJawBullets(PlayerSkillData.SkillSettings s, float chargeRatio)
    {
        int releaseCount = _preparedJawBullets.Count;
        float speedMult = 1.2f;

        for (int i = 0; i < releaseCount; i++)
        {
            var bullet = _preparedJawBullets[i];
            if (bullet == null) continue;

            bool isLeft = (i % 2 == 0);
            float targetAngle = isLeft ? _leftWallAngle : _rightWallAngle;

            bullet.ReleaseMovement(s.speed * speedMult, targetAngle);
            bullet.transform.rotation = Quaternion.Euler(0f, 0f, targetAngle - 90f);

            float life = 0.37f;
            bullet.StartSelfDestructTimer(life);
        }

        _preparedJawBullets.Clear();
    }

    private void CleanupPreparedBullets()
    {
        for (int i = _preparedJawBullets.Count - 1; i >= 0; i--)
        {
            var b = _preparedJawBullets[i];
            if (b != null)
            {
                b.Deactivate(true, force: true);
            }
        }
    }

    private Vector3 ResolveMouthCenter()
    {
        Transform target = null;

        foreach (var p in PlayerMove.AllPlayers)
        {
            if (p != null && p.gameObject != _rootOwner)
            {
                target = p.transform;
                break;
            }
        }

        if (target != null)
            return target.position;

        float targetAngle = GetAngleToTarget(transform.position);
        Vector3 dir = Quaternion.Euler(0f, 0f, targetAngle) * Vector3.right;
        return transform.position + dir * 2.5f;
    }

    private bool IsZButtonPressed(PlayerStatusManager status)
    {
        if (status == null || InputManager.Instance == null) return false;

        var inputSet = (status.playerId == 2) ? InputManager.Instance.player2 : InputManager.Instance.player1;
        if (inputSet.skillZ != null && inputSet.skillZ.action != null)
            return inputSet.skillZ.action.IsPressed();

        return Input.GetKey(KeyCode.L) || Input.GetKey(KeyCode.Z);
    }

    private Vector3 GetOpponentCenterOrFallback(PlayerMove me)
    {
        if (me != null && me.Opponent != null)
            return me.Opponent.transform.position;

        foreach (var player in PlayerMove.AllPlayers)
        {
            if (player != null && player != me)
                return player.transform.position;
        }

        return Vector3.zero;
    }

    private Vector3 GetRandomTopSpawnPoint(Vector3 opponentCenter, float noFireWidth)
    {
        Camera cam = Camera.main;
        if (cam == null)
            return new Vector3(Random.Range(-7f, 7f), 8f, 0f);

        float z = Mathf.Abs(cam.transform.position.z);
        Vector3 topLeft = cam.ViewportToWorldPoint(new Vector3(0f, 1f, z));
        Vector3 topRight = cam.ViewportToWorldPoint(new Vector3(1f, 1f, z));

        float minX = topLeft.x;
        float maxX = topRight.x;

        float safeMin = opponentCenter.x - noFireWidth;
        float safeMax = opponentCenter.x + noFireWidth;

        float x = 0f;
        int tries = 0;

        while (tries < 20)
        {
            x = Random.Range(minX, maxX);
            if (x < safeMin || x > safeMax)
                break;

            tries++;
        }

        if (tries >= 20)
            x = Random.Range(minX, maxX);

        float y = topLeft.y + 0.8f;
        return new Vector3(x, y, 0f);
    }

    private bool IsXButtonPressed(PlayerStatusManager status)
    {
        if (status == null || InputManager.Instance == null) return false;

        var inputSet = (status.playerId == 2) ? InputManager.Instance.player2 : InputManager.Instance.player1;
        if (inputSet.skillX != null && inputSet.skillX.action != null)
            return inputSet.skillX.action.IsPressed();

        return Input.GetKey(KeyCode.X);
    }
    protected override IEnumerator ExecuteSkillV(PlayerSkillData.SkillSettings s)
    {
        _activeSkillCoroutines++;

        PlayerAnimation pAnim = GetComponentInChildren<PlayerAnimation>();
        if (pAnim == null && _rootOwner != null) pAnim = _rootOwner.GetComponentInChildren<PlayerAnimation>();
        PlayerMove myMove = null;

        PlaySkillSE(SEPath.MECHA02);
        try
        {
            if (pAnim != null)
            {
                Animator anim = pAnim.GetComponentInChildren<Animator>();

                if (anim != null)
                {
                    anim.ResetTrigger("SkillV");
                    anim.SetTrigger("SkillV");
                }
            }

            myMove = _rootOwner != null
                ? _rootOwner.GetComponent<PlayerMove>()
                : GetComponentInParent<PlayerMove>();

            PlayerStatusManager myStatus = GetComponentInParent<PlayerStatusManager>();

            if (myMove == null || myStatus == null)
                yield break;

            if (!_isEXSkillActive)
                myMove.skillSpeedMultiplier = s.moveSpeedMultiplier;

            if (myMove.currentEnergy < s.cost)
                yield break;

            if (s.bulletData == null || s.bulletData.bulletPrefab == null)
                yield break;

            Transform target = null;

            foreach (var p in PlayerMove.AllPlayers)
            {
                if (p != null && p.gameObject != _rootOwner)
                {
                    target = p.transform;
                    break;
                }
            }

            if (target == null)
                yield break;

            Vector3 spawn = transform.position + new Vector3(0.7f, 0f, 0f);

            bool isSpellActive = myStatus.isSpellCardActive;

            // 通常時は1発、スペル中は3発
            float[] angles = isSpellActive
                ? new float[] { -20f, 0f, 20f }
                : new float[] { 0f };

            float purgeSpeed = Mathf.Max(2.5f, s.speed * 0.8f);
            float purgeRadius = 1.0f;
            float purgeLife = 3.5f;
            float purgeDamage = s.bulletData.damage;

            int ownerId = myStatus.playerId;
            int assignedLayer = LayerMask.NameToLayer(
                ownerId == 1 ? "Player1Bullet" : "Player2Bullet"
            );

            foreach (float angle in angles)
            {
                Vector3 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
                Vector3 bulletSpawn = spawn + direction * 0.2f;

                GameObject orbObj = Instantiate(
                    s.bulletData.bulletPrefab,
                    bulletSpawn,
                    Quaternion.identity
                );

                orbObj.tag = "PlayerBullet";

                if (assignedLayer >= 0)
                {
                    orbObj.layer = assignedLayer;
                    SetLayerRecursive(orbObj, assignedLayer);
                }
                PurgeOrbController orb = orbObj.GetComponent<PurgeOrbController>();

                if (orb == null)
                    orb = orbObj.AddComponent<PurgeOrbController>();
                // Initializeより先に角度を設定する
                orb.SetAngleOffset(angle);
                orb.Initialize(
                    transform,
                    target,
                    s.bulletData,
                    purgeSpeed,
                    purgeRadius,
                    purgeLife,
                    purgeDamage
                );

            }

            myMove.currentEnergy -= s.cost;
            myMove.AddUltimateEnergy(s.ultimateGain * 0.2f);

            yield return new WaitForSeconds(1.0f);
        }
        finally
        {
            if (myMove != null && !_isEXSkillActive)
                myMove.skillSpeedMultiplier = 1.0f;

            _activeSkillCoroutines--;

            if (_activeSkillCoroutines < 0)
                _activeSkillCoroutines = 0;
        }
    }



    protected override IEnumerator ExecuteSkillEX(PlayerSkillData.SkillSettings s)
    {
        _activeSkillCoroutines++;

        PlayerMove myMove = _rootOwner != null
            ? _rootOwner.GetComponent<PlayerMove>()
            : GetComponentInParent<PlayerMove>();

        PlayerStatusManager myStatus = GetComponentInParent<PlayerStatusManager>();
        bool wasSpellActive = myStatus != null && myStatus.isSpellCardActive;

        GameObject largeEffectObj = null;
        BurstExplosionEffect explosion = null;
        List<DanmakuBullet> bullets = new List<DanmakuBullet>();

        SEManager.Instance.Play(SEPath.LASER7, 0.5f);
        _isEXSkillActive = true;
        try
        {
            // 必要な設定を確認
            if (myMove == null ||
                s.bulletData == null ||
                s.multiBulletDatas == null ||
                s.multiBulletDatas.Length <= 1 ||
                s.multiBulletDatas[0] == null ||
                s.multiBulletDatas[0].bulletPrefab == null ||
                s.multiBulletDatas[1] == null ||
                s.multiBulletDatas[1].bulletPrefab == null)
            {
                Debug.LogWarning("Gluttony EX：必要なBulletDataまたはPrefabが設定されていません。");
                yield break;
            }

            BulletData largeData = s.bulletData;
            BulletData smallData = s.multiBulletDatas[0];
            BulletData explosionData = s.multiBulletDatas[1];

            // 発動時の座標を固定
            Vector3 center = transform.position;

            float placementDuration = 1.2f;
            float waitDuration = 0.5f;
            float convergeSpeed = 10.0f;
            float disappearDistance = 0.25f;

            // 1. 爆発用Prefabを発動地点に生成
            largeEffectObj = Instantiate(
                explosionData.bulletPrefab,
                center,
                Quaternion.identity
            );

            explosion = largeEffectObj.GetComponent<BurstExplosionEffect>();

            if (explosion != null)
            {
                Transform ownerTransform =
                    _rootOwner != null ? _rootOwner.transform : transform;

                explosion.Initialize(
                    ownerTransform,
                    largeData.damage,
                    5.0f,
                    0.2f,
                    0f,
                    0.2f,
                    false
                );
            }
            else
            {
                Debug.LogWarning(
                    "Gluttony EX：爆発PrefabにBurstExplosionEffectが設定されていません。",
                    largeEffectObj
                );
            }

            // 2. スペル状態に応じて弾幕の配置数を決定
            int wayCount = wasSpellActive ? 24 : 15;
            float angleInterval = wasSpellActive ? 15f : 24f;
            float angleadd = wasSpellActive ? 9 : 17f;
            float enemyDeleteDistance = 1.5f;
            int bulletsPerRadius = 20;
            float radiusInterval = 1.0f;
            float baseAngle = 0f;

            for (int j = 1; j <= bulletsPerRadius; j++)
            {
                if (!PlayerMove.CanShoot)
                    yield break;

                float radius = radiusInterval * j;

                PlaySkillSE(SEPath.SHOT1);

                for (int i = 0; i < wayCount; i++)
                {
                    if (!PlayerMove.CanShoot)
                        yield break;

                    float angle = i * angleInterval;
                    float totalAngle = baseAngle + angle;
                    float angleRad = totalAngle * Mathf.Deg2Rad;

                    Vector3 direction = new Vector3(
                        Mathf.Cos(angleRad),
                        Mathf.Sin(angleRad),
                        0f
                    );

                    Vector3 spawnPosition = center + direction * radius;

                    // 生成位置の近くに敵がいるか確認
                    bool isNearEnemy = false;

                    foreach (GameObject enemy in GameObject.FindGameObjectsWithTag("Enemy"))
                    {
                        if (enemy == null) continue;

                        if (Vector3.Distance(spawnPosition, enemy.transform.position)
                            <= enemyDeleteDistance)
                        {
                            isNearEnemy = true;
                            break;
                        }
                    }

                    // 敵のすぐそばに生成される弾は生成しない
                    if (isNearEnemy)
                        continue;

                    DanmakuBullet bullet = CreateShot(
                        smallData,
                        spawnPosition,
                        0f,
                        totalAngle,
                        delay: 0f
                    );

                    if (bullet != null)
                    {
                        bullet.transform.position = spawnPosition;
                        bullet.SetRuntimeSpeedAndAngle(0f, totalAngle);
                        bullet.SetIgnoreOutOfBounds(true);

                        bullets.Add(bullet);
                    }
                }

                baseAngle += angleadd;

                yield return new WaitForSeconds(
                    placementDuration / bulletsPerRadius
                );
            }

            // 3. 配置完了後、一定時間待機
            yield return new WaitForSeconds(waitDuration);

            Debug.Log($"Gluttony EX：収束開始。小弾数 = {bullets.Count}");

            // 4. 小弾を自機へ収束させる
            while (bullets.Count > 0)
            {
                if (!PlayerMove.CanShoot)
                    yield break;

                Vector3 targetPosition = myMove.transform.position;

                for (int i = bullets.Count - 1; i >= 0; i--)
                {
                    DanmakuBullet bullet = bullets[i];

                    // 他者の弾消しなどで消滅した弾も終了対象にする
                    if (bullet == null || !bullet.IsBulletActive)
                    {
                        bullets.RemoveAt(i);
                        continue;
                    }

                    Vector3 toTarget =
                        targetPosition - bullet.transform.position;

                    float distance = toTarget.magnitude;

                    // 自機に十分近づいた弾を消去
                    if (distance <= disappearDistance)
                    {
                        bullet.Deactivate(true, force: true);
                        bullets.RemoveAt(i);
                        continue;
                    }

                    float targetAngle =
                        Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;

                    bullet.SetRuntimeSpeedAndAngle(
                        convergeSpeed,
                        targetAngle
                    );
                }

                yield return null;
            }

            // 全小弾が消滅・無効化・収束したら爆発エフェクトを縮小
            Debug.Log("Gluttony EX：収束対象の小弾がすべて終了しました。");

            if (explosion != null)
            {
                Debug.Log("Gluttony EX：爆発エフェクトの縮小を開始します。");
                yield return StartCoroutine(explosion.Disappear(0.5f));
            }
        }
        finally
        {
            // 中断時も残っている小弾を消去
            foreach (DanmakuBullet bullet in bullets)
            {
                if (bullet != null)
                    bullet.Deactivate(true, force: true);
            }

            bullets.Clear();

            // 爆発エフェクトが残っていれば破棄
            if (largeEffectObj != null)
                Destroy(largeEffectObj);

            // EX発動時にスペルカードが有効だった場合、終了時に解除
            if (wasSpellActive &&
                myStatus != null &&
                myStatus.isSpellCardActive)
            {
                myStatus.DeactivateSpellCard(false);
            }

            _isEXSkillActive = false;
            _activeSkillCoroutines--;

            if (_activeSkillCoroutines < 0)
                _activeSkillCoroutines = 0;
        }
    }



}