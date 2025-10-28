using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LetterController : MonoBehaviour
{
    [Header("Components")]
    public TextMeshProUGUI letterText;
    public Image backgroundImage;
    public ParticleSystem selectionParticles;

    [Header("Colors")]
    public Color normalColor = Color.white;
    public Color correctColor = Color.green;
    public Color wrongColor = Color.red;

    public bool IsCorrectLetter { get; set; } = false;

    void Start()
    {
        StartCoroutine(FloatAnimation());
    }

    public void SetLetter(string letter)
    {
        if (letterText != null)
            letterText.text = letter;
    }

    public IEnumerator CorrectSelectionReaction()
    {
        // Color change
        if (backgroundImage != null)
        {
            yield return StartCoroutine(ColorAnimation(backgroundImage, normalColor, correctColor, 0.3f));
        }

        // Scale bounce
        yield return StartCoroutine(ScaleBounceAnimation(1.3f, 0.2f));

        // Particle effect
        if (selectionParticles != null)
            selectionParticles.Play();

        AudioManager.Instance.PlaySound("Correct");
    }

    public void WrongSelectionReaction()
    {
        StartCoroutine(ShakeAnimation());
        AudioManager.Instance.PlaySound("Wrong");
    }

    // Animation Coroutines
    IEnumerator FloatAnimation()
    {
        Vector3 startPos = transform.position;
        float amplitude = 0.1f;
        float speed = 1f;
        
        while (true)
        {
            float newY = startPos.y + Mathf.Sin(Time.time * speed) * amplitude;
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);
            yield return null;
        }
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

    IEnumerator ColorAnimation(Image image, Color fromColor, Color toColor, float duration)
    {
        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            image.color = Color.Lerp(fromColor, toColor, time / duration);
            yield return null;
        }
        image.color = toColor;
    }

    IEnumerator ShakeAnimation()
    {
        Vector3 originalRotation = transform.eulerAngles;
        float shakeDuration = 0.3f;
        float shakeMagnitude = 10f;
        
        float elapsed = 0f;
        while (elapsed < shakeDuration)
        {
            float z = Random.Range(-1f, 1f) * shakeMagnitude;
            transform.eulerAngles = originalRotation + new Vector3(0, 0, z);
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        transform.eulerAngles = originalRotation;
        
        // Color flash for wrong answer
        if (backgroundImage != null)
        {
            StartCoroutine(FlashColorAnimation());
        }
    }

    IEnumerator FlashColorAnimation()
    {
        Image image = backgroundImage;
        Color originalColor = image.color;
        
        yield return StartCoroutine(ColorAnimation(image, originalColor, wrongColor, 0.1f));
        yield return StartCoroutine(ColorAnimation(image, wrongColor, originalColor, 0.1f));
    }
}