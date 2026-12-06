using UnityEngine;
using UnityEngine.UI;

public class AboutModalController : MessageModalController
{
    [Header("Dedicated")]
    [SerializeField] private GameObject nextSelection;

    public override void Close()
    {
        previousSelection = nextSelection;
        base.Close();
        setTheRunTutorialViewed();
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
