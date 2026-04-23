using System.Collections.Generic;
using UnityEngine;

namespace ExitStrategy2
{
    /// <summary>
    /// Manages the 7x7 game board, tile types, and spatial queries.
    /// Board columns: A-G (0-6), Rows: 1-7 (0-6 internally).
    /// Exit: D4 (col=3, row=3)
    /// Obstacles: A4 (col=0, row=3), G4 (col=6, row=3)
    /// Column D = col index 3 (vertical restriction)
    /// Row 4    = row index 3 (horizontal restriction)
    /// </summary>
    public class BoardManager : MonoBehaviour
    {
        public const int BOARD_SIZE = 7;

        // Board coordinate constants
        public static readonly BoardPosition EXIT_POSITION    = new BoardPosition(3, 3); // D4
        public static readonly BoardPosition OBSTACLE_LEFT    = new BoardPosition(0, 3); // A4
        public static readonly BoardPosition OBSTACLE_RIGHT   = new BoardPosition(6, 3); // G4
        public const int RESTRICTED_ROW = 3;    // row 4 (index 3) - no horizontal placement
        public const int RESTRICTED_COL = 3;    // col D (index 3) - no vertical placement

        [Header("Prefabs")]
        public GameObject normalTilePrefab;
        public GameObject exitTilePrefab;
        public GameObject obstacleTilePrefab;

        [Header("Tile Size")]
        public float tileSize = 1.1f;

        private TileType[,] _board = new TileType[BOARD_SIZE, BOARD_SIZE];
        private GameObject[,] _tileObjects = new GameObject[BOARD_SIZE, BOARD_SIZE];

        // Runtime piece tracking: position -> mover id
        private Dictionary<string, int> _piecePositions = new Dictionary<string, int>();

        void Awake()
        {
            InitBoard();
        }

        // DEBUG: For testing, spawn tiles at start. In production, this might be triggered by a setup phase.
        void Start()
        {
            SpawnTiles();
        }
        // DEBUG END

        void InitBoard()
        {
            for (int c = 0; c < BOARD_SIZE; c++)
            {
                for (int r = 0; r < BOARD_SIZE; r++)
                {
                    _board[c, r] = TileType.Normal;
                }
            }

            _board[EXIT_POSITION.col, EXIT_POSITION.row]       = TileType.Exit;
            _board[OBSTACLE_LEFT.col, OBSTACLE_LEFT.row]        = TileType.Obstacle;
            _board[OBSTACLE_RIGHT.col, OBSTACLE_RIGHT.row]      = TileType.Obstacle;
        }

        public void SpawnTiles()
        {
            for (int c = 0; c < BOARD_SIZE; c++)
            {
                for (int r = 0; r < BOARD_SIZE; r++)
                {
                    Vector3 worldPos = BoardToWorld(new BoardPosition(c, r));
                    TileType type = _board[c, r];

                    GameObject prefab = type == TileType.Exit ? exitTilePrefab :
                                        type == TileType.Obstacle ? obstacleTilePrefab :
                                        normalTilePrefab;

                    if (prefab != null)
                    {
                        _tileObjects[c, r] = Instantiate(prefab, worldPos, Quaternion.identity, transform);
                        _tileObjects[c, r].name = $"Tile_{(char)('A' + c)}{r + 1}";
                    }
                }
            }
        }

        // ─── Coordinate helpers ───────────────────────────────────────────────

        public Vector3 BoardToWorld(BoardPosition pos)
        {
            return new Vector3(pos.col * tileSize, 0f, pos.row * tileSize);
        }

        public BoardPosition WorldToBoard(Vector3 worldPos)
        {
            int c = Mathf.RoundToInt(worldPos.x / tileSize);
            int r = Mathf.RoundToInt(worldPos.z / tileSize);
            return new BoardPosition(c, r);
        }

        public bool IsInBounds(BoardPosition pos)
        {
            return pos.col >= 0 && pos.col < BOARD_SIZE && pos.row >= 0 && pos.row < BOARD_SIZE;
        }

