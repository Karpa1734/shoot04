using KanKikuchi.AudioManager;
using System.Collections;
using System.Collections.Generic;
using Unity.AppUI.UI;
using UnityEngine;

public class Emitter_Pride : PlayerDanmakuEmitter
{
    // 傲慢のステート管理
    private bool IsAttackmode = false;

    private void PlaySkillAnimation(string skillName)
    {
        PlayerAnimation pAnim = GetComponentInChildren<PlayerAnimation>();
        if (pAnim == null && _rootOwner != null)
            pAnim = _rootOwner.GetComponentInChildren<PlayerAnimation>();

        if (pAnim != null)
            pAnim.TriggerSkillAnimation(skillName);
    }

    private void PlayEXAnimation()
    {
        PlayerAnimation pAnim = GetComponentInChildren<PlayerAnimation>();
        if (pAnim == null && _rootOwner != null)
            pAnim = _rootOwner.GetComponentInChildren<PlayerAnimation>();

        if (pAnim != null)
            pAnim.TriggerEXSkillAnimation();
    }

    protected override IEnumerator ExecuteSkillZ(PlayerSkillData.SkillSettings s)
    {
        yield return StartCoroutine(ExecuteIcicleRay(s));
    }

    protected override IEnumerator ExecuteSkillX(PlayerSkillData.SkillSettings s)
    {
        yield return StartCoroutine(ExecuteDarkPulsar(s));
    }

    protected override IEnumerator ExecuteSkillC(PlayerSkillData.SkillSettings s)
    {
        yield return StartCoroutine(ExecutePrideZoneTrap(s));
    }

    protected override IEnumerator ExecuteSkillV(PlayerSkillData.SkillSettings s)
    {
        yield return StartCoroutine(ExecuteFormChangeV(s));
    }

    protected override IEnumerator ExecuteSkillEX(PlayerSkillData.SkillSettings s)
    {
        yield return StartCoroutine(ExecutePrideUltimateEX(s));
    }

    // =========================================================
    // Zスキル：アイシクルレイ
    // =========================================================

    private List<List<EnemyLaserBeam>> _activeIcicleLaserSets =
        new List<List<EnemyLaserBeam>>();

    private const int MAX_ICICLE_SETS = 3;

    public bool HasReachedMaxIcicleLasers()
    {
        if (_activeIcicleLaserSets != null)
        {
            _activeIcicleLaserSets.RemoveAll(
                set => set == null || set.TrueForAll(l => l == null));

            return _activeIcicleLaserSets.Count >= MAX_ICICLE_SETS;
        }

        return false;
    }

    private IEnumerator ExecuteIcicleRay(PlayerSkillData.SkillSettings s)
    {
        if (BulletManager.Instance == null)
            yield break;

        if (_activeIcicleLaserSets != null)
        {
            _activeIcicleLaserSets.RemoveAll(
                set => set == null || set.TrueForAll(l => l == null));

            if (_activeIcicleLaserSets.Count >= MAX_ICICLE_SETS)
                yield break;
        }

        PlayerAnimation pAnim = GetComponentInChildren<PlayerAnimation>();
        if (pAnim == null && _rootOwner != null)
            pAnim = _rootOwner.GetComponentInChildren<PlayerAnimation>();

        if (pAnim != null)
        {
            Animator anim = pAnim.GetComponentInChildren<Animator>();

            if (anim != null)
            {
                anim.ResetTrigger("SkillZ");
                anim.SetTrigger("SkillZ");
            }
        }

        PlaySkillSE(s.sePath);

        int warningFrame = 30;
        float targetAngle = GetAngleToTarget(transform.position) + s.angleOffset;

        List<EnemyLaserBeam> currentSetLasers =
            new List<EnemyLaserBeam>();

        bool isRegistered = false;

        try
        {
            EnemyLaserBeam laser = CreateLaserShot(
                s.bulletData,
                transform.position,
                s.speed,
                s.count,
                s.wideAngle,
                warningFrame,
                isSetupB: true
            );

            if (laser != null)
            {
                currentSetLasers.Add(laser);

                laser.AddData(new EnemyLaserBeam.LaserTransformData
                {
                    frame = 0,
                    dist = 0f,
                    distAngle = 0f,
                    laserAngle = targetAngle,
                    distAngleVel = 0f,
                    laserAngleVel = 0f,
                    isSmooth = true
                });

                laser.AddData(new EnemyLaserBeam.LaserTransformData
                {
                    frame = warningFrame,
                    laserAngleVel = 0f,
                    isSmooth = true
                });

                laser.Fire();
            }

            if (currentSetLasers.Count > 0)
            {
                _activeIcicleLaserSets.Add(currentSetLasers);
                isRegistered = true;

                StartCoroutine(
                    ManageIcicleSetLifetime(
                        currentSetLasers,
                        (warningFrame / 60f) + 1.0f
                    )
                );
            }
        }
        finally
        {
            // 管理リストに登録できなかったレーザーを後始末する
            if (!isRegistered)
            {
                foreach (EnemyLaserBeam laser in currentSetLasers)
                {
                    if (laser != null)
                        laser.ForceClose();
                }
            }
        }

        // レーザーの発射処理自体はここで終了
        yield break;
    }

