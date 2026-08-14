using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public static Transform target;
    public Vector3 offset;
    public float smoothSpeed = 0.125f;
    public float maxXLimit = 2f;
    public float minXLimit = -2f;
    private bool isRotating = false;

    private Vector3 velocity = Vector3.zero;
    public float rotationAmount = 10f;
    public float rotationSpeed = 2f;

    [Header("Follow tightness (seconds to catch up, lower = tighter)")]
    [Tooltip("Sideways. The loosest axis, so lane changes read as a gentle drift.")]
    [SerializeField] private float sidewaysSmoothing = 0.125f;
    [Tooltip("Forward. Tighter, so the runner never drifts toward the screen edge.")]
    [SerializeField] private float forwardSmoothing = 0.0625f;
    [Tooltip("Vertical. Tightest, because a lagging Y reads as seasickness on jumps.")]
    [SerializeField] private float verticalSmoothing = 0.03125f;

    // הרעידה נשמרת בנפרד ומתווספת בסוף, במקום לכתוב ישירות ל-transform.
    // קודם הקורוטינה והמעקב נלחמו על אותו שדה: המעקב דרס את הרעידה בכל
    // פריים, ובסוף הרעידה הוחזר מיקום ישן שנשמר לפני שהמצלמה זזה.
    private Vector3 shakeOffset = Vector3.zero;

    /// <summary>
    /// LateUpdate ולא FixedUpdate: המצלמה חייבת לזוז אחרי שהשחקן כבר זז
    /// ולפני הציור. כשהיא רצה בקצב הפיזיקה והמסך מרונדר בקצב אחר, השחקן
    /// "רועד" מול המצלמה. זה השינוי היחיד שהכי משפיע על נוחות הצפייה,
    /// והוא עובד יחד עם Interpolate על ה-Rigidbody של השחקן.
    /// </summary>
    private void LateUpdate()
    {
        if (target == null)
        {
            // If the target is null, don't follow anything
            return;
        }

        Vector3 desiredPosition = target.position + offset;

        // Limit the camera's X position
        float targetX = Mathf.Clamp(desiredPosition.x, minXLimit, maxXLimit);

        Vector3 followed;
        followed.x = Mathf.SmoothDamp(transform.position.x, targetX, ref velocity.x, sidewaysSmoothing);
        followed.z = Mathf.SmoothDamp(transform.position.z, desiredPosition.z, ref velocity.z, forwardSmoothing);
        followed.y = Mathf.SmoothDamp(transform.position.y, desiredPosition.y, ref velocity.y, verticalSmoothing);

        transform.position = followed + shakeOffset;
    }

    public void CameraShake()
    {
        StartCoroutine(Shake(0.2f, 0.75f));
    }

    public IEnumerator Shake(float duration, float magnitude)
    {
        float elapsed = 0.0f;

        while (elapsed < duration)
        {
            // דעיכה לאורך הרעידה. עוצמה קבועה נקטעת בבת אחת ומרגישה כמו תקלה.
            float falloff = 1f - (elapsed / duration);

            shakeOffset = new Vector3(
                Random.Range(-1f, 1f) * magnitude * falloff,
                Random.Range(-1f, 1f) * magnitude * falloff,
                Random.Range(-1f, 1f) * magnitude * falloff);

            elapsed += Time.deltaTime * 2;
            yield return null;
        }

        shakeOffset = Vector3.zero;
    }
}
