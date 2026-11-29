using System.Collections;
using UnityEngine;

public abstract class SpellCardPattern : MonoBehaviour {
	protected PlayerMove bossMove;
	protected PlayerStatusManager bossStatus;
	protected PlayerDanmakuEmitter activeEmitter;
	protected BossDanmakuExecutor bossDanmaku;

	public virtual void Initialize(PlayerStatusManager status) {
		bossStatus = status;
		bossMove = status.GetComponent<PlayerMove>();
		bossDanmaku = status.GetComponent<BossDanmakuExecutor>();

		PlayerDanmakuEmitter[] emitters =
			status.GetComponentsInChildren<PlayerDanmakuEmitter>(true);

		foreach (var em in emitters) {
			if (em != null && em.enabled) {
				activeEmitter = em;
				break;
			}
		}
	}

	public abstract IEnumerator ExecutePatternRoutine();
	public virtual IEnumerator PrepareRoutine() {
		yield break;
	}
	public virtual void OnSpellEnd() {
		StopAllCoroutines();
	}
}