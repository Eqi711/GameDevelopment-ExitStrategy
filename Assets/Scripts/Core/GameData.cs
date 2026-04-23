using System;
using UnityEngine;

namespace ExitStrategy2
{
    public enum Team { Red, Blue }
    public enum Role { Leader, Mover }
    public enum GamePhase { Setup, Playing, OperationTime, GameOver }
    public enum MoveDirection { Up, Down, Left, Right }
    public enum TileType { Normal, Exit, Obstacle }

    [Serializable]
    public class BoardPosition
    {
        public int col; // 0-6 (A-G)
        public int row; // 0-6 (1-7)

        public BoardPosition(int col, int row)
        {
            this.col = col;
            this.row = row;
        }

        public bool Equals(BoardPosition other)
        {
            return other != null && col == other.col && row == other.row;
        }

        public static BoardPosition FromNotation(string notation)
        {
            // e.g. "D4" -> col=3, row=3
            int col = notation[0] - 'A';
            int row = int.Parse(notation[1].ToString()) - 1;
            return new BoardPosition(col, row);
        }

        public string ToNotation()
        {
            return $"{(char)('A' + col)}{row + 1}";
        }

        public override string ToString() => ToNotation();
    }

    [Serializable]
    public class PlayerInfo
    {
        public int id;
        public string playerName;
        public Team team;
        public Role role;
        public bool isEliminated;
        public BoardPosition position; // null for leaders (in base camp)
    }

    [Serializable]
    public class GameState
    {
        public GamePhase phase;
        public Team currentTurn;
        public int roundNumber;
        public float turnTimeRemaining;
        public float operationTimeRemaining;
        public bool operationTimeActive;
        public int redEscaped;
        public int blueEscaped;
    }
}
