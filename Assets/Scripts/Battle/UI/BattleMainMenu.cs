using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Battle.UI
{
    public sealed class BattleMainMenu : MonoBehaviour
    {
        private const float DesignAspect = 16f / 9f;
        private const string CancelInput = "Cancel";
        private static string lastMode;

        [SerializeField] private RectTransform stage;
        [SerializeField] private RectTransform duelist;
        [SerializeField] private RectTransform orbit;
        [SerializeField] private RectTransform foreground;
        [SerializeField] private CanvasGroup menuControls;
        [SerializeField] private BattleMenuItem[] items;
        [SerializeField] private Text status;
        [SerializeField] private Button exit;
        [SerializeField] private GameObject exitDialog;
        [SerializeField] private Button stay;
        [SerializeField] private Button confirmExit;
        [SerializeField] private BattleModeAssets modeAssets;
        [SerializeField] private RawImage playerPortrait;

        private BattleMenuItem selected;
        private GameObject returnFocus;
        private Rect previousSafeArea;
        private int previousWidth;
        private int previousHeight;
        private Vector2 duelistRest;
        private Vector2 foregroundRest;

        private void Start()
        {
            if (modeAssets != null && playerPortrait != null)
            {
                playerPortrait.texture = modeAssets.EquippedAvatar;
                playerPortrait.uvRect = new Rect(0, 0, 1, 1);
            }
            duelistRest = duelist.anchoredPosition;
            foregroundRest = foreground.anchoredPosition;
            exit.onClick.AddListener(OpenExitDialog);
            stay.onClick.AddListener(CloseExitDialog);
            confirmExit.onClick.AddListener(Quit);
            FitStage();
            var initial = string.IsNullOrEmpty(lastMode)
                ? items[0]
                : Array.Find(items, item => item.Destination == lastMode) ?? items[0];
            foreach (var item in items)
                item.SetHighlighted(item == initial);
            selected = initial;
            initial.Focus();
        }

        private void OnDestroy()
        {
            exit.onClick.RemoveListener(OpenExitDialog);
            stay.onClick.RemoveListener(CloseExitDialog);
            confirmExit.onClick.RemoveListener(Quit);
        }

        private void Update()
        {
            FitStage();
            var time = Time.unscaledTime;
            duelist.anchoredPosition = duelistRest + new Vector2(0, 4 * Mathf.Sin(time * .92f));
            orbit.localEulerAngles = new Vector3(0, 0, time * 6 % 360);
            foreground.anchoredPosition = foregroundRest + new Vector2(
                11 * Mathf.Sin(time * .52f), 8 * Mathf.Sin(time * .76f));
            if (selected != null)
                selected.Pulse(.66f + .24f * Mathf.Sin(time * 2.8f));

            if (Input.GetButtonDown(CancelInput))
            {
                if (exitDialog.activeSelf)
                    CloseExitDialog();
                else
                    OpenExitDialog();
            }
        }

        private void FitStage()
        {
            var safe = Screen.safeArea;
            var width = Screen.width;
            var height = Screen.height;
            if (width <= 0 || height <= 0 || safe.width <= 0 || safe.height <= 0)
                return;
            if (safe == previousSafeArea && width == previousWidth && height == previousHeight)
                return;

            previousSafeArea = safe;
            previousWidth = width;
            previousHeight = height;
            var fitWidth = Mathf.Min(safe.width, safe.height * DesignAspect);
            var fitHeight = fitWidth / DesignAspect;
            var center = safe.center;
            stage.anchorMin = new Vector2((center.x - fitWidth / 2) / width, (center.y - fitHeight / 2) / height);
            stage.anchorMax = new Vector2((center.x + fitWidth / 2) / width, (center.y + fitHeight / 2) / height);
        }

        internal void Pick(BattleMenuItem item)
        {
            if (exitDialog.activeSelf || selected == item)
                return;
            if (selected != null)
                selected.SetHighlighted(false);
            selected = item;
            selected.SetHighlighted(true);
            status.text = "";
        }

        internal void ShowUnavailable(string mode)
        {
            status.text = mode + " is not available yet.";
        }

        internal static void RememberMode(string destination) => lastMode = destination;

        private void OpenExitDialog()
        {
            if (exitDialog.activeSelf)
                return;
            var events = EventSystem.current;
            returnFocus = events == null ? null : events.currentSelectedGameObject;
            menuControls.interactable = false;
            menuControls.blocksRaycasts = false;
            exitDialog.SetActive(true);
            stay.Select();
        }

        private void CloseExitDialog()
        {
            exitDialog.SetActive(false);
            menuControls.interactable = true;
            menuControls.blocksRaycasts = true;
            var events = EventSystem.current;
            if (events != null && returnFocus != null && returnFocus.activeInHierarchy)
                events.SetSelectedGameObject(returnFocus);
            else if (selected != null)
                selected.Focus();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
