using UnityEngine;

public static class PreGameController
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void PreGameOperations()
    {
        CheckVersionAndReset();
        SetPreGameConditions();

        // PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }

    private static void CheckVersionAndReset()
    {
        string currentVersion = Application.version;
        string savedVersion = PlayerPrefs.GetString("GameVersion", "");

        if (savedVersion != currentVersion)
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetString("GameVersion", currentVersion);
        }
    }

    private static void SetPreGameConditions()
    {
        if (!PlayerPrefs.HasKey("IsFirstTimeOpeningTheRunMenu"))
        {
            PlayerPrefs.SetInt("IsFirstTimeOpeningTheRunMenu", 1);
        }
    }
}
