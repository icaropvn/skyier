using UnityEngine;
using UnityEngine.SceneManagement;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }
    private AudioSource audioSource;
    private int musicSceneHandle = int.MinValue;

    [Header("Music")]
    public AudioClip menuMusic;
    public AudioClip level1Music;
    public AudioClip level2Music;
    public AudioClip level3Music;
    [SerializeField] private AudioClip raceLobbyMusic;
    [SerializeField] private AudioClip[] raceMusic;

    private const float MUSIC_VOLUME = 0.1f;
    private AudioLowPassFilter lowPassFilter;

    private void Awake()
    {
        lowPassFilter = GetComponent<AudioLowPassFilter>();
        lowPassFilter.enabled = false;

        if (Instance == null)
        {
            Instance = this;
            audioSource = GetComponent<AudioSource>();
            audioSource.mute = PlayerPrefs.GetInt("MusicEnabled", 1) == 0;

            DontDestroyOnLoad(gameObject);

            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        var musicVolume = PlayerPrefs.GetFloat("MusicVolume", 1f);
        SetMusicVolume(musicVolume);

        audioSource.loop = true;

        ChangeMusicForScene(SceneManager.GetActiveScene());
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ChangeMusicForScene(scene);
    }

    private void ChangeMusicForScene(Scene scene)
    {
        if (scene.handle == musicSceneHandle)
            return;

        musicSceneHandle = scene.handle;
        AudioClip newMusic = null;

        switch (scene.name)
        {
            case "StartMenu":
            case "LevelSelectMenu":
            case "TheRunMainMenu":
            case "TheRunResults":
                newMusic = menuMusic;
                break;

            case TheRunSession.LobbyScene:
                newMusic = raceLobbyMusic;
                break;
            case TheRunSession.RaceScene:
                if (raceMusic != null && raceMusic.Length != 0)
                    newMusic = raceMusic[Random.Range(0, raceMusic.Length)];
                break;
            case "Level01":
                newMusic = level1Music;
                break;

            case "Level02":
                newMusic = level2Music;
                break;

            case "Level03":
                newMusic = level3Music;
                break;
        }

        if (newMusic != null)
        {
            PlayBackgroundMusic(newMusic);
        }
    }

    private void PlayBackgroundMusic(AudioClip audioClip)
    {
        if (audioSource.clip == audioClip)
            return;

        audioSource.Stop();
        audioSource.clip = audioClip;
        audioSource.Play();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    public void ToggleMusic(bool enabled)
    {
        audioSource.mute = !enabled;

        PlayerPrefs.SetInt("MusicEnabled", enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SetMusicVolume(float volume)
    {
        audioSource.volume = MUSIC_VOLUME * volume;
        PlayerPrefs.SetFloat("MusicVolume", volume);
    }

    public void SetMusicPaused(bool paused)
    {
        lowPassFilter.enabled = paused;
    }
}