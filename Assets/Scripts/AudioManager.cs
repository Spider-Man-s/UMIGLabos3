using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;
    public AudioSource bgSource;
    public AudioClip bgMusic;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            PlayBGM();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void PlayBGM()
    {
        if (bgSource == null || bgMusic == null)
            return;

        bgSource.clip = bgMusic;
        bgSource.loop = true;
        bgSource.Play();
    }
}