        public TileType GetTileType(BoardPosition pos)
        {
            if (!IsInBounds(pos)) return TileType.Obstacle;
            return _board[pos.col, pos.row];
        }

        // ─── Piece tracking ───────────────────────────────────────────────────

        public void RegisterPiece(int moverId, BoardPosition pos)
        {
            _piecePositions[pos.ToString()] = moverId;
        }

        public void UnregisterPiece(BoardPosition pos)
        {
            _piecePositions.Remove(pos.ToString());
        }

        public void MovePiece(BoardPosition from, BoardPosition to)
        {
            if (_piecePositions.TryGetValue(from.ToString(), out int id))
            {
                _piecePositions.Remove(from.ToString());
                _piecePositions[to.ToString()] = id;
            }
        }

        public bool HasPiece(BoardPosition pos)
        {
            return _piecePositions.ContainsKey(pos.ToString());
        }

        public int GetPieceAt(BoardPosition pos)
        {
            _piecePositions.TryGetValue(pos.ToString(), out int id);
            return id;
        }

        // ─── Movement resolution ──────────────────────────────────────────────

        /// <summary>
        /// Given a starting position and direction, returns the final position
        /// the piece will reach (stops before obstacles, board edges, other pieces).
        /// Returns null if the piece cannot move at all.
        /// </summary>
        public BoardPosition ResolveMove(BoardPosition start, MoveDirection dir)
        {
            int dc = 0, dr = 0;
            switch (dir)
            {
                case MoveDirection.Up:    dr =  1; break;
                case MoveDirection.Down:  dr = -1; break;
                case MoveDirection.Right: dc =  1; break;
                case MoveDirection.Left:  dc = -1; break;
            }

            BoardPosition current = new BoardPosition(start.col, start.row);
            BoardPosition last    = null;

            while (true)
            {
                BoardPosition next = new BoardPosition(current.col + dc, current.row + dr);

                if (!IsInBounds(next)) break;

                TileType nextType = GetTileType(next);

                if (nextType == TileType.Obstacle) break;
                if (HasPiece(next)) break;

                last = next;
                current = next;

                // Stop when reaching the exit (piece escapes)
                if (nextType == TileType.Exit) break;
            }

            // If last == start or null, piece didn't move
            return (last != null && !last.Equals(start)) ? last : null;
        }

        // ─── Placement validation ─────────────────────────────────────────────

        /// <summary>
        /// Returns true if a team can place a mover at the given position during setup.
        /// Rules:
        ///   - Must be in team's camp half (Red: rows 0-2, Blue: rows 4-6)
        ///   - Cannot be in restricted row (row 4 = index 3) horizontally
        ///   - Cannot be in restricted col (col D = index 3) vertically
        ///   - No two pieces in the same row for a team
        ///   - Position must be empty
        /// </summary>
        public bool IsValidPlacement(BoardPosition pos, Team team,
                                     List<BoardPosition> teamPlacements)
        {
            if (!IsInBounds(pos)) return false;
            if (GetTileType(pos) != TileType.Normal) return false;
            if (HasPiece(pos)) return false;

            // Team half restriction
            bool inRedCamp  = pos.row <= 2;
            bool inBlueCamp = pos.row >= 4;
            if (team == Team.Red  && !inRedCamp)  return false;
            if (team == Team.Blue && !inBlueCamp) return false;

            // Restricted column D (index 3)
            if (pos.col == RESTRICTED_COL) return false;

            // Restricted row 4 (index 3) — but that's the exit row, outside camps anyway
            if (pos.row == RESTRICTED_ROW) return false;

            // Max 2 pieces per row for this team
            int countInRow = 0;
            foreach (var placed in teamPlacements)
            {
                if (placed.row == pos.row) countInRow++;
            }
            if (countInRow >= 2) return false;

            return true;
        }
    }
}
