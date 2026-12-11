using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SplashEffect : MonoBehaviour
{
    [SerializeField] Animation anim;
    [SerializeField] RisingWater water;

    [SerializeField] Transform splashPos;

    void Update()
    {
        transform.position = new Vector3(splashPos.position.x, water.transform.position.y, splashPos.position.z);
    }

    public void splash()
    {
        Debug.Log("splash!!!");
        anim.Play("Splash");
    }
}
