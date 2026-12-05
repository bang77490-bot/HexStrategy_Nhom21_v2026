using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HexStrategy.App.View
{
    /// <summary>
    /// Detects right-clicks on HUD skill buttons to toggle the detail inspection tooltip
    /// without activating the skill or clearing the currently selected unit.
    /// </summary>
    public sealed class SkillButtonRightClickHandler : MonoBehaviour, IPointerClickHandler
    {
        public event Action OnRightClicked;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Right)
            {
                return;
            }

            eventData.Use();
            OnRightClicked?.Invoke();
        }
    }
}
