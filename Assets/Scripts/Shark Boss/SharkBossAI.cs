using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.UI;

// One attack's settings. Each attack has its own damage, timing and cooldown.
[System.Serializable]
public class BossAttack
{
    public string animationState = "Slash Attack"; // exact state name in the Animator
    public int damage = 20;
    public float hitDelay = 0.5f;   // seconds into the animation when the hit lands
    public float duration = 1.2f;   // total time the shark is busy with this attack (use the clip length)
    public float cooldown = 2f;     // minimum time before this attack can be used again
    [Range(0f, 1f)] public float weight = 0.5f; // how often it's picked among the close-range attacks

    [HideInInspector] public float nextUseTime;
}

// Self-contained AI for the shark boss. Do NOT put NavAIBrain or EnemyAttack on the shark.
// Plays animations directly by state name (CrossFade), so the Animator needs NO transitions or parameters.
// Reuses: NavMeshAgent, EnemyHealth (boss health, bark damage) and PlayerHealthManager (damage to the player).
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(EnemyHealth))]
public class SharkBossAI : MonoBehaviour
{
    private enum State { Dormant, Spawning, Fighting, Dead }

    [Header("Boss Health Bar")]
    public GameObject bossSlider;
    public Slider healthSlider;

    [Header("Fight Start")]
    public string fightAreaTag = "boss area fight";
    public Collider fightAreaCollider;     // optional: only THIS collider starts the fight (leave empty to use the tag)
    public bool hideUntilFight = true;     // shark is invisible and harmless until the fight starts
    public float spawnDuration = 3f;       // length of the Spawn animation

    [Header("Movement")]
    public float walkSpeed = 3.5f;
    public float runSpeed = 9f;
    public float runDistance = 12f;        // runs when the player is farther than this, walks when closer

    [Header("Ranges")]
    public float closeRange = 3f;          // within: slash / punch / pounce.  beyond: projectile
    public float projectileMaxRange = 30f;
    public float hitRangePadding = 1f;     // player can step back this far and still get hit by a melee attack

    [Header("Close-range attacks (picked randomly by weight)")]
    public BossAttack slash = new BossAttack { animationState = "Slash Attack", damage = 20, hitDelay = 0.5f, duration = 1.2f, cooldown = 2f, weight = 0.5f };
    public BossAttack punch = new BossAttack { animationState = "Punch Attack", damage = 15, hitDelay = 0.4f, duration = 1.0f, cooldown = 3f, weight = 0.25f };
    public BossAttack pounce = new BossAttack { animationState = "Pounce Attack In Place", damage = 30, hitDelay = 0.7f, duration = 1.6f, cooldown = 6f, weight = 0.25f };

    [Header("Ranged attack (player farther than Close Range)")]
    public BossAttack projectile = new BossAttack { animationState = "Projectile Attack", damage = 15, hitDelay = 0.8f, duration = 1.6f, cooldown = 6f };
    public GameObject projectilePrefab;
    public Transform projectileSpawnPoint; // e.g. an empty object at the shark's mouth/hand
    public float projectileSpeed = 18f;
    public float projectileAimHeight = 1f; // aims this far above the player's feet

    [Header("Attack pacing")]
    public float attackPause = 0.8f;       // rest after any attack before the next one

    [Header("Turning")]
    public float turnAngleThreshold = 70f; // beyond this angle it plays Turn Left / Turn Right
    public float turnDuration = 0.8f;      // length of the turn animation
    public float attackFacingAngle = 25f;  // must be facing the player within this angle to attack
    public float turnSpeed = 240f;         // degrees/sec for small facing adjustments

    [Header("Reactions")]
    public float hitReactCooldown = 1.5f;  // flinch at most this often (stops bark-spam from locking it)
    public float hitStunDuration = 0.6f;   // how long the shark pauses while flinching (use the Take Damage clip length)
    public float deathDestroyDelay = 8f;   // seconds before the body is removed (0 = never)

    [Header("Animation (exact state names from your Animator Controller)")]
    public Animator animator;              // auto-found on children if empty
    public string idleState = "Idle";
    public string walkState = "Walk Forward In Place";
    public string runState = "Run Forward In Place";
    public string spawnState = "Spawn";
    public string turnLeftState = "Turn Left";
    public string turnRightState = "Turn Right";
    public string takeDamageState = "Take Damage";
    public string dieState = "Die";
    public float crossFadeTime = 0.15f;    // blend time between animations (seconds)
    public float idleSpeedThreshold = 0.2f;// below this speed the shark plays Idle

