using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Put this on the barrier wall. The wall starts invisible and walk-through.
// When the boss fight starts it fades in (and becomes solid), and it stays until the boss is defeated.
// Keep the wall object ACTIVE in the scene: this script hides it itself.
public class BossBarrier : MonoBehaviour
{
    [Header("Fade")]
    public float fadeInDuration = 2f;
    public float fadeOutDuration = 2f;

    [Header("Connect to the boss (optional)")]
    public SharkBossAI boss; // fades in when the fight starts, fades out when the boss is defeated

    private class MaterialInfo
    {
        public Material material;
        public string colorProperty;
        public Color baseColor;
    }

    private readonly List<MaterialInfo> materials = new List<MaterialInfo>();
    private Renderer[] renderers;
    private Collider[] colliders;
    private float alpha;            // 0 = invisible, 1 = each material's own alpha
    private bool isUp;              // true while the barrier is up or fading in
    private Coroutine fadeRoutine;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);

        foreach (Renderer r in renderers)
        {
            // r.materials gives this wall its own material instances, so other objects aren't affected
            foreach (Material m in r.materials)
            {
                string prop = m.HasProperty("_BaseColor") ? "_BaseColor"
                            : m.HasProperty("_Color") ? "_Color"
                            : null;

                if (prop == null)
                {
                    Debug.LogWarning($"[BossBarrier] {name}: material '{m.name}' has no _BaseColor or _Color property, so it can't fade.", this);
                    continue;
                }

                WarnIfOpaque(m);

                materials.Add(new MaterialInfo
                {
                    material = m,
                    colorProperty = prop,
                    baseColor = m.GetColor(prop)
                });
            }
        }

        // Start hidden and walk-through
        alpha = 0f;
        ApplyAlpha();
        SetRenderers(false);
        SetColliders(false);
    }

    void Start()
    {
        if (boss != null)
        {
            boss.onFightStart.AddListener(FadeIn);
            boss.onBossDefeated.AddListener(FadeOut);
        }
    }

    void OnDestroy()
    {
        if (boss != null)
        {
            boss.onFightStart.RemoveListener(FadeIn);
            boss.onBossDefeated.RemoveListener(FadeOut);
        }

        foreach (MaterialInfo info in materials)
        {
            if (info.material != null)
                Destroy(info.material);
        }
    }

    // Also callable from a UnityEvent in the Inspector if you prefer wiring it by hand
    public void FadeIn()
    {
        if (isUp)
            return;

        isUp = true;
        SetColliders(true);   // solid right away so nobody slips through while it fades in
        SetRenderers(true);
        StartFade(1f, fadeInDuration);
    }

    public void FadeOut()
    {
        if (!isUp)
            return;

        isUp = false;
        SetColliders(false);  // walkable right away
        StartFade(0f, fadeOutDuration);
    }

    void StartFade(float targetAlpha, float duration)
    {
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine = StartCoroutine(FadeRoutine(targetAlpha, duration));
    }

    IEnumerator FadeRoutine(float targetAlpha, float duration)
    {
        float startAlpha = alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
            ApplyAlpha();
            yield return null;
        }

        alpha = targetAlpha;
        ApplyAlpha();

        if (targetAlpha <= 0f)
            SetRenderers(false);

        fadeRoutine = null;
    }

    void ApplyAlpha()
    {
        foreach (MaterialInfo info in materials)
        {
            if (info.material == null)
                continue;

            Color c = info.baseColor;
            c.a = info.baseColor.a * alpha;
            info.material.SetColor(info.colorProperty, c);
        }
    }

    void SetRenderers(bool visible)
    {
        foreach (Renderer r in renderers)
        {
            if (r != null)
                r.enabled = visible;
        }
    }

    void SetColliders(bool solid)
    {
        foreach (Collider c in colliders)
        {
            if (c != null)
                c.enabled = solid;
        }
    }

    // Fading only works if the material is set to a transparent mode
    void WarnIfOpaque(Material m)
    {
        bool opaque = false;

        if (m.HasProperty("_Surface"))          // URP: 0 = Opaque, 1 = Transparent
            opaque = m.GetFloat("_Surface") < 0.5f;
        else if (m.HasProperty("_Mode"))        // Built-in Standard: 0 Opaque, 1 Cutout, 2 Fade, 3 Transparent
            opaque = m.GetFloat("_Mode") < 1.5f;

        if (opaque)
        {
            Debug.LogWarning($"[BossBarrier] {name}: material '{m.name}' is Opaque, so it won't fade. Set Surface Type to Transparent (URP) or Rendering Mode to Fade (Built-in).", this);
        }
    }
}