    private IEnumerator ManageIcicleSetLifetime(
        List<EnemyLaserBeam> laserSet,
        float duration)
    {
        _activeSkillCoroutines++;

        try
        {
            // レーザーが生存している間はマナ自然回復をブロック
            yield return new WaitForSeconds(duration);
        }
        finally
        {
            if (laserSet != null)
            {
                foreach (EnemyLaserBeam laser in laserSet)
                {
                    if (laser != null)
                        laser.ForceClose();
                }
            }

            if (_activeIcicleLaserSets != null && laserSet != null)
                _activeIcicleLaserSets.Remove(laserSet);

            _activeSkillCoroutines =
                Mathf.Max(0, _activeSkillCoroutines - 1);
        }
    }

    // =========================================================
    // Xスキル：ダークパルサー
    // =========================================================

    private bool _isDarkPulsarRotReversed = false;

    private IEnumerator ExecuteDarkPulsar(PlayerSkillData.SkillSettings s)
    {
        _activeSkillCoroutines++;

        PlayerMove myMove = null;

        PlayerAnimation pAnim = GetComponentInChildren<PlayerAnimation>();
        if (pAnim == null && _rootOwner != null)
            pAnim = _rootOwner.GetComponentInChildren<PlayerAnimation>();
        try
        {
            PlayerHitHandler myHH = GetComponentInChildren<PlayerHitHandler>();
            myMove = GetComponentInParent<PlayerMove>();

            if (myMove != null && !_isEXSkillActive)
                myMove.skillSpeedMultiplier = s.moveSpeedMultiplier;


            if (pAnim != null)
            {
                Animator anim = pAnim.GetComponentInChildren<Animator>();

                if (anim != null)
                {
                    anim.ResetTrigger("SkillX");
                    anim.SetTrigger("SkillX");
                }
            }

            Vector3 pos = transform.position;

            // 1波あたりの弾数
            int baseBulletCount = s.count > 0 ? s.count : 16;

            if (baseBulletCount % 2 != 0)
                baseBulletCount++;

            int bulletCount = Mathf.Max(4, baseBulletCount);
            float step = 360f / bulletCount;

            // 自機の正面に弾ではなく隙間を向ける
            float evenWayOffset = step / 2f;

            float currentSpeed = 6f;

            // 使用するたびに回転方向を反転
            bool currentRotReversed = _isDarkPulsarRotReversed;
            _isDarkPulsarRotReversed = !_isDarkPulsarRotReversed;

            float rotDirection = currentRotReversed ? -1f : 1f;
            float angleIncrement = 12f * rotDirection;

            float targetAngle = GetAngleToTarget();

            float baseAngle =
                targetAngle + s.angleOffset + evenWayOffset;

            PlaySkillSE(s.sePath);

            // 全方位弾を生成
            for (int i = 0; i < bulletCount; i++)
            {
                float finalAngle = baseAngle + (step * i);

                CreateShot(
                    s.bulletData,
                    pos,
                    currentSpeed,
                    finalAngle,
                    delay: s.delay
                );
            }

            yield return new WaitForSeconds(s.cooldown);
        }
        finally
        {
            if (myMove != null && !_isEXSkillActive)
                myMove.skillSpeedMultiplier = 1.0f;

            _activeSkillCoroutines =
                Mathf.Max(0, _activeSkillCoroutines - 1);
        }
    }

