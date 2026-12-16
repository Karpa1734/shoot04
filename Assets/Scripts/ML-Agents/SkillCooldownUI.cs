using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SkillCooldownUI : MonoBehaviour {
	[Header("Player")]
	[SerializeField] private PlayerStatusManager ownerStatus;

	[Header("UI References")]
	public Image iconImage;
	public Image fillImage;
	public TextMeshProUGUI timerText;

	[Header("Transparency Settings")]
	[Range(0, 1)]
	public float cooldownFillAlpha = 0.5f;

	private void Awake() {
		if (ownerStatus == null)
			ownerStatus = GetComponentInParent<PlayerStatusManager>(true);

		if (GameModeManager.IsStoryMode &&
			ownerStatus != null &&
			ownerStatus.playerId == 2) {
			foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
				graphic.enabled = false;

			foreach (SpriteRenderer sprite in GetComponentsInChildren<SpriteRenderer>(true))
				sprite.enabled = false;
		}
	}

	public void SetSkillIcon(Sprite sprite) {
		if (iconImage != null)
			iconImage.sprite = sprite;
	}

	public void UpdateCooldown(float currentTimer, float maxCooldown) {
		if (timerText != null) {
			timerText.gameObject.SetActive(currentTimer > 0);

			if (currentTimer > 0)
				timerText.text = currentTimer.ToString("F1") + "s";
		}

		if (fillImage == null)
			return;

		if (currentTimer > 0 && maxCooldown > 0) {
			fillImage.fillAmount = currentTimer / maxCooldown;

			Color color = fillImage.color;
			color.a = cooldownFillAlpha;
			fillImage.color = color;
		} else {
			fillImage.fillAmount = 0;
		}
	}
}