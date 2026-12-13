using System;
using UnityEngine;
using UnityEngine.Events;

public class CreditsManager: MonoBehaviour
{
    public UnityEvent CreditsFinished;
    [SerializeField] private Animation trackedAnim;
    void Start()
    {
        //REMOVE LATER
        trackedAnim["CreditsCameraPanning"].speed = 5f;
    }
    void Update()
    {
        
        if (!trackedAnim.isPlaying)
        {
            CreditsFinished?.Invoke();
        }
    }
}