    // =========================================================
    // Cスキル：プライドゾーントラップ
    // =========================================================

    private bool _isPrideTrapCharging = false;
    private List<DanmakuBullet> _chargingTrapBullets =
        new List<DanmakuBullet>();

    private IEnumerator ExecutePrideZoneTrap(PlayerSkillData.SkillSettings s)
    {
        if (_isPrideTrapCharging)
            yield break;

        _isPrideTrapCharging = true;
        _activeSkillCoroutines++;

        PlayerMove myMove = null;
        PlayerStatusManager myStatus = null;

        float chargeMoveSpeed =
            (s.moveSpeedMultiplier > 0f)
                ? s.moveSpeedMultiplier
                : 0.5f;

        List<DanmakuBullet> spawnedBullets =
            new List<DanmakuBullet>();

        PlayerAnimation pAnim = GetComponentInChildren<PlayerAnimation>();
        if (pAnim == null && _rootOwner != null)
            pAnim = _rootOwner.GetComponentInChildren<PlayerAnimation>();
        try
        {
            // 初期化・SE・アニメーションもtry内で実行
            PlaySkillSE(s.sePath);
            PlaySkillAnimation(s.skillName);

            myStatus = GetComponentInParent<PlayerStatusManager>();

            myMove = _rootOwner != null
                ? _rootOwner.GetComponent<PlayerMove>()
                : GetComponentInParent<PlayerMove>();

            if (myMove != null && !_isEXSkillActive)
                myMove.skillSpeedMultiplier = chargeMoveSpeed;

            Vector3 pos = transform.position;
            int wayCount = 3;

            if (pAnim != null)
            {
                Animator anim = pAnim.GetComponentInChildren<Animator>();

                if (anim != null)
                {
                    anim.ResetTrigger("SkillC");
                    anim.SetTrigger("SkillC");
                }
            }

            // 3wayの罠弾を生成
            for (int i = 0; i < wayCount; i++)
            {
                float initialAngle = 120f * i;
                float shootSpeed = s.speed > 0f ? s.speed : 4f;

                BulletData targetBulletData = s.bulletData;

                if (s.multiBulletDatas != null &&
                    s.multiBulletDatas.Length > i &&
                    s.multiBulletDatas[i] != null)
                {
                    targetBulletData = s.multiBulletDatas[i];
                }

                DanmakuBullet bullet = ExecuteSubShot02_Returnable(
                    targetBulletData,
                    pos,
                    shootSpeed,
                    initialAngle,
                    0f,
                    shootSpeed,
                    targetTag,
                    gameObject.layer,
                    angularVelocity: 0f,
                    maxRotationLimit: 0f
                );

                if (bullet != null)
                    spawnedBullets.Add(bullet);
            }

            _chargingTrapBullets = spawnedBullets;

            UnityEngine.InputSystem.InputAction cAction = null;

            if (InputManager.Instance != null && myStatus != null)
            {
                var inputSet = myStatus.playerId == 2
                    ? InputManager.Instance.player2
                    : InputManager.Instance.player1;

                if (inputSet.skillC != null)
                    cAction = inputSet.skillC.action;
            }

            float maxOrbitRadius = 1.5f;
            float expandDuration = 0.5f;
            float chargeElapsed = 0f;

            float[] currentOrbitAngles =
                new float[spawnedBullets.Count];

            for (int i = 0; i < spawnedBullets.Count; i++)
            {
                currentOrbitAngles[i] =
                    (120f * i) * Mathf.Deg2Rad;
            }

            // フェーズ1：長押し中の回転・拡大
            bool isKeyReleased = false;

            while (!isKeyReleased)
            {
                if (!PlayerMove.CanShoot)
                {
                    isKeyReleased = true;
                    break;
                }

                if (myMove != null && !_isEXSkillActive)
                    myMove.skillSpeedMultiplier = chargeMoveSpeed;

                chargeElapsed += Time.fixedDeltaTime;

                float angularVelocity = 200f * Mathf.Deg2Rad;

                float currentRadius = Mathf.Min(
                    maxOrbitRadius,
                    (chargeElapsed / expandDuration) * maxOrbitRadius
                );

                for (int i = 0; i < spawnedBullets.Count; i++)
                {
                    if (spawnedBullets[i] != null)
                    {
                        currentOrbitAngles[i] +=
                            angularVelocity * Time.fixedDeltaTime;

                        float targetX =
                            transform.position.x +
                            Mathf.Cos(currentOrbitAngles[i]) * currentRadius;

                        float targetY =
                            transform.position.y +
                            Mathf.Sin(currentOrbitAngles[i]) * currentRadius;

                        spawnedBullets[i].transform.position =
                            new Vector3(targetX, targetY, 0f);

                        float facingAngleDeg =
                            (currentOrbitAngles[i] * Mathf.Rad2Deg) + 90f;

                        spawnedBullets[i].SetAngle(facingAngleDeg);
                    }
                }

                yield return new WaitForFixedUpdate();

                DanmakuAgent agent = GetComponentInChildren<DanmakuAgent>();

                if (agent == null)
                    agent = GetComponentInParent<DanmakuAgent>();

                if (agent != null && agent._useAutoEvadeAI)
                {
                    if (chargeElapsed >= 1.5f)
                        isKeyReleased = true;
                }
                else
                {
                    if (cAction != null && !cAction.IsPressed())
                        isKeyReleased = true;
                    else if (cAction == null && !Input.GetKey(KeyCode.C))
                        isKeyReleased = true;
                    else if (chargeElapsed >= 5.0f)
                        isKeyReleased = true;
                }
            }

            // フェーズ2：ホーミング突撃
            if (myMove != null && !_isEXSkillActive)
                myMove.skillSpeedMultiplier = 1.0f;

            PlaySkillSE(s.sePath);

            float homingDuration = 1.0f;
            float homingTimer = 0f;
            float homingSpeed = (s.speed > 0f ? s.speed : 4f) * 1.0f;

            float trailSpawnTimer = 0f;
            float trailInterval = 0.05f;

            if (pAnim != null)
            {
                Animator anim = pAnim.GetComponentInChildren<Animator>();

                if (anim != null)
                {
                    anim.ResetTrigger("SkillC2");
                    anim.SetTrigger("SkillC2");
                }
            }

            while (homingTimer < homingDuration)
            {
                float dt = Time.deltaTime;

                homingTimer += dt;
                trailSpawnTimer += dt;

                bool shouldLeaveTrail =
                    trailSpawnTimer >= trailInterval;

                if (shouldLeaveTrail)
                    trailSpawnTimer = 0f;

                for (int i = spawnedBullets.Count - 1; i >= 0; i--)
                {
                    DanmakuBullet b = spawnedBullets[i];

                    if (b != null)
                    {
                        // ホーミング処理
                        float targetAngleToEnemy =
                            GetAngleToTarget(b.transform.position);

                        float currentAngle = b.Angle;

                        float newAngle = Mathf.MoveTowardsAngle(
                            currentAngle,
                            targetAngleToEnemy,
                            300f * dt
                        );

                        b.SetAngle(newAngle);
                        b.SetSpeed(homingSpeed);

                        // 弾ごとの残像処理
                        if (shouldLeaveTrail && b.gameObject != null)
                        {
                            SpriteRenderer parentSR =
                                b.GetComponentInChildren<SpriteRenderer>();

                            if (parentSR != null && parentSR.sprite != null)
                            {
                                GameObject ghostObj =
                                    new GameObject("BulletTrailGhost");

                                ghostObj.transform.position =
                                    b.transform.position;

                                ghostObj.transform.rotation =
                                    b.transform.rotation;

                                ghostObj.transform.localScale =
                                    b.transform.localScale;

                                SpriteRenderer ghostSR =
                                    ghostObj.AddComponent<SpriteRenderer>();

                                ghostSR.sprite = parentSR.sprite;
                                ghostSR.material = parentSR.material;
                                ghostSR.sortingLayerID =
                                    parentSR.sortingLayerID;

                                ghostSR.sortingOrder =
                                    parentSR.sortingOrder - 1;

                                ghostSR.color =
                                    new Color(0.8f, 0.9f, 1f, 0.5f);

                                ghostObj.AddComponent<BulletGhostFade>();
                            }
                        }
                    }
                    else
                    {
                        spawnedBullets.RemoveAt(i);
                    }
                }

                yield return null;
            }

            yield return new WaitForSeconds(1.0f);
        }
        finally
        {
            if (myMove != null && !_isEXSkillActive)
                myMove.skillSpeedMultiplier = 1.0f;

            _isPrideTrapCharging = false;

            if (_chargingTrapBullets != null)
                _chargingTrapBullets.Clear();

            _activeSkillCoroutines =
                Mathf.Max(0, _activeSkillCoroutines - 1);
        }
    }

