using UnityEngine;

[CreateAssetMenu(
    fileName = "StageBackgroundData",
    menuName = "Game/Stage Background Data"
)]
public class StageBackgroundData : ScriptableObject
{
    [Header("ステージ名")]
    public string stageName;

    [Header("背景画像")]
    public Sprite farBackground;
    public Sprite middleBackground;
    public Sprite nearBackground;

    [Header("スクロール速度")]
    public float farSpeed = 0.5f;
    public float middleSpeed = 1.5f;
    public float nearSpeed = 3.0f;
}