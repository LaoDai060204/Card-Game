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
        [SerializeField] private Image plate;
        [SerializeField] private Sprite idlePlate;
        [SerializeField] private Sprite activePlate;
        [SerializeField] private CanvasGroup focusLight;
        [SerializeField] private string destinationScene;

        private void OnEnable() => button.onClick.AddListener(Open);
        private void OnDisable() => button.onClick.RemoveListener(Open);

        internal string Destination => destinationScene;

        public void OnSelect(BaseEventData eventData) => menu.Pick(this);

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button.IsInteractable())
                Focus();
        }

        internal void Focus() => button.Select();

        internal void SetHighlighted(bool highlighted)
        {
            plate.sprite = highlighted ? activePlate : idlePlate;
            focusLight.gameObject.SetActive(highlighted);
        }

        internal void Pulse(float strength) => focusLight.alpha = strength;

        private void Open()
        {
            if (!string.IsNullOrWhiteSpace(destinationScene) && Application.CanStreamedLevelBeLoaded(destinationScene))
            {
                BattleMainMenu.RememberMode(destinationScene);
                SceneManager.LoadSceneAsync(destinationScene);
                return;
            }

            menu.ShowUnavailable(title.text);
        }
    }
}
