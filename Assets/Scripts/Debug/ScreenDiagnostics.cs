using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Temporary diagnostic for the half-screen render on Android.
/// Self-installs before the first scene loads, so no scene file is modified and
/// it reports from Loading.unity onward regardless of which scene the auth flow
/// ends up in. Delete this file once the surface question is settled.
/// </summary>
public class ScreenDiagnostics : MonoBehaviour
{
    private const float RepeatSeconds = 2f;

    private int lastWidth;
    private int lastHeight;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        var go = new GameObject("~ScreenDiagnostics");
        DontDestroyOnLoad(go);
        go.AddComponent<ScreenDiagnostics>();
    }

    private void Start()
    {
        lastWidth = Screen.width;
        lastHeight = Screen.height;

        Report("Start");
        InvokeRepeating(nameof(ReportRepeating), RepeatSeconds, RepeatSeconds);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Report("Scene:" + scene.name);

    private void ReportRepeating() => Report("Repeat");

    private void OnRectTransformDimensionsChange() => Report("DimensionsChange");

    // Catches the exact frame of a late resize, which a 2s poll would blur.
    private void Update()
    {
        if (Screen.width == lastWidth && Screen.height == lastHeight)
            return;

        lastWidth = Screen.width;
        lastHeight = Screen.height;
        Report("Resized");
    }

    private void Report(string when)
    {
        Debug.Log(
            $"[SCREENDIAG {when}] " +
            $"Screen={Screen.width}x{Screen.height} " +
            $"orientation={Screen.orientation} " +
            $"currentResolution={Screen.currentResolution.width}x{Screen.currentResolution.height} " +
            $"systemDisplay={Display.main.systemWidth}x{Display.main.systemHeight} " +
            $"renderingDisplay={Display.main.renderingWidth}x{Display.main.renderingHeight} " +
            $"safeArea={Screen.safeArea} " +
            $"cutouts={Screen.cutouts.Length} " +
            $"dpi={Screen.dpi}");

        ReportCameras(when);
    }

    /// <summary>
    /// השאלה המכריעה: האם המצלמה עצמה מקבלת את המסך המלא.
    ///
    /// pixelRect הוא האזור בפיקסלים שהמצלמה מציירת אליו בפועל.
    /// אם Screen מדווח 2340x1080 אבל pixelRect הוא 1080x1080 — המצלמה
    /// היא הצוואר, והבעיה מעל שכבת הרינדור.
    /// אם גם pixelRect הוא 2340x1080 — המצלמה תקינה, והחיתוך קורה
    /// מתחתיה: ב-URP, ב-Blit או בשרשרת ההחלפה.
    /// אין אפשרות שלישית.
    /// </summary>
    private void ReportCameras(string when)
    {
        Camera[] cameras = Camera.allCameras;

        if (cameras.Length == 0)
        {
            Debug.Log($"[SCREENDIAG {when}] CAMERAS: none active");
            return;
        }

        for (int i = 0; i < cameras.Length; i++)
        {
            Camera cam = cameras[i];
            Debug.Log(
                $"[SCREENDIAG {when}] CAM[{i}] '{cam.name}' " +
                $"pixelRect={cam.pixelRect} " +
                $"pixelSize={cam.pixelWidth}x{cam.pixelHeight} " +
                $"normalizedRect={cam.rect} " +
                $"targetTexture={(cam.targetTexture == null ? "null" : cam.targetTexture.width + "x" + cam.targetTexture.height)} " +
                $"targetDisplay={cam.targetDisplay} " +
                $"depth={cam.depth}");
        }
    }
}
