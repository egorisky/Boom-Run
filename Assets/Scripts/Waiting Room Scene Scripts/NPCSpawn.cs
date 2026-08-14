using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class NPCSpawn : MonoBehaviourPunCallbacks
{
    public GameObject npcPrefab, npcParent;

    private const int MaxPlayers = 5;

    // The waiting room only lasts a few seconds, so we cannot afford a flat one second sleep
    // before spawning. We wait for the room roster instead and only fall back to this timeout
    // when a player object never shows up.
    private const float RosterWaitTimeout = 1f;

    private static readonly Vector3[] WaitingRoomSpawnPositions =
    {
        new Vector3(0f, 0f, 0f),        // id 1
        new Vector3(2.5f, 0f, 2.75f),   // id 2
        new Vector3(-2.5f, 0f, 2.75f),  // id 3
        new Vector3(-4.5f, 0f, 5f),     // id 4
        new Vector3(4.5f, 0f, 5f),      // id 5
    };

    private static readonly Quaternion SpawnRotation = Quaternion.Euler(0f, 160f, 0f);

    // Static so the ~190 entry pool is allocated once for the whole session instead of once per
    // WaitingRoom load.
    private static readonly string[] NpcNames =
    {
        "Alex", "Jordan", "Taylor", "Morgan", "Casey", "Dakota", "Bailey",
        "Hunter", "Skyler", "Riley", "Jamie", "Parker", "Avery", "Rowan",
        "Chris", "Sam34", "Drew", "Quinn", "Blake", "Elliot", "Charlie46",
        "Logaaan", "Harper", "Ashton", "Emerson", "Finley89", "Reese543", "Arden",
        "Phoenix", "Cameron", "Lane", "Sydney", "Jesse", "Kai", "Eden", "Sawyer",
        "Robin", "4Shay", "Payton56", "Dylan", "River", "Toby", "Hayden", "Spencer",
        "Quincy", "Lennon", "Blair", "Rowen", "Sage", "Jules",

        "Sergei-S", "Shoval-D", "Darius-F", "Adi-G", "Ofek-I", "Eliav-V", "Sasha-L",
        "Philip-K", "Oren-B", "David-S", "Daniel-S", "Konstantin-S", "Olesia-S",

        "ZiggyWiggy", "Bis_uit420", "FluffyDestroy3r", "CapnPineapplez",
        "MrCheezeBite", "LadyBanaynay", "SirSnixx", "PotatoK1ng69", "MegaMuffinX",
        "SpeedySl4wf", "C00lCucumber", "SassySoxxx", "Giggl3Gobbo",
        "WaffleWiz420", "N4choNinjah", "Bubble_Troublz", "SirSpuddles", "Ch0c0LocoX",
        "D0nutDyn0", "PizzaP4nduh66", "MightyMang0z", "CerealKillah",
        "GravyTr4inLOL", "Captain_C4ctuz", "Tac0TitanX", "DancinDragon2007",
        "SassyPicklez", "TurboTurtl3", "KungFuKoal4", "FizzyFizzX",
        "BananaBozz", "IceCreamOverlord99", "Marshm4llowHer0",
        "SirSprinklzz", "GlitchGobboX", "PixlPengwin", "C0smicCarr0t",
        "CheddarChamp420", "HotdogHustla", "RogueRad1sh", "Turbo_T4c0",

        "Shad0wHuntah44", "Dragon_Slay3r", "PixelWarz", "LavaK1ngX",
        "BlazeRunna", "SilentArr0wX", "MagicMaraud3r", "ThunderF4ngX",
        "Cryst4lMage", "SteelSamur4i", "RavenR1dah", "PhantomK1ght",
        "FrostFurry420", "InfernoBeast69", "QuantomR0gue", "Nova_Chumpion",
        "Eclipse_Wanderah", "SonicBlayde", "Star_Chas3rX", "Cosmic_R1der",
        "Storm_Breaka", "SilverWulfX", "DarkFlam3", "M3t3orStrik3r",
        "GalacticNomadz", "El3ctroPhantom", "CyberV1k1ng", "Iron_ShadowX",
        "AstralWizz420", "SolarSpr1nter2k", "Venom_V1p3r", "VoidVoyagah",
        "PhoenixR0gue", "PlasmaProwlah", "StarlightArch3rX"
    };

    private readonly List<int> takenIds = new List<int>(MaxPlayers);
    private readonly HashSet<string> usedNames = new HashSet<string>();

    private void Awake()
    {
        // The container has to exist on every client, because every client parents its own copy
        // of each NPC under it (see NPCData.OnPhotonInstantiate).
        if (npcParent != null && npcParent.GetComponent<NPCParentOrientation>() == null)
        {
            npcParent.AddComponent<NPCParentOrientation>();
        }
    }

    private void Start()
    {
        if (!PhotonNetwork.IsMasterClient) return;

        StartCoroutine(SpawnMissingNPCs());
    }

    private IEnumerator SpawnMissingNPCs()
    {
        int expectedPlayers = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom.PlayerCount : 1;
        float deadline = Time.realtimeSinceStartup + RosterWaitTimeout;

        // Player objects arrive from the previous scene, so their ids are not necessarily set on
        // the first frame. Poll instead of sleeping a fixed second.
        while (CollectTakenIds() < expectedPlayers && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        CollectTakenIds();

        // NPCs from an earlier session are DontDestroyOnLoad, so without this they accumulate
        // every time the waiting room is entered.
        ClearPreviousNPCs();

        usedNames.Clear();

        for (int id = 1; id <= MaxPlayers; id++)
        {
            if (takenIds.Contains(id)) continue;

            SpawnNPC(id);
        }
    }

    /// <summary>Fills <see cref="takenIds"/> with the ids already claimed by real players.</summary>
    private int CollectTakenIds()
    {
        takenIds.Clear();

        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");

        for (int i = 0; i < players.Length; i++)
        {
            NetUI netUI = players[i].GetComponent<NetUI>();

            // NPCs carry the Player tag as well, but they have no NetUI - skip them.
            if (netUI == null || netUI.myID <= 0) continue;

            if (!takenIds.Contains(netUI.myID))
            {
                takenIds.Add(netUI.myID);
            }
        }

        return takenIds.Count;
    }

    private void ClearPreviousNPCs()
    {
        if (!PhotonNetwork.InRoom) return;

        NPCData[] leftovers = FindObjectsByType<NPCData>(FindObjectsSortMode.None);

        for (int i = 0; i < leftovers.Length; i++)
        {
            PhotonView view = leftovers[i].GetComponent<PhotonView>();

            if (view != null && view.IsMine)
            {
                PhotonNetwork.Destroy(leftovers[i].gameObject);
            }
        }
    }

    private void SpawnNPC(int id)
    {
        if (id < 1 || id > WaitingRoomSpawnPositions.Length)
        {
            Debug.LogError($"No spawn position defined for ID: {id}");
            return;
        }

        Vector3 spawnPosition = WaitingRoomSpawnPositions[id - 1];

        // Id and name ride along as instantiation data so every client applies them the moment
        // the NPC appears, with no extra RPC and no race against the instantiate message.
        object[] instantiationData = { id, PickUnusedName() };

        PhotonNetwork.Instantiate(npcPrefab.name, spawnPosition, SpawnRotation, 0, instantiationData);
    }

    private string PickUnusedName()
    {
        // At most five NPCs against ~190 names, so a couple of retries always suffice.
        for (int attempt = 0; attempt < 8; attempt++)
        {
            string candidate = NpcNames[Random.Range(0, NpcNames.Length)];

            if (usedNames.Add(candidate))
            {
                return candidate;
            }
        }

        for (int i = 0; i < NpcNames.Length; i++)
        {
            if (usedNames.Add(NpcNames[i]))
            {
                return NpcNames[i];
            }
        }

        return NpcNames[0];
    }
}
