using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using TMPro;


public class Bark : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textDisplay;

    [SerializeField] private string text;
    [SerializeField] private float totalDuration = 1f;
    private float remainingDuration;
    private enum State { ScalingIn, Holding, ScalingOut }
    private State state = State.ScalingIn;

    [SerializeField] private float scaleInSpeed = 0.25f;

    [SerializeField] Animation anim;
    private string animName = "BarkScaleIn"; 

    [SerializeField] private GameObject canvasItems;

    private Vector3 worldSpacePosition = new Vector3();

    
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("Starting animation for bark.");
        remainingDuration = totalDuration;
        anim[animName].speed = scaleInSpeed;
        anim.Play(animName);
        //canvasItems = transform.GetChild(0).gameObject;
        //Debug.Log(canvasItems);
    }

    // Update is called once per frame
    void Update()
    {
        //Debug.Log(remainingDuration);
        switch (state)
        {
            case State.ScalingIn:
                if (!anim.isPlaying) state = State.Holding;
                break;

            case State.Holding:
                remainingDuration -= Time.deltaTime;
                if (remainingDuration <= 0f)
                {
                    var clip = anim[animName];
                    clip.speed = -scaleInSpeed;
                    clip.time = clip.length;   // start from the end
                    anim.Play(animName);
                    state = State.ScalingOut;
                }
                break;

            case State.ScalingOut:
                if (!anim.isPlaying) Destroy(gameObject);
                break;
        }
        
        //canvasItems.transform.position = Camera.main.WorldToScreenPoint(worldSpacePosition);
        //var ciPos = canvasItems.transform.position;
        //canvasItems.transform.position = new Vector3(ciPos.x, ciPos.y, 0);
        //canvasItems.transform.localRotation = Quaternion.;
        transform.position = Camera.main.WorldToScreenPoint(worldSpacePosition);
    }


    public void setText(string str) { 
        Debug.Log($"Bark text set to {str}");
        text = str;
        textDisplay.text = str;
    }
    public void setDuration(float dur) { 
        Debug.Log($"Bark duration set to {dur}");

        totalDuration = dur; 
        }
    
    public void setWorldSpacePosition(Vector3 pos)
    {
        worldSpacePosition = pos;
    }
    
    public TextMeshProUGUI getTextDisplay() { return textDisplay; }
}
