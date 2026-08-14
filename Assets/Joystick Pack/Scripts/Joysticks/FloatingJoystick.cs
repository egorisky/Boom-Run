using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class FloatingJoystick : Joystick
{
    public Transform defaultBackgroundPosition;

    protected override void Start()
    {
        base.Start();
        Debug.Log(background.position);
    }


    public override void OnPointerDown(PointerEventData eventData)
    {
        // background.anchoredPosition = ScreenPointToAnchoredPosition(eventData.position);
        // base.OnPointerDown(eventData);
        background.position = eventData.position;
        base.OnPointerDown(eventData);
    }
    public override void OnPointerUp(PointerEventData eventData)
    {
        background.anchorMin = new Vector2(1, 0);
        background.anchorMax = new Vector2(1, 0);
        background.pivot = new Vector2(0.5f, 0.5f);

        background.position = new Vector3(2232f,300f,0);
        base.OnPointerUp(eventData);
    }
}