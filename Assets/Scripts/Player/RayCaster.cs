using Unity.VisualScripting;
using UnityEngine;

public class RayCaster : MonoBehaviour
{
    [Header("Gun Settings")]
    public float shootRange;
    public int gunDamage;

    [Header("Interact Settings")]
    public float interactRange;
    public GameObject interactPromptDoor;

    // gun animator reference add
    [Header("References")]
    public AudioSource gunshotSFX;
    public Animator gunAnimator;
    public ParticleSystem gunShootParticles;

    void Start()
    {
        
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Debug.Log("PEW PEW");
            CastRay(shootRange, "shoot");
            gunshotSFX.Play();
            gunShootParticles.Play();
            gunAnimator.Play("recoil");
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            CastRay(interactRange, "interact");
        }
    }

        private void FixedUpdate()
         {
            //UpdateDoorPrompt();
         }

        private void UpdateDoorPrompt()
        {
            Ray ray = new Ray(transform.position, transform.forward);
            
            if (Physics.Raycast(ray, out RaycastHit hit, interactRange))
            {
                bool isDoor = hit.collider.CompareTag("door");
                interactPromptDoor.SetActive(isDoor);
            }
            else
            {
                interactPromptDoor.SetActive(false);
            }
        }
    

    void CastRay(float range, string action)

    {
        RaycastHit hit;
        Vector3 direction = transform.forward;

        Debug.DrawRay(transform.position, direction * range, Color.red, 3);

        if (Physics.Raycast(transform.position, direction, out hit, range))
        {
            if (action == "shoot")
            {
                if (hit.transform.gameObject.CompareTag("enemy"))
                {
                    hit.transform.gameObject.GetComponent<EnemyHealth>().TakeDamage(gunDamage);
                }
            }
            else if (action == "interact")
            {
                if(hit.transform.gameObject.CompareTag("door"))
                {
                    Destroy(hit.transform.gameObject);
                }
            }
        }
    }
}