    // =========================================================
    // Vスキル：フォームチェンジ
    // =========================================================

    private IEnumerator ExecuteFormChangeV(PlayerSkillData.SkillSettings s)
    {
        _activeSkillCoroutines++;

        PlayerMove myMove = null;

        SpriteRenderer[] bodyRenderers =
            new SpriteRenderer[0];

        Dictionary<SpriteRenderer, Color> originalColors =
            new Dictionary<SpriteRenderer, Color>();

        float skillDuration =
            s.cooldown > 0f ? Mathf.Min(s.cooldown, 2.5f) : 1.0f;

        try
        {
            PlaySkillSE(s.sePath);
            PlaySkillAnimation(s.skillName);

            myMove = _rootOwner != null
                ? _rootOwner.GetComponent<PlayerMove>()
                : GetComponentInParent<PlayerMove>();

            // 無敵化
            if (myMove != null)
                myMove.SetInvincible(skillDuration);

            // 移動速度アップ
            float boostSpeedMultiplier =
                s.moveSpeedMultiplier > 1.0f
                    ? s.moveSpeedMultiplier
                    : 1.6f;

            if (myMove != null && !_isEXSkillActive)
                myMove.skillSpeedMultiplier = boostSpeedMultiplier;

            // スプライトを半透明化
            bodyRenderers = GetComponentsInChildren<SpriteRenderer>();

            if (bodyRenderers.Length == 0 && _rootOwner != null)
                bodyRenderers =
                    _rootOwner.GetComponentsInChildren<SpriteRenderer>();

            foreach (var sr in bodyRenderers)
            {
                if (sr != null)
                {
                    originalColors[sr] = sr.color;

                    Color c = sr.color;
                    c.a = 0.4f;

                    sr.color = c;
                }
            }

            // 残像を生成しながら持続
            float elapsed = 0f;
            float ghostSpawnTimer = 0f;
            float ghostInterval = 0.04f;

            while (elapsed < skillDuration)
            {
                float dt = Time.deltaTime;

                elapsed += dt;
                ghostSpawnTimer += dt;

                if (ghostSpawnTimer >= ghostInterval)
                {
                    ghostSpawnTimer = 0f;

                    if (_rootOwner != null)
                    {
                        foreach (var sr in bodyRenderers)
                        {
                            if (sr != null &&
                                sr.sprite != null &&
                                sr.enabled)
                            {
                                GameObject ghostObj =
                                    new GameObject("PlayerGhostTrail");

                                ghostObj.transform.position =
                                    sr.transform.position;

                                ghostObj.transform.rotation =
                                    sr.transform.rotation;

                                ghostObj.transform.localScale =
                                    sr.transform.lossyScale;

                                SpriteRenderer ghostSR =
                                    ghostObj.AddComponent<SpriteRenderer>();

                                ghostSR.sprite = sr.sprite;
                                ghostSR.material = sr.material;

                                ghostSR.sortingLayerID =
                                    sr.sortingLayerID;

                                ghostSR.sortingOrder =
                                    sr.sortingOrder - 1;

                                ghostSR.color =
                                    new Color(0.7f, 0.85f, 1f, 0.4f);

                                ghostObj.AddComponent<BulletGhostFade>();
                            }
                        }
                    }
                }

                yield return null;
            }
        }
        finally
        {
            // 移動速度を復元
            if (myMove != null && !_isEXSkillActive)
                myMove.skillSpeedMultiplier = 1.0f;

            // 元の色・不透明度を復元
            foreach (var kvp in originalColors)
            {
                if (kvp.Key != null)
                    kvp.Key.color = kvp.Value;
            }

            _activeSkillCoroutines =
                Mathf.Max(0, _activeSkillCoroutines - 1);
        }
    }

