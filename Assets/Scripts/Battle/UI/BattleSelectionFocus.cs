using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Battle.UI
{
    public sealed class BattleSelectionFocus : MonoBehaviour, ISelectHandler
    {
        internal Action Changed { private get; set; }

        public void OnSelect(BaseEventData eventData) => Changed?.Invoke();
    }
}
