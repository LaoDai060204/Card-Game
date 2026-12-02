using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Battle.Decks
{
    public sealed class BattleCardFocus : MonoBehaviour, ISelectHandler
    {
        internal Action Changed { private get; set; }

        public void OnSelect(BaseEventData eventData) => Changed?.Invoke();
    }
}
