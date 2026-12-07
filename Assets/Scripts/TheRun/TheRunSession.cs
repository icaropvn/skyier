using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class TheRunSession : MonoBehaviour, INetworkRunnerCallbacks
{
    public const int Capacity = 4;
    public const string LobbyScene = "TheRunLobbyMenu";
    private const string MenuScene = "TheRunMainMenu";
    internal const string RaceScene = "TheRunLevel01";
    public const string ResultsScene = "TheRunResults";
    private const string RoomTitleKey = "title";
    private const int RosterMessage = 1;
    private static readonly ReliableKey RaceResultKey = ReliableKey.FromInts(2, 0, 0, 0);
    private static readonly ReliableKey ResultAckKey = ReliableKey.FromInts(3, 0, 0, 0);

    [Serializable]
    private sealed class Roster
    {
        public int revision;
        public int joinCount;
        public string[] names = Array.Empty<string>();
        public int[] playerIds = Array.Empty<int>();
    }

    private readonly Dictionary<PlayerRef, string> nicknames = new();
    private readonly HashSet<PlayerRef> resultAcks = new();
    private double resultDeadline;
    private bool openingResults;
    private NetworkRunner runner;
    private string nickname;
    private string roomTitle;
    private string roomCode;
    private bool connected;
    private bool leaving;
    private bool startingRace;
    private bool roomEnded;
    private int rosterRevision;

    public static TheRunSession Current { get; private set; }
    internal NetworkRunner Runner => runner;
    internal TheRunRace Race { get; set; }
    internal Dictionary<PlayerRef, string> RaceEntrants { get; } = new();
    public static TheRunRaceResult LastResult { get; private set; }
    public static int ResultPlayer { get; private set; }
    public static string MenuNotice { get; private set; }
    public bool IsHost => runner != null && runner.IsServer;
    public string RoomTitle => roomTitle;
    public string RoomCode => roomCode;
    public int LobbyJoinCount { get; private set; }
    public IReadOnlyList<string> Players { get; private set; } = Array.Empty<string>();

    public event Action Changed;

    public static string TakeMenuNotice()
    {
        string notice = MenuNotice;
        MenuNotice = null;
        return notice;
    }

    public static async Task<string> ConnectAsync(bool host, string titleOrCode, string playerNickname)
    {
        if (Current != null)
            return "Já existe uma conexão com a Corrida.";

        var room = new GameObject("TheRunSession").AddComponent<TheRunSession>();
        Current = room;
        LastResult = null;
        DontDestroyOnLoad(room.gameObject);
        return await room.ConnectInternalAsync(host, titleOrCode, playerNickname);
    }

    private async Task<string> ConnectInternalAsync(bool host, string titleOrCode, string playerNickname)
    {
        nickname = playerNickname;
        roomTitle = host
            ? (string.IsNullOrWhiteSpace(titleOrCode) ? "Corrida de " + nickname : titleOrCode)
            : "Corrida";
        roomCode = host ? Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant()
                        : titleOrCode.ToUpperInvariant();
        try
        {
            runner = gameObject.AddComponent<NetworkRunner>();
            runner.AddCallbacks(this);

            var sceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>();
            var appSettings = PhotonAppSettings.Global.AppSettings.GetCopy();
            if (string.IsNullOrWhiteSpace(appSettings.FixedRegion))
                appSettings.FixedRegion = "sa";

            var args = new StartGameArgs
            {
                GameMode = host ? GameMode.Host : GameMode.Client,
                SessionName = roomCode,
                EnableClientSessionCreation = false,
                ConnectionToken = Encoding.UTF8.GetBytes(nickname),
                CustomPhotonAppSettings = appSettings,
                SceneManager = sceneManager
            };
            if (host)
            {
                var scenes = new NetworkSceneInfo();
                scenes.AddSceneRef(sceneManager.GetSceneRef(LobbyScene), LoadSceneMode.Single);
                args.Scene = scenes;
                args.PlayerCount = Capacity;
                args.IsVisible = false;
                args.SessionProperties = new Dictionary<string, SessionProperty> { { RoomTitleKey, roomTitle } };
            }

            var result = await runner.StartGame(args);
            if (result.Ok && !roomEnded)
            {
                connected = true;
                UpdateRoomTitle();
                Changed?.Invoke();
                return null;
            }

            string message = result.ShutdownReason switch
            {
                ShutdownReason.GameNotFound => "Nenhuma corrida encontrada com esse código.",
                ShutdownReason.GameIsFull => "Essa corrida está lotada.",
                ShutdownReason.GameClosed => "Essa corrida já foi fechada.",
                _ => "Não foi possível conectar à corrida. Tente novamente."
            };
            await ExitAsync(null, false);
            return message;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            await ExitAsync(null, false);
            return "Não foi possível conectar à corrida. Tente novamente.";
        }
    }

    public async void StartRace()
    {
        if (!connected || !IsHost || leaving || startingRace)
            return;

        startingRace = true;
        RaceEntrants.Clear();
        foreach (var player in runner.ActivePlayers)
            RaceEntrants[player] = nicknames.TryGetValue(player, out string name) ? name : "Corredor";
        Changed?.Invoke();
        try
        {
            runner.SessionInfo.IsOpen = false;
            var operation = runner.LoadScene(RaceScene, LoadSceneMode.Single);
            await operation;
            if (operation.Error != null)
                throw operation.Error;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            if (runner != null && runner.IsRunning && !leaving)
                runner.SessionInfo.IsOpen = true;
            startingRace = false;
            Changed?.Invoke();
        }
    }

    internal void PublishRaceResult(TheRunRaceResult result)
    {
        if (!IsHost || LastResult != null)
            return;

        RecordRaceResult(result);
        resultDeadline = Time.unscaledTimeAsDouble + 5;
        byte[] payload = Encoding.UTF8.GetBytes(JsonUtility.ToJson(result));
        foreach (var player in runner.ActivePlayers)
            if (player != runner.LocalPlayer)
                runner.SendReliableDataToPlayer(player, RaceResultKey, payload);
    }

    private void RecordRaceResult(TheRunRaceResult result)
    {
        LastResult = result;
        ResultPlayer = runner.LocalPlayer.RawEncoded;
        result.SavePoints(ResultPlayer);
        Race?.StopForResults();
        Changed?.Invoke();
    }

    private bool ResultDelivered()
    {
        foreach (var player in runner.ActivePlayers)
            if (player != runner.LocalPlayer && !resultAcks.Contains(player))
                return false;
        return true;
    }

    private async Task OpenResultsAsync()
    {
        openingResults = true;
        try
        {
            var operation = runner.LoadScene(ResultsScene, LoadSceneMode.Single);
            await operation;
            if (operation.Error != null)
                throw operation.Error;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            await ExitAsync(null, false);
            SceneManager.LoadScene(ResultsScene);
        }
    }

    public async void LeaveResults()
    {
        await ExitAsync(null, true);
    }


    public bool CanStart => connected && IsHost && !startingRace && !leaving;
    public bool CanLeave => !startingRace && !leaving;

    public async void Leave()
    {
        if (CanLeave)
            await ExitAsync(null, true);
    }

    private async Task ExitAsync(string notice, bool returnToMenu)
    {
        if (leaving)
            return;

        leaving = true;
        Changed?.Invoke();
        try
        {
            if (runner != null && !runner.IsShutdown)
                await runner.Shutdown(destroyGameObject: false);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            if (Current == this)
                Current = null;
            Destroy(gameObject);
        }

        if (returnToMenu)
        {
            MenuNotice = notice;
            SceneManager.LoadScene(MenuScene);
        }
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnUnitySceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnUnitySceneLoaded;

    private async void OnUnitySceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (connected && scene.name != LobbyScene && scene.name != RaceScene && scene.name != ResultsScene)
            await ExitAsync(null, false);
    }

    private async void Update()
    {
        if (!connected || leaving)
            return;

        if (roomEnded)
        {
            if (LastResult == null)
                await ExitAsync("A conex\u00e3o com a corrida foi encerrada.", true);
            else
            {
                await ExitAsync(null, false);
                if (SceneManager.GetActiveScene().name != ResultsScene)
                    SceneManager.LoadScene(ResultsScene);
            }
        }
        else if (IsHost && LastResult != null && !openingResults &&
            (Time.unscaledTimeAsDouble >= resultDeadline || ResultDelivered()))
            await OpenResultsAsync();
    }

    private void UpdateRoomTitle()
    {
        if (runner.SessionInfo.Properties != null &&
            runner.SessionInfo.Properties.TryGetValue(RoomTitleKey, out var title))
            roomTitle = (string)title;
    }

    internal string GetNickname(PlayerRef player)
    {
        if (nicknames.TryGetValue(player, out string name))
            return name;

        return runner != null && player == runner.LocalPlayer ? nickname : "Corredor";
    }

    private void PublishRoster()
    {
        var names = new List<string>(Capacity);
        var ids = new List<int>(Capacity);
        if (nicknames.TryGetValue(runner.LocalPlayer, out string host))
        {
            names.Add(host);
            ids.Add(runner.LocalPlayer.RawEncoded);
        }
        foreach (var entry in nicknames)
        {
            if (entry.Key == runner.LocalPlayer)
                continue;
            names.Add(entry.Value);
            ids.Add(entry.Key.RawEncoded);
        }

        var roster = new Roster
        {
            revision = ++rosterRevision,
            joinCount = LobbyJoinCount,
            names = names.ToArray(),
            playerIds = ids.ToArray()
        };
        Players = roster.names;
        Changed?.Invoke();

        byte[] data = Encoding.UTF8.GetBytes(JsonUtility.ToJson(roster));
        foreach (var player in runner.ActivePlayers)
            if (player != runner.LocalPlayer)
                runner.SendReliableDataToPlayer(player, ReliableKey.FromInts(RosterMessage, roster.revision, 0, 0), data);
    }

    void INetworkRunnerCallbacks.OnPlayerJoined(NetworkRunner source, PlayerRef player)
    {
        if (!source.IsServer)
            return;

        byte[] token = player == source.LocalPlayer ? null : source.GetPlayerConnectionToken(player);
        string name = player == source.LocalPlayer ? nickname
            : token == null || token.Length > 80 ? "" : Encoding.UTF8.GetString(token).Trim();
        if (name.Length > 20)
            name = name.Substring(0, 20);
        if (!nicknames.ContainsKey(player))
            LobbyJoinCount++;
        nicknames[player] = string.IsNullOrWhiteSpace(name) ? "Corredor" : name;
        PublishRoster();
    }

    void INetworkRunnerCallbacks.OnPlayerLeft(NetworkRunner source, PlayerRef player)
    {
        if (source.IsServer && !leaving && nicknames.Remove(player))
            PublishRoster();
    }

    void INetworkRunnerCallbacks.OnReliableDataReceived(NetworkRunner source, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data)
    {
        if (source.IsServer)
        {
            if (LastResult != null && key.Equals(ResultAckKey))
                resultAcks.Add(player);
            return;
        }
        if (data.Length == 0 || data.Length > 4096)
            return;
        if (key.Equals(RaceResultKey))
        {
            if (LastResult == null)
            {
                var result = JsonUtility.FromJson<TheRunRaceResult>(Encoding.UTF8.GetString(data.ToArray()));
                if (result?.entries == null || result.entries.Length > Capacity)
                    return;
                RecordRaceResult(result);
            }
            source.SendReliableDataToServer(ResultAckKey, new byte[] { 1 });
            return;
        }
        if (data.Length > 1024)
            return;

        var roster = JsonUtility.FromJson<Roster>(Encoding.UTF8.GetString(data.ToArray()));
        if (roster == null || roster.revision <= rosterRevision || roster.names == null || roster.names.Length > Capacity ||
            !key.Equals(ReliableKey.FromInts(RosterMessage, roster.revision, 0, 0)))
            return;

        rosterRevision = roster.revision;
        LobbyJoinCount = roster.joinCount;
        if (roster.playerIds != null && roster.playerIds.Length == roster.names.Length)
        {
            nicknames.Clear();
            for (int i = 0; i < roster.playerIds.Length; i++)
                nicknames[PlayerRef.FromEncoded(roster.playerIds[i])] = roster.names[i];
        }
        Players = roster.names;
        Changed?.Invoke();
    }

    void INetworkRunnerCallbacks.OnSceneLoadDone(NetworkRunner source)
    {
        UpdateRoomTitle();
        Changed?.Invoke();
    }

    void INetworkRunnerCallbacks.OnShutdown(NetworkRunner source, ShutdownReason reason) => roomEnded = true;
    void INetworkRunnerCallbacks.OnDisconnectedFromServer(NetworkRunner source, NetDisconnectReason reason) => roomEnded = true;
    void INetworkRunnerCallbacks.OnObjectExitAOI(NetworkRunner source, NetworkObject obj, PlayerRef player) { }
    void INetworkRunnerCallbacks.OnObjectEnterAOI(NetworkRunner source, NetworkObject obj, PlayerRef player) { }
    void INetworkRunnerCallbacks.OnInput(NetworkRunner source, NetworkInput input) { }
    void INetworkRunnerCallbacks.OnInputMissing(NetworkRunner source, PlayerRef player, NetworkInput input) { }
    void INetworkRunnerCallbacks.OnConnectedToServer(NetworkRunner source) { }
    void INetworkRunnerCallbacks.OnConnectRequest(NetworkRunner source, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
    {
        if (startingRace || leaving)
            request.Refuse();
        else
            request.Accept();
    }
    void INetworkRunnerCallbacks.OnConnectFailed(NetworkRunner source, NetAddress address, NetConnectFailedReason reason) { }
    void INetworkRunnerCallbacks.OnSessionListUpdated(NetworkRunner source, List<SessionInfo> sessions) { }
    void INetworkRunnerCallbacks.OnCustomAuthenticationResponse(NetworkRunner source, Dictionary<string, object> data) { }
    void INetworkRunnerCallbacks.OnHostMigration(NetworkRunner source, HostMigrationToken token) { }
    void INetworkRunnerCallbacks.OnReliableDataProgress(NetworkRunner source, PlayerRef player, ReliableKey key, float progress) { }
    void INetworkRunnerCallbacks.OnSceneLoadStart(NetworkRunner source) { }
}
