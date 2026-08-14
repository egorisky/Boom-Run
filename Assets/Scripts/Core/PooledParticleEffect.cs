using UnityEngine;

/// <summary>
/// מאפס מערכת חלקיקים בין שימושים בבריכה. יושב על שורש פריפאב האפקט.
///
/// בלי זה השימוש השני באפקט נשבר בשתי דרכים: או שלא נראה כלום, כי המערכת
/// כבר סיימה לנגן ו-SetActive לבד לא מנגן אותה מחדש, או שנראים חלקיקים
/// שנשארו מהשימוש הקודם. זו התקלה המוכרת של אפקטים מבריכה.
/// </summary>
public class PooledParticleEffect : MonoBehaviour, IPooled
{
    [Tooltip("מערכת החלקיקים הראשית. אם ריק — נמצאת לבד בזמן ריצה.")]
    [SerializeField] private ParticleSystem rootSystem;

    private bool resolved;

    /// <summary>
    /// איתור עצמי, כדי שהרכיב יעבוד גם כשגררו אותו לפריפאב בלי למלא שדות.
    /// לא ב-Awake: מופע שנוצר מכובה עוד לא הריץ Awake כשהבריכה נוגעת בו.
    /// </summary>
    private ParticleSystem Root()
    {
        if (resolved) return rootSystem;
        resolved = true;

        if (rootSystem == null) rootSystem = GetComponent<ParticleSystem>();
        if (rootSystem == null) rootSystem = GetComponentInChildren<ParticleSystem>(true);

        if (rootSystem == null)
            Debug.LogWarning("PooledParticleEffect on " + name + " found no ParticleSystem to reset.", this);

        return rootSystem;
    }

    public void OnSpawnedFromPool()
    {
        ParticleSystem root = Root();
        if (root == null) return;

        // withChildren: true — לפריפאב הפיצוץ יש שמונה מערכות, וכולן
        // צריכות להתנקות ולהתחיל מחדש, לא רק זו שבשורש.
        root.Clear(true);
        root.Play(true);
    }

    public void OnReturnedToPool()
    {
        ParticleSystem root = Root();
        if (root == null) return;

        root.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
