using System;
using UnityEngine;

namespace ExitStrategy2
{
    /// <summary>
    /// Manages the 1-minute turn timers and 5-minute operation time per round.
    /// Call Tick(deltaTime) from a manager's Update().
    /// </summary>
    public class TimerSystem : MonoBehaviour
    {
        public const float TURN_TIME_LIMIT      = 60f;   // 1 minute per turn
        public const float OPERATION_TIME_LIMIT = 300f;  // 5 minutes per round

        // ─── Turn timer ───────────────────────────────────────────────────────

        public float TurnTimeRemaining { get; private set; }
        public bool TurnTimerActive    { get; private set; }

        public event Action OnTurnTimerExpired;

        public void StartTurnTimer()
        {
            TurnTimeRemaining = TURN_TIME_LIMIT;
            TurnTimerActive   = true;
        }

        public void StopTurnTimer()
        {
            TurnTimerActive = false;
        }

        public void PauseTurnTimer()
        {
            TurnTimerActive = false;
        }

        public void ResumeTurnTimer()
        {
            TurnTimerActive = true;
        }

        // ─── Operation time ───────────────────────────────────────────────────

        public float OperationTimeRemaining   { get; private set; }
        public bool  OperationTimeActive      { get; private set; }
        public bool  RedOperationUsed         { get; private set; }
        public bool  BlueOperationUsed        { get; private set; }

        public event Action OnOperationTimeExpired;

        /// <summary>
        /// Call at the start of each new round to reset operation time availability.
        /// </summary>
        public void ResetOperationTimeForRound()
        {
            RedOperationUsed  = false;
            BlueOperationUsed = false;
        }

        /// <summary>
        /// Leaders can request operation time once per round.
        /// Returns true if operation time was granted.
        /// </summary>
        public bool RequestOperationTime(Team requestingTeam)
        {
            if (OperationTimeActive) return false;

            if (requestingTeam == Team.Red  && RedOperationUsed)  return false;
            if (requestingTeam == Team.Blue && BlueOperationUsed) return false;

            if (requestingTeam == Team.Red)  RedOperationUsed  = true;
            else                             BlueOperationUsed = true;

            OperationTimeRemaining = OPERATION_TIME_LIMIT;
            OperationTimeActive    = true;
            PauseTurnTimer(); // Turn timer pauses during operation time
            Debug.Log($"[TimerSystem] {requestingTeam} operation time started.");
            return true;
        }

        public void EndOperationTime()
        {
            OperationTimeActive = false;
            ResumeTurnTimer();
            Debug.Log("[TimerSystem] Operation time ended.");
            OnOperationTimeExpired?.Invoke();
        }

        // ─── Update ───────────────────────────────────────────────────────────

        public void Tick(float deltaTime)
        {
            if (OperationTimeActive)
            {
                OperationTimeRemaining -= deltaTime;
                if (OperationTimeRemaining <= 0f)
                {
                    OperationTimeRemaining = 0f;
                    EndOperationTime();
                }
                return; // Don't tick turn timer during operation time
            }

            if (TurnTimerActive)
            {
                TurnTimeRemaining -= deltaTime;
                if (TurnTimeRemaining <= 0f)
                {
                    TurnTimeRemaining = 0f;
                    TurnTimerActive   = false;
                    OnTurnTimerExpired?.Invoke();
                }
            }
        }

        // ─── Helpers ──────────────────────────────────────────────────────────

        public string FormatTime(float seconds)
        {
            int m = (int)(seconds / 60f);
            int s = (int)(seconds % 60f);
            return $"{m:00}:{s:00}";
        }

        public string GetTurnTimerDisplay()    => FormatTime(TurnTimeRemaining);
        public string GetOperationTimerDisplay() => FormatTime(OperationTimeRemaining);
    }
}
