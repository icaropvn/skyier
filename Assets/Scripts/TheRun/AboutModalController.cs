using UnityEngine;
using UnityEngine.UI;

public class AboutModalController : MessageModalController
{
    [Header("Dedicated")]
    [SerializeField] private GameObject nextSelection;

    public event System.Action Closed;

    public override void Close()
    {
        if (!modalRoot.activeSelf)
            return;

        previousSelection = nextSelection;
        base.Close();
        setTheRunTutorialViewed();
        Closed?.Invoke();
    }

    public void setTheRunTutorialViewed()
    {
        var isFirstTime = PlayerPrefs.GetInt("IsFirstTimeOpeningTheRunMenu", 1);

        if (isFirstTime == 1)
        {
            PlayerPrefs.SetInt("IsFirstTimeOpeningTheRunMenu", 0);
            PlayerPrefs.Save();
        }
    }
}
