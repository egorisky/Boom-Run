using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class CrownPosition : MonoBehaviourPunCallbacks
{
    public GameObject crown;

    private bool resolved;

    /// <summary>
    /// הכתר, ואם השדה ריק — חיפוש עצמי בילדים.
    ///
    /// למה: חלק מפריפאבי הסקינים נושאים CrownPosition גם על השורש וגם על
    /// עצם הראש, וזה שעל השורש נשאר בלי הפניה. GetComponentInChildren מחזיר
    /// את הראשון שהוא מוצא, ולפעמים זה דווקא הריק. אז נזרקה חריגה בתוך
    /// RPC, והיא הפילה את FinishLine.Update באמצע — כולל את הבדיקה
    /// שמעבירה לחדר המנצחים.
    /// </summary>
    private GameObject ResolveCrown()
    {
        if (resolved) return crown;
        resolved = true;

        if (crown != null) return crown;

        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child == transform) continue;
            if (!child.name.Contains("Crown")) continue;

            crown = child.gameObject;
            return crown;
        }

        Debug.LogWarning("CrownPosition on '" + name + "' has no crown assigned and none found in children.", this);
        return null;
    }

    [PunRPC]
    public void CrownActivate()
    {
        GameObject target = ResolveCrown();
        if (target != null) target.SetActive(true);
    }

    [PunRPC]
    public void CrownDeActivate()
    {
        GameObject target = ResolveCrown();
        if (target != null) target.SetActive(false);
    }
}
