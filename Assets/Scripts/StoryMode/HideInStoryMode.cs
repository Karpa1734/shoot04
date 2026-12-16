using UnityEngine;
using UnityEngine.UI;

public class HideInStoryMode : MonoBehaviour {
	private void Start() {
		if (!GameModeManager.IsStoryMode)
			return;

		foreach (Renderer target in GetComponentsInChildren<Renderer>(true))
			target.enabled = false;

		foreach (Graphic target in GetComponentsInChildren<Graphic>(true))
			target.enabled = false;
	}
}