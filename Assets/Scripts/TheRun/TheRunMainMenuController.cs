using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TheRunMainMenuController : MonoBehaviour
{
    public TextMeshProUGUI playerNicknameLabel;
    public TextMeshProUGUI playerRunPointsLabel;
    [SerializeField] private MessageModalController aboutModalController;

    void Start()
    {
        SetPlayerLabels();
        VerifyAndOpenAboutModal();
    }

    public void SetPlayerLabels()
    {
        // setar nickname e pontos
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
        // abrir modal para criar corrida
    }

    public void OnEnterRunClick()
    {
        // abrir modal para inserir codigo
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
