using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Narrative;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Analytics;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class DialogueSystem : MonoBehaviour
{
    private static DialogueSystem _ds;

    private DialogueSystem() { }
    public static DialogueSystem Instance { get { return _ds; }}

    //Setting up singleton
    void Awake()
    {
        if(_ds != null && _ds != this)
        {
            Destroy(this.gameObject);
        }
        else
        {
            //Debug.Log("Initialized dialogueSystem.");
            _ds = this;
        }
    }
    //Is the dialogue UI visible?
    private bool isActive = false;
    //Are the choice buttons visible?
    private bool buttonsActive = false;

    private float portraitFadeInSpeed = 0.5f;
    private float portraitFadeOutSpeed = 0.5f;
    private float portraitDarkenSpeed = 0.5f;
    private float portraitExitDarkenSpeed = 0.5f;
    private bool progressDialogueButtonEnabled = true;
    //Current chunk being displayed
    private int chunkIndex = 0;

    [SerializeField] private int goodEndingMinTallyScore = 1;

    private int tallyScore = 0;
    //Current dialogue being worked through
    private Dialogue currentDialogue = null;
    #region References to Visual Components
    [SerializeField] private DialogueBox dialogueBox;
    [SerializeField] private DialoguePortrait portraitLeft;
    [SerializeField] private DialoguePortrait portraitRight;
    [SerializeField] private GameObject ChoiceButton; //This is a prefab instanced multiple times
    [SerializeField] private GameObject choiceButtonContainer;
    [SerializeField] private Sprite empty;
    [SerializeField] private ChoiceResponsePopup cPop;
    private OrbitCamera cameraOrbit;
    private InputHandler inputHandler;
    private GameObject firstChoiceButton = null;
    #endregion
    #region Data Containers
    //Used to make the dictionary below
    [SerializeField] private List<Sprite> rawSprites = new List<Sprite>();
    //portrait ID -> portrait Sprite
    [SerializeField] private Dictionary<string, Sprite> portraitIDSprite = new Dictionary<string, Sprite>();
    //Raw dialogues as TextAssets, used to make the dictionary below
    [SerializeField] private List<TextAsset> rawDialogues = new List<TextAsset>();
    //dialogueID -> Dialogue
    [SerializeField] private Dictionary<string, Dialogue> idDialogue = new Dictionary<string, Dialogue>();
    //SFXID -> Sound Effect
    [SerializeField] private List<AudioClip> rawAudio = new List<AudioClip>();
    [SerializeField] private Dictionary<string, AudioClip> idSFX = new Dictionary<string, AudioClip>();
    //TODO: Make SFX database after the sfx system has been implimented.
    #endregion
    
    #region Events
    public UnityEvent dialogueFinished;
    #endregion
    //Current line in a dialogue that we are at
    
    void Start()
    {
        //TODO: Make this less contrived, these should all just be grabbing the reference set in the editor.
        //Grab box for dialogue from scene by type
        dialogueBox = GameObject.FindAnyObjectByType<DialogueBox>();
        //Grab container for choice buttons from container
        choiceButtonContainer = GameObject.FindGameObjectWithTag("ChoiceButtonContainer");
        //add all dialogues to dictionary
        loadDialogues();
        //add all sprites to the dictionary
        loadSprites();

        loadAudio();

        cameraOrbit = GameObject.FindGameObjectWithTag("MainCamera").GetComponent<OrbitCamera>();
        inputHandler = FindAnyObjectByType<InputHandler>();
    }

    //Starts a dialogue based in the input string
    public void startDialogue(string CSV)
    {
        if(currentDialogue != null) return;

        //Resetting everything
        //Could be function, but only used here.
        isActive = true;
        dialogueBox.ClearName();
        chunkIndex = -1;
        currentDialogue = DialogueParser.ParseDialogue(CSV);

        portraitLeft.EnterFade(portraitFadeInSpeed);
        portraitRight.EnterFade(portraitFadeInSpeed);

        progressDialogue();
        dialogueBox.OpenTextbox();
        //Debug.Log($"Added dialogue with {currentDialogue.getText(chunkIndex)} as its first dialogue.");
        //Debug.Log($"Added dialogue with {currentDialogue.getText(chunkIndex + 1)} as its second dialogue.");
        
    }
    //Version with a Dialogue passed instead of a string to parse
    public void startDialogue(Dialogue dia)
    {
        //Debug.Log("Running start dialogue...");
        if(currentDialogue != null) return;
        isActive = true;
        dialogueBox.ClearName();
        chunkIndex = -1;
        currentDialogue = dia;
        progressDialogueButtonEnabled = true;
        portraitLeft.EnterFade(portraitFadeInSpeed);
        portraitRight.EnterFade(portraitFadeInSpeed);
        //Debug.Log($"Added dialogue with {currentDialogue.getText(chunkIndex)} as its first dialogue.");
        //Debug.Log($"Added dialogue with {currentDialogue.getText(chunkIndex + 1)} as its second dialogue.");
        progressDialogue();
        dialogueBox.OpenTextbox();
    }

    private void updatePortraits()
    {
        portraitLeft.SetSprite(portraitIDSprite[currentDialogue.getPortraitLeftID(chunkIndex)]);
        portraitRight.SetSprite(portraitIDSprite[currentDialogue.getPortraitRightID(chunkIndex)]);
    }

    //Creates the choice buttons
    private void startChoiceScreen(Dialogue dlg)
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        progressDialogueButtonEnabled = false;
        //Create buttons for each option
        List<DialogueChoice> choices = dlg.choices;
        Dictionary<int, string> tallyResponse = new Dictionary<int, string>();
        string[] response = { "Seedlin considers what Lotus said.", "Seedlin ignores Lotus’s advice.", "Seedlin remains stubborn." };
        if (choices.Count == 3)
        {
            DialogueChoice minC = choices[0];
            DialogueChoice maxC = choices[0];
            DialogueChoice midC = choices[0];

            for (int i = 0; i < choices.Count; i++)
            {
                if(choices[i].tallyValue > maxC.tallyValue) maxC = choices[i];
                if(choices[i].tallyValue < minC.tallyValue) minC = choices[i];
                if(choices[i].tallyValue < maxC.tallyValue && choices[i].tallyValue > minC.tallyValue) midC = choices[i];
            }
            
            tallyResponse[minC.tallyValue] = response[2];
            tallyResponse[midC.tallyValue] = response[1];
            tallyResponse[maxC.tallyValue] = response[0];            
        }

        firstChoiceButton = null;

        foreach (DialogueChoice choice in choices)
        {
            Debug.Log($"Creating button for {choice.buttonText}.");
            DialogueButton newChoiceButton = Instantiate(ChoiceButton, choiceButtonContainer.transform).GetComponent<DialogueButton>();
            if (firstChoiceButton == null) firstChoiceButton = newChoiceButton.gameObject;
            newChoiceButton.setChoice(choice);
            //Adding listener to each button for unique choice
            newChoiceButton.GetComponent<Button>().onClick.AddListener(() => {
                makeChoice(choice);
                cPop.setText(tallyResponse[choice.tallyValue]);
            });
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            if (inputHandler != null && inputHandler.LastInputWasGamepad && firstChoiceButton != null)
            {
                EventSystem.current.SetSelectedGameObject(firstChoiceButton);
            }
        }
    }
    //Called on button press, starts the next dialogue based on the passed in choice
    public void makeChoice(DialogueChoice choice)
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        Debug.Log($"Made choice {choice.buttonText}");
        isActive = false;
        tallyScore += choice.tallyValue;
        
        foreach (Transform child in choiceButtonContainer.transform)
        {
            Destroy(child.gameObject);
        }
        
        //Initiate chosen Dialogue
        if (idDialogue.Keys.Contains(choice.nextDialogueID))
        {
            startDialogue(idDialogue[choice.nextDialogueID]);
        }
        else
        {
            Debug.Log($"Attempted to start dialogue with ID {choice.nextDialogueID} when no dialogue has such id.");
        }
        
    }

    public int getTallyScore() { return tallyScore; }
    public bool getIsActive() { return isActive; }

    //Input detection
    //TODO: Make the key changeable
    void Update()
    {
        //updateDialogueBox();
        if (isActive)
        {
            if (dialogueBox.IsOpen)
            {
                dialogueBox.UpdateText();
            }

            bool advancePressed = inputHandler != null && inputHandler.AdvancePressedThisFrame();
            
            if (advancePressed && progressDialogueButtonEnabled)
            {
                
                if (dialogueBox.isEndOfText())
                {
                    progressDialogue();
                }
                else
                {
                    dialogueBox.CheckInput();
                }
            }
        }
    }

    //Updating the dialogue after every space press
    void progressDialogue()
    {
        //Reached the end of the current dialogue

        if (currentDialogue.isEndofDialogue(chunkIndex))
        {
            portraitLeft.ExitFade(0.5f);
            portraitRight.ExitFade(0.5f);
            dialogueBox.CloseTextbox();
            //Start choices if we have any
            if (currentDialogue.hasChoices())
            {
                startChoiceScreen(currentDialogue);
            }
            else
            {
                if (cameraOrbit == null)
                {
                    cameraOrbit = GameObject.FindGameObjectWithTag("MainCamera").GetComponent<OrbitCamera>();

                }

                if (cameraOrbit != null)
                {
                    cameraOrbit.ClearDialogueTarget();
                }

                PlayerController playerController = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerController>();
                if (playerController != null)
                {
                    playerController.canMove = true;
                }

                if (AudioLayering.Instance != null)
                {
                    // Unmute environment volume (push blocks)
                    StartCoroutine(AudioLayering.Instance.SetEnvironmentVolume(1));
                }
                dialogueFinished?.Invoke();
                isActive = false;
            }
            currentDialogue = null;
            
        }
        else //We aren't at the end of the current dialogue
        {
            //Move to next chunk and update
            chunkIndex++;
            setDialogueBox();
            setPortraitSprites();
            setPortraitSpriteDarkness();
            playAudio();
            
        }
    }
    //Updates the dialogue boxes open or closed state
    void updateDialogueBox()
    {
        if (!dialogueBox.IsOpen && currentDialogue != null) dialogueBox.OpenTextbox();
        if(dialogueBox.IsOpen && currentDialogue == null) dialogueBox.CloseTextbox();
    }
    //sets the dialogue boxes line and name safely
    void setDialogueBox()
    {
        string newName = currentDialogue.getTextboxTitle(chunkIndex);
        dialogueBox.SetLine(currentDialogue.getText(chunkIndex));
        dialogueBox.SetName(newName);
    }

    void setPortraitSpriteDarkness()
    {
        string newName = currentDialogue.getTextboxTitle(chunkIndex);
        if(newName == "Lotus")
        {
            portraitLeft.EnterDarken(portraitDarkenSpeed);
            portraitRight.ExitDarken(portraitExitDarkenSpeed);
        }

        if(newName == "Seedlin")
        {
            portraitLeft.ExitDarken(portraitExitDarkenSpeed);
            portraitRight.EnterDarken(portraitDarkenSpeed);
        }
    }
    
    void setPortraitSprites()
    {
        //Debug.Log($"Trying to change sprite to {currentDialogue.getPortraitLeftID(chunkIndex)}");
        //Debug.Log($"Trying to change sprite to {currentDialogue.getPortraitRightID(chunkIndex)}");


        if(portraitIDSprite.Keys.Contains<string>(currentDialogue.getPortraitLeftID(chunkIndex)))
        portraitLeft.SetSprite(portraitIDSprite[currentDialogue.getPortraitLeftID(chunkIndex)]);
        


        if(portraitIDSprite.Keys.Contains<string>(currentDialogue.getPortraitRightID(chunkIndex)))
        portraitRight.SetSprite(portraitIDSprite[currentDialogue.getPortraitRightID(chunkIndex)]);
    }

    void playAudio()
    {
        //Debug.Log($"Trying to play audio {currentDialogue.getSoundID(chunkIndex)}");
        if (idSFX.Keys.Contains<string>(currentDialogue.getSoundID(chunkIndex)))
        {
            AudioController.Instance.PlayDialogueAudio(idSFX[currentDialogue.getSoundID(chunkIndex)]);
            //Debug.Log($"Added {currentDialogue.getSoundID(chunkIndex)}");
        }
    }

    //Adds all sprites to the dictionary with their keys being their names in files
    void loadSprites()
    {
        foreach(Sprite spr in rawSprites)
        {
            portraitIDSprite[spr.name] = spr;
            //Debug.Log($"Added {spr.name} to spriteID.");
        }
        portraitIDSprite["EMPTY"] = empty;
    }

    void loadAudio()
    {
        foreach(AudioClip audio in rawAudio)
        {
            idSFX[audio.name] = audio;
            //Debug.Log($"Added {audio.name} to Audio.");
        }
        //portraitIDSprite["EMPTY"] = null;
    }

    void loadDialogues()
    {
      foreach(TextAsset rawTxt in rawDialogues)
        {
            Dialogue newDia = DialogueParser.ParseDialogue(rawTxt.ToString());
            idDialogue[newDia.getID()] = newDia;
        }  
    }

    public void resetTallyScore()
    {
        tallyScore = 0;
    }

    //Returns if the player is elligible for the good ending.
    public bool hasGoodEnding() { return tallyScore > goodEndingMinTallyScore; }
}
