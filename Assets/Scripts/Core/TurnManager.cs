using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExitStrategy2
{
    /// <summary>
    /// Manages turn flow:
    ///   1. Leader Phase: Active team's leader designates a mover number (60s).
    ///   2. Mover Phase:  Designated mover selects a direction and moves (60s).
    ///   3. On expire:    Pass turn / eliminate mover.
    /// </summary>
    public class TurnManager : MonoBehaviour
    {
        public enum TurnPhase { LeaderDesignation, MoverSelection, Idle }

        [Header("References")]
        public TimerSystem timerSystem;
        public GameManager gameManager;

        // ─── State ────────────────────────────────────────────────────────────

        public Team    ActiveTeam        { get; private set; } = Team.Red;
        public TurnPhase CurrentPhase    { get; private set; } = TurnPhase.Idle;
        public int     DesignatedMoverId { get; private set; } = -1; // -1 = none
        public int     RoundNumber       { get; private set; } = 1;

        // Events
        public event Action<Team>    OnTurnStarted;
        public event Action<int>     OnMoverDesignated;    // mover id
        public event Action<Team>    OnTurnPassed;         // turn passed (timer expired on leader)
        public event Action<int>     OnMoverEliminated;    // mover failed to move in time
        public event Action<int>     OnNewRound;

        void OnEnable()
        {
            timerSystem.OnTurnTimerExpired += HandleTurnTimerExpired;
        }

        void OnDisable()
        {
            timerSystem.OnTurnTimerExpired -= HandleTurnTimerExpired;
        }

        // ─── Turn flow ────────────────────────────────────────────────────────

        public void StartGame()
        {
            RoundNumber = 1;
            timerSystem.ResetOperationTimeForRound();
            BeginLeaderPhase(Team.Red);
        }

        void BeginLeaderPhase(Team team)
        {
            ActiveTeam        = team;
            DesignatedMoverId = -1;
            CurrentPhase      = TurnPhase.LeaderDesignation;
            timerSystem.StartTurnTimer();
            OnTurnStarted?.Invoke(team);
            Debug.Log($"[TurnManager] Round {RoundNumber} - {team} leader phase (60s to designate mover).");
        }

        /// <summary>
        /// Called by the UI when the active team's leader picks a mover (1-6).
        /// </summary>
        public bool LeaderDesignateMover(int moverId)
        {
            if (CurrentPhase != TurnPhase.LeaderDesignation) return false;
            if (!gameManager.IsMoverAvailable(ActiveTeam, moverId)) return false;

            DesignatedMoverId = moverId;
            CurrentPhase      = TurnPhase.MoverSelection;
            timerSystem.StartTurnTimer(); // Reset 60s for mover
            OnMoverDesignated?.Invoke(moverId);
            Debug.Log($"[TurnManager] {ActiveTeam} leader designated Mover {moverId}. Mover has 60s to move.");
            return true;
        }

        /// <summary>
        /// Called by the UI when the designated mover picks a direction.
        /// Returns true if the move was valid.
        /// </summary>
        public bool MoverSelectDirection(MoveDirection direction)
        {
            if (CurrentPhase != TurnPhase.MoverSelection) return false;
            if (DesignatedMoverId < 0) return false;

            bool moved = gameManager.ExecuteMoverMove(ActiveTeam, DesignatedMoverId, direction);

            if (moved)
            {
                timerSystem.StopTurnTimer();
                EndTurn();
            }
            // If move returned false (blocked), mover must pick again within remaining time
            return moved;
        }

        void HandleTurnTimerExpired()
        {
            switch (CurrentPhase)
            {
                case TurnPhase.LeaderDesignation:
                    // Leader failed to designate → pass turn
                    Debug.Log($"[TurnManager] {ActiveTeam} leader failed to designate. Turn passed.");
                    OnTurnPassed?.Invoke(ActiveTeam);
                    EndTurn();
                    break;

                case TurnPhase.MoverSelection:
                    // Mover failed to move → eliminate mover, end turn
                    Debug.Log($"[TurnManager] {ActiveTeam} Mover {DesignatedMoverId} failed to move. Eliminated.");
                    gameManager.EliminateMover(ActiveTeam, DesignatedMoverId);
                    OnMoverEliminated?.Invoke(DesignatedMoverId);
                    EndTurn();
                    break;
            }
        }

        void EndTurn()
        {
            CurrentPhase = TurnPhase.Idle;
            Team nextTeam = ActiveTeam == Team.Red ? Team.Blue : Team.Red;

            // Check if both teams have now moved → new round
            if (nextTeam == Team.Red)
            {
                RoundNumber++;
                timerSystem.ResetOperationTimeForRound();
                OnNewRound?.Invoke(RoundNumber);
                Debug.Log($"[TurnManager] === Round {RoundNumber} begins ===");
            }

            if (!gameManager.IsGameOver())
            {
                BeginLeaderPhase(nextTeam);
            }
        }

        // ─── Operation time ───────────────────────────────────────────────────

        /// <summary>
        /// Only the active team's leader may request operation time.
        /// </summary>
        public bool RequestOperationTime(Team requestingTeam)
        {
            if (requestingTeam != ActiveTeam) return false;
            if (CurrentPhase == TurnPhase.Idle) return false;
            return timerSystem.RequestOperationTime(requestingTeam);
        }
    }
}
