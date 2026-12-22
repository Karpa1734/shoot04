
using KanKikuchi.AudioManager;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StageSelectManager : MonoBehaviour
{
    [Header("ステージ名表示（7つ）")]
    public TextMeshProUGUI[] stageNameTexts;

    [Header("選択表示")]
    public Color selectedColor = Color.yellow;
    public Color unselectedColor = Color.white;

    [Header("シーン設定")]
    public string gameplaySceneName = "Shoot";

    [Header("画面切り替え")]
    public GameObject characterSelectSubMenu;

    [Header("ロード画面・プログレスバー設定")]
    public GameObject loadingScreenCanvas;
    public Slider progressBarSlider;
    public TextMeshProUGUI progressText;

    [Header("カーソル移動設定")]
    public float firstScrollDelay = 0.4f;
    public float repeatScrollSpeed = 0.15f;

    private int _currentCursor = 0;
    private bool _isLoadingScene = false;

    // 長押し制御
    private float _cursorKeyHoldTimer = 0f;
    private bool _isCursorFirstScrollDone = false;

    [Header("ステージ背景データ（表示順）")]
    public StageBackgroundData[] stageBackgrounds;

    [SerializeField]
    private StageSelectBackgroundPreview backgroundPreview;

    private void OnEnable()
    {
        _currentCursor = 0;
        _isLoadingScene = false;

        _cursorKeyHoldTimer = 0f;
        _isCursorFirstScrollDone = false;

        if (loadingScreenCanvas != null)
            loadingScreenCanvas.SetActive(false);

        InitializeStageNames();
        UpdateSelectionVisuals();
    }
    private void InitializeStageNames()
    {
        if (stageNameTexts == null || stageBackgrounds == null)
            return;

        int count = Mathf.Min(
            stageNameTexts.Length,
            stageBackgrounds.Length
        );

        for (int i = 0; i < stageNameTexts.Length; i++)
        {
            if (stageNameTexts[i] == null)
                continue;

            if (i < count && stageBackgrounds[i] != null)
            {
                stageNameTexts[i].text =
                    stageBackgrounds[i].stageName;

                stageNameTexts[i].gameObject.SetActive(true);
            }
            else
            {
                stageNameTexts[i].text = "";
                stageNameTexts[i].gameObject.SetActive(false);
            }
        }
    }
    private void Update()
    {
        if (_isLoadingScene)
            return;

        bool isUpHeld = false;
        bool isDownHeld = false;
        bool isDecidePressed = false;
        bool isCancelPressed = false;

        if (MenuInputManager.Instance != null)
        {
            Vector2 nav =
                MenuInputManager.Instance.navigateP1.action.ReadValue<Vector2>();

            isUpHeld = nav.y > 0.5f;
            isDownHeld = nav.y < -0.5f;

            isDecidePressed =
                MenuInputManager.Instance.submitP1.action.triggered;

            isCancelPressed =
                MenuInputManager.Instance.cancelP1.action.triggered;
        }
        else
        {
            isUpHeld =
                Input.GetKey(KeyCode.UpArrow) ||
                Input.GetKey(KeyCode.W);

            isDownHeld =
                Input.GetKey(KeyCode.DownArrow) ||
                Input.GetKey(KeyCode.S);

            isDecidePressed = Input.GetKeyDown(KeyCode.Z);

            isCancelPressed =
                Input.GetKeyDown(KeyCode.X) ||
                Input.GetKeyDown(KeyCode.Escape);
        }

        // カーソル移動の長押し制御
        bool executeCursorScroll = false;

        if (isUpHeld || isDownHeld)
        {
            if (_cursorKeyHoldTimer == 0f &&
                !_isCursorFirstScrollDone)
            {
                // 押した直後は1回移動
                executeCursorScroll = true;
                _isCursorFirstScrollDone = true;
                _cursorKeyHoldTimer = firstScrollDelay;
            }
            else
            {
                _cursorKeyHoldTimer -= Time.unscaledDeltaTime;

                if (_cursorKeyHoldTimer <= 0f)
                {
                    executeCursorScroll = true;
                    _cursorKeyHoldTimer = repeatScrollSpeed;
                }
            }
        }
        else
        {
            // キーを離したら長押し状態をリセット
            _cursorKeyHoldTimer = 0f;
            _isCursorFirstScrollDone = false;
        }

        if (executeCursorScroll)
        {
            if (isUpHeld)
            {
                MoveCursor(-1);
            }
            else if (isDownHeld)
            {
                MoveCursor(1);
            }
        }

        if (isDecidePressed)
        {
            ConfirmSelection();
        }

        if (isCancelPressed)
        {
            ReturnToCharacterSelect();
        }
    }

    private void MoveCursor(int direction)
    {
        int stageCount = GetStageCount();

        if (stageCount <= 0)
            return;

        _currentCursor =
            (_currentCursor + direction + stageCount) % stageCount;

        PlaySelectSE();
        UpdateSelectionVisuals();
    }

    private int GetStageCount()
    {
        if (stageNameTexts == null || stageBackgrounds == null)
            return 0;

        return Mathf.Min(
            stageNameTexts.Length,
            stageBackgrounds.Length
        );
    }

    private void UpdateSelectionVisuals()
    {
        // 選択中のステージ名を強調表示
        for (int i = 0; i < stageNameTexts.Length; i++)
        {
            if (stageNameTexts[i] == null)
                continue;

            stageNameTexts[i].color =
                (i == _currentCursor)
                    ? selectedColor
                    : unselectedColor;
        }

        // 選択中のステージに対応する背景を表示
        if (backgroundPreview != null &&
            stageBackgrounds != null &&
            _currentCursor >= 0 &&
            _currentCursor < stageBackgrounds.Length)
        {
            backgroundPreview.SetBackground(
                stageBackgrounds[_currentCursor]
            );
        }
    }

    private void ConfirmSelection()
    {
        int stageCount = GetStageCount();

        if (stageCount <= 0)
        {
            Debug.LogWarning("ステージ名のTextが設定されていません。");
            return;
        }

        // ステージIDは1～7
        StageSelectionData.SelectedStageId = _currentCursor + 1;

        _isLoadingScene = true;

        if (SEManager.Instance != null)
            SEManager.Instance.Play(SEPath.MENUDECIDE, 0.5f);

        // 非同期ロード＋ロード画面を開始
        StartCoroutine(LoadSceneAsyncRoutine(gameplaySceneName));
    }

    private IEnumerator LoadSceneAsyncRoutine(string sceneName)
    {
		// ロード画面を表示
		if (loadingScreenCanvas != null) {
			LoadingScreenAutoHide autoHide =
				loadingScreenCanvas.GetComponent<LoadingScreenAutoHide>();

			if (autoHide != null)
				autoHide.ArmForNextSceneLoad();

			loadingScreenCanvas.SetActive(true);
		}

		if (progressBarSlider != null)
            progressBarSlider.value = 0f;

        if (progressText != null)
            progressText.text = "0%";

        AsyncOperation asyncOp = SceneManager.LoadSceneAsync(sceneName);

        if (asyncOp == null)
        {
            Debug.LogError($"シーンのロードを開始できませんでした: {sceneName}");
            _isLoadingScene = false;

            if (loadingScreenCanvas != null)
                loadingScreenCanvas.SetActive(false);

            yield break;
        }

        // 90%で一旦ロードを止め、表示を整えてから遷移
        asyncOp.allowSceneActivation = false;

        float fakeProgress = 0f;
        float targetFakeProgress = 0f;
        float timer = 0f;

        while (!asyncOp.isDone)
        {
            float realProgress =
                Mathf.Clamp01(asyncOp.progress / 0.9f);

            timer -= Time.unscaledDeltaTime;

            if (timer <= 0f)
            {
                timer = Random.Range(0.05f, 0.22f);

                if (fakeProgress < realProgress)
                {
                    float maxNext = Mathf.Min(
                        realProgress,
                        fakeProgress + Random.Range(0.02f, 0.12f));

                    targetFakeProgress =
                        Random.Range(fakeProgress, maxNext);
                }
                else if (realProgress >= 1f && fakeProgress < 0.95f)
                {
                    targetFakeProgress = Mathf.MoveTowards(
                        fakeProgress,
                        1f,
                        Random.Range(0.03f, 0.08f));
                }
            }

            fakeProgress = Mathf.MoveTowards(
                fakeProgress,
                targetFakeProgress,
                Time.unscaledDeltaTime * Random.Range(0.6f, 1.5f));

            if (fakeProgress > realProgress && realProgress < 1f)
                fakeProgress = realProgress;

            if (progressBarSlider != null)
                progressBarSlider.value = fakeProgress;

            if (progressText != null)
                progressText.text =
                    $"{Mathf.RoundToInt(fakeProgress * 100f)}%";

            if (fakeProgress >= 0.99f && realProgress >= 1f)
            {
                if (progressBarSlider != null)
                    progressBarSlider.value = 1f;

                if (progressText != null)
                    progressText.text = "100%";

                yield return new WaitForSecondsRealtime(0.25f);

                Time.timeScale = 1f;
                PlayerMove.CanInput = true;
                PlayerMove.CanShoot = true;
                PlayerStatusManager.isAnyVJTActive = false;

                asyncOp.allowSceneActivation = true;
            }

            yield return null;
        }
    }

    private void ReturnToCharacterSelect()
    {
        if (SEManager.Instance != null)
            SEManager.Instance.Play(SEPath.MENUCANCEL, 0.5f);

        // ステージ選択を閉じ、キャラクター選択を再表示
        gameObject.SetActive(false);

        if (characterSelectSubMenu != null)
            characterSelectSubMenu.SetActive(true);
    }

    private void PlaySelectSE()
    {
        if (SEManager.Instance != null)
            SEManager.Instance.Play(SEPath.MENUSELECT, 0.5f);
    }
}
