using UnityEngine;

/// <summary>
/// מאפס AudioSource בין שימושים בבריכה. יושב על פריפאב מקור הצליל.
///
/// למה זה נחוץ: הנתיב המרוחק של SoundEffects מחשב עוצמה לפי מרחק. מקור
/// שהושאל מחדש בלי איפוס יישא את העוצמה המוחלשת ההיא לצליל המקומי הבא,
/// והוא יישמע חלש בלי סיבה. אותו דבר לגבי קליפ שנשאר מהשימוש הקודם.
/// </summary>
public class PooledAudioSource : MonoBehaviour, IPooled
{
    [Tooltip("המקור לאיפוס. אם ריק — נמצא לבד בזמן ריצה.")]
    [SerializeField] private AudioSource source;

    [SerializeField] private float defaultVolume = 1f;
    [SerializeField] private float defaultPitch = 1f;

    private bool resolved;

    private AudioSource Source()
    {
        if (resolved) return source;
        resolved = true;

        if (source == null) source = GetComponent<AudioSource>();
        if (source == null) source = GetComponentInChildren<AudioSource>(true);

        if (source == null)
            Debug.LogWarning("PooledAudioSource on " + name + " found no AudioSource to reset.", this);

        return source;
    }

    /// <summary>
    /// איפוס לפני שהמתקשר משייך קליפ ועוצמה. הסדר חשוב: PoolManager קורא
    /// לזה לפני שהוא מחזיר את האובייקט, ולכן ההגדרות של המתקשר גוברות.
    /// </summary>
    public void OnSpawnedFromPool()
    {
        AudioSource audio = Source();
        if (audio == null) return;

        audio.volume = defaultVolume;
        audio.pitch = defaultPitch;
    }

    public void OnReturnedToPool()
    {
        AudioSource audio = Source();
        if (audio == null) return;

        audio.Stop();
        audio.clip = null;
        audio.volume = defaultVolume;
        audio.pitch = defaultPitch;
    }
}
