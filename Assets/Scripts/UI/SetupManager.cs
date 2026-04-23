using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ExitStrategy2
{
    /// <summary>
    /// Handles the pre-game setup phase where each team places their 6 movers.
    /// Each team places movers in their camp (Red: rows 1-3, Blue: rows 5-7),
    /// obeying the column D and row 4 restrictions and max-2-per-row rule.
    /// </summary>
    public class SetupManager : MonoBehaviour
    {
        [Header("References")]
        public GameManager  gameManager;
        public BoardManager boardManager;

        [Header("Setup UI")]
        public GameObject setupPanel;
        public TextMeshProUGUI instructionLabel;
        public TextMeshProUGUI teamLabel;
        public Button     confirmButton;
        public TextMeshProUGUI confirmButtonLabel;

        [Header("Grid Input")]
        public Transform  gridButtonContainer;
        public Button     gridButtonPrefab;

        // ─── State ────────────────────────────────────────────────────────────

        private Team  _currentSetupTeam = Team.Red;
        private int   _placingMoverId   = 1;
        private List<BoardPosition> _redPlacements  = new List<BoardPosition>();
        private List<BoardPosition> _bluePlacements = new List<BoardPosition>();

        private List<Button> _gridButtons = new List<Button>();

        void Start()
        {
            BuildGridButtons();
            UpdateSetupUI();

            if (confirmButton)
                confirmButton.onClick.AddListener(OnConfirmClicked);
        }

        // ─── Grid ─────────────────────────────────────────────────────────────

        void BuildGridButtons()
        {
            if (!gridButtonContainer || !gridButtonPrefab) return;

            for (int r = BoardManager.BOARD_SIZE - 1; r >= 0; r--)
            {
                for (int c = 0; c < BoardManager.BOARD_SIZE; c++)
                {
                    int col = c, row = r;
                    BoardPosition pos = new BoardPosition(col, row);

                    Button btn = Instantiate(gridButtonPrefab, gridButtonContainer);
                    btn.name = pos.ToNotation();

                    var label = btn.GetComponentInChildren<TextMeshProUGUI>();
                    if (label) label.text = pos.ToNotation();

                    btn.onClick.AddListener(() => OnGridButtonClicked(pos));
                    _gridButtons.Add(btn);
                }
            }

            RefreshGridButtons();
        }

        void RefreshGridButtons()
        {
            List<BoardPosition> currentPlacements =
                _currentSetupTeam == Team.Red ? _redPlacements : _bluePlacements;

            foreach (Button btn in _gridButtons)
            {
                if (!btn) continue;

                // Parse position from name
                string notation = btn.name;
                if (notation.Length < 2) continue;
                int col = notation[0] - 'A';
                if (!int.TryParse(notation[1].ToString(), out int rowNum)) continue;
                BoardPosition pos = new BoardPosition(col, rowNum - 1);

                bool valid = boardManager.IsValidPlacement(pos, _currentSetupTeam, currentPlacements);
                bool taken = currentPlacements.Exists(p => p.Equals(pos));

                btn.interactable = valid && !taken;

                // Visual feedback via color
                var colors = btn.colors;
                if (taken)
                {
                    colors.normalColor = _currentSetupTeam == Team.Red
                        ? new Color(1f, 0.4f, 0.4f)
                        : new Color(0.4f, 0.6f, 1f);
                }
                else if (!valid)
                {
                    colors.normalColor = new Color(0.3f, 0.3f, 0.3f);
                }
                else
                {
                    colors.normalColor = Color.white;
                }
                btn.colors = colors;
            }
        }

        void OnGridButtonClicked(BoardPosition pos)
        {
            if (_placingMoverId > GameManager.MOVERS_PER_TEAM) return;

            List<BoardPosition> currentPlacements =
                _currentSetupTeam == Team.Red ? _redPlacements : _bluePlacements;

            if (!boardManager.IsValidPlacement(pos, _currentSetupTeam, currentPlacements)) return;

            bool placed = gameManager.PlaceMover(_currentSetupTeam, _placingMoverId, pos);
            if (!placed) return;

            currentPlacements.Add(pos);
            _placingMoverId++;

            UpdateSetupUI();
            RefreshGridButtons();
        }

        // ─── UI ───────────────────────────────────────────────────────────────

        void UpdateSetupUI()
        {
            if (teamLabel)
                teamLabel.text = $"{_currentSetupTeam} Team Setup";

            if (instructionLabel)
            {
                if (_placingMoverId <= GameManager.MOVERS_PER_TEAM)
                    instructionLabel.text = $"Place Mover {_placingMoverId} of {GameManager.MOVERS_PER_TEAM}";
                else
                    instructionLabel.text = "All movers placed! Confirm when ready.";
            }

            bool allPlaced = _placingMoverId > GameManager.MOVERS_PER_TEAM;
            if (confirmButton)
            {
                confirmButton.interactable = allPlaced;
                if (confirmButtonLabel)
                    confirmButtonLabel.text = _currentSetupTeam == Team.Red
                        ? "Confirm Red Setup"
                        : "Start Game";
            }
        }

        void OnConfirmClicked()
        {
            if (_currentSetupTeam == Team.Red)
            {
                // Switch to Blue setup
                _currentSetupTeam = Team.Blue;
                _placingMoverId   = 1;
                UpdateSetupUI();
                RefreshGridButtons();
            }
            else
            {
                // Both teams placed — start the game
                setupPanel?.SetActive(false);
                gameManager.StartGame();
            }
        }

        // ─── Undo last placement ──────────────────────────────────────────────

        public void UndoLastPlacement()
        {
            List<BoardPosition> currentPlacements =
                _currentSetupTeam == Team.Red ? _redPlacements : _bluePlacements;

            if (currentPlacements.Count == 0) return;

            int lastId = _placingMoverId - 1;
            if (lastId < 1) return;

            BoardPosition lastPos = currentPlacements[currentPlacements.Count - 1];
            currentPlacements.RemoveAt(currentPlacements.Count - 1);
            boardManager.UnregisterPiece(lastPos);

            // Destroy the mover object
            MoverPiece mover = gameManager.GetMover(_currentSetupTeam, lastId);
            if (mover) Destroy(mover.gameObject);

            _placingMoverId = lastId;
            UpdateSetupUI();
            RefreshGridButtons();
        }
    }
}
