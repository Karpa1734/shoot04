using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StoryModeManager : MonoBehaviour
{
    public static StoryModeManager Instance { get; private set; }

    [Header("📖 全キャラのルート設定アセット一覧 (0〜7)")]
    public StoryRouteData[] allPlayerRoutes;
	[Header("ロード画面")]
	[SerializeField] private GameObject loadingScreenCanvas;
	[SerializeField] private UnityEngine.UI.Slider progressBarSlider;
	[SerializeField] private TMPro.TextMeshProUGUI progressText;
	public static int CurrentStageNumber = 1;
    public static StoryRouteData CurrentActiveRoute { get; private set; }

    // 🌟【新規追加】：クリア処理の二重実行・ループを防ぐためのロックフラグ
    private bool _isStageClearing = false;
	private bool _isSceneLoading;
	public static int CurrentBossPhaseIndex { get; set; } = 0;
	private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

#if UNITY_EDITOR
        if (CurrentActiveRoute == null && allPlayerRoutes != null && allPlayerRoutes.Length > 0)
        {
            CurrentActiveRoute = allPlayerRoutes[0];
            CurrentStageNumber = 1;

            if (CurrentActiveRoute != null && CurrentActiveRoute.stages.Count > 0)
            {
                int firstBossId = CurrentActiveRoute.stages[0].bossCharacterId;
                GameSelectionData.SelectedCharacterP2 = firstBossId;
                PlayerStatusManager.FromCharacterSelect = true;

                Debug.Log($"<color=yellow>🔧 [DEBUG AWAKE] Shoot直起動を検知。1面ボスID [{firstBossId}] (Charlotte) を先行セットしました。</color>");
            }
        }
#endif
    }

    private void Start()
    {
    }

    public void StartStoryMode(int selectedPlayerId)
    {
		ResetStoryProgress();
		CurrentStageNumber = 1;
		CurrentBossPhaseIndex = 0; // 新規ストーリー開始時だけ初期化
		_isStageClearing = false;

		if (allPlayerRoutes != null && selectedPlayerId >= 0 && selectedPlayerId < allPlayerRoutes.Length)
        {
            CurrentActiveRoute = allPlayerRoutes[selectedPlayerId];
        }

        if (CurrentActiveRoute == null)
        {
            Debug.LogError("❌ [StoryMode] 該当する StoryRouteData が見つかりません！");
            return;
        }

        SetupAndLoadStage(CurrentStageNumber);
    }

    public void SetupAndLoadStage(int stageNum)
    {
        CurrentStageNumber = stageNum;

        if (CurrentActiveRoute == null) return;

        StoryRouteData.StageBossConfig targetStage = null;
        foreach (var st in CurrentActiveRoute.stages)
        {
            if (st.stageNumber == CurrentStageNumber)
            {
                targetStage = st;
                break;
            }
        }

		if (targetStage != null) {
			StageSelectionData.SelectedStageId = targetStage.stageNumber;
			GameSelectionData.SelectedCharacterP2 = targetStage.bossCharacterId;
			PlayerStatusManager.FromCharacterSelect = true;

			Debug.Log(
				$"<color=gold>📖【Story Route】第 {CurrentStageNumber} 面開始！ ボスID: {targetStage.bossCharacterId}</color>");

			StartCoroutine(LoadSceneAsyncRoutine("Shoot"));
		} else {
			Debug.LogError(
	$"[StoryMode] Stage {stageNum} がルート「{CurrentActiveRoute.playerCharacterName}」にありません。");
			Debug.Log("<color=gold>🏆🏆🏆【STORY CLEAR】全ステージクリア！タイトルへ戻ります。</color>");

			ResetStoryProgress();
			StartCoroutine(LoadSceneAsyncRoutine("Title"));
		}
	}
	private void ResetStoryProgress() {
		CurrentStageNumber = 1;
		CurrentBossPhaseIndex = 0;
		_isStageClearing = false;
	}
	public void OnStageCleared() {
		if (_isStageClearing || _isSceneLoading)
			return;

		_isStageClearing = true;
		StartCoroutine(NextStageRoutine());
	}

	private IEnumerator NextStageRoutine() {
		yield return new WaitForSecondsRealtime(2.5f);

		CurrentStageNumber++;
		CurrentBossPhaseIndex = 0; // 次ステージはフェーズ0から開始
		SetupAndLoadStage(CurrentStageNumber);
	}
	private IEnumerator LoadSceneAsyncRoutine(string sceneName) {
		if (_isSceneLoading)
			yield break;

		_isSceneLoading = true;

		if (loadingScreenCanvas != null)
			loadingScreenCanvas.SetActive(true);

		if (progressBarSlider != null)
			progressBarSlider.value = 0f;

		if (progressText != null)
			progressText.text = "0%";

		AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);

		if (operation == null) {
			Debug.LogError($"シーンのロードを開始できませんでした: {sceneName}");

			if (loadingScreenCanvas != null)
				loadingScreenCanvas.SetActive(false);

			_isSceneLoading = false;
			yield break;
		}

		operation.allowSceneActivation = false;

		float fakeProgress = 0f;
		float targetFakeProgress = 0f;
		float timer = 0f;
		bool activationRequested = false;

		while (!operation.isDone) {
			float realProgress = Mathf.Clamp01(operation.progress / 0.9f);

			timer -= Time.unscaledDeltaTime;
			if (timer <= 0f) {
				timer = Random.Range(0.05f, 0.22f);

				if (fakeProgress < realProgress) {
					float maxNext = Mathf.Min(
						realProgress,
						fakeProgress + Random.Range(0.02f, 0.12f));

					targetFakeProgress =
						Random.Range(fakeProgress, maxNext);
				} else if (realProgress >= 1f && fakeProgress < 0.95f) {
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

			if (!activationRequested &&
				fakeProgress >= 0.99f &&
				realProgress >= 1f) {
				activationRequested = true;

				if (progressBarSlider != null)
					progressBarSlider.value = 1f;

				if (progressText != null)
					progressText.text = "100%";

				yield return new WaitForSecondsRealtime(0.25f);

				Time.timeScale = 1f;
				PlayerMove.CanInput = true;
				PlayerMove.CanShoot = true;
				PlayerStatusManager.isAnyVJTActive = false;

				operation.allowSceneActivation = true;
			}

			yield return null;
		}

		if (loadingScreenCanvas != null)
			loadingScreenCanvas.SetActive(false);

		_isSceneLoading = false;

		if (sceneName == "Shoot")
			_isStageClearing = false;
	}
}