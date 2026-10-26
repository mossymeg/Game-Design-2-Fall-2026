using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoomScript : MonoBehaviour
{
    public float explosionRadius = 5;
    public float explosionForce = 15;
    public float bombLife = 8;
    public int bombDamage = 40;

    public float rollTime;

    //reference for bomb explosion particles
    public ParticleSystem bombExplode;

    public GameObject GFX;

    void Start()
    {
        Destroy(gameObject, bombLife);
    }

    void OnCollisionEnter(Collision other)
    {
        if (!other.gameObject.CompareTag("IgnoreBomb"))
        {
            StartCoroutine(BoomDelay());
        }
    }

    IEnumerator BoomDelay()
    {
        yield return new WaitForSeconds(rollTime);
        var surroundingObjects = Physics.OverlapSphere(transform.position, explosionRadius);

        foreach (var obj in surroundingObjects)
        {
            if (obj.CompareTag("NormalExplosion"))
            {
                var rb = obj.GetComponent<Rigidbody>();
                if (rb == null) continue;
                rb.AddExplosionForce(explosionForce * 100, transform.position, explosionRadius);
            }

            else if (obj.CompareTag("AntiGravityExplosion"))
            {
                var rb = obj.GetComponent<Rigidbody>();
                rb.useGravity = false;
                rb.linearDamping = 5f;
                rb.AddExplosionForce(explosionForce * 25, transform.position, explosionRadius);
            }

            else if (obj.CompareTag("GetBigger"))
            {
                var rb = obj.GetComponent<Rigidbody>();
                rb.transform.localScale *= 1.5f;
                rb.AddExplosionForce(explosionForce * 50, transform.position, explosionRadius);
            }

            else if (obj.CompareTag("GetBiggerAntiGravity"))
            {
                var rb = obj.GetComponent<Rigidbody>();
                rb.transform.localScale *= 1.5f;
                rb.useGravity = false;
                rb.linearDamping = 5f;
                rb.AddExplosionForce(explosionForce * 25, transform.position, explosionRadius);
            }

            else if (obj.CompareTag("enemy"))
            {
                obj.GetComponent<EnemyHealth>().TakeDamage(bombDamage);
            }
        }


        Rigidbody thisRB = gameObject.GetComponent<Rigidbody>();
        bombExplode.Play();
        thisRB.freezeRotation = true;
        thisRB.constraints = RigidbodyConstraints.FreezePosition;

        GFX.SetActive(false);

        Destroy(gameObject, 0.5f);

    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}
