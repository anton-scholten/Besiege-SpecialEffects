using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SpecialEffectsMod
{
    // A transparent sheet over an Input Field that turns a horizontal drag into a
    // change of value, and a click into a caret.
    //
    // It has to be a sheet rather than a behaviour on the field itself: InputField
    // implements IDragHandler for text selection, uGUI dispatches a drag to every
    // handler on the object it hits, and dragging a number would sweep a selection
    // across it at the same time. A child intercepts the drag first, and passes a
    // plain click on to the field.
    public class ValueField : MonoBehaviour, IDragHandler, IPointerClickHandler
    {
        public UnityEngine.UI.InputField field;

        // Pixels dragged, handed to whoever owns the number.
        public Action<float> dragged;

        // Off while the row's Auto switch is off: the sheet stays, so the field
        // below it cannot be typed into either.
        public bool locked;

        // How far the pointer may wander before a click counts as a drag. Without
        // it a hand that moves one pixel between press and release turned a click
        // into a drag: the field never took focus, so the caret came and went, and
        // the value was nudged by whatever that pixel was worth.
        private const float Slack = 4f;

        public void OnDrag(PointerEventData move)
        {
            if (locked || dragged == null) return;
            if (Steady(move)) return;
            dragged(move.delta.x);
        }

        private static bool Steady(PointerEventData pointer)
        {
            return (pointer.position - pointer.pressPosition).sqrMagnitude < Slack * Slack;
        }

        public void OnPointerClick(PointerEventData click)
        {
            if (locked || field == null) return;
            // A drag ends with a click too; only a pointer that stayed put means
            // "type here".
            if (!Steady(click)) return;

            // Not activated here. The sheet handles neither pointer-down nor
            // selection, so both reach the field on their own -- which is what puts
            // the caret where the pointer is. Activating it as well queues a second
            // activation that lands at the end of the frame and drags the caret
            // back to the start. Watched instead, and only stepped in on if the
            // field somehow has not taken focus by itself.
            waiting = Patience;
            if (click.clickCount >= 2) selecting = Insist;
        }

        // Double-click selects the lot. The field would do this itself, but the
        // sheet is what the pointer hits. Not in the click either: ActivateInputField
        // only asks for focus, and an unfocused field has nothing to select.
        //
        // Asserted over a few frames: the field settles its own caret in its
        // LateUpdate, and which of the two runs first is not ours to decide.
        private const int Insist = 3;

        // Frames a click is given to focus the field by itself before this does it.
        private const int Patience = 2;

        private int selecting;
        private int waiting;

        private void LateUpdate()
        {
            if (field == null) return;

            if (waiting > 0)
            {
                waiting--;
                if (waiting == 0 && !field.isFocused) field.ActivateInputField();
            }

            if (selecting <= 0 || !field.isFocused) return;

            // Anchor and focus, and nothing else. `caretPosition` looks like the
            // third thing to set and is not: its setter writes both ends at once,
            // so it collapses the selection that was just made.
            selecting--;
            field.selectionAnchorPosition = 0;
            field.selectionFocusPosition = field.text.Length;
        }
    }
}
