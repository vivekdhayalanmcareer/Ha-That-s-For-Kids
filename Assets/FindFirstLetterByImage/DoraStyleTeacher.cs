using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DoraStyleTeacher : MonoBehaviour
{
    [System.Serializable]
    public class Lesson
    {
        public string subjectName;
        public GameObject subject3DModel;
        public char correctLetter;
        public char[] wrongLetters;
        public string fullWord;
    }

    [Header("Lesson Data")] public Lesson[] lessons;
    private int currentLessonIndex = 0;

    [Header("Scene References")] public Transform subjectSpawnPoint;
    public Transform letterSpawnPoint;
    public GameObject[] letterPrefabs;
    public Transform wordDisplayPoint;

    [Header("Animation Settings")] public float pauseDuration = 3f;
    public float mouseMoveSpeed = 2f;

    private List<GameObject> currentLetters = new List<GameObject>();
    private GameObject currentSubject;
    private GameObject correctLetterObj;
    private GameObject mouseCursor;
    private Dictionary<char, GameObject> letterPrefabMap = new Dictionary<char, GameObject>();

    // Add this dictionary to track float coroutines
    private Dictionary<GameObject, Coroutine> floatAnimations = new Dictionary<GameObject, Coroutine>();

    void Start()
    {
        InitializeLetterPrefabMap();
        StartLesson(0);
    }

    void InitializeLetterPrefabMap()
    {
        letterPrefabMap.Clear();
        foreach (GameObject prefab in letterPrefabs)
        {
            if (prefab != null)
            {
                string prefabName = prefab.name.ToUpper();
                char letter = ExtractLetterFromName(prefabName);

                if (letter != ' ' && !letterPrefabMap.ContainsKey(letter))
                {
                    letterPrefabMap[letter] = prefab;
                }
            }
        }
    }

    char ExtractLetterFromName(string name)
    {
        foreach (char c in name)
        {
            if (char.IsLetter(c))
            {
                return char.ToUpper(c);
            }
        }

        return ' ';
    }

    public void StartLesson(int lessonIndex)
    {
        if (lessonIndex < 0 || lessonIndex >= lessons.Length)
        {
            Debug.LogError($"Invalid lesson index: {lessonIndex}");
            return;
        }

        currentLessonIndex = lessonIndex;
        Lesson currentLesson = lessons[lessonIndex];

        ClearPreviousLesson();
        ShowSubject(currentLesson);
        StartCoroutine(TeachingFlow(currentLesson));
    }

    IEnumerator TeachingFlow(Lesson lesson)
    {
        yield return new WaitForSeconds(2f);
        yield return StartCoroutine(SpawnLetters(lesson));
        yield return StartCoroutine(InteractivePause());
        yield return StartCoroutine(MouseClickSequence());
        yield return StartCoroutine(ShowFullWord(lesson));
        Celebration();

        yield return new WaitForSeconds(3f);
        NextLesson();
    }

    void ShowSubject(Lesson lesson)
    {
        if (lesson.subject3DModel != null && subjectSpawnPoint != null)
        {
            currentSubject = Instantiate(lesson.subject3DModel, subjectSpawnPoint.position, Quaternion.identity);
            StartCoroutine(ScaleAnimation(currentSubject, Vector3.zero, Vector3.one, 0.8f));
            StartCoroutine(ContinuousRotation());
        }
    }

    IEnumerator ContinuousRotation()
    {
        while (currentSubject != null)
        {
            currentSubject.transform.Rotate(0, 10 * Time.deltaTime, 0);
            yield return null;
        }
    }

    IEnumerator SpawnLetters(Lesson lesson)
    {
        correctLetterObj = null;

        List<char> allLetters = new List<char>();
        allLetters.Add(lesson.correctLetter);
        allLetters.AddRange(lesson.wrongLetters);
    
        Shuffle(allLetters);
    
        float radius = 2f;
        float fixedZ = letterSpawnPoint.position.z; // Fixed Z for all letters
    
        for (int i = 0; i < allLetters.Count; i++)
        {
            char currentLetter = allLetters[i];
        
            if (!letterPrefabMap.TryGetValue(char.ToUpper(currentLetter), out GameObject letterPrefab))
            {
                continue;
            }

            float angle = i * Mathf.PI * 2f / allLetters.Count;
        
            // Calculate X and Y, but use fixed Z position
            Vector3 spawnPos = new Vector3(
                letterSpawnPoint.position.x + Mathf.Cos(angle) * radius, 
                letterSpawnPoint.position.y + Mathf.Sin(angle) * radius, 
                fixedZ  // Fixed Z position for all letters
            );
        
            Quaternion fixedRotation = Quaternion.Euler(0, -180, 0);
            GameObject letterObj = Instantiate(letterPrefab, spawnPos, fixedRotation);
        
            LetterController3D letterController = letterObj.GetComponent<LetterController3D>();
        
            if (letterController != null)
            {
                if (char.ToUpper(currentLetter) == char.ToUpper(lesson.correctLetter))
                {
                    correctLetterObj = letterObj;
                    letterController.IsCorrectLetter = true;
                }
            }
        
            currentLetters.Add(letterObj);
        
            StartCoroutine(ScaleAnimation(letterObj, Vector3.zero, Vector3.one, 0.5f));
            StartFloatAnimation(letterObj);
        
            yield return new WaitForSeconds(0.2f);
        }
    }

    IEnumerator InteractivePause()
    {
        yield return new WaitForSeconds(pauseDuration);
        yield return new WaitForSeconds(pauseDuration);
    }

    IEnumerator MouseClickSequence()
    {
        if (correctLetterObj == null)
        {
            Debug.LogError("Cannot start MouseClickSequence - correctLetterObj is null!");
            yield break;
        }

        if (mouseCursor == null)
        {
            mouseCursor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mouseCursor.name = "MouseCursor";
            mouseCursor.transform.localScale = Vector3.one * 0.2f;
            mouseCursor.GetComponent<Renderer>().material.color = Color.red;
        }

        Vector3 startPos = correctLetterObj.transform.position + Vector3.left * 4f;
        mouseCursor.transform.position = startPos;
        mouseCursor.SetActive(true);

        Vector3 targetPos = correctLetterObj.transform.position + new Vector3(0, 0.5f, 0);

        yield return StartCoroutine(MoveAnimation(mouseCursor, startPos, targetPos, 1f / mouseMoveSpeed));

        yield return StartCoroutine(ClickAnimation());

        LetterController3D letterController = correctLetterObj.GetComponent<LetterController3D>();
        if (letterController != null)
        {
            yield return StartCoroutine(letterController.CorrectSelectionReaction());
        }

        yield return new WaitForSeconds(0.5f);
        mouseCursor.SetActive(false);
    }

    IEnumerator ClickAnimation()
    {
        if (mouseCursor == null) yield break;

        Vector3 originalScale = mouseCursor.transform.localScale;
        yield return StartCoroutine(ScaleAnimation(mouseCursor, originalScale, originalScale * 0.5f, 0.1f));
        yield return StartCoroutine(ScaleAnimation(mouseCursor, originalScale * 0.5f, originalScale, 0.1f));
    }

    IEnumerator FloatAnimationCoroutine(GameObject obj)
    {
        if (obj == null) yield break;
    
        Vector3 startPos = obj.transform.position;
        float amplitude = 0.2f;
        float speed = 1f;
    
        while (obj != null)
        {
            // Only modify Y position, keep X and Z the same
            Vector3 currentPos = obj.transform.position;
            float newY = startPos.y + Mathf.Sin(Time.time * speed) * amplitude;
            obj.transform.position = new Vector3(currentPos.x, newY, currentPos.z);
            yield return null;
        }
    }

    // Method to start float animation and track it
    public void StartFloatAnimation(GameObject obj)
    {
        if (obj != null && !floatAnimations.ContainsKey(obj))
        {
            Coroutine floatCoroutine = StartCoroutine(FloatAnimationCoroutine(obj));
            floatAnimations[obj] = floatCoroutine;
        }
    }

    // Method to stop float animation
    public void StopFloatAnimation(GameObject obj)
    {
        if (obj != null && floatAnimations.TryGetValue(obj, out Coroutine coroutine))
        {
            if (coroutine != null)
            {
                StopCoroutine(coroutine);
            }

            floatAnimations.Remove(obj);
        }
    }

    // Updated ShowFullWord method
    IEnumerator ShowFullWord(Lesson lesson)
{
    if (correctLetterObj == null)
    {
        Debug.LogError("Cannot start ShowFullWord - correctLetterObj is null!");
        yield break;
    }

    StopFloatAnimation(correctLetterObj);

    // Remove wrong letters
    List<GameObject> lettersToRemove = new List<GameObject>();
    foreach (GameObject letterObj in currentLetters)
    {
        if (letterObj != null && letterObj != correctLetterObj)
        {
            lettersToRemove.Add(letterObj);
            StopFloatAnimation(letterObj);
        }
    }

    foreach (GameObject letterObj in lettersToRemove)
    {
        if (letterObj != null)
        {
            StartCoroutine(ScaleAnimation(letterObj, Vector3.one, Vector3.zero, 0.3f));
            Destroy(letterObj, 0.3f);
            currentLetters.Remove(letterObj);
            floatAnimations.Remove(letterObj);
        }
    }
    
    yield return new WaitForSeconds(0.5f);
    
    // Calculate centered word position
    Vector3 wordStartPos = wordDisplayPoint != null ? wordDisplayPoint.position : Vector3.zero;
    float spacing = 1.2f;
    float totalWordWidth = (lesson.fullWord.Length - 1) * spacing;
    Vector3 centeredStartPos = wordStartPos - Vector3.right * (totalWordWidth / 2f);
    
    // Ensure correct letter has -180 Y rotation
    correctLetterObj.transform.rotation = Quaternion.Euler(0, -180, 0);
    
    // Move correct letter to its new permanent position
    Vector3 firstLetterPos = centeredStartPos;
    yield return StartCoroutine(MoveAnimation(correctLetterObj, correctLetterObj.transform.position, firstLetterPos, 0.5f));
    
    StartFloatAnimation(correctLetterObj);
    
    // Spawn remaining letters with -180 Y rotation
    for (int i = 1; i < lesson.fullWord.Length; i++)
    {
        Vector3 letterPos = centeredStartPos + Vector3.right * (i * spacing);
        
        char currentLetter = lesson.fullWord[i];
        if (letterPrefabMap.TryGetValue(char.ToUpper(currentLetter), out GameObject letterPrefab))
        {
            // Force -180 Y rotation for all new letters
            Quaternion fixedRotation = Quaternion.Euler(0, -180, 0);
            GameObject letterObj = Instantiate(letterPrefab, letterPos, fixedRotation);
            
            StartCoroutine(ScaleAnimation(letterObj, Vector3.zero, Vector3.one, 0.5f));
            StartFloatAnimation(letterObj);
            
            currentLetters.Add(letterObj);
        }
        
        yield return new WaitForSeconds(0.3f);
    }
    
    yield return new WaitForSeconds(0.5f);
    
    foreach (GameObject letterObj in currentLetters.ToArray())
    {
        if (letterObj != null)
        {
            StartCoroutine(BounceAnimation(letterObj));
        }
    }
}

    void Celebration()
    {
        if (currentSubject != null)
        {
            StartCoroutine(SubjectCelebration());
        }

        StartCoroutine(CameraCelebration());
    }

    IEnumerator SubjectCelebration()
    {
        if (currentSubject == null) yield break;

        Vector3 originalPos = currentSubject.transform.position;
        Vector3 jumpPos = originalPos + Vector3.up * 0.5f;

        yield return StartCoroutine(MoveAnimation(currentSubject, originalPos, jumpPos, 0.3f));
        yield return StartCoroutine(MoveAnimation(currentSubject, jumpPos, originalPos, 0.3f));
    }

    IEnumerator CameraCelebration()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null) yield break;

        Vector3 originalPos = mainCamera.transform.localPosition;
        float duration = 0.5f;
        float magnitude = 0.1f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;

            mainCamera.transform.localPosition = originalPos + new Vector3(x, y, 0);
            elapsed += Time.deltaTime;
            yield return null;
        }

        mainCamera.transform.localPosition = originalPos;
    }

    // FIXED ANIMATION COROUTINES WITH NULL CHECKS
    IEnumerator ScaleAnimation(GameObject obj, Vector3 fromScale, Vector3 toScale, float duration)
    {
        if (obj == null) yield break;

        float time = 0f;
        while (time < duration && obj != null)
        {
            time += Time.deltaTime;
            obj.transform.localScale = Vector3.Lerp(fromScale, toScale, time / duration);
            yield return null;
        }

        if (obj != null)
        {
            obj.transform.localScale = toScale;
        }
    }

    IEnumerator MoveAnimation(GameObject obj, Vector3 fromPos, Vector3 toPos, float duration)
    {
        if (obj == null) yield break;

        float time = 0f;
        while (time < duration && obj != null)
        {
            time += Time.deltaTime;
            obj.transform.position = Vector3.Lerp(fromPos, toPos, time / duration);
            yield return null;
        }

        if (obj != null)
        {
            obj.transform.position = toPos;
        }
    }

    IEnumerator FloatAnimation(GameObject obj)
    {
        if (obj == null) yield break;

        Vector3 startPos = obj.transform.position;
        float amplitude = 0.2f;
        float speed = 1f;

        while (obj != null)
        {
            float newY = startPos.y + Mathf.Sin(Time.time * speed) * amplitude;
            obj.transform.position = new Vector3(obj.transform.position.x, newY, obj.transform.position.z);
            yield return null;
        }
    }

    IEnumerator BounceAnimation(GameObject obj)
    {
        if (obj == null) yield break;

        Vector3 originalScale = obj.transform.localScale;
        yield return StartCoroutine(ScaleAnimation(obj, originalScale, originalScale * 1.3f, 0.2f));
        yield return StartCoroutine(ScaleAnimation(obj, originalScale * 1.3f, originalScale, 0.2f));
    }

    void ClearPreviousLesson()
    {
        // Stop all coroutines first
        StopAllCoroutines();

        // Stop all tracked float animations
        foreach (var kvp in floatAnimations)
        {
            if (kvp.Value != null)
            {
                StopCoroutine(kvp.Value);
            }
        }

        floatAnimations.Clear();

        foreach (GameObject letter in currentLetters)
        {
            if (letter != null) Destroy(letter);
        }

        currentLetters.Clear();

        if (currentSubject != null)
        {
            Destroy(currentSubject);
        }

        correctLetterObj = null;
    }

    void NextLesson()
    {
        currentLessonIndex++;
        if (currentLessonIndex >= lessons.Length) currentLessonIndex = 0;
        StartLesson(currentLessonIndex);
    }

    void Shuffle<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            T temp = list[i];
            int randomIndex = Random.Range(i, list.Count);
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }
}