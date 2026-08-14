using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public static class PlayFabEventsManager
{
    public static event Action<PlayFabEvent> OnEventRaised;

    public static void RaiseEvent(string eventName, Dictionary<string, object> eventData)
    {
        var playFabEvent = new PlayFabEvent(eventName, eventData);
        OnEventRaised?.Invoke(playFabEvent);
        Debug.Log("OnEventRaised");
    }
}
