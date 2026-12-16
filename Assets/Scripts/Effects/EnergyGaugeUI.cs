using UnityEngine;
using UnityEngine.UI;

public class EnergyGaugeUI : MonoBehaviour {
	[SerializeField] private Slider _energySlider;

	private PlayerMove _playerMove;
	private PlayerStatusManager _statusManager;
	private Image _fillImage;

	public void Initialize(PlayerMove playerMove) {
		_playerMove = playerMove;

		_statusManager = playerMove != null
			? playerMove.GetComponentInParent<PlayerStatusManager>()
			: null;

		if (GameModeManager.IsStoryMode &&
			_statusManager != null &&
			_statusManager.playerId == 2) {
			gameObject.SetActive(false);
			return;
		}

		if (_energySlider == null)
			_energySlider = GetComponent<Slider>();

		if (_energySlider != null) {
			_energySlider.maxValue = playerMove != null
				? playerMove.maxEnergy
				: 0f;

			_energySlider.value = playerMove != null
				? playerMove.currentEnergy
				: 0f;

			if (_energySlider.fillRect != null)
				_fillImage = _energySlider.fillRect.GetComponent<Image>();
		}
	}

	private void Update() {
		if (_playerMove == null || _energySlider == null)
			return;

		_energySlider.value = _playerMove.currentEnergy;

		if (_fillImage == null || _statusManager == null)
			return;

		if (_statusManager.isSpellCardActive)
			_fillImage.color = new Color(0.8f, 0.9f, 1f, 1f);
		else if (_statusManager.isOverheated)
			_fillImage.color = new Color(0.2f, 0.5f, 1f, 1f);
		else
			_fillImage.color = new Color(0.5f, 0.8f, 1f, 1f);
	}
}