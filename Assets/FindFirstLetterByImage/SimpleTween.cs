using UnityEngine;

public class SimpleTween : MonoBehaviour
{
    public static void Scale(GameObject obj, Vector3 targetScale, float duration)
    {
        obj.GetComponent<MonoBehaviour>().StartCoroutine(ScaleCoroutine(obj, targetScale, duration));
    }

    private static System.Collections.IEnumerator ScaleCoroutine(GameObject obj, Vector3 targetScale, float duration)
    {
        Vector3 startScale = obj.transform.localScale;
        float time = 0;
        
        while (time < duration)
        {
            time += Time.deltaTime;
            obj.transform.localScale = Vector3.Lerp(startScale, targetScale, time / duration);
            yield return null;
        }
        
        obj.transform.localScale = targetScale;
    }
}