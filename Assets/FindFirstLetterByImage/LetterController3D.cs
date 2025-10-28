using System.Collections;
using UnityEngine;

public class LetterController3D : MonoBehaviour
{
    [Header("Color Settings")]
    public Color normalColor = Color.white;
    public Color correctColor = Color.green;
    public Color wrongColor = Color.red;

    [Header("Components - Auto-assigned")]
    public MeshRenderer meshRenderer;

    public bool IsCorrectLetter { get; set; } = false;

    void Start()
    {
        // Auto-get the MeshRenderer from this GameObject
        if (meshRenderer == null)
            meshRenderer = GetComponent<MeshRenderer>();

        // Set initial color
        if (meshRenderer != null)
        {
            meshRenderer.material.color = normalColor;
        }
        else
        {
            Debug.LogWarning($"MeshRenderer not found on {gameObject.name}");
        }
    }

    public IEnumerator CorrectSelectionReaction()
    {
        Debug.Log($"🎯 Starting CorrectSelectionReaction on {gameObject.name}");
        
        // Color change to green
        if (meshRenderer != null)
        {
            yield return StartCoroutine(ColorAnimation(normalColor, correctColor, 0.3f));
        }

        // Scale bounce
        yield return StartCoroutine(ScaleBounceAnimation(1.5f, 0.2f));

        // Spin animation
        yield return StartCoroutine(SpinAnimation());

        // AudioManager.Instance.PlaySound("Correct"); // Uncomment when ready
        Debug.Log($"✅ CorrectSelectionReaction completed on {gameObject.name}");
    }

    public void WrongSelectionReaction()
    {
        Debug.Log($"❌ Starting WrongSelectionReaction on {gameObject.name}");
        StartCoroutine(ShakeAnimation());
        // AudioManager.Instance.PlaySound("Wrong"); // Uncomment when ready
    }

    // Animation Coroutines
    IEnumerator ColorAnimation(Color fromColor, Color toColor, float duration)
    {
        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            meshRenderer.material.color = Color.Lerp(fromColor, toColor, time / duration);
            yield return null;
        }
        meshRenderer.material.color = toColor;
    }

    IEnumerator ScaleBounceAnimation(float scaleMultiplier, float duration)
    {
        Vector3 originalScale = transform.localScale;
        Vector3 targetScale = originalScale * scaleMultiplier;
        
        // Scale up
        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            transform.localScale = Vector3.Lerp(originalScale, targetScale, time / duration);
            yield return null;
        }
        
        // Scale down
        time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            transform.localScale = Vector3.Lerp(targetScale, originalScale, time / duration);
            yield return null;
        }
        
        transform.localScale = originalScale;
    }

    IEnumerator SpinAnimation()
    {
        float duration = 0.5f;
        float time = 0f;
    
        // Store the fixed rotation (-180 Y)
        Quaternion fixedRotation = Quaternion.Euler(0, -180, 0);
    
        // Do the spin animation
        while (time < duration)
        {
            time += Time.deltaTime;
            transform.Rotate(0, 180 * Time.deltaTime / duration, 0);
            yield return null;
        }
    
        // Always return to -180 Y rotation after spin
        transform.rotation = fixedRotation;
    }

    IEnumerator ShakeAnimation()
    {
        Vector3 originalPosition = transform.position;
        float shakeDuration = 0.3f;
        float shakeMagnitude = 0.1f;
        
        float elapsed = 0f;
        while (elapsed < shakeDuration)
        {
            float x = Random.Range(-1f, 1f) * shakeMagnitude;
            float z = Random.Range(-1f, 1f) * shakeMagnitude;
            transform.position = originalPosition + new Vector3(x, 0, z);
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        transform.position = originalPosition;
        
        // Color flash for wrong answer
        if (meshRenderer != null)
        {
            yield return StartCoroutine(FlashColorAnimation());
        }
    }

    IEnumerator FlashColorAnimation()
    {
        yield return StartCoroutine(ColorAnimation(normalColor, wrongColor, 0.1f));
        yield return StartCoroutine(ColorAnimation(wrongColor, normalColor, 0.1f));
    }
}