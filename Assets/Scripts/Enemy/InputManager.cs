// --- InputManager.cs コントローラー2台完全排他分離版 ---
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class InputManager : MonoBehaviour
{
    public static InputManager Instance;

    [Header("Action Asset")]
    [SerializeField] private InputActionAsset _actionAsset;

    [System.Serializable]
    public struct PlayerActionSet
    {
        public InputActionReference move;
        public InputActionReference skillZ;
        public InputActionReference skillX;
        public InputActionReference skillC;
        public InputActionReference skillV;
        public InputActionReference skillEX;
        public InputActionReference skillVJT;
        public InputActionReference slow;
        public InputActionReference barrier;
        public InputActionReference pause;
    }

    [Header("Players Input Sets")]
    public PlayerActionSet player1;
    public PlayerActionSet player2;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Debug.Log($"<color=yellow>⚠️ 古い {gameObject.name} の残存を検知したため差し替えます。</color>");
            Destroy(Instance.gameObject);
            Instance = this;
        }

        _actionAsset.Enable();
        InitializeDeviceAssignments();
    }
	private void InitializeDeviceAssignments() {
		AssignDevices(
			_actionAsset.FindActionMap("Player1"),
			_actionAsset.FindActionMap("Player2"));
	}
	private void AssignDevices(InputActionMap p1Map, InputActionMap p2Map) {
		if (p1Map == null || p2Map == null) {
			Debug.LogError("入力アクションマップが見つかりません。マップ名を確認してください。");
			return;
		}

		var gamepads = Gamepad.all;
		Keyboard keyboard = Keyboard.current;

		// 1Pはキーボードと1台目のパッド
		if (keyboard != null && gamepads.Count > 0)
			p1Map.devices = new InputDevice[] { keyboard, gamepads[0] };
		else if (keyboard != null)
			p1Map.devices = new InputDevice[] { keyboard };
		else if (gamepads.Count > 0)
			p1Map.devices = new InputDevice[] { gamepads[0] };
		else
			p1Map.devices = System.Array.Empty<InputDevice>();

		// 2Pは2台目のパッド。なければキーボード
		if (gamepads.Count >= 2)
			p2Map.devices = new InputDevice[] { gamepads[1] };
		else if (keyboard != null)
			p2Map.devices = new InputDevice[] { keyboard };
		else
			p2Map.devices = System.Array.Empty<InputDevice>();
	}
}