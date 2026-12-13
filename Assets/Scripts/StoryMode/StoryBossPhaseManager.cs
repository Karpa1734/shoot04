using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StoryBossPhaseManager : MonoBehaviour
{
    public StoryRouteData currentRouteData;
    public int currentStageNumber = 1;
	private Coroutine _currentSpellRoutine;
	private int _currentPhaseIndex = 0;
    private List<StoryRouteData.BossPhaseData> _activePhaseList = new List<StoryRouteData.BossPhaseData>();

    private PlayerStatusManager _statusManager;
    private DanmakuAgent _aiAgent;
	private int _transitionTargetPhaseIndex = -1;
	// 現在稼働中のプログラムインスタンス
	private SpellCardPattern _currentActiveSpellInstance;
    // フェーズ遷移中の重複実行を防ぐための制御用フラグ
    private bool _isTransitioning = false;
	private const float SpellAnnouncementDelay = 2f;
	private const float BossArrivalTime = 1.5f;
	private float _phaseTransitionStartedAt;
	private bool _isSuspendedForPlayerRebirth;

	void Awake()
    {
        _statusManager = GetComponent<PlayerStatusManager>();
        _aiAgent = GetComponent<DanmakuAgent>();
    }

    void Start()
    {
        if (!GameModeManager.IsStoryMode || (_statusManager != null && _statusManager.playerId != 2))
        {
            this.enabled = false;
            return;
        }

        // 🌟 StoryModeManager から「現在進行中の自機ルート」と「現在の面数」を自動引き継ぎ！
        if (StoryModeManager.Instance != null && StoryModeManager.CurrentActiveRoute != null)
        {
            currentRouteData = StoryModeManager.CurrentActiveRoute;
            currentStageNumber = StoryModeManager.CurrentStageNumber;
        }

		LoadCurrentStagePhases();

		if (_activePhaseList.Count > 0) {
			_currentPhaseIndex = StoryModeManager.CurrentBossPhaseIndex;

			if (_currentPhaseIndex < 0 ||
				_currentPhaseIndex >= _activePhaseList.Count) {
				_currentPhaseIndex = 0;
				StoryModeManager.CurrentBossPhaseIndex = 0;
			}

			StartPhase(_currentPhaseIndex);
		}
	}

    private void LoadCurrentStagePhases()
    {
        if (currentRouteData == null) return;

        foreach (var stage in currentRouteData.stages)
        {
            if (stage.stageNumber == currentStageNumber)
            {
                _activePhaseList = stage.bossPhases;
                return;
            }
        }
    }

	public void EndCurrentSpellForPlayerDefeat() {
		if (_currentPhaseIndex < 0 ||
			_currentPhaseIndex >= _activePhaseList.Count ||
			_activePhaseList[_currentPhaseIndex].phaseType !=
				StoryRouteData.BossPhaseData.PhaseType.SpellCard) {
			return;
		}

		_isSuspendedForPlayerRebirth = true;

		ClearPreviousInstances();
		ClearAllBullets();

		_statusManager.isSpellCardActive = false;
		_statusManager.spellHP = 0f;
		_statusManager.spellMaxHP = 0f;
		_statusManager.spellTimer = 0f;

		if (_statusManager.spellBarrier != null)
			_statusManager.spellBarrier.SetBarrierActive(false);

		if (_statusManager.playerCollider != null) {
			_statusManager.playerCollider.transform.localScale =
				_statusManager.originalColliderScale;
		}

		if (VJTSpellBackgroundManager2D.Instance != null) {
			VJTSpellBackgroundManager2D.Instance.SetSpellBackgroundActive(
				false,
				_statusManager.characterData);
		}
	}

	public IEnumerator RestartCurrentSpellAfterPlayerRebirth() {
		if (!_isSuspendedForPlayerRebirth ||
			_currentPhaseIndex < 0 ||
			_currentPhaseIndex >= _activePhaseList.Count ||
			_activePhaseList[_currentPhaseIndex].phaseType !=
				StoryRouteData.BossPhaseData.PhaseType.SpellCard) {
			yield break;
		}

		// フェーズ番号は進めず、移動・宣言待ちを省略して即時再発動
		yield return StartCoroutine(
			StartPhaseRoutine(_currentPhaseIndex, skipPrepare: true));

		_isSuspendedForPlayerRebirth = false;
	}

	void Update()
    {
		if (!GameModeManager.IsStoryMode ||
	 _statusManager == null ||
	 _activePhaseList.Count == 0 ||
	 _isTransitioning ||
	 _isSuspendedForPlayerRebirth) {
			return;
		}

		// 🌟 バリアのHP切れ、または【スペルカード自体の制限時間切れ（spellTimer <= 0f）】を監視して次段階へ移行！
		if (_statusManager.isSpellCardActive)
        {
            if (_statusManager.spellHP <= 0f || _statusManager.spellTimer <= 0f)
            {
                // 時間切れの場合、バリアを強制0にしてから次へ進む
                _statusManager.spellHP = 0f;
                AdvanceToNextPhase();
            }
        }
        else
        {
            if (_statusManager.currentHP <= 0f)
            {
                AdvanceToNextPhase();
            }
        }
    }

	public void AdvanceToNextPhase() {
		if (_isTransitioning) return;

		SetPhaseTransitionInvincible(true);

		_transitionTargetPhaseIndex = _currentPhaseIndex + 1;
		StartCoroutine(TransitionToNextPhaseRoutine());
	}

	private IEnumerator TransitionToNextPhaseRoutine() {
		_isTransitioning = true;

		ClearPreviousInstances();
		ClearAllBullets();

		_currentPhaseIndex = _transitionTargetPhaseIndex;
		StoryModeManager.CurrentBossPhaseIndex = _currentPhaseIndex;

		yield return StartCoroutine(StartPhaseRoutine(_currentPhaseIndex));

		SetPhaseTransitionInvincible(false);

		_transitionTargetPhaseIndex = -1;
		_isTransitioning = false;
	}

	private void SetPhaseTransitionInvincible(bool active) {
		PlayerHitHandler hitHandler =
			GetComponentInChildren<PlayerHitHandler>(true);

		if (hitHandler != null)
			hitHandler.SetPhaseTransitionInvincible(active);
	}

	public bool HasRemainingPhases() {
		// 移行中は移行先が存在するかを判定する。
		// これにより、次フェーズ開始前にボスを誤って非表示にしない。
		if (_isTransitioning && _transitionTargetPhaseIndex >= 0)
			return _transitionTargetPhaseIndex < _activePhaseList.Count;

		return _currentPhaseIndex < _activePhaseList.Count - 1;
	}

	private void ClearAllBullets() {
		DanmakuBullet[] danmakuBullets =
			FindObjectsByType<DanmakuBullet>(FindObjectsSortMode.None);

		foreach (var bullet in danmakuBullets) {
			if (bullet != null)
				bullet.Deactivate(true, force: true);
		}

		EnemyBullet[] enemyBullets =
			FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None);

		foreach (var bullet in enemyBullets) {
			if (bullet != null)
				bullet.Deactivate(true);
		}
		EnemyLaserBeam[] lasers =
			FindObjectsByType<EnemyLaserBeam>(FindObjectsSortMode.None);

		foreach (EnemyLaserBeam laser in lasers) {
			if (laser != null)
				laser.ForceClose();
		}


		// HitHandler のラウンド終了時と同様に、ボス側のEX発動状態もリセット
		PlayerDanmakuEmitter[] emitters =
			transform.root.GetComponentsInChildren<PlayerDanmakuEmitter>(true);

		foreach (var emitter in emitters) {
			if (emitter == null) continue;

			var exField = typeof(PlayerDanmakuEmitter).GetField(
				"_isEXSkillActive",
				System.Reflection.BindingFlags.NonPublic |
				System.Reflection.BindingFlags.Instance);

			if (exField != null)
				exField.SetValue(emitter, false);
		}

		PlayerAnimation animation =
			transform.root.GetComponentInChildren<PlayerAnimation>(true);

		if (animation != null)
			animation.isInvincible = false;
	}


	// StartPhase をコルーチン化
	private void StartPhase(int index) {
		_phaseTransitionStartedAt = Time.realtimeSinceStartup;
		StartCoroutine(StartPhaseRoutine(index));
	}

	private IEnumerator StartPhaseRoutine(int index, bool skipPrepare = false) {
        // 🌟【安全ガード】：フェーズ切替の瞬間は、前フェーズのVJT領域フラグ、バリア、コライダーを確実にリセット
        _statusManager.isSpellCardActive = false;
        _statusManager.spellHP = 0f;
        _statusManager.spellMaxHP = 0f;

        if (_statusManager.spellBarrier != null)
        {
            _statusManager.spellBarrier.SetBarrierActive(false);
        }

        if (_statusManager.playerCollider != null)
        {
            _statusManager.playerCollider.transform.localScale = _statusManager.originalColliderScale;
        }


        if (index >= _activePhaseList.Count)
        {
            Debug.Log("<color=gold>🏆【Story Boss】全フェーズ撃破！ステージクリアへ移行します。</color>");
            _statusManager.ApplyDamage((int)_statusManager.currentHP + 9999);

            if (StoryModeManager.Instance != null)
            {
                StoryModeManager.Instance.OnStageCleared();
            }
            yield break;
        }

        // 前のフェーズで動いていたインスタンスの後処理
        ClearPreviousInstances();

        // 🌟【安全ガード】：フェーズ切替の瞬間は、前フェーズのVJT領域フラグを確実にオフにしてリセット
        _statusManager.isSpellCardActive = false;
        _statusManager.spellHP = 0f;
        _statusManager.spellMaxHP = 0f;

        StoryRouteData.BossPhaseData currentPhase = _activePhaseList[index];

        int remainingPhasesAsLives = _activePhaseList.Count - index - 1;
        _statusManager.life = Mathf.Max(0, remainingPhasesAsLives);

		if (currentPhase.phaseType == StoryRouteData.BossPhaseData.PhaseType.NormalAI) {
			if (_aiAgent != null)
				_aiAgent._useAutoEvadeAI = true;

			_statusManager.isSpellCardActive = false;
			_statusManager.currentHP = currentPhase.normalPhaseHP;
			_statusManager.maxHP = currentPhase.normalPhaseHP;
			_statusManager.UpdateUI();

		} 
		else if (currentPhase.phaseType ==
		   StoryRouteData.BossPhaseData.PhaseType.SpellCard) {
			if (_aiAgent != null)
				_aiAgent._useAutoEvadeAI = false;

			if (currentPhase.spellPatternPrefab == null) {
				Debug.LogError(
					$"[StoryBoss] フェーズ {index + 1} の spellPatternPrefab が設定されていません。");
				yield break;
			}

			PlayerHitHandler hitHandler =
				GetComponentInChildren<PlayerHitHandler>(true);

			if (hitHandler != null) {
				hitHandler.SetPlayerActiveState(true);
				hitHandler.currentState = PlayerHitHandler.PlayerState.Normal;
			}

			PlayerMove playerMove = GetComponent<PlayerMove>();
			if (playerMove != null)
				playerMove.enabled = true;

			_currentActiveSpellInstance =
			Instantiate(currentPhase.spellPatternPrefab, transform);

			_currentActiveSpellInstance.Initialize(_statusManager);

			if (!skipPrepare) {
				yield return StartCoroutine(
					_currentActiveSpellInstance.PrepareRoutine());

				yield return new WaitForSecondsRealtime(1.0f);
			}

			SetupSpellCardUIAndHP(currentPhase);

			_currentSpellRoutine =
				StartCoroutine(
					_currentActiveSpellInstance.ExecutePatternRoutine());
		}
	}

    private void SetupSpellCardUIAndHP(StoryRouteData.BossPhaseData phase)
    {
        DanmakuBullet[] pBullets = FindObjectsByType<DanmakuBullet>(FindObjectsSortMode.None);
        foreach (var b in pBullets) b.Deactivate(true, force: true);

        // =========================================================================
        // 💖【最重要修正】：スペルカード（バリア）突入時は、本体HPも必ず満タン（全快）にリセットする！
        // =========================================================================
        _statusManager.currentHP = _statusManager.maxHP;
        _statusManager.UpdateUI();

        // 1. ステータス側のVJT（領域）フラグとHP・タイマーをセット
        _statusManager.isSpellCardActive = true;
        _statusManager.spellMaxHP = phase.spellHP;
        _statusManager.spellHP = phase.spellHP;
        _statusManager.totalSpellDuration = phase.timeLimit;
        _statusManager.spellTimer = phase.timeLimit;

        // 2. 当たり判定（コライダー）の肥大化
        if (_statusManager.playerCollider != null)
        {
            _statusManager.playerCollider.transform.localScale = _statusManager.originalColliderScale * 30f;
        }

        // 3. バリアビジュアル（SpellBarrierEffect）を展開＆カラー同調
        if (_statusManager.spellBarrier != null)
        {
            Color charColor = (_statusManager.characterData != null) ? _statusManager.characterData.imageColor : Color.white;
            _statusManager.spellBarrier.SetBarrierActive(true);

            Renderer[] barrierRenderers = _statusManager.spellBarrier.GetComponentsInChildren<Renderer>(true);
            foreach (var r in barrierRenderers)
            {
                if (r is SpriteRenderer sr) sr.color = charColor;
                else if (r is LineRenderer lr) { lr.startColor = charColor; lr.endColor = charColor; }
                else if (r.material != null) r.material.color = charColor;
            }

            ParticleSystem[] barrierParticles = _statusManager.spellBarrier.GetComponentsInChildren<ParticleSystem>(true);
            foreach (var ps in barrierParticles)
            {
                var mainModule = ps.main;
                mainModule.startColor = charColor;
            }
        }

        // 4. 看板UI（EnemySpellCardUI）の表示
        if (EnemySpellCardUI.Instance != null)
        {
            EnemySpellCardUI.Instance.DisplaySpell(
                phase.spellName,
                0, 0, 1000000f, false, _statusManager.playerId
            );
        }

        // 5. 専用2D背景の展開
        if (VJTSpellBackgroundManager2D.Instance != null)
        {
            VJTSpellBackgroundManager2D.Instance.SetSpellBackgroundActive(true, _statusManager.characterData);
        }

        // 6. リング（PlayerSpellRing_Line）の動的生成
        if (_statusManager.spellRingPrefab != null)
        {
            System.Reflection.FieldInfo ringField = typeof(PlayerStatusManager).GetField("spawnedRingInstance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            GameObject spawnedRing = ringField != null ? (GameObject)ringField.GetValue(_statusManager) : null;

            if (spawnedRing == null)
            {
                spawnedRing = Instantiate(_statusManager.spellRingPrefab, _statusManager.transform.position, Quaternion.identity);
                PlayerSpellRing_Line ringScript = spawnedRing.GetComponent<PlayerSpellRing_Line>();
                if (ringScript != null)
                {
                    ringScript.targetStatus = _statusManager;
                    ringScript.Activate(phase.timeLimit);
                }
                if (ringField != null) ringField.SetValue(_statusManager, spawnedRing);
            }
        }

        // 7. 魔法陣（PlayerSpellCircle）の動的生成
        if (_statusManager.spellCirclePrefab != null)
        {
            System.Reflection.FieldInfo circleField = typeof(PlayerStatusManager).GetField("spawnedCircleInstance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            GameObject spawnedCircle = circleField != null ? (GameObject)circleField.GetValue(_statusManager) : null;

            if (spawnedCircle == null)
            {
                spawnedCircle = Instantiate(_statusManager.spellCirclePrefab, _statusManager.transform.position, Quaternion.identity);
                PlayerSpellCircle circleScript = spawnedCircle.GetComponent<PlayerSpellCircle>();
                if (circleScript != null)
                {
                    circleScript.Activate(_statusManager, phase.timeLimit);
                }
                if (circleField != null) circleField.SetValue(_statusManager, spawnedCircle);
            }
        }
    }

	private void ClearPreviousInstances() {


		if (_currentSpellRoutine != null) {
			StopCoroutine(_currentSpellRoutine);
			_currentSpellRoutine = null;
		}


		if (_currentActiveSpellInstance != null) {
			_currentActiveSpellInstance.OnSpellEnd();
			Destroy(_currentActiveSpellInstance.gameObject);
			_currentActiveSpellInstance = null;
		}

		if (EnemySpellCardUI.Instance != null) {
			EnemySpellCardUI.Instance.HideSpell();
		}
	}

}