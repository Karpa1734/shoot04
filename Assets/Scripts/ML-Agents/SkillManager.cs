// --- SkillManager.cs 【チャージ解放時コスト消費＆アルカナ充填＆シールド即時パージ完全適合版】 ---
using KanKikuchi.AudioManager;
using TMPro;
using UnityEngine;

public class SkillManager : MonoBehaviour
{
    PlayerSkillData skillData;

    private PlayerMove playerMove;
    private PlayerHitHandler hitHandler;
    private PlayerDanmakuEmitter emitter;
    private PlayerStatusManager statusManager;

    [Header("UI Slots (Normal Skills Only)")]
    public SkillCooldownUI uiZ;
    public SkillCooldownUI uiX;
    public SkillCooldownUI uiC;
    public SkillCooldownUI uiV;

    private int burstCountZ, burstCountX, burstCountC, burstCountV;
    private float burstResetTimerZ, burstResetTimerX, burstResetTimerC, burstResetTimerV;
    private float _recoveryDelayTimer = 0f;
    private const float BURST_RESET_DELAY = 0.5f;
    public float timerZ, timerX, timerC, timerV, timerEX;

    private const float EX_COOLDOWN = 2.5f;

    [Header("Energy UI")]
    public EnergyGaugeUI energyGauge;
    [Header("Ultimate UI")]
    public UltimateGaugeUI ultimateGaugeUI;

    private float _cPressedTimestamp = -100f;
    private float _vPressedTimestamp = -100f;
    private const float INTERACTION_WINDOW = 0.08f;

    private int _cHoldFrame = 0;
    private int _vHoldFrame = 0;
    private const int HOLD_REMAINS_FRAMES = 5;

    private bool _isExExecutedInThisWindow = false;
    private PlayerMove.ReplayFrame _lastInput;
    private float _recoveryCooldownTimer = 0f;
    private float CostRegenMultiplier = 0;

    // 🧬【汎用チャージマネジメントスロット】：各スロットが現在溜め状態にあるかを追跡
    private bool _isZCharging = false;

    [Header("🔧 Cost Debug UI Slots")]
    [Tooltip("コストの現在値と最大値を表示するTMPテキストを登録してください")]
    public TextMeshProUGUI energyNumericText;
    [Tooltip("マナ自然回復が再開するまでの待機硬直タイマーを表示するTMPテキストを登録してください")]
    public TextMeshProUGUI recoveryDelayNumericText;

    private const float BASE_WAIT_SECONDS = 0.5f;

    void Start()
    {
        playerMove = GetComponentInParent<PlayerMove>();
        hitHandler = GetComponentInParent<PlayerHitHandler>();
        emitter = GetComponentInParent<PlayerDanmakuEmitter>();
        statusManager = GetComponentInParent<PlayerStatusManager>();

        if (ultimateGaugeUI != null && playerMove != null)
        {
            ultimateGaugeUI.Initialize(playerMove);
        }

        if (statusManager != null)
        {
            skillData = statusManager.characterData;
        }

        if (playerMove != null && skillData != null)
        {
            playerMove.currentEnergy = playerMove.maxEnergy;

            if (energyGauge != null) energyGauge.Initialize(playerMove);
        }

        if (skillData != null)
        {
            if (uiZ != null) uiZ.SetSkillIcon(skillData.skillZ.skillIcon);
            if (uiX != null) uiX.SetSkillIcon(skillData.skillX.skillIcon);
            if (uiC != null) uiC.SetSkillIcon(skillData.skillC.skillIcon);
            if (uiV != null) uiV.SetSkillIcon(skillData.skillV.skillIcon);
        }

        ResetAllTimers();
        UpdateAllCooldownUI();
        UpdateCostNumericText();
    }

