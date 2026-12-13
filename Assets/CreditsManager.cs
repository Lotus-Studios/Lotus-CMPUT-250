using UnityEngine;
using UnityEngine.Events;

public class CreditsManager : MonoBehaviour
{
    public UnityEvent CreditsFinished;
    [SerializeField] private Animation trackedAnim;

    void Start()
    {
        
    }

    void Update()
    {
       
        bool animDone = !trackedAnim.isPlaying;
        bool skipPressed = false;//Input.anyKeyDown;

        if (animDone || skipPressed)
        {
            CreditsFinished?.Invoke();
        }
    }
}