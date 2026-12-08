using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ChoiceResponsePopup : MonoBehaviour
{
    [SerializeField] private string text = "";
    [SerializeField] private TMP_Text textDisplay;
    [SerializeField] private float hangTime = 1.0f;
    [SerializeField] private Animation anim;
    private float remainingTime = 0.0f;
    private bool active = false;
    // Start is called before the first frame update
    private string fadeIn = "choiceNotificationPopIn";
    private string fadeOut = "choiceNotificationPopOut";
    void Start()
    {
        //Disable visibility if enabled on start
        if (gameObject.activeSelf)
        {
            gameObject.SetActive(false);
        }
        DialogueSystem.Instance.dialogueFinished.AddListener(activate);
    }

    // Update is called once per frame
    void Update()
    {
        if (active)
        {
            if(remainingTime > 0f)
            {
                remainingTime -= Time.deltaTime;
            }
            else
            {
                active = false;
                text = "";
                anim.Play(fadeOut);
            }
        }
    }

    public void setText(string txt)
    {
        text = txt;
        textDisplay.text = text;
    }

    public void activate()
    {
        if(text == "") return;

        anim.Play(fadeIn);
        active = true;
        remainingTime = hangTime;
        gameObject.SetActive(true);
    }
}
