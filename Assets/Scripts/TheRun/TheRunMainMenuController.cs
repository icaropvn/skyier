using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TheRunMainMenuController : MonoBehaviour
{
    public TextMeshProUGUI playerNicknameLabel;
    public TextMeshProUGUI playerRunPointsLabel;

    void Start()
    {
        SetPlayerLabels();
    }

    public void SetPlayerLabels()
    {
        // setar nickname e pontos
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
        // abrir modal sobre
    }

    public void OnBackClick()
    {
        SceneManager.LoadScene("StartMenu");
    }
}
