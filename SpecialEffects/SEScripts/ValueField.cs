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

            // Only when it is not already focused: activating a field that is
            // resets its caret at the end of the frame, over anything set here.
            if (!field.isFocused) field.ActivateInputField();
            if (click.clickCount >= 2) selecting = Insist;
        }

        // Double-click selects the lot.
        //
        // The field would do this itself, but the sheet is what the pointer hits,
        // so its click never reaches it. And the selection cannot be made in the
        // click either: ActivateInputField only asks for focus, and a field that is
        // not focused yet has nothing to select.
        //
        // Asserted over a few frames rather than once. The field settles its own
        // caret in its LateUpdate, and which of the two runs first is not ours to
        // decide, so saying it once can be undone in the same frame it is said.
        private const int Insist = 3;

        private int selecting;

        private void LateUpdate()
        {
            if (selecting <= 0 || field == null) return;
            if (!field.isFocused) return;

            selecting--;
            field.selectionAnchorPosition = 0;
            field.selectionFocusPosition = field.text.Length;
            field.caretPosition = field.text.Length;
        }
    }
}
