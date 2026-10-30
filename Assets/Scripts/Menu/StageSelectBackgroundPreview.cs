
using UnityEngine;
using UnityEngine.UI;

public class StageSelectBackgroundPreview : MonoBehaviour
{
    [Header("îwåiÉfÅ[É^")]
    [SerializeField] private StageBackgroundData backgroundData;

    [Header("îwåiâÊëúÅiUI ImageÅj")]
    [SerializeField] private RawImage farBackground;
    [SerializeField] private RawImage middleBackground;
    [SerializeField] private RawImage nearBackground;

    private float _farOffset;
    private float _middleOffset;
    private float _nearOffset;

    public void SetBackground(StageBackgroundData data)
    {
        if (data == null) return;

        backgroundData = data;

        ApplyBackground(
            farBackground,
            data.farBackground,
            data.farSpeed
        );

        ApplyBackground(
            middleBackground,
            data.middleBackground,
            data.middleSpeed
        );

        ApplyBackground(
            nearBackground,
            data.nearBackground,
            data.nearSpeed
        );

        _farOffset = 0f;
        _middleOffset = 0f;
        _nearOffset = 0f;
    }

    private void ApplyBackground(
        RawImage image,
        Sprite sprite,
        float speed)
    {
        if (image == null || sprite == null) return;

        image.texture = sprite.texture;
        image.uvRect = new Rect(0f, 0f, 1f, 1f);
    }

    private void Update()
    {
        if (backgroundData == null) return;

        Scroll(
            farBackground,
            ref _farOffset,
            backgroundData.farSpeed
        );

        Scroll(
            middleBackground,
            ref _middleOffset,
            backgroundData.middleSpeed
        );

        Scroll(
            nearBackground,
            ref _nearOffset,
            backgroundData.nearSpeed
        );
    }

    private void Scroll(
        RawImage image,
        ref float offset,
        float speed)
    {
        if (image == null) return;

        offset += speed * Time.deltaTime / 30;
        offset %= 1f;

        Rect rect = image.uvRect;
        rect.x = offset;
        image.uvRect = rect;
    }
}
