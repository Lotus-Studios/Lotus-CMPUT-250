using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SplashEffect : MonoBehaviour
{
    [SerializeField] Animation anim;
    [SerializeField] RisingWater water;

    [SerializeField] Transform splashPos;

    void Start()
    {
        transform.SetParent(null);
    }

    public void splash()
    {
        if (splashPos != null && water != null)
        {
            transform.position = new Vector3(splashPos.position.x, water.transform.position.y, splashPos.position.z);
        }

        Debug.Log("splash!!!");
        anim.Play("Splash");
    }
}
