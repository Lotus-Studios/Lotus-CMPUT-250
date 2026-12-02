using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
public class GameManager : MonoBehaviour
{
    private static GameManager _instance;
    public static GameManager Instance { get { return _instance; } }
    public UnityEvent MainMenuToGame;
    public UnityEvent GameStart;
    public UnityEvent MainMenuStart;

    //Skip having the main menu on game start for debuggin purposes
    [SerializeField] private bool mainMenuBypass = false;
    [SerializeField] private MainMenu mainMenu;
    [SerializeField] private GameMenu gameMenu;
    [SerializeField] private Canvas hudCanvas;
    [SerializeField] private GameObject firstMainMenuButton;
    [SerializeField] private GameObject firstGameMenuButton;

    private PlayerController player;
    private InputHandler inputHandler;
    // Start is called before the first frame update

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
    }

    void Start()
    {
        inputHandler = FindAnyObjectByType<InputHandler>();

        foreach (GameObject pl in GameObject.FindGameObjectsWithTag("Player"))
        {
             if(pl.GetComponent<PlayerController>() != null)
            {
                player = pl.GetComponent<PlayerController>();
            }
        }
       
        if(player != null)
        {
            player.playerTeleported.AddListener(OnPlayerTeleported);

            if (mainMenuBypass)
            {
                player.canMove = true;
                if (hudCanvas != null) hudCanvas.gameObject.SetActive(true);
                setCursor(false);
                setCursorLockState(CursorLockMode.Locked);
                hideMainMenu();
            }
            else
            {
                player.canMove = false;
                if(hudCanvas != null) hudCanvas.gameObject.SetActive(false);
                showMainMenu();
            }
        }
        else
        {
            Debug.Log($"Game manager couldn't find playerController! Found player as {GameObject.FindGameObjectWithTag("Player").name}");
        }
    }

    private void OnDestroy()
    {
        if (player != null)
        {
            player.playerTeleported.RemoveListener(OnPlayerTeleported);
        }
    }

    private void OnPlayerTeleported()
    {
        foreach (GameObject npc in GameObject.FindGameObjectsWithTag("NPC"))
        {
            LotusNPC lotus = npc.GetComponent<LotusNPC>();
            if (lotus != null)
            {
                if (lotus.getDummy() != null)
                {
                    lotus.getDummy().ResetMe();
                }

                if (Vector3.Distance(lotus.transform.position, player.transform.position) < 35f)
                {
                    lotus.gameObject.SetActive(true);
                }
            }
        }
    }

    public void resetGame()
    {
        player.ResetAll();
        DialogueSystem.Instance.resetTallyScore();

        foreach(LotusNPC npc in FindObjectsOfType<LotusNPC>())
        {
            npc.resetDoneFirstDialogue();
        }
    }

    // call this if you want to reset to previous checkpoint
    public void ResetToPreviousCheckpointClicked()
    {
        ResumeGame();
        if (player != null)
        {
            player.ResetToPreviousCheckpoint();
        }
    }

    // Call this if you want to reset to current checkpoint
    public void ResetToCurrentCheckpointClicked()
    {
        ResumeGame();
        if (player != null)
        {
            player.ResetToCurrentCheckpoint();
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (mainMenu == null || gameMenu == null) return;

        bool pausePressed = inputHandler != null && inputHandler.PausePressedThisFrame();
        bool isDialogueActive = DialogueSystem.Instance != null && DialogueSystem.Instance.getIsActive();

        if (pausePressed && !mainMenu.gameObject.activeSelf && !isDialogueActive)
        {
            if (gameMenu.gameObject.activeSelf)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }

        if (mainMenu.gameObject.activeSelf && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && Gamepad.current != null)
        {
            if (Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.1f || Gamepad.current.dpad.ReadValue().sqrMagnitude > 0.1f)
            {
                EventSystem.current.SetSelectedGameObject(firstMainMenuButton);
            }
        }
    }

    public void GoToGame()
    {
        Debug.Log("Beginning GoToGame");
        //Reference to fade class
        ScreenFadeToBlack fade = ScreenFadeToBlack.Instance;

        //behaviour when the screen is fully black
        void onBlack()
        {   
            hideMainMenu();
            setCursor(false);
            setCursorLockState(CursorLockMode.Locked);
            fade.beginWaitOnBlack.RemoveListener(onBlack); //self unsubcribe
        }
        //Behaviour when the animation is complete
        void onEnd()
        {
            if(player != null) player.canMove = true;
            if (hudCanvas != null) hudCanvas.gameObject.SetActive(true);
            GameStart.Invoke();
            fade.endBasicFade.RemoveListener(onEnd); //self unsubcribe
        }
        //Add both as listeners to their respective events in ScreenFadeToBlack
        ScreenFadeToBlack.Instance.beginWaitOnBlack.AddListener(onBlack);
        ScreenFadeToBlack.Instance.endBasicFade.AddListener(onEnd);
        //Call the function
        fade.BasicFade();
    }

    //TODO: Finish this function
    public void GoToCredits()
    {
        GoToMainMenu();
        // Debug.Log("Beginning GoToCredits");
        // //Reference to fade class
        // ScreenFadeToBlack fade = ScreenFadeToBlack.Instance;

        // //behaviour when the screen is fully black
        // void onBlack()
        // {   
        //     hideMainMenu();
        //     setCursor(false);
        //     setCursorLockState(CursorLockMode.Locked);
        //     fade.beginWaitOnBlack.RemoveListener(onBlack); //self unsubcribe
        // }
        // //Behaviour when the animation is complete
        // void onEnd()
        // {
        //     if(player != null) player.canMove = true;
        //     if (hudCanvas != null) hudCanvas.gameObject.SetActive(true);
        //     GameStart.Invoke();
        //     fade.endBasicFade.RemoveListener(onEnd); //self unsubcribe
        // }
        // //Add both as listeners to their respective events in ScreenFadeToBlack
        // ScreenFadeToBlack.Instance.beginWaitOnBlack.AddListener(onBlack);
        // ScreenFadeToBlack.Instance.endBasicFade.AddListener(onEnd);
        // //Call the function
        // fade.BasicFade();
    }

    public void GoToMainMenu()
    {
        if(DialogueSystem.Instance.getIsActive()) return;
        Debug.Log("GoToMainMenu starting...");

        //Time.timeScale = 1f; 

        ScreenFadeToBlack fade = ScreenFadeToBlack.Instance;

        if(player != null) player.canMove = false;
        
        void onBlack()
        {
            if (hudCanvas != null) hudCanvas.gameObject.SetActive(false);
            hideGameMenu();
            showMainMenu();
            setCursor(true);
            setCursorLockState(CursorLockMode.None);
            fade.beginWaitOnBlack.RemoveListener(onBlack);
        }

        void onEnd()
        {
            fade.endBasicFade.RemoveListener(onEnd);
            MainMenuStart.Invoke();
        }

        fade.beginWaitOnBlack.AddListener(onBlack);
        fade.endBasicFade.AddListener(onEnd);

        player.ResetToCurrentCheckpoint();
    }

    public void PauseGame()
    {
        if (hudCanvas != null) hudCanvas.gameObject.SetActive(false);
        showGameMenu();
        setCursor(true);
        setCursorLockState(CursorLockMode.None);
        //Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        if (hudCanvas != null) hudCanvas.gameObject.SetActive(true);
        hideGameMenu();
        setCursor(false);
        setCursorLockState(CursorLockMode.Locked);
        //Time.timeScale = 1f;
    }

    private void hideMainMenu()
    {
        mainMenu.gameObject.SetActive(false);
    }
    private void showMainMenu()
    {
        mainMenu.gameObject.SetActive(true);
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }
    public void hideGameMenu()
    {
        gameMenu.gameObject.SetActive(false);
    }
    private void showGameMenu()
    {
        gameMenu.gameObject.SetActive(true);
        if (EventSystem.current != null && firstGameMenuButton != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(firstGameMenuButton);
        }
    }

    public void hideHUD()
    {
        hudCanvas.enabled = false;
    }
    public void showHUD()
    {
        hudCanvas.enabled = true;
    }
    public void setCursor(bool State) { Cursor.visible = State; }
    public void setCursorLockState(UnityEngine.CursorLockMode State) { Cursor.lockState = State; }
}
