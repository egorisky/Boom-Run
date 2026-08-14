using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayFabEvent
{
    public string EventName { get; private set; }
    public Dictionary<string, object> EventData { get; private set; }

    public PlayFabEvent(string eventName, Dictionary<string, object> eventData)
    {
        EventName = eventName;
        EventData = eventData;
    }
}

