using UnityEngine;
using UnityEngine.Events;

public class CreditsManager : MonoBehaviour
{
    public UnityEvent CreditsFinished;
    [SerializeField] private Animation trackedAnim;
    [SerializeField] private GameObject continuePrompt;
    [SerializeField] private float continuePromptDelay = 4.0f;

    private InputHandler inputHandler;
    private float timer = 0f;
    private bool hasFinished = false;

    void Start()
    {
        inputHandler = FindAnyObjectByType<InputHandler>();
    }

    void OnEnable()
    {
        timer = 0f;
        hasFinished = false;

        if (continuePrompt != null)
        {
            continuePrompt.SetActive(false);
        }
    }

    void Update()
    {
        bool fadeReady = ScreenFadeToBlack.Instance == null || ScreenFadeToBlack.Instance.IsIdle;
        if (!fadeReady) return;

        if (hasFinished) return;
        timer += Time.deltaTime;

        if (timer >= continuePromptDelay && continuePrompt != null && !continuePrompt.activeSelf)
        {
            continuePrompt.SetActive(true);
        }
       
        bool animDone = !trackedAnim.isPlaying;
        bool skipPressed = timer >= continuePromptDelay && inputHandler.AdvancePressedThisFrame();

        if (animDone || skipPressed)
        {
            hasFinished = true;

            if (continuePrompt != null)
            {
                continuePrompt.SetActive(false);
            }
            if (AudioLayering.Instance != null)
            {
                AudioLayering.Instance.StopCutsceneMusic();
            }

            CreditsFinished?.Invoke();
        }
    }
}