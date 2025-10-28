using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Robust HDRP-ready logo animation script with jet flyby animation.
/// Handles missing parts gracefully and adds optional cinematic camera + light effects.
/// </summary>
public class LogoHDRPAnimator : MonoBehaviour
{
    [Header("Optional Logo Mesh References")]
    public Transform letterH;
    public Transform letterA;
    public Transform exclamation;
    public Transform tagline;
    public Transform kidsSpot;   // Green oval
    public Transform kidsText;   // White "KIDS" text

    [Header("Jet Animation Settings")]
    public JetController jetController;
    public bool enableJetAnimation = true;
    public List<Transform> jetWaypoints = new List<Transform>();

    [Header("BounceIn Animation Settings")]
    public Vector3 bounceStartOffset = new Vector3(0, 10.5f, 0);
    public Vector3 bounceEndOffset = Vector3.zero;
    public float bounceAmplitude = 0.7f;
    public float bounceSpeed = 4f;
    public float delayBetween = 0.25f;
    
    [Header("Stretch & Squash Settings")]
    public float stretchIntensity = 0.3f;
    public float squashIntensity = 0.2f;
    public AnimationCurve stretchCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("SlideIn Animation Settings")]
    public Vector3 slideStartOffset = new Vector3(0, -2f, 0);
    public Vector3 slideEndOffset = Vector3.zero;

    [Header("Fade Settings")]
    public bool enableFadeIn = true;
    public float fadeInDuration = 0.5f;

    [Header("Lighting FX (optional)")]
    public Light rimLight;
    public AnimationCurve lightPulse = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Cinematic FX (optional)")]
    public bool enableCinematicFX = true;
    public Camera mainCamera;
    public float cameraPushDistance = 0.4f;
    public float cameraPushSpeed = 3f;
    public Light flashLight;
    public float flashIntensity = 10000f;
    public float flashDuration = 0.2f;

    // Store original positions and materials
    private Vector3[] originalPositions;
    private Vector3[] originalScales;
    private Material[] originalMaterials;
    private Material[] instanceMaterials;

    void Start()
    {
        StoreOriginalData();
        StartCoroutine(PlaySequence());
    }

    void StoreOriginalData()
    {
        // Store original positions and scales for all transforms
        Transform[] allTransforms = { letterH, letterA, exclamation, tagline, kidsSpot, kidsText };
        originalPositions = new Vector3[allTransforms.Length];
        originalScales = new Vector3[allTransforms.Length];
        
        for (int i = 0; i < allTransforms.Length; i++)
        {
            if (allTransforms[i] != null)
            {
                originalPositions[i] = allTransforms[i].localPosition;
                originalScales[i] = allTransforms[i].localScale;
            }
        }

        // Create material instances for fade effects
        CreateMaterialInstances();
    }

    void CreateMaterialInstances()
    {
        Transform[] allTransforms = { letterH, letterA, exclamation, tagline, kidsSpot, kidsText };
        originalMaterials = new Material[allTransforms.Length];
        instanceMaterials = new Material[allTransforms.Length];

        for (int i = 0; i < allTransforms.Length; i++)
        {
            if (allTransforms[i] != null)
            {
                Renderer rend = allTransforms[i].GetComponent<Renderer>();
                if (rend != null)
                {
                    originalMaterials[i] = rend.material;
                    instanceMaterials[i] = new Material(originalMaterials[i]);
                    rend.material = instanceMaterials[i];
                }
            }
        }
    }

    IEnumerator PlaySequence()
    {
        // --- Initialize positions safely ---
        if (letterH) letterH.localPosition = originalPositions[0] + bounceStartOffset;
        if (letterA) letterA.localPosition = originalPositions[1] + bounceStartOffset;
        if (exclamation) exclamation.localPosition = originalPositions[2] + bounceStartOffset;
        if (tagline) tagline.localPosition = originalPositions[3] + slideStartOffset;
        if (kidsSpot) kidsSpot.localScale = Vector3.zero;
        if (kidsText) kidsText.localScale = Vector3.zero;

        // Set initial alpha to 0 for fade-in
        if (enableFadeIn)
        {
            SetAlphaForAll(0f);
        }

        // --- Sequence ---
        if (letterH) yield return BounceIn(letterH, 0, true);
        yield return new WaitForSeconds(delayBetween);



        if (letterA) yield return BounceIn(letterA, 1);
        yield return new WaitForSeconds(delayBetween);

        if (exclamation) yield return BounceIn(exclamation, 2);
        yield return new WaitForSeconds(0.5f);

        if (tagline) yield return SlideIn(tagline, 3);
        yield return new WaitForSeconds(0.3f);
        


        if (kidsSpot || kidsText)
            yield return AnimateKidsSpotAndText();
        
        // --- Jet Flyby after first letter ---
        if (enableJetAnimation && jetController != null && jetWaypoints.Count > 1)
        {
            yield return jetController.FlyAlongPath(jetWaypoints);
        }

    }

    IEnumerator BounceIn(Transform target, int materialIndex, bool pulse = false)
    {
        if (!target) yield break;

        Vector3 start = originalPositions[materialIndex] + bounceStartOffset;
        Vector3 end = originalPositions[materialIndex] + bounceEndOffset;
        Vector3 originalScale = originalScales[materialIndex];
        
        if (enableFadeIn)
        {
            SetAlphaForTransform(target, materialIndex, 0f);
        }

        float t = 0;

        while (t < 1f)
        {
            t += Time.deltaTime * bounceSpeed;
            float curve = Mathf.Sin(t * Mathf.PI);
            
            // Position animation with bounce
            target.localPosition = Vector3.Lerp(start, end, t) + Vector3.up * curve * bounceAmplitude * 0.3f;
            
            // Stretch and squash effect based on bounce curve
            float stretchFactor = 1f + (curve * stretchIntensity);
            float squashFactor = 1f - (Mathf.Abs(curve) * squashIntensity * 0.5f);
            
            // Apply stretch in Y direction and squash in X/Z directions during fall
            if (curve > 0) // Falling down - stretch vertically
            {
                target.localScale = new Vector3(
                    originalScale.x * squashFactor,
                    originalScale.y * stretchFactor,
                    originalScale.z * squashFactor
                );
            }
            else // Bouncing up - return to normal
            {
                float returnFactor = Mathf.Lerp(stretchFactor, 1f, Mathf.Abs(curve));
                target.localScale = originalScale * returnFactor;
            }

            // Apply stretch curve for more control
            float stretchCurveValue = stretchCurve.Evaluate(Mathf.Abs(curve));
            Vector3 stretchedScale = Vector3.Lerp(originalScale, target.localScale, stretchCurveValue);
            target.localScale = stretchedScale;

            // Fade in animation
            if (enableFadeIn)
            {
                float fadeProgress = Mathf.Clamp01(t * (bounceSpeed / fadeInDuration));
                SetAlphaForTransform(target, materialIndex, fadeProgress);
            }

            if (pulse && rimLight)
                rimLight.intensity = Mathf.Lerp(3000, 8000, lightPulse.Evaluate(curve));

            yield return null;
        }

        target.localPosition = end;
        target.localScale = originalScale; // Return to original scale
        SetAlphaForTransform(target, materialIndex, 1f);
        
        if (pulse && rimLight) rimLight.intensity = 3000;
    }

    IEnumerator TornadoIn(Transform target, int materialIndex)
    {
        if (!target) yield break;

        // Set initial alpha
        if (enableFadeIn)
        {
            SetAlphaForTransform(target, materialIndex, 0f);
        }

        // Tornado spin + fade parameters
        float duration = 1.2f;
        float spinCount = 5f;
        float t = 0f;

        Vector3 startPos = originalPositions[materialIndex] + bounceStartOffset * 0.5f;
        Vector3 endPos = originalPositions[materialIndex];
        Vector3 originalScale = originalScales[materialIndex];

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float ease = Mathf.SmoothStep(0, 1, t);

            target.localPosition = Vector3.Lerp(startPos, endPos, ease);
            float spinAngle = Mathf.Lerp(spinCount * 360f, 0f, ease);
            target.localRotation = Quaternion.Euler(0f, 0f, spinAngle);

            // Add slight scale variation during tornado spin
            float scaleVariation = Mathf.Sin(ease * Mathf.PI * 2f) * 0.1f;
            target.localScale = originalScale * (1f + scaleVariation);

            if (enableFadeIn)
            {
                SetAlphaForTransform(target, materialIndex, ease);
            }

            yield return null;
        }

        target.localPosition = endPos;
        target.localRotation = Quaternion.identity;
        target.localScale = originalScale;
        SetAlphaForTransform(target, materialIndex, 1f);

        yield return BounceIn(target, materialIndex, false);
    }

    IEnumerator SlideIn(Transform target, int materialIndex)
    {
        if (!target) yield break;

        Vector3 start = originalPositions[materialIndex] + slideStartOffset;
        Vector3 end = originalPositions[materialIndex] + slideEndOffset;
        Vector3 originalScale = originalScales[materialIndex];
        
        if (enableFadeIn)
        {
            SetAlphaForTransform(target, materialIndex, 0f);
        }

        float t = 0;

        while (t < 1)
        {
            t += Time.deltaTime * 1.5f;
            float p = Mathf.SmoothStep(0, 1, t);
            target.localPosition = Vector3.Lerp(start, end, p);
            
            // Add slight stretch during slide
            float stretch = Mathf.Sin(p * Mathf.PI) * 0.05f;
            target.localScale = new Vector3(
                originalScale.x * (1f + stretch),
                originalScale.y * (1f - stretch * 0.5f),
                originalScale.z
            );
            
            if (enableFadeIn)
            {
                float fadeProgress = Mathf.Clamp01(t * (1.5f / fadeInDuration));
                SetAlphaForTransform(target, materialIndex, fadeProgress);
            }
            
            yield return null;
        }

        target.localPosition = end;
        target.localScale = originalScale;
        SetAlphaForTransform(target, materialIndex, 1f);
    }

    IEnumerator AnimateKidsSpotAndText()
    {
        // --- Green spot stretch and squash ---
        if (kidsSpot)
        {
            int materialIndex = 4;
            Vector3 originalScale = originalScales[4];
            
            if (enableFadeIn)
            {
                SetAlphaForTransform(kidsSpot, materialIndex, 0f);
            }

            float t = 0;
            while (t < 1)
            {
                t += Time.deltaTime * 3f;
                float squash = Mathf.Sin(t * Mathf.PI);
                kidsSpot.localScale = Vector3.Lerp(Vector3.zero, originalScale, t)
                                    + new Vector3(0.3f * squash, -0.2f * squash, 0);
                
                if (enableFadeIn)
                {
                    SetAlphaForTransform(kidsSpot, materialIndex, t);
                }
                
                yield return null;
            }
            kidsSpot.localScale = originalScale;
            SetAlphaForTransform(kidsSpot, materialIndex, 1f);
        }

        yield return new WaitForSeconds(0.1f);

        if (kidsText)
        {
            int materialIndex = 5;
            Vector3 originalScale = originalScales[5];
            
            if (enableFadeIn)
            {
                SetAlphaForTransform(kidsText, materialIndex, 0f);
            }

            float t = 0;
            while (t < 1)
            {
                t += Time.deltaTime * 5f;
                float pop = Mathf.Sin(t * Mathf.PI);
                kidsText.localScale = originalScale * Mathf.Lerp(0f, 1.1f, pop);
                
                if (enableFadeIn)
                {
                    SetAlphaForTransform(kidsText, materialIndex, t);
                }
                
                yield return null;
            }
            kidsText.localScale = originalScale;
            SetAlphaForTransform(kidsText, materialIndex, 1f);
        }

        if (enableCinematicFX)
            yield return TriggerCinematicFX();
    }

    IEnumerator TriggerCinematicFX()
    {
        // --- Camera push ---
        if (mainCamera)
        {
            Vector3 startPos = mainCamera.transform.position;
            Vector3 endPos = startPos - mainCamera.transform.forward * cameraPushDistance;
            float t = 0;
            while (t < 1)
            {
                t += Time.deltaTime * cameraPushSpeed;
                float curve = Mathf.SmoothStep(0, 1, t);
                mainCamera.transform.position = Vector3.Lerp(startPos, endPos, curve);
                yield return null;
            }
        }

        // --- Light flash ---
        if (flashLight)
        {
            float originalIntensity = flashLight.intensity;
            flashLight.intensity = flashIntensity;

            yield return new WaitForSeconds(flashDuration);

            flashLight.intensity = originalIntensity;
        }
    }

    // Helper methods for alpha control
    void SetAlphaForTransform(Transform target, int materialIndex, float alpha)
    {
        if (materialIndex >= 0 && materialIndex < instanceMaterials.Length && instanceMaterials[materialIndex] != null)
        {
            Material mat = instanceMaterials[materialIndex];
            if (mat.HasProperty("_BaseColor"))
            {
                Color color = mat.GetColor("_BaseColor");
                color.a = alpha;
                mat.SetColor("_BaseColor", color);
            }
            else if (mat.HasProperty("_Color"))
            {
                Color color = mat.GetColor("_Color");
                color.a = alpha;
                mat.SetColor("_Color", color);
            }
        }
    }

    void SetAlphaForAll(float alpha)
    {
        for (int i = 0; i < instanceMaterials.Length; i++)
        {
            if (instanceMaterials[i] != null)
            {
                SetAlphaForTransform(null, i, alpha);
            }
        }
    }

    // Cleanup material instances when destroyed
    void OnDestroy()
    {
        if (Application.isPlaying)
        {
            Transform[] allTransforms = { letterH, letterA, exclamation, tagline, kidsSpot, kidsText };
            for (int i = 0; i < allTransforms.Length; i++)
            {
                if (allTransforms[i] != null && originalMaterials[i] != null)
                {
                    Renderer rend = allTransforms[i].GetComponent<Renderer>();
                    if (rend != null)
                    {
                        rend.material = originalMaterials[i];
                    }
                }
                if (instanceMaterials[i] != null)
                {
                    Destroy(instanceMaterials[i]);
                }
            }
        }
    }

    // Editor helper to visualize waypoints and curved path
    void OnDrawGizmosSelected()
    {
        if (enableJetAnimation && jetWaypoints.Count > 1)
        {
            Gizmos.color = Color.red;
            
            // Draw waypoints
            for (int i = 0; i < jetWaypoints.Count; i++)
            {
                if (jetWaypoints[i] != null)
                {
                    Gizmos.DrawWireSphere(jetWaypoints[i].position, 0.3f);
                }
            }

            // Draw curved path
            Gizmos.color = Color.yellow;
            int curveSegments = 50;
            for (int i = 0; i < curveSegments; i++)
            {
                float t1 = (float)i / curveSegments;
                float t2 = (float)(i + 1) / curveSegments;

                Vector3 point1 = GetCatmullRomPosition(jetWaypoints, t1);
                Vector3 point2 = GetCatmullRomPosition(jetWaypoints, t2);

                Gizmos.DrawLine(point1, point2);
            }
        }
    }

    // Helper method for gizmo drawing
    Vector3 GetCatmullRomPosition(List<Transform> waypoints, float t)
    {
        if (waypoints == null || waypoints.Count < 2) return Vector3.zero;

        int numPoints = waypoints.Count;
        float segmentLength = 1f / (numPoints - 1);
        int currentSegment = Mathf.FloorToInt(t / segmentLength);
        float segmentT = (t - (currentSegment * segmentLength)) / segmentLength;

        int p0 = Mathf.Clamp(currentSegment - 1, 0, numPoints - 1);
        int p1 = Mathf.Clamp(currentSegment, 0, numPoints - 1);
        int p2 = Mathf.Clamp(currentSegment + 1, 0, numPoints - 1);
        int p3 = Mathf.Clamp(currentSegment + 2, 0, numPoints - 1);

        Vector3 point0 = waypoints[p0].position;
        Vector3 point1 = waypoints[p1].position;
        Vector3 point2 = waypoints[p2].position;
        Vector3 point3 = waypoints[p3].position;

        return CalculateCatmullRomPoint(point0, point1, point2, point3, segmentT);
    }

    Vector3 CalculateCatmullRomPoint(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;

        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3
        );
    }
}