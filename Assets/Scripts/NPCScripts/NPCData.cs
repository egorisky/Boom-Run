using UnityEngine;
using TMPro;
using Photon.Pun;

public class NPCData : MonoBehaviour, IPunInstantiateMagicCallback
{
    public int NPCID;
    public TMP_Text myName_Text;

    /// <summary>
    /// The id and the display name travel with PhotonNetwork.Instantiate instead of a follow-up
    /// RPC. An RPC sent right after the instantiate can arrive before the object exists on the
    /// remote client, which used to leave NPCs nameless there.
    /// </summary>
    public void OnPhotonInstantiate(PhotonMessageInfo info)
    {
        object[] data = info.photonView.InstantiationData;

        if (data != null)
        {
            if (data.Length > 0 && data[0] is int id)
            {
                NPCID = id;
            }

            if (data.Length > 1 && data[1] is string npcName && myName_Text != null)
            {
                myName_Text.text = npcName;
            }
        }

        // Every client parents its own copy, so the NPCs survive the load into the race scene
        // on remote clients too - not just on the master that spawned them.
        NPCParentOrientation.Adopt(transform);
    }
}
