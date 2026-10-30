
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BGMIntroLoop : MonoBehaviour
{
    [Header("BGM設定")]
    [SerializeField] private AudioClip bgmClip;

    [Tooltip("曲の最後まで再生したあと、ここに戻る（秒）")]
    [SerializeField] private float loopStartTime = 60f;

    private AudioSource _source;
    private bool _isPlaying;

    private void Awake()
    {
        _source = GetComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.loop = false;
    }

    public void Play()
    {
        if (bgmClip == null)
        {
            Debug.LogWarning("BGMが設定されていません。");
            return;
        }

        if (loopStartTime < 0f || loopStartTime >= bgmClip.length)
        {
            Debug.LogWarning("ループ開始位置が不正です。");
            return;
        }

        _source.Stop();
        _source.clip = bgmClip;
        _source.time = 0f;
        _source.Play();

        _isPlaying = true;
    }

    public void Stop()
    {
        _isPlaying = false;
        _source.Stop();
    }

    private void Update()
    {
        if (!_isPlaying || _source.clip == null)
            return;

        if (!_source.isPlaying)
        {
            // 曲の最後まで再生したら指定位置に戻る
            _source.time = loopStartTime;
            _source.Play();
        }
    }
}
