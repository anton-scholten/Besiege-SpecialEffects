using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SpecialEffectsMod
{
    // Stops the camera zooming while the pointer is over the thing this is on, so
    // the wheel scrolls the panel or a selector's list instead of pulling the
    // camera in.
    //
    // StatMaster.DisableCameraZoom is a counter, not a flag -- Besiege's own
    // scrollbars hold it the same way -- so every hold has to be given back
    // exactly once, including when the object goes away while still hovered.
    //
    // Enter and exit reach the whole chain of parents of whatever the pointer is
    // actually on, so one of these on a window covers every row in it.
    public class ZoomGuard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private bool held;

        public void OnPointerEnter(PointerEventData pointer) { Hold(true); }
        public void OnPointerExit(PointerEventData pointer) { Hold(false); }

        private void OnDisable() { Hold(false); }

        private void Hold(bool on)
        {
            if (held == on) return;
            try
            {
                StatMaster.DisableCameraZoom(on);
                held = on;
            }
            catch (Exception)
            {
                held = false;
            }
        }
    }
}
