
using System.Collections.Generic;
using UnityEngine;

public class ScrollingSpriteBackground : MonoBehaviour
{
    [Header("背景設定")]
    [SerializeField] private Sprite backgroundSprite;

    [Header("スクロール設定")]
    [SerializeField] private float scrollSpeed = 1f;
    [SerializeField] private Camera targetCamera;
    [SerializeField] private int sortingOrder = -10;

    private readonly List<Transform> tiles = new();
    private float tileWidth;
    private float tileHeight;
    private bool initialized;

    public float ScrollSpeed
    {
        get => scrollSpeed;
        set => scrollSpeed = value;
    }

    private void Start()
    {
        Initialize();
    }

    public void SetSprites(Sprite sprite)
    {
        if (sprite == null) return;

        backgroundSprite = sprite;
        Initialize();
    }

    public void SetBackground(Sprite sprite, float speed)
    {
        scrollSpeed = speed;
        SetSprites(sprite);
    }

    private void Initialize()
    {
        if (backgroundSprite == null)
        {
            Debug.LogError($"{name}: 背景画像が設定されていません。", this);
            return;
        }

        if (targetCamera == null)
            targetCamera = Camera.main;

        if (targetCamera == null || !targetCamera.orthographic)
        {
            Debug.LogError(
                $"{name}: Orthographic Cameraを設定してください。", this);
            return;
        }

        // 既存のタイルを削除して作り直す
        foreach (Transform tile in tiles)
        {
            if (tile != null)
                Destroy(tile.gameObject);
        }

        tiles.Clear();
        initialized = false;

        // Spriteの実際のワールドサイズを取得
        tileWidth = backgroundSprite.bounds.size.x * transform.lossyScale.x;
        tileHeight = backgroundSprite.bounds.size.y * transform.lossyScale.y;

        if (tileWidth <= 0f)
        {
            Debug.LogError($"{name}: 背景画像の幅が不正です。", this);
            return;
        }

        // カメラの表示幅
        float cameraWidth =
            targetCamera.orthographicSize * 2f * targetCamera.aspect;

        // 画面幅より左右に余裕を持たせてタイルを生成
        int count = Mathf.CeilToInt(cameraWidth / tileWidth) + 3;

        float cameraLeft =
            targetCamera.transform.position.x - cameraWidth / 2f;

        float startX = cameraLeft - tileWidth;

        for (int i = 0; i < count; i++)
        {
            GameObject tile = new GameObject($"{name}_Tile_{i}");
            tile.transform.SetParent(transform, false);

            tile.transform.localPosition = new Vector3(
                (startX + tileWidth * 0.5f + tileWidth * i)
                    - transform.position.x,
                0f,
                0f
            );

            // 親の拡大率を使い、Spriteの表示サイズを統一
            tile.transform.localScale = Vector3.one;

            SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
            sr.sprite = backgroundSprite;
            sr.sortingOrder = sortingOrder;
            sr.sortingLayerName = "Back";
            tiles.Add(tile.transform);
        }

        initialized = true;
    }

    private void Update()
    {
        if (!initialized || tiles.Count == 0) return;

        float moveDistance = scrollSpeed * Time.deltaTime;

        foreach (Transform tile in tiles)
        {
            tile.position += Vector3.left * moveDistance;
        }

        float cameraLeft =
            targetCamera.transform.position.x
            - targetCamera.orthographicSize * targetCamera.aspect;

        // 左端から完全に外れたタイルを、右端へ移動
        foreach (Transform tile in tiles)
        {
            SpriteRenderer sr = tile.GetComponent<SpriteRenderer>();

            if (sr.bounds.max.x <= cameraLeft)
            {
                float rightmost = float.MinValue;

                foreach (Transform other in tiles)
                {
                    if (other == tile) continue;

                    SpriteRenderer otherRenderer =
                        other.GetComponent<SpriteRenderer>();

                    rightmost = Mathf.Max(
                        rightmost, otherRenderer.bounds.max.x);
                }

                tile.position = new Vector3(
                    rightmost + sr.bounds.extents.x,
                    tile.position.y,
                    tile.position.z
                );
            }
        }
    }

    private void OnDestroy()
    {
        // 子オブジェクトは親と一緒に破棄される
        tiles.Clear();
    }
}
