using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerNicknameModalController : InputModalController
{
    public void Back()
    {
        Close();
        SceneManager.LoadScene("StartMenu");
    }
}
