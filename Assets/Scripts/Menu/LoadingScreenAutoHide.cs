using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadingScreenAutoHide : MonoBehaviour {
	private bool _armed;

	public void ArmForNextSceneLoad() {
		_armed = true;
		DontDestroyOnLoad(gameObject);

		SceneManager.sceneLoaded -= OnSceneLoaded;
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
		if (!_armed)
			return;

		_armed = false;
		SceneManager.sceneLoaded -= OnSceneLoaded;
		gameObject.SetActive(false);
	}

	private void OnDestroy() {
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}
}