    // =========================================================
    // EXスキル：傲慢の究極術式
    // =========================================================

    private IEnumerator ExecutePrideUltimateEX(PlayerSkillData.SkillSettings s)
    {
        _activeSkillCoroutines++;

        PlayerMove myMove = null;
        PlayerStatusManager myStatus = null;
        GameObject lineObj = null;

        try
        {
            _isEXSkillActive = true;

            PlaySkillSE(SEPath.LASER2);
            PlayEXAnimation();

            myMove = _rootOwner != null
                ? _rootOwner.GetComponent<PlayerMove>()
                : GetComponentInParent<PlayerMove>();

            myStatus = GetComponentInParent<PlayerStatusManager>();

            // 詠唱・発射中は移動を制限
            if (myMove != null)
                myMove.skillSpeedMultiplier = 0.1f;

            // 発動時点の敵方向を固定
            float fixedAimAngle =
                GetAngleToTarget(transform.position) + s.angleOffset - 60;

            // フェーズ1：予告線の生成
            lineObj = new GameObject("EXLaserPreviewLine");

            LineRenderer previewLine =
                lineObj.AddComponent<LineRenderer>();

            previewLine.material =
                new Material(Shader.Find("Sprites/Default"));

            previewLine.startColor =
                new Color(1f, 0.3f, 1f, 0.7f);

            previewLine.endColor =
                new Color(1f, 0.3f, 1f, 0.7f);

            previewLine.startWidth = 0.04f;
            previewLine.endWidth = 0.04f;
            previewLine.positionCount = 2;

            float warningDuration = 0.8f;
            float warningElapsed = 0f;

            PlayerAnimation pAnim = GetComponentInChildren<PlayerAnimation>();
            if (pAnim == null && _rootOwner != null)
                pAnim = _rootOwner.GetComponentInChildren<PlayerAnimation>();
            if (pAnim != null)
            {
                Animator anim = pAnim.GetComponentInChildren<Animator>();

                if (anim != null)
                {
                    anim.ResetTrigger("ULT");
                    anim.SetTrigger("ULT");
                }
            }

            while (warningElapsed < warningDuration)
            {
                warningElapsed += Time.deltaTime;

                if (previewLine != null)
                {
                    previewLine.SetPosition(0, transform.position);

                    float rad = fixedAimAngle * Mathf.Deg2Rad;

                    Vector3 endpoint =
                        transform.position +
                        new Vector3(
                            Mathf.Cos(rad),
                            Mathf.Sin(rad),
                            0f
                        ) * 30f;

                    previewLine.SetPosition(1, endpoint);
                }

                yield return null;
            }

            // 予告線を破棄
            if (lineObj != null)
            {
                Destroy(lineObj);
                lineObj = null;
            }

            // フェーズ2：固定方向へレーザー発射
            PlaySkillSE(SEPath.LASER7);

            bool isSpellActive =
                myStatus != null && myStatus.isSpellCardActive;

            float[] startAngles = isSpellActive
                ? new float[]
                {
                    fixedAimAngle - 15f,
                    fixedAimAngle + 15f
                }
                : new float[]
                {
                    fixedAimAngle
                };

            float[] finalAngles = isSpellActive
                ? new float[]
                {
                    fixedAimAngle,
                    fixedAimAngle
                }
                : new float[]
                {
                    fixedAimAngle
                };

            for (int i = 0; i < startAngles.Length; i++)
            {
                GameObject beamObj = null;

                if (s.bulletData != null &&
                    s.bulletData.bulletPrefab != null)
                {
                    beamObj = Instantiate(
                        s.bulletData.bulletPrefab,
                        transform.position,
                        Quaternion.identity
                    );

                    PrideUltimateLaser laserScript =
                        beamObj.GetComponent<PrideUltimateLaser>();

                    if (laserScript == null)
                    {
                        laserScript =
                            beamObj.AddComponent<PrideUltimateLaser>();
                    }

                    float targetWidth =
                        s.bulletData.bulletScale > 0f
                            ? s.bulletData.bulletScale * 9.0f
                            : 2.5f;

                    int laserDmg =
                        s.bulletData.damage > 0
                            ? s.bulletData.damage
                            : 30;

                    if (isSpellActive)
                    {
                        laserScript.InitializeWithConvergence(
                            startAngles[i],
                            finalAngles[i],
                            targetWidth,
                            transform,
                            targetTag,
                            laserDmg,
                            120.0f
                        );
                    }
                    else
                    {
                        laserScript.Initialize(
                            startAngles[i],
                            targetWidth,
                            transform,
                            targetTag,
                            laserDmg
                        );
                    }
                }
                else
                {
                    beamObj = new GameObject("DefaultEXBeam");
                    beamObj.transform.position = transform.position;
                }

                // 所属チームのタグとレイヤーを適用
                int ownerId = myStatus != null
                    ? myStatus.playerId
                    : 1;

                string assignedTag = ownerId == 1
                    ? "PlayerBullet"
                    : "EnemyBullet";

                int assignedLayer = LayerMask.NameToLayer(
                    ownerId == 1
                        ? "Player1Bullet"
                        : "Player2Bullet"
                );

                beamObj.tag = assignedTag;
                beamObj.layer = assignedLayer;

                SetLayerRecursive(beamObj, assignedLayer);
            }

            // フェーズ3：レーザー発射中の画面揺れ
            float laserDuration = 2.5f;
            float laserElapsed = 0f;

            while (laserElapsed < laserDuration)
            {
                laserElapsed += Time.deltaTime;

                if (CameraShake.Instance != null)
                    CameraShake.Instance.Shake(0.15f, 0.15f);

                yield return null;
            }

            // クールダウン待機
            yield return new WaitForSeconds(s.cooldown);
        }
        finally
        {
            // プレビュー線を必ず破棄
            if (lineObj != null)
                Destroy(lineObj);

            // EX状態を解除
            _isEXSkillActive = false;

            // 移動速度を復元
            if (myMove != null)
                myMove.skillSpeedMultiplier = 1.0f;

            _activeSkillCoroutines =
                Mathf.Max(0, _activeSkillCoroutines - 1);

            // 発動中のスペルカードを解除
            if (myStatus != null && myStatus.isSpellCardActive)
                myStatus.DeactivateSpellCard(false);
        }
    }
}