    [Header("Events")]
    public UnityEvent onFightStart;        // e.g. close doors, start music
    public UnityEvent onBossDefeated;      // e.g. open doors, show victory

    [Header("Boss Music")]
    public AudioSource bossMusicSource;
    public AudioClip bossMusicClip;
    [Range(0f, 1f)]
    public float bossMusicVolume = 0.7f;

    [Header("Debug")]
    public bool debugLogs = false;

    private NavMeshAgent agent;
    private EnemyHealth health;
    private Transform target;
    private PlayerHealthManager playerHealth;
    private Renderer[] renderers;

    private State state = State.Dormant;
    private bool isAttacking;
    private bool isTurning;
    private float nextAttackTime;
    private float stunUntil;
    private float lastHitReactTime = -999f;
    private bool warnedNoProjectile;
    private string currentState = "";      // the animation state we last asked for

    // -------------------------
    // SETUP
    // -------------------------

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<EnemyHealth>();

        if (bossSlider != null)
            bossSlider.SetActive(false);

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator != null)
            animator.applyRootMotion = false; // the NavMeshAgent moves the shark, not the animation

        ValidateAnimationStates();

        // The fight-area tag must exist in Project Settings > Tags and Layers
        try
        {
            gameObject.CompareTag(fightAreaTag);
        }
        catch (UnityException)
        {
            Debug.LogError($"[SharkBossAI] {name}: the tag '{fightAreaTag}' doesn't exist. Add it under Project Settings > Tags and Layers.", this);
            enabled = false;
            return;
        }

        ThirdPersonController player = FindFirstObjectByType<ThirdPersonController>();
        if (player == null)
        {
            Debug.LogError($"[SharkBossAI] {name}: no ThirdPersonController found in the scene.", this);
            enabled = false;
            return;
        }

        target = player.transform;

        playerHealth = FindFirstObjectByType<PlayerHealthManager>();
        if (playerHealth == null)
            Debug.LogWarning($"[SharkBossAI] {name}: no PlayerHealthManager found, the shark can't damage the player.", this);

        // Snap onto the NavMesh if we started slightly off it
        if (!agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }
            else
            {
                Debug.LogError($"[SharkBossAI] {name} is not near any NavMesh. Bake one or move the shark onto it.", this);
                enabled = false;
                return;
            }
        }

        agent.stoppingDistance = Mathf.Max(0.1f, closeRange - 0.5f);

        // Boss health: keep the body around so the Die animation can play, and stay invulnerable until the fight starts
        health.destroyOnDeath = false;
        health.invulnerable = true;
        health.OnDamaged += HandleDamaged;
        health.OnDied += HandleDied;

        renderers = GetComponentsInChildren<Renderer>(true);
        if (hideUntilFight)
            SetVisible(false);
    }

    void OnDestroy()
    {
        if (health != null)
        {
            health.OnDamaged -= HandleDamaged;
            health.OnDied -= HandleDied;
        }
    }

    // Warns about any state name that doesn't exist in the Animator, so typos are easy to spot
    void ValidateAnimationStates()
    {
        if (animator == null)
        {
            Debug.LogWarning($"[SharkBossAI] {name}: no Animator found. The shark will work but won't animate.", this);
            return;
        }

        string[] names =
        {
            idleState, walkState, runState, spawnState, turnLeftState, turnRightState,
            takeDamageState, dieState,
            slash.animationState, punch.animationState, pounce.animationState, projectile.animationState
        };

        foreach (string stateName in names)
        {
            if (!animator.HasState(0, Animator.StringToHash(stateName)))
            {
                Debug.LogWarning($"[SharkBossAI] {name}: the Animator has no state named '{stateName}' on layer 0. Check the spelling in the Animator window.", this);
            }
        }
    }

    // -------------------------
    // MAIN LOOP
    // -------------------------

    void Update()
    {
        if (target == null)
            return;

        if (state == State.Dormant)
        {
            if (PlayerInFightArea())
                StartFight();
        }
        else if (state == State.Fighting)
        {
            // Idle / walk / run follow the shark's actual speed, but never override an attack, turn or flinch
            if (!isAttacking && !isTurning && Time.time >= stunUntil)
                UpdateLocomotionAnimation();

            FightUpdate();
        }
    }

    void FightUpdate()
    {
        if (!agent.isOnNavMesh || isTurning)
            return;

        if (isAttacking)
        {
            FaceTarget();
            return;
        }

        if (Time.time < stunUntil)
        {
            agent.ResetPath();
            return;
        }

        float distance = FlatDistanceToTarget();
        float signedAngle = SignedAngleToTarget();
        float absAngle = Mathf.Abs(signedAngle);

        bool inClose = distance <= closeRange;
        bool wantsToShoot = !inClose
                            && distance <= projectileMaxRange
                            && Time.time >= projectile.nextUseTime;

        if (inClose || wantsToShoot)
        {
            // Stand still, line up with the player, then attack
            agent.ResetPath();

            if (absAngle > turnAngleThreshold)
            {
                StartCoroutine(TurnRoutine(signedAngle));
                return;
            }

            FaceTarget();

            if (absAngle <= attackFacingAngle && Time.time >= nextAttackTime)
            {
                BossAttack chosen = inClose ? PickCloseAttack() : projectile;

                if (chosen != null)
                    StartCoroutine(AttackRoutine(chosen, !inClose));
            }
        }
        else
        {
            Chase(distance);
        }
    }

    // -------------------------
    // ANIMATION
    // -------------------------

    // Plays an animation state by name. Calling it again for the same state restarts it.
    void PlayState(string stateName)
    {
        if (animator == null || string.IsNullOrEmpty(stateName))
            return;

        animator.CrossFadeInFixedTime(stateName, crossFadeTime);
        currentState = stateName;
    }

    // Picks Idle / Walk / Run from the agent's speed (no blend tree needed)
    void UpdateLocomotionAnimation()
    {
        float speed = agent.isOnNavMesh ? agent.velocity.magnitude : 0f;

        string desired;
        if (speed < idleSpeedThreshold)
            desired = idleState;
        else if (speed > (walkSpeed + runSpeed) * 0.5f)
            desired = runState;
        else
            desired = walkState;

        if (desired != currentState)
            PlayState(desired);
    }

    // -------------------------
    // FIGHT START
    // -------------------------

    public void StartFight()
    {
        if (state != State.Dormant)
            return;

        StartCoroutine(SpawnRoutine());
    }

    IEnumerator SpawnRoutine()
    {
        state = State.Spawning;

        if (debugLogs) Debug.Log($"[SharkBossAI] {name}: fight started.", this);

        SetVisible(true);
        if (bossSlider != null)
            bossSlider.SetActive(true);
        UpdateBossHealthBar();

        PlayBossMusic();
        PlayState(spawnState);
        onFightStart?.Invoke();

        yield return new WaitForSeconds(spawnDuration);

        health.invulnerable = false;
        currentState = ""; // lets idle/walk/run take over again
        state = State.Fighting;
    }

    void PlayBossMusic()
    {
        if (bossMusicSource == null || bossMusicClip == null)
            return;

        bossMusicSource.clip = bossMusicClip;
        bossMusicSource.volume = bossMusicVolume;
        bossMusicSource.loop = true;
        bossMusicSource.Play();
    }

    void StopBossMusic()
    {
        if (bossMusicSource != null)
            bossMusicSource.Stop();
    }

    // True while the player overlaps the boss fight area
    bool PlayerInFightArea()
    {
        Vector3 center = target.position;
        float radius = 0.5f;

        CharacterController cc = target.GetComponent<CharacterController>();
        if (cc != null)
        {
            center = target.TransformPoint(cc.center);
            radius = cc.radius;
        }

        Collider[] hits = Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Collide);

        foreach (Collider col in hits)
        {
            if (fightAreaCollider != null)
            {
                if (col == fightAreaCollider) return true;
            }
            else if (col.CompareTag(fightAreaTag))
            {
                return true;
            }
        }

        return false;
    }

    // -------------------------
    // MOVEMENT
    // -------------------------

    void Chase(float distance)
    {
        agent.speed = distance > runDistance ? runSpeed : walkSpeed;
        agent.SetDestination(target.position);
    }

    IEnumerator TurnRoutine(float signedAngle)
    {
        isTurning = true;
        PlayState(signedAngle > 0f ? turnRightState : turnLeftState);

        float rate = Mathf.Abs(signedAngle) / Mathf.Max(0.1f, turnDuration);
        float elapsed = 0f;

        while (elapsed < turnDuration && target != null)
        {
            Vector3 dir = target.position - transform.position;
            dir.y = 0f;

            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    Quaternion.LookRotation(dir),
                    rate * Time.deltaTime
                );
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        isTurning = false;
        currentState = ""; // back to idle/walk/run
    }

    // -------------------------
    // ATTACKS
    // -------------------------

    BossAttack PickCloseAttack()
    {
        BossAttack[] options = { slash, punch, pounce };

        float total = 0f;
        foreach (BossAttack a in options)
        {
            if (Time.time >= a.nextUseTime)
                total += a.weight;
        }

        if (total <= 0f)
            return null; // everything on cooldown: wait

        float roll = Random.value * total;
        BossAttack lastAvailable = null;

        foreach (BossAttack a in options)
        {
            if (Time.time < a.nextUseTime)
                continue;

            lastAvailable = a;
            roll -= a.weight;

            if (roll <= 0f)
                return a;
        }

        return lastAvailable;
    }

    IEnumerator AttackRoutine(BossAttack attack, bool ranged)
    {
        isAttacking = true;
        attack.nextUseTime = Time.time + attack.cooldown;
        nextAttackTime = Time.time + attack.duration + attackPause;

        agent.ResetPath();
        PlayState(attack.animationState);

        if (debugLogs) Debug.Log($"[SharkBossAI] {name}: {attack.animationState} ({(ranged ? "ranged" : "close")}).", this);

        yield return new WaitForSeconds(attack.hitDelay);

        if (ranged)
        {
            FireProjectile(attack);
        }
        else if (playerHealth != null && FlatDistanceToTarget() <= closeRange + hitRangePadding)
        {
            playerHealth.takeDamage(attack.damage);
        }

        yield return new WaitForSeconds(Mathf.Max(0f, attack.duration - attack.hitDelay));

        isAttacking = false;
        currentState = ""; // back to idle/walk/run
    }

    void FireProjectile(BossAttack attack)
    {
        if (projectilePrefab == null)
        {
            if (!warnedNoProjectile)
            {
                warnedNoProjectile = true;
                Debug.LogWarning($"[SharkBossAI] {name}: no Projectile Prefab assigned, so the ranged attack plays its animation but fires nothing.", this);
            }
            return;
        }

        Vector3 origin = projectileSpawnPoint != null
            ? projectileSpawnPoint.position
            : transform.position + Vector3.up * 1.5f + transform.forward;

        Vector3 aimPoint = target.position + Vector3.up * projectileAimHeight;
        Vector3 dir = (aimPoint - origin).normalized;

        GameObject go = Instantiate(projectilePrefab, origin, Quaternion.LookRotation(dir));

        BossProjectile proj = go.GetComponent<BossProjectile>();
        if (proj == null)
            proj = go.AddComponent<BossProjectile>();

        proj.Launch(dir, projectileSpeed, attack.damage, playerHealth, transform);
    }

    // -------------------------
    // REACTIONS
    // -------------------------


    void HandleDamaged(int damage)
    {
        UpdateBossHealthBar();

        if (state != State.Fighting)
            return;

        if (Time.time < lastHitReactTime + hitReactCooldown)
            return;

        lastHitReactTime = Time.time;

        // Interrupt current actions.
        StopAllCoroutines();

        isAttacking = false;
        isTurning = false;

        // Stop the NavMeshAgent.
        if (agent != null && agent.isOnNavMesh)
            agent.ResetPath();

        // Apply stun.
        stunUntil = Time.time + hitStunDuration;

        // Force the damage animation.
        currentState = "";
        PlayState(takeDamageState);

        if (debugLogs)
            Debug.Log("[SharkBossAI] Playing Take Damage animation!", this);
    }


    void HandleDied()
    {
        state = State.Dead;
        if (bossSlider != null)
            bossSlider.SetActive(false);
        StopBossMusic();

        StopAllCoroutines();
        isAttacking = false;
        isTurning = false;

        if (agent != null && agent.isOnNavMesh)
            agent.ResetPath();

        // Die has no way out in the Animator, so it plays once and holds the final pose
        PlayState(dieState);

        if (debugLogs) Debug.Log($"[SharkBossAI] {name}: defeated.", this);

        onBossDefeated?.Invoke();

        if (deathDestroyDelay > 0f)
            Destroy(gameObject, deathDestroyDelay);
    }

    void UpdateBossHealthBar()
    {
        if (healthSlider == null || health == null) return;

        healthSlider.maxValue = health.maxHealth;
        healthSlider.value = health.currentHealth;
    }

    // -------------------------
    // HELPERS
    // -------------------------

    void SetVisible(bool visible)
    {
        if (renderers == null)
            return;

        foreach (Renderer r in renderers)
        {
            if (r != null)
                r.enabled = visible;
        }
    }

    float FlatDistanceToTarget()
    {
        Vector3 offset = target.position - transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }

    float SignedAngleToTarget()
    {
        Vector3 dir = target.position - transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.001f)
            return 0f;

        return Vector3.SignedAngle(transform.forward, dir, Vector3.up);
    }

    void FaceTarget()
    {
        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            Quaternion.LookRotation(direction),
            turnSpeed * Time.deltaTime
        );
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, closeRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, runDistance);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, projectileMaxRange);
    }
}