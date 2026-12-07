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
    [SerializeField] private AboutModalController aboutModalController;

    [SerializeField] private InputModalController enterRunModalController;

    [Header("Events")]
    [SerializeField] private UnityEvent<string> onJoinRunRequested;

    private TextMeshProUGUI connectionStatus;
    private bool connecting;

    void Start()
    {
        playerRunPointsLabel.text = TheRunRaceResult.TotalPoints.ToString();
        ShowConnectionStatus(TheRunSession.TakeMenuNotice());
        aboutModalController.Closed += VerifyAndOpenPlayerNicknameModal;
        if (PlayerPrefs.GetInt("IsFirstTimeOpeningTheRunMenu", 1) == 1)
            VerifyAndOpenAboutModal();
        else
            VerifyAndOpenPlayerNicknameModal();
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
        if (!connecting)
            createRunModalController.Open();
    }

    public void OnEnterRunClick()
    {
        if (!connecting)
            enterRunModalController.Open();
    }

    public void OnJoinRunCodeConfirmed(string code)
    {
        Connect(false, code);
        onJoinRunRequested?.Invoke(code);
    }

    public void OnCreateRunNameConfirmed(string roomName)
    {
        Connect(true, roomName);
    }

    private async void Connect(bool host, string titleOrCode)
    {
        if (connecting)
            return;

        string nickname = PlayerPrefs.GetString(PlayerNicknameKey, "").Trim();
        if (string.IsNullOrEmpty(nickname))
        {
            VerifyAndOpenPlayerNicknameModal();
            return;
        }

        connecting = true;
        ShowConnectionStatus(host ? "Criando corrida..." : "Entrando na corrida...");
        string error = await TheRunSession.ConnectAsync(host, titleOrCode, nickname);
        if (this != null)
        {
            connecting = false;
            ShowConnectionStatus(error);
        }
    }

    private void ShowConnectionStatus(string message)
    {
        if (connectionStatus == null)
        {
            var canvas = playerNicknameLabel.GetComponentInParent<Canvas>().rootCanvas;
            connectionStatus = new GameObject("Connection Status", typeof(RectTransform))
                .AddComponent<TextMeshProUGUI>();
            var rect = connectionStatus.rectTransform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = new Vector2(0.1f, 0);
            rect.anchorMax = new Vector2(0.9f, 0);
            rect.anchoredPosition = new Vector2(0, 46);
            rect.sizeDelta = new Vector2(0, 52);
            connectionStatus.font = playerNicknameLabel.font;
            connectionStatus.fontSize = 22;
            connectionStatus.alignment = TextAlignmentOptions.Center;
            connectionStatus.raycastTarget = false;
        }

        connectionStatus.text = message ?? "";
    }

    public void OnAboutClick()
    {
        if (!connecting)
            aboutModalController.Open();
    }

    public void OnBackClick()
    {
        if (!connecting)
            SceneManager.LoadScene("StartMenu");
    }
}
