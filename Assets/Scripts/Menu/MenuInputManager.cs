// --- MenuInputManager.cs タイトル・キャラ選択画面専用の入力デバイス動的分配クラス（最終決定版） ---
using UnityEngine;
using UnityEngine.InputSystem;

public class MenuInputManager : MonoBehaviour
{
    public static MenuInputManager Instance;

    [Header("Action Asset")]
    [SerializeField] private InputActionAsset _actionAsset;

    [Header("Menu Actions Reference (1P)")]
    public InputActionReference navigateP1; // UIPl1/Navigate
    public InputActionReference submitP1;   // UIPl1/Submit
    public InputActionReference cancelP1;   // UIPl1/Cancel

    [Header("Menu Actions Reference (2P)")]
    public InputActionReference navigateP2; // UIPl2/Navigate
    public InputActionReference submitP2;   // UIPl2/Submit
    public InputActionReference cancelP2;   // UIPl2/Cancel

    void Awake()
    {
        // 🌟 タイトルから選択画面を跨いでも破棄されないようにシングルトン化
        if (Instance == null)
        {
            Instance = this;
            // もしこのマネージャー自体を永続化させたい場合はここで設定
            // DontDestroyOnLoad(gameObject); 
        }
        else
        {
            // 💡【核心の修正】：古いインスタンス（Instance）がすでに存在していた場合、
            // その古い方のゲームオブジェクトを物理的に破壊し、今回の新しい方を最優先で登録し直します。
            Debug.Log($"<color=yellow>⚠️ 古い {gameObject.name} の残存を検知したため、古い方を破棄して現在のシーンの新しい方に差し替えます。</color>");

            Destroy(Instance.gameObject);
            Instance = this;
        }

        // アセット全体の入力を有効化
        _actionAsset.Enable();

        // 🎯 起動時にコントローラーの接続数に合わせて、デバイスを1Pと2Pに動的分配
        InitializeMenuDeviceAssignments();
    }

    void OnEnable()
    {
        // コントローラーが途中で抜き差しされたイベントを検知して自動で再分配するセーフティを結合
        InputSystem.onDeviceChange += OnDeviceChangeDetected;
    }

    void OnDisable()
    {
        InputSystem.onDeviceChange -= OnDeviceChangeDetected;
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
	public void InitializeMenuDeviceAssignments() {
		if (_actionAsset == null) {
			Debug.LogError("MenuInputManager の Action Asset が設定されていません。");
			return;
		}

		AssignDevices(
			_actionAsset.FindActionMap("UIPl1"),
			_actionAsset.FindActionMap("UIPl2"));
	}
	/// <summary>
	/// ゲーム中にデバイスの抜き差しが発生した際に走るUnityイベントコールバック
	/// </summary>
	private void OnDeviceChangeDetected(InputDevice device, InputDeviceChange change)
    {
        if (change == InputDeviceChange.Added || change == InputDeviceChange.Removed)
        {
            Debug.Log($"<color=lime>🔄【MenuInput】デバイスの変化を検知（{change}）。操作権を再割り当てします。</color>");
            InitializeMenuDeviceAssignments();
        }
    }

    public void RefreshMenuDevices()
    {
        InitializeMenuDeviceAssignments();
    }
}