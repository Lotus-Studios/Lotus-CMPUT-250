using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.InputSystem;
using Unity.VisualScripting;

public class DialogueButton : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    [SerializeField] private TextMeshProUGUI text;
    private DialogueChoice choice;
    private string response;

    public void setChoice(DialogueChoice newChoice)
    {
        choice = newChoice;
        text.text = choice.buttonText;
    }

    public DialogueChoice getChoice() { return choice; }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (EventSystem.current != null && Mouse.current != null &&
            Mouse.current.delta.ReadValue().sqrMagnitude > 0.01f)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (Input.GetMouseButton(0) && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }
}
