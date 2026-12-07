using System;
using System.Collections.Generic;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class TheRunRace : SimulationBehaviour
{
    [SerializeField] private Transform localPlayer;
    [SerializeField] private BoxCollider2D finishLine;
    [SerializeField] private TheRunCountdown countdown;

    private const double PoseInterval = 1.0 / 15.0;
    private static readonly int YVelocity = Animator.StringToHash("yVelocity");
    private static readonly int Magnitude = Animator.StringToHash("magnitude");
    private static readonly int WallSliding = Animator.StringToHash("isWallSliding");
    private static readonly int Jump = Animator.StringToHash("jump");

    private sealed class Ghost
    {
        public SpriteRenderer sprite;
        public TextMeshPro nameplate;
        public Animator animator;
        public Vector2 position;
        public float lastVerticalSpeed;
        public int sequence;
    }

    private readonly Dictionary<PlayerRef, Ghost> ghosts = new();
    private readonly List<Rect> placedNameplates = new(TheRunSession.Capacity);
    private readonly HashSet<PlayerRef> ready = new();
    private readonly List<PlayerRef> finishOrder = new();
    private TheRunSession session;
    private NetworkRunner runner;
    private Rigidbody2D body;
    private PlayerInput input;
    private SpriteRenderer playerSprite;
    private Animator playerAnimator;
    private Transform nameplates;
    private TextMeshPro localNameplate;
    private Vector2 previousPosition;
    private double readyDeadline;
    private double nextReady;
    private double nextPose;
    private double startsAt = double.PositiveInfinity;
    private double endsAt = double.PositiveInfinity;
    private int poseSequence;
    private bool released;
    private bool finishSent;
    private bool concluded;

    private void Start()
    {
        session = TheRunSession.Current;
        if (session == null)
            return;

        runner = session.Runner;
        session.Race = this;
        body = localPlayer.GetComponent<Rigidbody2D>();
        input = localPlayer.GetComponent<PlayerInput>();
        playerSprite = localPlayer.GetComponentInChildren<SpriteRenderer>();
        playerAnimator = localPlayer.GetComponent<Animator>();
        var labels = new GameObject("Runner nameplates");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(labels, gameObject.scene);
        nameplates = labels.transform;
        localNameplate = CreateNameplate(playerSprite, false);
        SetDriving(false);
        readyDeadline = Time.unscaledTimeAsDouble + 25;
        countdown.UseRaceClock(() => released ? Math.Max(0, endsAt - runner.SimulationTime) : countdown.DurationSeconds);
    }

    private void OnDestroy()
    {
        if (session != null && session.Race == this)
            session.Race = null;
    }

    private void SetDriving(bool enabled)
    {
        if (enabled)
        {
            body.simulated = true;
            input.ActivateInput();
        }
        else
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            input.DeactivateInput();
        }
    }

    private void Update()
    {
        if (runner == null || !runner.IsRunning || concluded)
            return;

        double now = runner.SimulationTime;
        if (double.IsPositiveInfinity(startsAt))
        {
            WaitForRacers();
            return;
        }

        countdown.ShowStartSeconds(startsAt - now);
        if (now >= endsAt)
        {
            if (released && !finishSent)
            {
                finishSent = true;
                SetDriving(false);
            }
            if (runner.IsServer)
                Conclude();
            return;
        }

        if (now < startsAt)
        {
            if (now >= nextPose)
                SendPose(now, body.position);
            return;
        }

        if (!released)
        {
            released = true;
            SetDriving(true);
            previousPosition = body.position;
        }

        if (!finishSent)
            SampleLocalPlayer(now);

        foreach (var pair in ghosts)
        {
            Ghost ghost = pair.Value;
            bool visible = runner.IsPlayerValid(pair.Key);
            if (ghost.sprite.enabled != visible)
                ghost.sprite.enabled = visible;
            if (!visible)
                continue;

            Vector3 target = ghost.position;
            Transform visual = ghost.sprite.transform;
            visual.position = (visual.position - target).sqrMagnitude > 25
                ? target : Vector3.Lerp(visual.position, target, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
        }

        if (runner.IsServer && AllPresentPlayersFinished())
            Conclude();
    }

    private void WaitForRacers()
    {
        if (runner.IsServer)
        {
            ready.Add(runner.LocalPlayer);
            foreach (var player in session.RaceEntrants.Keys)
                if (runner.IsPlayerValid(player) && !ready.Contains(player) &&
                    Time.unscaledTimeAsDouble < readyDeadline)
                    return;

            startsAt = runner.SimulationTime + 3.25;
            endsAt = startsAt + countdown.DurationSeconds;
            RPC_Start(runner, startsAt, endsAt);
        }
        else if (Time.unscaledTimeAsDouble >= nextReady)
        {
            nextReady = Time.unscaledTimeAsDouble + 1;
            RPC_Ready(runner);
        }
    }

    private void SampleLocalPlayer(double now)
    {
        Vector2 position = body.position;
        if (CrossesFinish(previousPosition, position))
        {
            SendPose(now, position);
            finishSent = true;
            SetDriving(false);
            if (runner.IsServer)
                AcceptFinish(runner.LocalPlayer, previousPosition, position);
            else
                RPC_Finish(runner, previousPosition, position);
            return;
        }

        if (now >= nextPose)
            SendPose(now, position);
        previousPosition = position;
    }

    private void SendPose(double now, Vector2 position)
    {
        nextPose = now + PoseInterval;
        RPC_Pose(runner, ++poseSequence, position, localPlayer.localScale.x < 0,
            body.linearVelocity.y, Mathf.Abs(body.linearVelocity.x), playerAnimator.GetBool(WallSliding));
    }

    private bool CrossesFinish(Vector2 previous, Vector2 current)
    {
        Bounds bounds = finishLine.bounds;
        if (previous.x >= bounds.min.x || current.x < bounds.min.x || current.x <= previous.x)
            return false;

        float fraction = (bounds.min.x - previous.x) / (current.x - previous.x);
        float y = Mathf.Lerp(previous.y, current.y, fraction);
        return y >= bounds.min.y && y <= bounds.max.y;
    }

    private void AcceptFinish(PlayerRef player, Vector2 previous, Vector2 current)
    {
        double now = runner.SimulationTime;
        if (concluded || now < startsAt || now >= endsAt || !session.RaceEntrants.ContainsKey(player) ||
            !runner.IsPlayerValid(player) || finishOrder.Contains(player) || !CrossesFinish(previous, current))
            return;

        finishOrder.Add(player);
        if (AllPresentPlayersFinished())
            Conclude();
    }

    private bool AllPresentPlayersFinished()
    {
        foreach (var player in session.RaceEntrants.Keys)
            if (runner.IsPlayerValid(player) && !finishOrder.Contains(player))
                return false;
        return true;
    }

    private void Conclude()
    {
        if (concluded)
            return;

        var entries = new List<TheRunRaceResult.Entry>(session.RaceEntrants.Count);
        foreach (var player in finishOrder)
            entries.Add(new TheRunRaceResult.Entry
            {
                player = player.RawEncoded, name = session.RaceEntrants[player], position = entries.Count + 1
            });
        foreach (var entrant in session.RaceEntrants)
            if (!finishOrder.Contains(entrant.Key))
                entries.Add(new TheRunRaceResult.Entry { player = entrant.Key.RawEncoded, name = entrant.Value });

        StopForResults();
        session.PublishRaceResult(new TheRunRaceResult { raceId = Guid.NewGuid().ToString("N"), entries = entries.ToArray() });
    }

    internal void StopForResults()
    {
        concluded = true;
        countdown.ShowStartSeconds(0);
        if (body != null)
            SetDriving(false);
    }

    private void ReceivePose(PlayerRef player, int sequence, Vector2 position, bool facingLeft,
        float verticalSpeed, float speed, bool wallSliding)
    {
        if (player == runner.LocalPlayer || !runner.IsPlayerValid(player) ||
            !float.IsFinite(position.x) || !float.IsFinite(position.y))
            return;

        if (!ghosts.TryGetValue(player, out Ghost ghost))
        {
            var visual = new GameObject("Ghost " + player.PlayerId);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(visual, gameObject.scene);
            visual.transform.position = position;
            var scale = playerSprite.transform.lossyScale;
            visual.transform.localScale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            var sprite = visual.AddComponent<SpriteRenderer>();
            sprite.sprite = playerSprite.sprite;
            sprite.sharedMaterial = playerSprite.sharedMaterial;
            sprite.sortingLayerID = playerSprite.sortingLayerID;
            sprite.sortingOrder = playerSprite.sortingOrder - 1;
            sprite.color = new Color(0.62f, 0.88f, 1f, 0.48f);
            var animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = playerAnimator.runtimeAnimatorController;
            ghost = new Ghost { sprite = sprite, animator = animator, nameplate = CreateNameplate(sprite, true) };
            ghosts.Add(player, ghost);
        }
        if (sequence <= ghost.sequence)
            return;

        ghost.sequence = sequence;
        ghost.position = position;
        ghost.sprite.flipX = facingLeft;
        if (verticalSpeed > 2 && ghost.lastVerticalSpeed <= 2)
            ghost.animator.SetTrigger(Jump);
        ghost.animator.SetFloat(YVelocity, verticalSpeed);
        ghost.animator.SetFloat(Magnitude, speed);
        ghost.animator.SetBool(WallSliding, wallSliding);
        ghost.lastVerticalSpeed = verticalSpeed;
    }

    private TextMeshPro CreateNameplate(SpriteRenderer sprite, bool isGhost)
    {
        var nameplate = new GameObject("Runner nickname").AddComponent<TextMeshPro>();
        nameplate.transform.SetParent(nameplates, false);
        nameplate.font = countdown.Font;
        nameplate.fontSize = 1.8f;
        nameplate.rectTransform.sizeDelta = new Vector2(6, 0.5f);
        nameplate.alignment = TextAlignmentOptions.Center;
        nameplate.textWrappingMode = TextWrappingModes.NoWrap;
        nameplate.richText = false;
        nameplate.color = isGhost ? new Color(0.62f, 0.88f, 1f, 0.85f) : Color.white;
        nameplate.outlineColor = Color.black;
        nameplate.outlineWidth = 0.2f;
        var renderer = nameplate.GetComponent<MeshRenderer>();
        renderer.sortingLayerID = sprite.sortingLayerID;
        renderer.sortingOrder = sprite.sortingOrder + 5;
        return nameplate;
    }

    private void LateUpdate()
    {
        if (runner == null || localNameplate == null)
            return;

        placedNameplates.Clear();
        PositionNameplate(localNameplate, playerSprite, runner.LocalPlayer);
        foreach (var pair in ghosts)
            PositionNameplate(pair.Value.nameplate, pair.Value.sprite, pair.Key);
    }

    private void PositionNameplate(TextMeshPro nameplate, SpriteRenderer sprite, PlayerRef player)
    {
        if (nameplate.gameObject.activeSelf != sprite.enabled)
            nameplate.gameObject.SetActive(sprite.enabled);
        if (!sprite.enabled)
            return;

        string nickname = session.GetNickname(player);
        if (nameplate.text != nickname)
            nameplate.text = nickname;

        Bounds bounds = sprite.bounds;
        float width = Mathf.Max(0.15f, nameplate.preferredWidth + 0.1f);
        float height = Mathf.Max(0.18f, nameplate.preferredHeight + 0.04f);
        var labelBounds = new Rect(bounds.center.x - width * 0.5f, bounds.max.y + 0.08f, width, height);
        for (int i = 0; i < placedNameplates.Count; i++)
        {
            if (!labelBounds.Overlaps(placedNameplates[i]))
                continue;

            labelBounds.y = placedNameplates[i].yMax + 0.03f;
            i = -1;
        }
        placedNameplates.Add(labelBounds);
        nameplate.transform.position = new Vector3(labelBounds.center.x, labelBounds.center.y, bounds.center.z);
    }

    private static TheRunRace FindRace(NetworkRunner sender)
    {
        var race = TheRunSession.Current?.Race;
        return race != null && race.runner == sender ? race : null;
    }

    [Rpc(TickAligned = false)]
    private static void RPC_Ready(NetworkRunner sender, RpcInfo info = default)
    {
        var race = FindRace(sender);
        if (race == null || !sender.IsServer || !race.session.RaceEntrants.ContainsKey(info.Source))
            return;

        race.ready.Add(info.Source);
        if (!double.IsPositiveInfinity(race.startsAt))
            RPC_Start(sender, race.startsAt, race.endsAt);
    }

    [Rpc(TickAligned = false)]
    private static void RPC_Start(NetworkRunner sender, double start, double end, RpcInfo info = default)
    {
        var race = FindRace(sender);
        if (race == null || sender.IsServer || info.Source.IsRealPlayer)
            return;

        race.startsAt = start;
        race.endsAt = end;
    }

    [Rpc(Channel = RpcChannel.Unreliable, TickAligned = false, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private static void RPC_Pose(NetworkRunner sender, int sequence, Vector2 position, bool facingLeft,
        float verticalSpeed, float speed, bool wallSliding, RpcInfo info = default)
    {
        var race = FindRace(sender);
        if (race != null && !race.concluded && info.Source.IsRealPlayer)
            race.ReceivePose(info.Source, sequence, position, facingLeft, verticalSpeed, speed, wallSliding);
    }

    [Rpc(TickAligned = false)]
    private static void RPC_Finish(NetworkRunner sender, Vector2 previous, Vector2 current, RpcInfo info = default)
    {
        var race = FindRace(sender);
        if (race != null && sender.IsServer)
            race.AcceptFinish(info.Source, previous, current);
    }
}
