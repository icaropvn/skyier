using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class TheRunResultsMenu : MonoBehaviour
{
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text code;
    [SerializeField] private TMP_Text count;
    [SerializeField] private TMP_Text[] slots;

    private TheRunSession session;
    private bool leaving;

    private void Start()
    {
        session = TheRunSession.Current;
        if (session != null)
            session.Changed += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (session != null)
            session.Changed -= Refresh;
    }

    private void Refresh()
    {
        var result = TheRunSession.LastResult;
        if (result == null)
        {
            title.text = "Resultado";
            code.text = "Nenhuma corrida finalizada.";
            count.text = "";
            foreach (var slot in slots)
                slot.transform.parent.gameObject.SetActive(false);
            return;
        }

        var local = result.FindPlayer(TheRunSession.ResultPlayer);
        int finished = result.entries.Count(entry => entry.position > 0);
        int earned = TheRunRaceResult.PointsFor(local?.position ?? 0);
        title.text = finished == 0 ? "Ningu\u00e9m completou" : "Ordem de chegada";
        code.text = finished + " de " + result.entries.Length + " completaram";
        count.text = local != null && local.position > 0
            ? "Voc\u00ea ficou em " + local.position + "\u00ba | +" + earned + " pontos"
            : "Voc\u00ea n\u00e3o completou | +0 pontos";

        for (int i = 0; i < slots.Length; i++)
        {
            bool used = i < result.entries.Length;
            slots[i].transform.parent.gameObject.SetActive(used);
            if (!used)
                continue;

            var entry = result.entries[i];
            slots[i].text = entry.position > 0
                ? entry.position + ". " + entry.name + "   +" + TheRunRaceResult.PointsFor(entry.position)
                : entry.name + "   |   N\u00e3o completou";
        }
    }

    public void OnContinueClick()
    {
        if (leaving)
            return;

        leaving = true;
        if (TheRunSession.Current != null)
            TheRunSession.Current.LeaveResults();
        else
            SceneManager.LoadScene("TheRunMainMenu");
    }
}
