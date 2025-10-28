using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;
    
    [Header("Audio Clips")]
    public AudioClip clickSound;
    public AudioClip correctSound;
    public AudioClip wrongSound;
    public AudioClip celebrationSound;

    private AudioSource audioSource;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
        
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
    }

    public void PlaySound(string soundName)
    {
        AudioClip clip = null;
        
        switch (soundName)
        {
            case "Click": clip = clickSound; break;
            case "Correct": clip = correctSound; break;
            case "Wrong": clip = wrongSound; break;
            case "Celebration": clip = celebrationSound; break;
        }
        
        if (clip != null)
            audioSource.PlayOneShot(clip);
    }
}