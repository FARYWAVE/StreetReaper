using System.Collections;
using UnityEngine;

public class HitStop : MonoBehaviour
{
    private const float FrozenTimeScale = 0.05f;
    private static HitStop _instance;

    private void Awake()
    {
        if (_instance == null) _instance = this;
    }

    public static void Freeze(float duration = 0.05f)
    {
        if (_instance != null && Time.timeScale > 0f)
        {
            _instance.StopAllCoroutines();
            _instance.StartCoroutine(_instance.DoFreeze(duration));
        }
    }

    private IEnumerator DoFreeze(float duration)
    {
        Time.timeScale = FrozenTimeScale;
        yield return new WaitForSecondsRealtime(duration);
        if (Mathf.Approximately(Time.timeScale, FrozenTimeScale)) Time.timeScale = 1f;
    }
}
