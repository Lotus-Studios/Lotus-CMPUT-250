using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
public class GameManager : MonoBehaviour
{
    private static GameManager _instance;
    public static GameManager Instance { get { return _instance; } }
    public UnityEvent MainMenuToGame;
    public UnityEvent GameStart;
    public UnityEvent MainMenuStart;
    public UnityEvent CreditsFinished;

    //Skip having the main menu on game start for debuggin purposes
    [SerializeField] private bool mainMenuBypass = false;
    [SerializeField] private MainMenu mainMenu;
    [SerializeField] private GameMenu gameMenu;
    [SerializeField] private Canvas hudCanvas;
    [SerializeField] private GameObject firstMainMenuButton;
    [SerializeField] private GameObject firstGameMenuButton;

    public static bool skipMainMenuOnce = false;
    public static bool hasPlayedComic = false;

    //Credits
    [SerializeField] private GameObject creditsPrefab;
    private GameObject creditsInstance;
    [SerializeField] private Vector3 creditsOffset = new Vector3(0f, -1000f, 0f);
    private PlayerController player;
    private InputHandler inputHandler;
    private Camera mainCamera;
    private bool doingCredits;
    private float creditsButtonEmergencyCooldown; //Work around for not knowing when a fade in / out coroutine ends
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
       
        bool bypassMenu = mainMenuBypass || skipMainMenuOnce;
        skipMainMenuOnce = false;
        creditsButtonEmergencyCooldown = 0f;
        if(player != null)
        {
            player.playerTeleported.AddListener(OnPlayerTeleported);

            if (bypassMenu)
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
                setCursor(true);
                setCursorLockState(CursorLockMode.None);
                showMainMenu();
            }
        }
        else
        {
            Debug.Log($"Game manager couldn't find playerController! Found player as {GameObject.FindGameObjectWithTag("Player").name}");
        }
        //normalMusicFadeIn = StartCoroutine(AudioLayering.Instance.StartFade("NormalMusicVolume", 2f, 1));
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
        hasPlayedComic = false;

        ScreenFadeToBlack fade = ScreenFadeToBlack.Instance;
        if (fade != null)
        {
            if (player != null) player.canMove = false;
            hideGameMenu();

            void onBlack()
            {
                fade.beginWaitOnBlack.RemoveListener(onBlack);
                ReloadScene(false);
            }

            fade.beginWaitOnBlack.AddListener(onBlack);
            fade.BasicFade();
        }
        else
        {
            ReloadScene(false);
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
        creditsButtonEmergencyCooldown -= Time.deltaTime;
    }

    public void GoToGame()
    {
        Debug.Log("Beginning GoToGame");
        //Reference to fade class
        ScreenFadeToBlack fade = ScreenFadeToBlack.Instance;

        if(!fade.IsIdle) return;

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

  
    public void GoToCredits(bool goToMainMenu = true)
    {
        var fade = ScreenFadeToBlack.Instance;
        if(!fade.IsIdle || doingCredits || creditsButtonEmergencyCooldown > 0f) return;
        doingCredits = true;
        //AudioLayering.Instance.StartFade("NormalMusicVolume", 0.5f, 0);
        //creditsInstance = null;


        void onBlack()
        {
            mainCamera = Camera.main;
            mainCamera.gameObject.SetActive(false);
            hideMainMenu();
            creditsInstance = Instantiate(creditsPrefab, creditsOffset, Quaternion.identity);
            fade.beginWaitOnBlack.RemoveListener(onBlack);

            AudioLayering.Instance.PlayCreditsMusic(0);

            creditsInstance.GetComponent<CreditsManager>().CreditsFinished.AddListener(onCreditsFinished);
        }

        void onCreditsFinished()
        {
            CreditsFinished?.Invoke();
            doingCredits = false;
            if(goToMainMenu) GoToMainMenu(true);
            //Dont need to remove listener bc the credits instance deletes itself
        }

        fade.beginWaitOnBlack.AddListener(onBlack);
        fade.BasicFade();
    }

    public void GoToMainMenu(bool fromCredits = false)
    {
        
        if(DialogueSystem.Instance.getIsActive()) return;
        Debug.Log("GoToMainMenu starting...");

        //Time.timeScale = 1f; 
        hideGameMenu();
        ScreenFadeToBlack fade = ScreenFadeToBlack.Instance;

        if(player != null) player.canMove = false;
        
        void onBlack()
        {
            if (hudCanvas != null) hudCanvas.gameObject.SetActive(false);

            if (fromCredits)
            {
                Destroy(creditsInstance);
                mainCamera.gameObject.SetActive(true);
            } 
            
            showMainMenu();
            setCursor(true);
            setCursorLockState(CursorLockMode.None);
            fade.beginWaitOnBlack.RemoveListener(onBlack);
            AudioLayering.Instance.FadeToChill();

        }

        void onEnd()
        {
            creditsButtonEmergencyCooldown = 0f;
            fade.endBasicFade.RemoveListener(onEnd);
            MainMenuStart.Invoke();
        }

        fade.beginWaitOnBlack.AddListener(onBlack);
        fade.endBasicFade.AddListener(onEnd);

        // player can move after credits on main menu otherwise
        if (fromCredits)
        {
            fade.BasicFade();
        }
        else
        {
            player.ResetToCurrentCheckpoint();
        }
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
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            if (inputHandler != null && inputHandler.LastInputWasGamepad && firstGameMenuButton != null)
            {
                EventSystem.current.SetSelectedGameObject(firstGameMenuButton);
            }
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

    public void ReloadScene(bool skipMainMenu = false)
    {
        //if(!ScreenFadeToBlack.Instance.IsIdle) return;
        skipMainMenuOnce = skipMainMenu;
        ScreenFadeToBlack.startBlackOnLoad = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void setCursor(bool State) { Cursor.visible = State; }
    public void setCursorLockState(UnityEngine.CursorLockMode State) { Cursor.lockState = State; }
}
