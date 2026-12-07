using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class TheRunLobbyMenuController : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI code;
    [SerializeField] private TextMeshProUGUI count;
    [SerializeField] private TextMeshProUGUI[] slots;
    [SerializeField] private TextMeshProUGUI leaveLabel;
    [SerializeField] private Button leave;
    [SerializeField] private Button start;
    [SerializeField] private AudioClip playerEntersRun;

    private static readonly Color FreeSlotColor = new Color(0.72f, 0.72f, 0.72f);

    private TheRunSession session;
    private int heardJoinCount;

    private void Start()
    {
        session = TheRunSession.Current;
        if (session != null)
            session.Changed += Refresh;

        Refresh();
        EventSystem.current?.SetSelectedGameObject(leave.gameObject);
    }

    private void OnDestroy()
    {
        if (session != null)
            session.Changed -= Refresh;
    }

    public void OnLeaveClick()
    {
        if (session != null)
            session.Leave();
        else
            SceneManager.LoadScene("TheRunMainMenu");
    }

    public void OnStartRaceClick()
    {
        if (session != null)
            session.StartRace();
    }

    private void Refresh()
    {
        bool hasSession = session != null;
        if (hasSession && session.LobbyJoinCount > heardJoinCount)
        {
            heardJoinCount = session.LobbyJoinCount;
            var sfx = SFXManager.Instance;
            if (sfx != null)
                sfx.Play(playerEntersRun);
        }
        bool isHost = hasSession && session.IsHost;
        title.text = hasSession ? session.RoomTitle : "Nome da sala";
        code.text = hasSession ? "Código da sala: " + session.RoomCode : "Código da sala: --------";
        int playerCount = hasSession ? session.Players.Count : 0;
        count.text = "Jogadores " + playerCount + " / " + TheRunSession.Capacity;
        for (int i = 0; i < slots.Length; i++)
        {
            bool occupied = i < playerCount;
            slots[i].text = occupied ? session.Players[i] : "Vaga livre";
            if (occupied && i == 0)
                slots[i].text += " (Host)";
            slots[i].color = occupied ? Color.white : FreeSlotColor;
        }

        leaveLabel.text = isHost ? "CANCELAR" : hasSession ? "SAIR" : "VOLTAR";
        leave.interactable = !hasSession || session.CanLeave;
        start.gameObject.SetActive(!hasSession || isHost);
        start.interactable = isHost && session.CanStart;
    }
}
