using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EndingPool : MonoBehaviour
{
    [SerializeField] private float inPoolWaitAlarm = 1f;
    private bool playerInPool = false;
    private float currentPoolAlarm = 0f;
    PlayerController playerController;
    public UnityEvent poolAlarm;
    // Start is called before the first frame update
    void Start()
    {
        currentPoolAlarm = inPoolWaitAlarm;
    }

    // Update is called once per frame
    void Update()
    {
        if (playerInPool && playerController != null)
        {

            currentPoolAlarm -= Time.deltaTime;
            if(currentPoolAlarm <= 0)
            {
                poolAlarm?.Invoke();
                Destroy(this.gameObject);
            }
        }
        else
        {
            currentPoolAlarm = inPoolWaitAlarm;
        }

        //Debug.Log($"Current pool alarm {currentPoolAlarm}");
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<PlayerController>(out PlayerController player))
        {
            playerController = player;
            playerInPool = true;
            player.canJump = false;
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent<PlayerController>(out PlayerController player))
        {
            playerInPool = false;
            player.canJump = true;
        }
    }
}
