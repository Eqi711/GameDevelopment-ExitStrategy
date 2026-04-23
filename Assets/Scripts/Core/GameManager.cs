using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExitStrategy2
{
    /// <summary>
    /// Central game coordinator. Manages teams, escape/elimination tracking,
    /// win conditions, and bridges TurnManager ↔ BoardManager ↔ MoverPieces.
    /// 
    /// Win condition: First team to have 2 movers escape wins.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public const int MOVERS_PER_TEAM  = 6;
        public const int LEADERS_PER_TEAM = 2;
        public const int ESCAPE_TARGET    = 2;

        [Header("References")]
        public BoardManager boardManager;
        public TurnManager  turnManager;
        public TimerSystem  timerSystem;

        [Header("Prefabs")]
        public GameObject redMoverPrefab;
        public GameObject blueMoverPrefab;

        // ─── State ────────────────────────────────────────────────────────────

        private Dictionary<int, MoverPiece> _redMovers  = new Dictionary<int, MoverPiece>();
        private Dictionary<int, MoverPiece> _blueMovers = new Dictionary<int, MoverPiece>();

        public int RedEscaped  { get; private set; }
        public int BlueEscaped { get; private set; }

        public GamePhase CurrentPhase { get; private set; } = GamePhase.Setup;
        public Team?     Winner       { get; private set; }

        // Events
        public event Action<Team, int, BoardPosition, BoardPosition> OnMoverMoved;
        public event Action<Team, int>  OnMoverEscaped;
        public event Action<Team, int>  OnMoverEliminated;
        public event Action<Team>       OnGameOver;

        // ─── Lifecycle ────────────────────────────────────────────────────────

        void Awake()
        {
            if (boardManager == null) boardManager = FindObjectOfType<BoardManager>();
            if (timerSystem  == null) timerSystem  = FindObjectOfType<TimerSystem>();
            if (turnManager  == null) turnManager  = FindObjectOfType<TurnManager>();
        }

        void Update()
        {
            if (CurrentPhase == GamePhase.Playing || CurrentPhase == GamePhase.OperationTime)
            {
                timerSystem.Tick(Time.deltaTime);
            }
        }

        // ─── Setup ────────────────────────────────────────────────────────────

        /// <summary>
        /// Called during setup phase to place a mover.
        /// </summary>
        public bool PlaceMover(Team team, int moverId, BoardPosition pos)
        {
            if (CurrentPhase != GamePhase.Setup) return false;

            List<BoardPosition> existing = GetTeamPositions(team);
            if (!boardManager.IsValidPlacement(pos, team, existing)) return false;

            GameObject prefab = team == Team.Red ? redMoverPrefab : blueMoverPrefab;
            GameObject go = prefab != null
                ? Instantiate(prefab)
                : new GameObject($"{team}_Mover_{moverId}");

            MoverPiece mover = go.GetComponent<MoverPiece>() ?? go.AddComponent<MoverPiece>();
            mover.moverId      = moverId;
            mover.team         = team;
            mover.boardManager = boardManager;
            mover.turnManager  = turnManager;

            mover.OnEscaped    += HandleMoverEscaped;
            mover.OnEliminated += HandleMoverEliminated;
            mover.OnMoved      += HandleMoverMoved;

            mover.PlaceAt(pos);

            GetMovers(team)[moverId] = mover;
            return true;
        }

        public void StartGame()
        {
            if (CurrentPhase != GamePhase.Setup) return;
            CurrentPhase = GamePhase.Playing;
            turnManager.StartGame();
        }

        // ─── Queried by TurnManager ───────────────────────────────────────────

        public bool IsMoverAvailable(Team team, int moverId)
        {
            var movers = GetMovers(team);
            if (!movers.ContainsKey(moverId)) return false;
            MoverPiece m = movers[moverId];
            return !m.isEliminated && !m.hasEscaped;
        }

        public bool ExecuteMoverMove(Team team, int moverId, MoveDirection direction)
        {
            var movers = GetMovers(team);
            if (!movers.ContainsKey(moverId)) return false;
            return movers[moverId].TryMove(direction);
        }

        public void EliminateMover(Team team, int moverId)
        {
            var movers = GetMovers(team);
            if (movers.ContainsKey(moverId))
                movers[moverId].Eliminate();
        }

        public bool IsGameOver() => Winner.HasValue;

        // ─── Event handlers ───────────────────────────────────────────────────

        void HandleMoverEscaped(MoverPiece mover)
        {
            if (mover.team == Team.Red) RedEscaped++;
            else                        BlueEscaped++;

            OnMoverEscaped?.Invoke(mover.team, mover.moverId);
            Debug.Log($"[GameManager] {mover.team} escapes: {(mover.team == Team.Red ? RedEscaped : BlueEscaped)}/{ESCAPE_TARGET}");

            CheckWinCondition();
        }

        void HandleMoverEliminated(MoverPiece mover)
        {
            OnMoverEliminated?.Invoke(mover.team, mover.moverId);
        }

        void HandleMoverMoved(MoverPiece mover, BoardPosition from, BoardPosition to)
        {
            OnMoverMoved?.Invoke(mover.team, mover.moverId, from, to);
        }

        void CheckWinCondition()
        {
            if (RedEscaped  >= ESCAPE_TARGET) DeclareWinner(Team.Red);
            else if (BlueEscaped >= ESCAPE_TARGET) DeclareWinner(Team.Blue);
        }

        void DeclareWinner(Team team)
        {
            Winner       = team;
            CurrentPhase = GamePhase.GameOver;
            timerSystem.StopTurnTimer();
            OnGameOver?.Invoke(team);
            Debug.Log($"[GameManager] === GAME OVER: {team} WINS! ===");
        }

        // ─── Helpers ──────────────────────────────────────────────────────────

        Dictionary<int, MoverPiece> GetMovers(Team team)
            => team == Team.Red ? _redMovers : _blueMovers;

        List<BoardPosition> GetTeamPositions(Team team)
        {
            var positions = new List<BoardPosition>();
            foreach (var kv in GetMovers(team))
                if (!kv.Value.isEliminated && !kv.Value.hasEscaped)
                    positions.Add(kv.Value.currentPosition);
            return positions;
        }

        public List<MoverPiece> GetActiveMovers(Team team)
        {
            var result = new List<MoverPiece>();
            foreach (var kv in GetMovers(team))
                if (!kv.Value.isEliminated && !kv.Value.hasEscaped)
                    result.Add(kv.Value);
            return result;
        }

        public MoverPiece GetMover(Team team, int id)
        {
            GetMovers(team).TryGetValue(id, out MoverPiece m);
            return m;
        }
    }
}
