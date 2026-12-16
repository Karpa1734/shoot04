
using UnityEngine;

public class StageBackgroundManager : MonoBehaviour
{
    [System.Serializable]
    public class StageBackgroundEntry
    {
        public int stageId;
        public StageBackgroundData backgroundData;
    }

    [Header("背景スクロール")]
    [SerializeField] private ScrollingSpriteBackground farBackground;
    [SerializeField] private ScrollingSpriteBackground middleBackground;
    [SerializeField] private ScrollingSpriteBackground nearBackground;

    [Header("ステージ別背景設定")]
    [SerializeField] private StageBackgroundEntry[] stageBackgrounds;
	private void Start() {
		if (GameSelectionData.CurrentMode == GameSelectionData.GameMode.Story &&
			StoryModeManager.CurrentActiveRoute != null) {
			foreach (var stage in StoryModeManager.CurrentActiveRoute.stages) {
				if (stage != null &&
					stage.stageNumber == StoryModeManager.CurrentStageNumber &&
					stage.backgroundData != null) {
					ApplyBackground(stage.backgroundData);
					return;
				}
			}

			Debug.LogWarning(
				$"ストーリールートにステージ {StoryModeManager.CurrentStageNumber} の背景が未設定です。");
		}

		SetStage(StageSelectionData.SelectedStageId);
	}

	public void SetStage(int stageId) {
		if (stageBackgrounds == null)
			return;

		foreach (var entry in stageBackgrounds) {
			if (entry == null ||
				entry.backgroundData == null ||
				entry.stageId != stageId) {
				continue;
			}

			ApplyBackground(entry.backgroundData);
			Debug.Log($"ステージ {stageId} の背景を設定しました。");
			return;
		}

		Debug.LogWarning($"ステージ {stageId} の背景設定が見つかりません。");
	}

	private void ApplyBackground(StageBackgroundData data) {
		if (farBackground != null) {
			farBackground.SetSprites(data.farBackground);
			farBackground.ScrollSpeed = data.farSpeed;
		}

		if (middleBackground != null) {
			middleBackground.SetSprites(data.middleBackground);
			middleBackground.ScrollSpeed = data.middleSpeed;
		}

		if (nearBackground != null) {
			nearBackground.SetSprites(data.nearBackground);
			nearBackground.ScrollSpeed = data.nearSpeed;
		}
	}
}
