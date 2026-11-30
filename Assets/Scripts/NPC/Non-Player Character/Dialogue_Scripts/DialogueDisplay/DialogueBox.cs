using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
//using UnityEngine.UI;

namespace Narrative
{
    /// <summary>
    /// A component class for the dialogue textbox display.
    /// </summary>
    public class DialogueBox : MonoBehaviour
    {
        //Event Callbacks
        public UnityEvent onAdvance;

        //Sub-object references
        [SerializeField] private TextMeshProUGUI textLabel;
        [SerializeField] private TextMeshProUGUI nameLabel;
        [SerializeField] private AdvanceArrow advanceArrow;
        [SerializeField] private Animator animator;
        [SerializeField] private GameObject lotusLabel;
        [SerializeField] private GameObject seedlinLabel;
        [SerializeField] private Sprite textboxLeft;
        [SerializeField] private Sprite textboxRight;

        //Object properties
        public float charactersPerSecond = 45.0f;//how many characters are displayed per second
        private float currentCharacter = 0f; //current position where
        private int textLength = 0;//cached content length

        //State tracking variables and getters, useful for timing
        //serialized so the animator can edit them but shouldn't be modified otherwise
        [SerializeField] [HideInInspector] private bool isOpen = false;
        [SerializeField] [HideInInspector] private bool isActive = false;
        public bool IsOpen { get { return isOpen; } }
        public bool IsActive { get { return isActive; } }

        // Start is called before the first frame update
        private void Start()
        {
            //Connect onAdvance event to hide the advancearrow object on invoke
            onAdvance.AddListener(() => advanceArrow.SetVisible(false));
            lotusLabel.SetActive(false);
            seedlinLabel.SetActive(false);
        }

        // Update is called once per frame
        void Update()
        {
            if (isOpen)
            {
                //Update state
                CheckInput();
                UpdateText();
            }
            //Debug.Log($"Current title {nameLabel.text}");
        }

        /// <summary>
        /// Checks player input during frame update
        /// </summary>
        private void CheckInput()
        {
            //Input for advancing textbox
            if (Input.GetKeyDown(KeyCode.E) && currentCharacter != 0) //Removing currentCharacter != 0 will make it so that the text skips to end immediately (due to GetKeyDown being still true after changing to new line)
            {
                if (isEndOfText())
                {
                    AdvanceLine();
                }
                else
                {
                    currentCharacter = textLength;
                    UpdateText(true);
                }
            }
        }

        /// <summary>
        /// Advances per character text.
        /// </summary>
        private void UpdateText(bool forceUpdate = false)
        {
            if (currentCharacter < textLength || forceUpdate) //force update if we need to skip to end of line but still trigger a refresh for the label
            {
                //Advance visible characters
                currentCharacter += Time.deltaTime * charactersPerSecond;
                textLabel.maxVisibleCharacters = Mathf.FloorToInt(currentCharacter);

                if (isEndOfText())
                {
                    advanceArrow.SetVisible(true);
                }
            }
        }

        /// <summary>
        /// Opens the textbox with playing the open animation
        /// </summary>
        public void OpenTextbox()
        {
            Debug.Log("Opening textbox.");
            animator.SetBool("isOpen", true);
            advanceArrow.SetVisible(false);
            isActive = true;
            if (AudioController.Instance != null) {
                AudioController.Instance.PlayOpenWoosh();
            }
        }

        public void ClearName()
        {
            textLabel.SetText("");
        }

        /// <summary>
        /// Closes the textbox by playing the close animation
        /// </summary>
        public void CloseTextbox()
        {
            Debug.Log("Closing textbox.");
            animator.SetBool("isOpen", false);
            lotusLabel.SetActive(false);
            seedlinLabel.SetActive(false);
            if (AudioController.Instance != null) {
                AudioController.Instance.PlayCloseWoosh();
            }
        }

        /// <summary>
        /// Sets the line and resets the per character scrolling
        /// </summary>
        /// <param name="sourceText"></param>
        public void SetLine(string sourceText)
        {
            textLabel.SetText(sourceText);

            //Reset scroll
            textLabel.maxVisibleCharacters = 0;
            currentCharacter = 0f;
            textLength = sourceText.Length;
        }

        /// <summary>
        /// Sets the speaker name.
        /// </summary>
        /// <param name="sourceText">The name to be displayed</param>
        public void SetName(string sourceText)
        {
            //Debug.Log($"Updating name to {sourceText}.");
            // if (nameLabel.text != sourceText && nameLabel.text != "")
            // {
            //     //Jostle the textbox when the speaker changes
            //     animator.SetTrigger("jostle");
            // }
            
            if(sourceText.Equals("Seedlin")  || sourceText.Equals("Lotus"))
            {
                //Debug.Log($"Set name {sourceText} inside special cases, running special case.");
                specialSetTextbox(sourceText);
            }

            //Apply text to label
            nameLabel.SetText(sourceText);
        }

        private void specialSetTextbox(string name)
        {
            UnityEngine.UI.Image textboxImage = gameObject.GetComponent<UnityEngine.UI.Image>();
            //Debug.Log("Current Image: ", textboxImage);
            if(name == "Seedlin")
            {
                textboxImage.sprite = textboxLeft;
                lotusLabel.SetActive(false);
                seedlinLabel.SetActive(true);
            }
            else if(name == "Lotus")
            {
                textboxImage.sprite = textboxRight;
                lotusLabel.SetActive(true);
                seedlinLabel.SetActive(false);
            }
        }

        /// <summary>
        /// Checks if the per character scrolling reached the end of the text.
        /// </summary>
        /// <returns></returns>
        public bool isEndOfText()
        {
            return currentCharacter >= textLength;
        }

        /// <summary>
        /// Called when the line advances. Invokes the onAdvance event.
        /// </summary>
        public void AdvanceLine()
        {
            advanceArrow.SetVisible(false);
            onAdvance.Invoke();
        }
    }
}
