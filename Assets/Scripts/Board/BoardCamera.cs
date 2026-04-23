using UnityEngine;

namespace ExitStrategy2
{
    /// <summary>
    /// Simple top-down camera controller for the 7x7 board.
    /// Attach to the Main Camera. Optionally supports panning and zooming.
    /// </summary>
    public class BoardCamera : MonoBehaviour
    {
        [Header("Target")]
        public BoardManager boardManager;

        [Header("Camera Settings")]
        public float height        = 10f;
        public float tiltAngle     = 55f;   // degrees from horizontal
        public float panSpeed      = 5f;
        public float zoomSpeed     = 2f;
        public float minHeight     = 5f;
        public float maxHeight     = 20f;

        void Start()
        {
            CenterOnBoard();
        }

        void CenterOnBoard()
        {
            if (boardManager == null) return;

            float center = (BoardManager.BOARD_SIZE - 1) * boardManager.tileSize * 0.5f;
            Vector3 target = new Vector3(center, 0f, center);

            transform.position = new Vector3(center, height, center - height * Mathf.Tan(Mathf.Deg2Rad * (90f - tiltAngle)));
            transform.LookAt(target);
        }

        void Update()
        {
            HandlePan();
            HandleZoom();
        }

        void HandlePan()
        {
            float h = Input.GetAxis("Horizontal");
            float v = Input.GetAxis("Vertical");
            
            if (h != 0 || v != 0)
            {
                // Panning moves X and Z freely
                Vector3 move = new Vector3(h, 0f, v) * panSpeed * Time.deltaTime;
                transform.position += move;
            }
        }

        void HandleZoom()
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll != 0)
            {
                height = Mathf.Clamp(height - scroll * zoomSpeed * 10f, minHeight, maxHeight);
                
                // Only change the Y (height) and Z (offset), don't reset X!
                ApplyZoom();
            }
        }

        void ApplyZoom()
        {
            // 1. Calculate how much the Z needs to be offset from the focal point based on the NEW height
            float zOffset = height * Mathf.Tan(Mathf.Deg2Rad * (90f - tiltAngle));

            // 2. We find the current point on the ground (y=0) that the camera is looking at
            // This ensures we stay focused on the same spot even after panning
            float currentFocusZ = transform.position.z + (transform.position.y * Mathf.Tan(Mathf.Deg2Rad * (90f - tiltAngle)));

            // 3. Set the new position: Keep X, use new Height, and adjust Z to maintain the angle to the focus point
            transform.position = new Vector3(transform.position.x, height, currentFocusZ - zOffset);

            // 4. Look at that focal point
            transform.LookAt(new Vector3(transform.position.x, 0f, currentFocusZ));
        }
    }
}
