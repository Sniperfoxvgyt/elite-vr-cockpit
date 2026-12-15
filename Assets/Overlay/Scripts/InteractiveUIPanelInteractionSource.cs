using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EVRC.Core.Actions;

namespace EVRC.Core.Overlay
{
    /// <summary>
    /// Bridges VR controller interaction into UGUI clicks on a world-space
    /// canvas. Ported from dantman/elite-vr-cockpit v0.9.0 (MPL-2.0); hover is
    /// trigger-based here (the fork removed IHoverable / controller hover calls).
    /// </summary>
    public class InteractiveUIPanelInteractionSource : MonoBehaviour, IActivateable
    {
        public Vector2 size;
        public InteractiveUIPanelInteractionDestination destination;
        public Dictionary<ControllerInteractionPoint, Coroutine> hoveringRoutines = new Dictionary<ControllerInteractionPoint, Coroutine>();

        private void OnTriggerEnter(Collider other)
        {
            var interactionPoint = other.GetComponent<ControllerInteractionPoint>();
            if (interactionPoint != null && !hoveringRoutines.ContainsKey(interactionPoint))
            {
                hoveringRoutines.Add(interactionPoint, StartCoroutine(Hovering(interactionPoint)));
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var interactionPoint = other.GetComponent<ControllerInteractionPoint>();
            if (interactionPoint != null)
            {
                Unhover(interactionPoint);
            }
        }

        public void Unhover(ControllerInteractionPoint interactionPoint)
        {
            if (hoveringRoutines.ContainsKey(interactionPoint))
            {
                StopCoroutine(hoveringRoutines[interactionPoint]);
                hoveringRoutines.Remove(interactionPoint);
            }

            if (destination)
            {
                destination.Hover();
            }
        }

        public IEnumerator Hovering(ControllerInteractionPoint interactionPoint)
        {
            Vector2 cursorPoint;
            while (enabled)
            {
                cursorPoint = CalculateCursorPoint(interactionPoint.transform.position);

                if (destination)
                {
                    destination.Hover(cursorPoint);
                }

                yield return null;
            }
        }

        public Action Activate(ControllerInteractionPoint interactionPoint)
        {
            Vector2 clickPoint = CalculateCursorPoint(interactionPoint.transform.position);

            if (destination)
            {
                destination.Click(clickPoint);
            }

            // Return a noop since all we care about for now is clicks
            return () => { };
        }

        /**
         * Calculate a 0-1 viewpoint coordinate for the cursor based on a world space 3d point
         */
        protected Vector2 CalculateCursorPoint(Vector3 worldPoint)
        {
            var localPoint = transform.InverseTransformPoint(worldPoint);

            return localPoint / size + Vector2.one / 2f;
        }
    }
}
