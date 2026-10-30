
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
    private void Start()
    {
        int stageId = StageSelectionData.SelectedStageId;
        SetStage(stageId);
    }
    public void SetStage(int stageId)
    {
        foreach (var entry in stageBackgrounds)
        {
            if (entry == null ||
                entry.backgroundData == null ||
                entry.stageId != stageId)
            {
                continue;
            }

            StageBackgroundData data = entry.backgroundData;

            farBackground.SetSprites(data.farBackground);
            middleBackground.SetSprites(data.middleBackground);
            nearBackground.SetSprites(data.nearBackground);

            farBackground.ScrollSpeed = data.farSpeed;
            middleBackground.ScrollSpeed = data.middleSpeed;
            nearBackground.ScrollSpeed = data.nearSpeed;

            Debug.Log($"ステージ {stageId} の背景を設定しました。");
            return;
        }

        Debug.LogWarning(
            $"ステージ {stageId} の背景設定が見つかりません。"
        );
    }
}
