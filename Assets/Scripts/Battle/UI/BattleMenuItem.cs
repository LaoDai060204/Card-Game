using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Battle.UI
{
    public sealed class BattleMenuItem : MonoBehaviour, ISelectHandler, IPointerEnterHandler
    {
        [SerializeField] private BattleMainMenu menu;
        [SerializeField] private Button button;
        [SerializeField] private Text title;
        [SerializeField] private RawImage plate;
        [SerializeField] private Texture idlePlate;
        [SerializeField] private Texture activePlate;
        [SerializeField] private CanvasGroup focusLight;
        [SerializeField] private string destinationScene;

        private void OnEnable() => button.onClick.AddListener(Open);
        private void OnDisable() => button.onClick.RemoveListener(Open);

        public void OnSelect(BaseEventData eventData) => menu.Pick(this);

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button.IsInteractable())
                Focus();
        }

        internal void Focus() => button.Select();

        internal void SetHighlighted(bool highlighted)
        {
            plate.texture = highlighted ? activePlate : idlePlate;
            focusLight.gameObject.SetActive(highlighted);
        }

        internal void Pulse(float strength) => focusLight.alpha = strength;

        private void Open()
        {
            if (!string.IsNullOrWhiteSpace(destinationScene) && Application.CanStreamedLevelBeLoaded(destinationScene))
            {
                SceneManager.LoadSceneAsync(destinationScene);
                return;
            }

            menu.ShowUnavailable(title.text);
        }
    }
}
