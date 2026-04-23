using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ExitStrategy2
{
    /// <summary>
    /// Manages all in-game UI. Attach to a Canvas GameObject.
    /// Requires TextMeshPro for text elements.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("References")]
        public GameManager  gameManager;
        public TurnManager  turnManager;
        public TimerSystem  timerSystem;

        // ─── HUD ──────────────────────────────────────────────────────────────
        [Header("HUD")]
        public TextMeshProUGUI roundLabel;
        public TextMeshProUGUI activeTeamLabel;
        public TextMeshProUGUI phaseLabel;
        public TextMeshProUGUI turnTimerLabel;
        public TextMeshProUGUI operationTimerLabel;
        public TextMeshProUGUI redScoreLabel;
        public TextMeshProUGUI blueScoreLabel;

        // ─── Leader Panel ─────────────────────────────────────────────────────
        [Header("Leader Panel")]
        public GameObject     leaderPanel;
        public TextMeshProUGUI leaderInstructionLabel;
        public Button         operationTimeButton;
        public TextMeshProUGUI operationTimeButtonLabel;

        // ─── Mover Panel ──────────────────────────────────────────────────────
        [Header("Mover Panel")]
        public GameObject moverPanel;
        public TextMeshProUGUI moverInstructionLabel;
        public Button     btnUp, btnDown, btnLeft, btnRight;

        // ─── Log ──────────────────────────────────────────────────────────────
        [Header("Event Log")]
        public TextMeshProUGUI eventLogText;
        private Queue<string> _logLines = new Queue<string>();
        private const int MAX_LOG_LINES = 8;

        // ─── Game Over ────────────────────────────────────────────────────────
        [Header("Game Over")]
        public GameObject     gameOverPanel;
        public TextMeshProUGUI gameOverLabel;
        public Button         restartButton;

        // ─── Setup Panel ──────────────────────────────────────────────────────
        [Header("Setup Panel")]
        public GameObject setupPanel;

        // ─────────────────────────────────────────────────────────────────────

        void OnEnable()
        {
            turnManager.OnTurnStarted    += OnTurnStarted;
            turnManager.OnMoverDesignated += OnMoverDesignated;
            turnManager.OnTurnPassed     += OnTurnPassed;
            turnManager.OnMoverEliminated += OnMoverEliminatedByTimer;
            turnManager.OnNewRound       += OnNewRound;

            gameManager.OnMoverMoved      += OnMoverMoved;
            gameManager.OnMoverEscaped    += OnMoverEscaped;
            gameManager.OnMoverEliminated += OnMoverEliminated;
            gameManager.OnGameOver        += OnGameOver;

            timerSystem.OnOperationTimeExpired += OnOperationTimeExpired;

            // Direction buttons
            if (btnUp)    btnUp.onClick.AddListener(()    => turnManager.MoverSelectDirection(MoveDirection.Up));
            if (btnDown)  btnDown.onClick.AddListener(()  => turnManager.MoverSelectDirection(MoveDirection.Down));
            if (btnLeft)  btnLeft.onClick.AddListener(()  => turnManager.MoverSelectDirection(MoveDirection.Left));
            if (btnRight) btnRight.onClick.AddListener(() => turnManager.MoverSelectDirection(MoveDirection.Right));

            if (operationTimeButton)
                operationTimeButton.onClick.AddListener(OnOperationTimeButtonClicked);

            if (restartButton)
                restartButton.onClick.AddListener(OnRestartClicked);
        }

        void OnDisable()
        {
            turnManager.OnTurnStarted    -= OnTurnStarted;
            turnManager.OnMoverDesignated -= OnMoverDesignated;
            turnManager.OnTurnPassed     -= OnTurnPassed;
            turnManager.OnMoverEliminated -= OnMoverEliminatedByTimer;
            turnManager.OnNewRound       -= OnNewRound;

            gameManager.OnMoverMoved      -= OnMoverMoved;
            gameManager.OnMoverEscaped    -= OnMoverEscaped;
            gameManager.OnMoverEliminated -= OnMoverEliminated;
            gameManager.OnGameOver        -= OnGameOver;

            timerSystem.OnOperationTimeExpired -= OnOperationTimeExpired;
        }

        void Update()
        {
            UpdateTimerDisplays();
            UpdateScores();
        }

        // ─── HUD Updates ──────────────────────────────────────────────────────

        void UpdateTimerDisplays()
        {
            if (turnTimerLabel)
                turnTimerLabel.text = $"Turn: {timerSystem.GetTurnTimerDisplay()}";

            if (operationTimerLabel)
            {
                if (timerSystem.OperationTimeActive)
                {
                    operationTimerLabel.gameObject.SetActive(true);
                    operationTimerLabel.text = $"OP TIME: {timerSystem.GetOperationTimerDisplay()}";
                }
                else
                {
                    operationTimerLabel.gameObject.SetActive(false);
                }
            }
        }

        void UpdateScores()
        {
            if (redScoreLabel)
                redScoreLabel.text  = $"Red Escaped: {gameManager.RedEscaped}/2";
            if (blueScoreLabel)
                blueScoreLabel.text = $"Blue Escaped: {gameManager.BlueEscaped}/2";
        }

        // ─── Turn Events ──────────────────────────────────────────────────────

        void OnTurnStarted(Team team)
        {
            if (activeTeamLabel) activeTeamLabel.text = $"Active Team: {team}";
            if (phaseLabel)      phaseLabel.text      = "Leader: Designate a Mover";

            ShowLeaderPanel(team);
            HideMoverPanel();

            Log($"{team} team's turn — leader designate a mover!");
        }

        void OnMoverDesignated(int moverId)
        {
            if (phaseLabel) phaseLabel.text = $"Mover {moverId}: Choose Direction";
            HideLeaderPanel();
            ShowMoverPanel(moverId);
            Log($"Mover {moverId} designated — choose your direction!");
        }

        void OnTurnPassed(Team team)
        {
            Log($"{team} leader failed to designate — turn passed!");
            HideLeaderPanel();
            HideMoverPanel();
        }

        void OnMoverEliminatedByTimer(int moverId)
        {
            Log($"Mover {moverId} failed to move in time — ELIMINATED!");
            HideMoverPanel();
        }

        void OnNewRound(int round)
        {
            if (roundLabel) roundLabel.text = $"Round {round}";
            Log($"=== Round {round} begins ===");
        }

        void OnOperationTimeExpired()
        {
            Log("Operation time expired. Resuming turn...");
        }

        // ─── Game Events ──────────────────────────────────────────────────────

        void OnMoverMoved(Team team, int id, BoardPosition from, BoardPosition to)
        {
            Log($"{team} Mover {id} moved: {from} → {to}");
        }

        void OnMoverEscaped(Team team, int id)
        {
            Log($"🎉 {team} Mover {id} ESCAPED through D4!");
        }

        void OnMoverEliminated(Team team, int id)
        {
            Log($"❌ {team} Mover {id} eliminated.");
        }

        void OnGameOver(Team winner)
        {
            leaderPanel?.SetActive(false);
            moverPanel?.SetActive(false);

            if (gameOverPanel) gameOverPanel.SetActive(true);
            if (gameOverLabel) gameOverLabel.text = $"{winner} Team Wins!";

            Log($"GAME OVER — {winner} wins!");
        }

        // ─── Leader Panel ─────────────────────────────────────────────────────

        void ShowLeaderPanel(Team team)
        {
            if (!leaderPanel) return;
            leaderPanel.SetActive(true);

            if (leaderInstructionLabel)
                leaderInstructionLabel.text = $"{team} Leader: Click on a mover to select it";

            // Operation time button
            bool opAvailable = !timerSystem.OperationTimeActive &&
                               !(team == Team.Red  ? timerSystem.RedOperationUsed
                                                   : timerSystem.BlueOperationUsed);
            if (operationTimeButton)
            {
                operationTimeButton.interactable = opAvailable;
                if (operationTimeButtonLabel)
                    operationTimeButtonLabel.text = opAvailable ? "Request Operation Time" : "Op Time Used";
            }
        }

        void HideLeaderPanel() => leaderPanel?.SetActive(false);

        void OnOperationTimeButtonClicked()
        {
            bool granted = turnManager.RequestOperationTime(turnManager.ActiveTeam);
            if (granted) Log($"{turnManager.ActiveTeam} operation time started (5 min)!");
        }

        // ─── Mover Panel ──────────────────────────────────────────────────────

        void ShowMoverPanel(int moverId)
        {
            if (!moverPanel) return;
            moverPanel.SetActive(true);
            if (moverInstructionLabel)
                moverInstructionLabel.text = $"Mover {moverId}: Select direction (or you'll be eliminated!)";
        }

        void HideMoverPanel() => moverPanel?.SetActive(false);

        // ─── Restart ──────────────────────────────────────────────────────────

        void OnRestartClicked()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        // ─── Event Log ────────────────────────────────────────────────────────

        void Log(string message)
        {
            _logLines.Enqueue(message);
            while (_logLines.Count > MAX_LOG_LINES) _logLines.Dequeue();
            if (eventLogText)
                eventLogText.text = string.Join("\n", _logLines);
            Debug.Log($"[UIManager] {message}");
        }
    }
}
