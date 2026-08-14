using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Lives on the "npcParent" container in the WaitingRoom scene. The NPCs have to survive the
/// jump into the race scene, so the container is the thing that gets marked DontDestroyOnLoad
/// and every NPC is parented under it.
///
/// It is a singleton on purpose: WaitingRoom can be entered more than once per session and the
/// scene copy of npcParent would otherwise pile up next to the surviving one.
/// </summary>
public class NPCParentOrientation : MonoBehaviour
{
    public static NPCParentOrientation Instance { get; private set; }

    // The scene the NPCs are spawned into. The container has to stay neutral while we are in it,
    // because the spawn positions are plain world coordinates of that scene.
    private const string SpawnSceneName = "WaitingRoom";

    private static readonly Quaternion ParentRotation = Quaternion.Euler(0f, 180f, 0f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // A container from an earlier WaitingRoom visit is already carrying the NPCs.
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// Makes an NPC a child of the persistent container so it survives the scene change.
    /// Called by every client, not only the master, so remote NPCs persist as well.
    /// </summary>
    public static void Adopt(Transform npc)
    {
        if (npc == null) return;

        if (Instance != null)
        {
            npc.SetParent(Instance.transform, true);
        }
        else
        {
            // No container in this scene - keep the NPC alive on its own rather than losing it.
            DontDestroyOnLoad(npc.root.gameObject);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == SpawnSceneName)
        {
            // NPCs are about to be spawned into this scene's own world coordinates, so the
            // container has to be neutral while that happens. Rotating it here would just be
            // baked out again by the world-space reparenting, and the race scene would lose
            // the mirror it depends on.
            transform.rotation = Quaternion.identity;
            return;
        }

        // Flipping the container mirrors the whole waiting-room formation onto the start line, so
        // the NPCs line up behind the start instead of spreading out ahead of it, and it turns
        // them to face down the track.
        transform.rotation = ParentRotation;

        for (int i = 0; i < transform.childCount; i++)
        {
            transform.GetChild(i).rotation = Quaternion.identity;
        }
    }
}
