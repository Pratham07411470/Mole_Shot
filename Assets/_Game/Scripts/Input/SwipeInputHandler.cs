using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace MoleShot.Input
{
    /// <summary>
    /// Detects swipe gestures on touchscreen and mouse (editor fallback).
    /// Broadcasts events for interested systems (BallLauncher, TrajectoryPreview).
    ///
    /// Mapping logic is intentionally kept in <see cref="BallLauncher"/> — this
    /// class only reports raw screen-space data so it stays reusable.
    /// </summary>
    public class SwipeInputHandler : MonoBehaviour
    {
        // ── Events ────────────────────────────────────────────────────────────
        /// <summary>Touch/click pressed. Arg = screen position (pixels).</summary>
        public event Action<Vector2> OnSwipeStarted;

        /// <summary>Finger/cursor moved after press. Args = start pos, current pos (pixels).</summary>
        public event Action<Vector2, Vector2> OnSwipeUpdated;

        /// <summary>
        /// Touch/click released. Args = total screen delta (pixels), duration (seconds).
        /// Delta is currentPos - startPos.
        /// </summary>
        public event Action<Vector2, float> OnSwipeReleased;

        // ── Configuration ─────────────────────────────────────────────────────
        [Tooltip("Minimum pixel distance to register as a swipe (avoids accidental taps).")]
        [SerializeField] private float minSwipePixels = 30f;

        // ── State ─────────────────────────────────────────────────────────────
        private Vector2 _startPosition;
        private float   _startTime;
        private bool    _tracking;

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void Update()
        {
            // Prioritise touch; fall back to mouse for editor/desktop testing.
            if (Touchscreen.current != null && Touchscreen.current.touches.Count > 0)
                HandleTouch();
            else
                HandleMouse();
        }

        // ── Touch ─────────────────────────────────────────────────────────────

        private void HandleTouch()
        {
            // Use primary finger only.
            TouchControl                     touch = Touchscreen.current.primaryTouch;
            UnityEngine.InputSystem.TouchPhase phase = touch.phase.ReadValue();

            switch (phase)
            {
                case UnityEngine.InputSystem.TouchPhase.Began:
                    BeginSwipe(touch.position.ReadValue());
                    break;

                case UnityEngine.InputSystem.TouchPhase.Moved:
                    if (_tracking)
                        UpdateSwipe(touch.position.ReadValue());
                    break;

                case UnityEngine.InputSystem.TouchPhase.Ended:
                case UnityEngine.InputSystem.TouchPhase.Canceled:
                    if (_tracking)
                        EndSwipe(touch.position.ReadValue());
                    break;
            }
        }

        // ── Mouse (editor / desktop fallback) ────────────────────────────────

        private void HandleMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.leftButton.wasPressedThisFrame)
                BeginSwipe(mouse.position.ReadValue());
            else if (mouse.leftButton.isPressed && _tracking)
                UpdateSwipe(mouse.position.ReadValue());
            else if (mouse.leftButton.wasReleasedThisFrame && _tracking)
                EndSwipe(mouse.position.ReadValue());
        }

        // ── Swipe Lifecycle ───────────────────────────────────────────────────

        private void BeginSwipe(Vector2 screenPos)
        {
            _startPosition = screenPos;
            _startTime     = Time.unscaledTime;
            _tracking      = true;
            OnSwipeStarted?.Invoke(screenPos);
        }

        private void UpdateSwipe(Vector2 currentPos)
        {
            OnSwipeUpdated?.Invoke(_startPosition, currentPos);
        }

        private void EndSwipe(Vector2 endPos)
        {
            _tracking = false;
            Vector2 delta = endPos - _startPosition;

            // Filter noise: ignore tiny movements.
            if (delta.magnitude < minSwipePixels)
                return;

            float duration = Time.unscaledTime - _startTime;
            OnSwipeReleased?.Invoke(delta, duration);
        }
    }
}
