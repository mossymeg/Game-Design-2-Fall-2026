using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ThrowBomb : MonoBehaviour
{
    public float throwForce;
    public float throwDelay;

    public GameObject bomb;
    public GameObject bombSpawn;

    private bool canThrow = true;


    void Update()
    {
        if (Input.GetMouseButtonDown(0) && canThrow)
        {
            Throw();
        }
    }

    void Throw()
    {
        GameObject bombClone = Instantiate(bomb, bombSpawn.transform.position, Quaternion.identity);
        Rigidbody boomRB = bombClone.GetComponent<Rigidbody>();
        boomRB.AddForce(bombSpawn.transform.forward * throwForce, ForceMode.Impulse);

        canThrow = false;
        StartCoroutine(ThrowCooldown());
    }

    IEnumerator ThrowCooldown()
    {
        yield return new WaitForSeconds(throwDelay);
        canThrow = true;
    }
}
