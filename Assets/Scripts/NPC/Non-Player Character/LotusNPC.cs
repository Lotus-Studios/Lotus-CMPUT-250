using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

public class LotusNPC : MonoBehaviour
{
    private GameObject player = null;

    [SerializeField] private PlayerDrowning playerDrowning;
    [SerializeField] private Collider forcedDialogueCollider;
    [SerializeField] private SpriteRenderer sprite;
    public bool doneFirstDialogue = false;

    private Color CLEAR = new Color(1, 1, 1, 0);

    private Color defaultColor;
    [SerializeField] private TextAsset firstDialogue;
    [SerializeField] private TextAsset tallyThresholdDialogue;

    [SerializeField] private int tallyThresholdValue = 0;

    [SerializeField] private List<string> BarkList;

    [SerializeField] private Vector3 barkOffset = new Vector3(0, 1.25f, -0.25f);
    private int barkIndex = -1;
    private bool saidBarkThisLife = true;
    [SerializeField] RisingWater water;
    private LotusGuruFloatingDummy dummy;
    [SerializeField] private GameObject dummyPrefab;
    [SerializeField] private bool hasDummy = true;

    [SerializeField] private bool FocusPlayer = false;
    [SerializeField] private float FocusPlayerVerticalOffset = -2.5f;

    public UnityEvent finishedFirstDialogue;
    // Start is called before the first frame update
    void Start()
    {
        //Setting up dummy
        if (hasDummy)
        {
            dummy = Instantiate(dummyPrefab, transform).GetComponent<LotusGuruFloatingDummy>();
            dummy.water = water;
            dummy.setResetTransform(transform);
        }
        

        defaultColor = sprite.color;
        //Getting reference to player.
        foreach(GameObject pl in GameObject.FindGameObjectsWithTag("Player"))
        {
            if(pl.GetComponent<PlayerController>() != null)
            {
                player = pl;
            }
        }
        
        
        if(player == null)
        {
            Debug.Log("NPC unable to find reference to player.");
        }
        hide();
        playerDrowning.playerDied.AddListener(setNewDeathBark);
    }
    void Update()
    {
        if (!saidBarkThisLife && (Vector3.Distance(player.transform.position, transform.position) < 4))
        {
            afterDeathBark();
        }
    }
    private void afterDeathBark()
    {
        saidBarkThisLife = true;
        if (BarkList == null || barkIndex < 0 || barkIndex >= BarkList.Count) return;
        BarkSystem.Instance.bark(gameObject, BarkList[barkIndex], 6, barkOffset);
    }

    private void setNewDeathBark()
    {
        //Dont change barks if dying before hearing the first dielaogue
        if (!doneFirstDialogue || BarkList == null || BarkList.Count == 0) return;

        saidBarkThisLife = false;
        if (barkIndex < BarkList.Count - 1)
        {
            barkIndex++;
        }
    }
    public void doFirstDialogue()
    {
        if(doneFirstDialogue) return;

        OrbitCamera cam = GameObject.FindGameObjectWithTag("MainCamera").GetComponent<OrbitCamera>();
        Transform tempDialogueTarget = null;

        if (FocusPlayer && player != null)
        {
            GameObject targetObj = new GameObject("PlayerDialogueTarget");
            targetObj.transform.SetParent(player.transform, false);
            targetObj.transform.localPosition = new Vector3(0f, FocusPlayerVerticalOffset, 0f);
            tempDialogueTarget = targetObj.transform;
            cam.SetDialogueTarget(tempDialogueTarget);
        }
        else
        {
            cam.SetDialogueTarget(transform);
        }

        PlayerController playerController = player.GetComponent<PlayerController>();
        
        if (playerController != null)
        {
            playerController.canMove = false;
        }

        if(DialogueSystem.Instance.getTallyScore() >= tallyThresholdValue && tallyThresholdValue != 0)
        {
            DialogueSystem.Instance.startDialogue(tallyThresholdDialogue.ToString());
        }
        else
        {
            DialogueSystem.Instance.startDialogue(firstDialogue.ToString());
        }

        if (AudioLayering.Instance != null) 
        {
            // Mute environment volume (push blocks)
            StartCoroutine(AudioLayering.Instance.SetEnvironmentVolume(0));
        }
        
        doneFirstDialogue = true;
        Debug.Log($"[LotusNPC] doFirstDialogue fired on {gameObject.name}");

        //Manage re enabling player movement
        void reenablePlayerMovementAndInvokeEnd()
        {
            if (tempDialogueTarget != null) Destroy(tempDialogueTarget.gameObject);
            playerController.canMove = true;
            finishedFirstDialogue.Invoke();
            DialogueSystem.Instance.dialogueFinished.RemoveListener(reenablePlayerMovementAndInvokeEnd);
        }

        DialogueSystem.Instance.dialogueFinished.AddListener(reenablePlayerMovementAndInvokeEnd);
    }

    void hide()
    {
        defaultColor = sprite.color;
        sprite.color = CLEAR;
    }

    void show()
    {
        sprite.color = defaultColor;
    }

    public void resetDoneFirstDialogue()
    {
        doneFirstDialogue = false;
    }

    public void ResetForNewRun()
    {
        doneFirstDialogue = false;
        if (forcedDialogueCollider != null) forcedDialogueCollider.enabled = true;
        Debug.Log($"[LotusNPC] ResetForNewRun called on {gameObject.name}");
        barkIndex = -1;
        saidBarkThisLife = true;
        hide();
        if (dummy != null)
        {
            dummy.ResetMe();
        }
    }
    public LotusGuruFloatingDummy getDummy()
    {
        return dummy;
    }
}
