
using UnityEngine;

/// <summary>
/// シーンが始まったときに流すBGMを指定する。各シーンに1つ置く。
/// 「なし」にすると、前のシーンから流れているBGMを止める。
/// </summary>
public class SceneBGM : MonoBehaviour
{
    [SerializeField] private BgmId bgm = BgmId.None;

    [Tooltip("前のBGMから切り替わるまでの秒数")]
    [SerializeField, Min(0f)] private float fadeDuration = 1f;

    private void Start()
    {
        AudioManager audioManager = AudioManager.Instance;

        if (audioManager != null)
            audioManager.PlayBgm(bgm, fadeDuration);
    }
}
