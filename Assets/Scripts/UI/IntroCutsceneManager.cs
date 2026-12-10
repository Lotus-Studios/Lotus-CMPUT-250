using System.Collections;
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine;

public class IntroCutsceneManager : MonoBehaviour
{

    [SerializeField] private GameObject cutsceneCanvas;
    [SerializeField] private GameObject[] pages;
    [SerializeField] private UnityEvent[] audioFunctions;
    [SerializeField] private UnityEvent endAudioFunction;

    [SerializeField] private float delayBetweenPanels = 0.2f;

    [SerializeField] private GameObject continuePrompt;
    [SerializeField] private float continuePromptDelay = 0.5f;

    private bool isPlaying = false;
    [SerializeField] private bool skipIntroForDebug = false;
    private bool hasPlayedIntro = false;
    private InputHandler inputHandler;

    private void Start()
    {
        inputHandler = FindAnyObjectByType<InputHandler>();
    }
    public void PlayIntro()
    {
        if (isPlaying) return;

        if (skipIntroForDebug || GameManager.hasPlayedComic)// Skip if debugging or the intro has already played.
        {
            GameManager.Instance.GoToGame();
            return;
        }

        isPlaying = true;
        GameManager.hasPlayedComic = true;

        // Make sure all pages start hidden.
        foreach (GameObject page in pages)
        {
            page.SetActive(false);
        }

        cutsceneCanvas.SetActive(true);

        StartCoroutine(PlayPages());
    }

    private IEnumerator PlayPages()
    {
        for (int i = 0; i < pages.Length; i++)
        {
            GameObject page = pages[i];
            UnityEvent audioEvent = audioFunctions[i];
            if (audioEvent != null) {
                audioEvent.Invoke();
            }

            page.SetActive(false); //Had to add this because the first page was being weird
            page.SetActive(true);// Activate the current page.

            // Find all animated panels on this page.
            IntroComic[] panels = page.GetComponentsInChildren<IntroComic>(true);

            
            foreach (IntroComic panel in panels)// Move every panel to its starting position.
            {
                panel.Prepare();
            }

            // Animate the panels sequentially.
            for (int j = 0; j < panels.Length; j++)
            {
                yield return StartCoroutine(panels[j].SlideIn());

                if (j < panels.Length - 1)
                {
                    yield return new WaitForSecondsRealtime(delayBetweenPanels);
                }
            }
                yield return new WaitForSecondsRealtime(continuePromptDelay);
                continuePrompt.SetActive(true); //Enable the bobbing icon
                yield return new WaitUntil(() => inputHandler != null && inputHandler.AdvancePressedThisFrame()); //Wait for e or A/X for controllers
                continuePrompt.SetActive(false); //Disable the bobbing icon


                
                Coroutine[] exitCoroutines = new Coroutine[panels.Length]; //Run all exit animations at the same time

                for (int j = 0; j < panels.Length; j++)
                {
                    exitCoroutines[j] = StartCoroutine(panels[j].SlideOut());
                }

                // Wait for every panel to finish exiting.
                foreach (Coroutine exit in exitCoroutines)
                {
                    yield return exit;
                }

                // Hide the page once all panels have exited.
                page.SetActive(false);
        }


        ScreenFadeToBlack fade = ScreenFadeToBlack.Instance;

        void OnBlack()
        {
            Destroy(cutsceneCanvas);


            fade.beginWaitOnBlack.RemoveListener(OnBlack);// Remove the listener

            isPlaying = false;
            Resources.UnloadUnusedAssets();
        }

        
        fade.beginWaitOnBlack.AddListener(OnBlack);// Listen for the midpoint of the fade.
        endAudioFunction.Invoke();

        
        GameManager.Instance.GoToGame(); //Start the game


        
    }
}