    void Update()
    {
        if (playerMove == null || skillData == null || statusManager == null) return;

        if (!PlayerMove.CanShoot)
        {
            playerMove.currentEnergy = playerMove.maxEnergy;
        }

        if (Mathf.Approximately(Time.timeScale, 0f))
        {
            if (_isZCharging)
            {
                _isZCharging = false;
            }
            return;
        }

        PlayerDanmakuEmitter activeEmitter = null;
        PlayerDanmakuEmitter[] allEmitters = GetComponents<PlayerDanmakuEmitter>();
        if (allEmitters == null || allEmitters.Length == 0) allEmitters = GetComponentsInChildren<PlayerDanmakuEmitter>(true);

        foreach (var em in allEmitters)
        {
            if (em != null && em.enabled)
            {
                activeEmitter = em;
                break;
            }
        }

        if (activeEmitter == null) activeEmitter = emitter;

        // ★ 回復待ちタイマーの更新
        // 発動直後は _recoveryCooldownTimer を 0.5 秒に持ち上げる
        // その間は回復させない
        if (activeEmitter != null && activeEmitter.IsAnySkillActive)
        {
            float passiveDelayRate = 1.0f;
            if (statusManager != null && statusManager.HasPassiveSkill(PassiveSkillType.GreedReduction))
            {
                passiveDelayRate = 0.7f;
            }

            float targetDelay = BASE_WAIT_SECONDS;
            if (statusManager.isSpellCardActive)
            {
                targetDelay *= 0.5f;
            }
            else if (statusManager.isOverheated)
            {
                targetDelay *= 2.0f;
            }

            targetDelay *= passiveDelayRate;
            _recoveryCooldownTimer = Mathf.Max(_recoveryCooldownTimer, targetDelay);
        }
        else if (_recoveryCooldownTimer > 0f)
        {
            _recoveryCooldownTimer -= Time.deltaTime;
        }

        // ★ 回復待ち中は回復しない
        if (_recoveryCooldownTimer <= 0f && PlayerMove.CanShoot)
        {
            float regenMultiplier = 1.0f;
            if (statusManager.isOverheated) regenMultiplier = 0.5f;
            else if (statusManager.isSpellCardActive)
            {
                regenMultiplier = 2.0f;

                if (statusManager.characterData != null && statusManager.characterData.vjtEffectType == VJTEffectType.GreedCast && !GameModeManager.IsStoryMode)
                {
                    regenMultiplier *= 1.5f;
                }
            }

            if (playerMove != null && playerMove.Opponent != null)
            {
                PlayerStatusManager oppStatus = playerMove.Opponent.GetComponent<PlayerStatusManager>();
                if (oppStatus != null && oppStatus.isSpellCardActive && oppStatus.characterData != null)
                {
                    if (oppStatus.characterData.vjtEffectType == VJTEffectType.GreedCast && !GameModeManager.IsStoryMode)
                    {
                        regenMultiplier *= 0.5f;
                    }
                }
            }

            if (statusManager != null && statusManager.IsSlothRegenBlocked())
            {
                regenMultiplier = 0f;
            }

            if (statusManager != null && statusManager.IsSlothBoostActive())
            {
                regenMultiplier *= 1.5f;
            }

            playerMove.currentEnergy = Mathf.Min(
                playerMove.maxEnergy,
                playerMove.currentEnergy + (playerMove.energyRegenRate * regenMultiplier * Time.deltaTime)
            );
        }

        UpdateTimers();
        UpdateAllCooldownUI();
        UpdateCostNumericText();

        if (!PlayerMove.CanShoot) return;
        if (hitHandler != null && hitHandler.currentState != PlayerHitHandler.PlayerState.Normal) return;

        bool zPressed = false;
        bool xPressed = false;
        bool cPressed = false;
        bool vPressed = false;
        bool exPressed = false;
        bool vjtPressed = false;

        DanmakuAgent agent = GetComponentInParent<DanmakuAgent>();

        if (agent != null && (agent._useAutoEvadeAI || playerMove.currentMode == PlayerMove.ReplayMode.Playing))
        {
            var input = playerMove.currentFrameInput;
            zPressed = input.shotZ;
            xPressed = input.shotX;
            cPressed = input.shotV ? false : input.shotC;
            vPressed = input.shotV;
            exPressed = input.ultimate;
            vjtPressed = (agent._useAutoEvadeAI && input.ultimate &&
                          playerMove.ultimateEnergy >= 200f && !statusManager.isSpellCardActive);
        }
        else
        {
            if (InputManager.Instance != null)
            {
                var inputSet = (playerMove.playerId == 1) ? InputManager.Instance.player1 : InputManager.Instance.player2;

                zPressed = inputSet.skillZ.action.IsPressed();
                xPressed = inputSet.skillX.action.IsPressed();
                cPressed = inputSet.skillC.action.IsPressed();
                vPressed = inputSet.skillV.action.IsPressed();

                bool isZX_Combination = (zPressed && xPressed);
                if (isZX_Combination && (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.X)))
                {
                    vjtPressed = true;
                }

                if (!vjtPressed && inputSet.skillVJT != null && inputSet.skillVJT.action != null)
                {
                    if (inputSet.skillVJT.action.WasPressedThisFrame())
                    {
                        vjtPressed = true;
                    }
                }

                if (inputSet.skillEX != null && inputSet.skillEX.action != null)
                {
                    exPressed = inputSet.skillEX.action.WasPressedThisFrame();
                }
                else
                {
                    if (cPressed && vPressed && (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.V)))
                    {
                        exPressed = true;
                    }
                }
            }
        }
		if (GameModeManager.IsStoryMode) {
			vjtPressed = false;
		}
		if (vjtPressed && !GameModeManager.IsStoryMode)
        {
            Debug.Log($"<color=orange>🔮 [VJT INPUT SUCCESS] Player {playerMove.playerId} の領域入力が完全成立！</color>");
            statusManager.ActivateSpellCard();
            return;
        }

        if (exPressed)
        {
            if (statusManager.isSpellCardActive)
            {
                if (timerEX <= 0f)
                {
                    playerMove.ultimateEnergy = 0f;
                    activeEmitter.FireEX(skillData.skillEX);
                    timerEX = skillData.skillEX.cooldown > 0f ? skillData.skillEX.cooldown : EX_COOLDOWN;
                }
            }
            else
            {
                if (timerEX <= 0f && playerMove.ultimateEnergy >= 100f)
                {
                    playerMove.ultimateEnergy -= 100f;
                    activeEmitter.FireEX(skillData.skillEX);
                    timerEX = skillData.skillEX.cooldown > 0f ? skillData.skillEX.cooldown : EX_COOLDOWN;
                }
            }
            return;
        }

        if (activeEmitter != null && activeEmitter.IsUltimateSkillActive)
        {
            return;
        }

        bool isMyVjtActive = (statusManager != null && statusManager.isSpellCardActive);
        HandleSkillInput(zPressed, ref timerZ, skillData.skillZ, isMyVjtActive, activeEmitter);
        HandleSkillInput(xPressed, ref timerX, skillData.skillX, isMyVjtActive, activeEmitter);
        HandleSkillInput(cPressed, ref timerC, skillData.skillC, isMyVjtActive, activeEmitter);
        HandleSkillInput(vPressed, ref timerV, skillData.skillV, isMyVjtActive, activeEmitter);

        UpdateCostNumericText();
    }

    private void UpdateCostNumericText()
    {
        if (playerMove == null) return;

        if (energyNumericText != null)
        {
            int currentEnergyInt = (int)playerMove.currentEnergy;
            int maxEnergyInt = (int)playerMove.maxEnergy;
            energyNumericText.text = $"{currentEnergyInt} / {maxEnergyInt}";
        }

        if (recoveryDelayNumericText != null)
        {
            if (_recoveryCooldownTimer > 0f)
            {
                recoveryDelayNumericText.text = $"{_recoveryCooldownTimer:F1}s";
                recoveryDelayNumericText.color = new Color(1f, 1f, 1f);
            }
            else
            {
                recoveryDelayNumericText.text = "";
            }
        }
    }

    private void HandleSkillInput(bool isPressed, ref float timer, PlayerSkillData.SkillSettings settings, bool isVjtActive, PlayerDanmakuEmitter activeEmitter)
    {
        bool isCostAllowed = (playerMove.currentEnergy >= settings.cost);
        bool isEmitterReady = (activeEmitter != null && activeEmitter.CanFire(settings));

        if (settings.isChargeSkill)
        {
            if (isPressed && timer <= 0 && isCostAllowed && isEmitterReady && !_isZCharging)
            {
                _isZCharging = true;
                SetRecoveryDelay(BASE_WAIT_SECONDS);   // ★ ここが重要
                activeEmitter.Fire(settings);
            }

            if (!isPressed && _isZCharging)
            {
                _isZCharging = false;

                if (playerMove.currentEnergy < settings.cost) return;
                playerMove.currentEnergy -= settings.cost;

                if (playerMove != null && statusManager != null)
                {
                    float finalGain = settings.ultimateGain;
                    if (statusManager.isOverheated)
                    {
                        finalGain *= 0.5f;
                    }
                    playerMove.AddUltimateEnergy(finalGain);
                }

                if (activeEmitter is Emitter_Lust lustEmitter && lustEmitter.IsShieldActive)
                {
                    lustEmitter.PurgeActiveShield();
                }

                float cooldownMultiplier = statusManager.isOverheated ? 1.5f : 1.0f;
                timer = settings.cooldown * cooldownMultiplier;
            }
        }
        else
        {
            if (isPressed && timer <= 0 && isCostAllowed && isEmitterReady)
            {
                SetRecoveryDelay(BASE_WAIT_SECONDS);  // ★ ここが重要
                activeEmitter.Fire(settings);

                float cooldownMultiplier = statusManager.isOverheated ? 1.5f : 1.0f;
                timer = settings.cooldown * cooldownMultiplier;
            }
        }
    }

    private void SetRecoveryDelay(float delaySeconds)
    {
        if (_recoveryCooldownTimer < delaySeconds)
        {
            _recoveryCooldownTimer = delaySeconds;
        }
    }

    private void UpdateTimers()
    {
        float dtMultiplier = 1.0f;
        if (statusManager != null && statusManager.IsSlothBoostActive())
        {
            dtMultiplier = 1.3f;
        }

        float dt = Time.deltaTime * dtMultiplier;

        if (timerZ > 0) timerZ -= dt;
        if (timerX > 0) timerX -= dt;
        if (timerC > 0) timerC -= dt;
        if (timerV > 0) timerV -= dt;
        if (timerEX > 0) timerEX -= dt;
    }

    private void ResetAllTimers()
    {
        timerZ = timerX = timerC = timerV = timerEX = 0;
        burstCountZ = burstCountX = burstCountC = burstCountV = 0;
        burstResetTimerZ = burstResetTimerX = burstResetTimerC = burstResetTimerV = 0;
    }

    private void UpdateAllCooldownUI()
    {
        if (skillData == null) return;
        if (uiZ != null) uiZ.UpdateCooldown(timerZ, skillData.skillZ.cooldown * (statusManager.isOverheated ? 1.5f : 1.0f));
        if (uiX != null) uiX.UpdateCooldown(timerX, skillData.skillX.cooldown * (statusManager.isOverheated ? 1.5f : 1.0f));
        if (uiC != null) uiC.UpdateCooldown(timerC, skillData.skillC.cooldown * (statusManager.isOverheated ? 1.5f : 1.0f));
        if (uiV != null) uiV.UpdateCooldown(timerV, skillData.skillV.cooldown * (statusManager.isOverheated ? 1.5f : 1.0f));
    }

    public void InstantFullRecovery()
    {
        ResetAllTimers();
        if (playerMove != null)
        {
            playerMove.currentEnergy = playerMove.maxEnergy;
        }
        _recoveryDelayTimer = 0f;
        _recoveryCooldownTimer = 0f;
        UpdateAllCooldownUI();
    }
}