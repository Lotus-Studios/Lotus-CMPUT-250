using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.VisualScripting;

public class DialogueButton : MonoBehaviour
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
    
    public string getResponse() { return response; }
    public void setResponse(string txt) { response = txt; }
}
