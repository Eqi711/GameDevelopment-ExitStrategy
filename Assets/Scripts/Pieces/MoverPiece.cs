using System;
using UnityEngine;

namespace ExitStrategy2
{
    /// <summary>
    /// Represents one of the 6 movers on the board.
    /// Attached to a GameObject that visually represents the piece.
    /// </summary>
    public class MoverPiece : MonoBehaviour
    {
        [Header("Identity")]
        public int moverId;          // 1-6 (unique per team: Red 1-6, Blue 1-6)
        public Team team;

        [Header("State")]
        public BoardPosition currentPosition;
        public bool isEliminated;
        public bool hasEscaped;

        [Header("References")]
        public BoardManager boardManager;
        public TurnManager turnManager;

        // Events
        public event Action<MoverPiece> OnEliminated;
        public event Action<MoverPiece> OnEscaped;
        public event Action<MoverPiece, BoardPosition, BoardPosition> OnMoved;

        // ─── Movement ─────────────────────────────────────────────────────────

        /// <summary>
        /// Attempts to move in the given direction.
        /// Returns true if the piece moved, false if blocked.
        /// If the piece lands on the exit, it escapes.
        /// </summary>
        public bool TryMove(MoveDirection direction)
        {
            if (isEliminated || hasEscaped) return false;

            BoardPosition destination = boardManager.ResolveMove(currentPosition, direction);

            if (destination == null) return false; // No movement possible

            BoardPosition from = currentPosition;

            // Update board tracking
            boardManager.UnregisterPiece(from);
            boardManager.RegisterPiece(moverId, destination);

            currentPosition = destination;

            // Move the visual
            transform.position = boardManager.BoardToWorld(destination);

            OnMoved?.Invoke(this, from, destination);

            // Check escape
            if (boardManager.GetTileType(destination) == TileType.Exit)
            {
                Escape();
            }

            return true;
        }

        public void Escape()
        {
            hasEscaped = true;
            boardManager.UnregisterPiece(currentPosition);
            gameObject.SetActive(false);
            OnEscaped?.Invoke(this);
            Debug.Log($"[ExitStrategy2] {team} Mover {moverId} ESCAPED!");
        }

        public void Eliminate()
        {
            if (isEliminated) return;
            isEliminated = true;
            boardManager.UnregisterPiece(currentPosition);
            gameObject.SetActive(false);
            OnEliminated?.Invoke(this);
            Debug.Log($"[ExitStrategy2] {team} Mover {moverId} ELIMINATED for speaking.");
        }

        // ─── Setup ────────────────────────────────────────────────────────────

        void Awake()
        {
            // Ensure we have a collider for click detection
            if (GetComponent<Collider>() == null)
            {
                gameObject.AddComponent<BoxCollider>();
            }
        }

        public void PlaceAt(BoardPosition pos)
        {
            currentPosition = pos;
            boardManager.RegisterPiece(moverId, pos);
            transform.position = boardManager.BoardToWorld(pos);
        }

        // ─── Input Handling ───────────────────────────────────────────────────

        void OnMouseDown()
        {
            if (turnManager == null) return;
            if (isEliminated || hasEscaped) return;
            if (turnManager.CurrentPhase != TurnManager.TurnPhase.LeaderDesignation) return;
            if (turnManager.ActiveTeam != team) return;

            turnManager.LeaderDesignateMover(moverId);
        }
    }
}
