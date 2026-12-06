using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class TheRunMainMenuController : MonoBehaviour
{
    private const string PlayerNicknameKey = "PlayerNickname";

    [Header("Labels")]
    [SerializeField] public TextMeshProUGUI playerNicknameLabel;
    [SerializeField] public TextMeshProUGUI playerRunPointsLabel;

    [Header("Modals")]
    [SerializeField] private InputModalController playerNicknameModalController;
    [SerializeField] private InputModalController createRunModalController;
    [SerializeField] private MessageModalController aboutModalController;

    [SerializeField] private InputModalController enterRunModalController;

    [Header("Events")]
    [SerializeField] private UnityEvent<string> onJoinRunRequested;

    void Start()
    {
        VerifyAndOpenPlayerNicknameModal();
        VerifyAndOpenAboutModal();
    }

    public void VerifyAndOpenPlayerNicknameModal()
    {
        string nickname = PlayerPrefs.GetString(PlayerNicknameKey, "").Trim();

        if (string.IsNullOrEmpty(nickname))
        {
            playerNicknameModalController.Open();
            return;
        }

        playerNicknameLabel.text = nickname;
    }

    public void OnPlayerNicknameConfirmed(string nickname)
    {
        PlayerPrefs.SetString(PlayerNicknameKey, nickname);
        PlayerPrefs.Save();
        playerNicknameLabel.text = nickname;
    }

    public void VerifyAndOpenAboutModal()
    {
        var isFirstTime = PlayerPrefs.GetInt("IsFirstTimeOpeningTheRunMenu", 1);

        if (isFirstTime == 1)
        {
            aboutModalController.Open();
        }
    }

    public void OnCreateRunClick()
    {
        createRunModalController.Open();
    }

    public void OnEnterRunClick()
    {
        enterRunModalController.Open();
    }

    public void OnJoinRunCodeConfirmed(string code)
    {
        onJoinRunRequested?.Invoke(code);
    }

    public void OnAboutClick()
    {
        aboutModalController.Open();
    }

    public void OnBackClick()
    {
        SceneManager.LoadScene("StartMenu");
    }
}
