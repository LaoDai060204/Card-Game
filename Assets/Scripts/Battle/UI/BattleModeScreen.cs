using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Battle.UI
{
    public sealed partial class BattleModeScreen : MonoBehaviour
    {
        private enum Mode { Story, FreeBattle, Ranked, Customization }

        [SerializeField] private Mode mode;
        [SerializeField] private TextAsset layout;
        [SerializeField] private BattleModeAssets assets;

        private BattleUi ui;
        private Transform stage;
        private int storyPage = -1;

        private void Start()
        {
            ui = new BattleUi(assets.Regular, assets.Bold, assets.Frame("SlantedCyan").texture);
            var root = BattleKitView.Build(layout.text, assets.Frame, assets.Backdrop,
                box => ui.Label(box, "", 30, TextAnchor.MiddleCenter, BattleUi.Ink, 0, 0, 1, 1, true));
            root.transform.SetParent(transform, false);
            stage = root.transform.Find("Canvas 1920 x 1080");

            if (EventSystem.current == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform, false);
            }

            SetText("Currency", "0 BC", 29);

            Action("Back", "Back", Back);
            SetText("Controls", "ENTER  Select    /    ESC  Back", 21, BattleUi.Muted, TextAnchor.MiddleLeft);

            switch (mode)
            {
                case Mode.Story:
                    SetupStory();
                    break;
                case Mode.FreeBattle:
                    SetupFreeBattle();
                    break;
                case Mode.Ranked:
                    SetupRanked();
                    break;
                case Mode.Customization:
                    SetupCustomization();
                    break;
            }
        }

        private void Update()
        {
            if (Input.GetButtonDown("Cancel"))
                Back();
        }

        private void Back()
        {
            if (mode == Mode.Story && storyPage >= 0)
            {
                storyPage = -1;
                ShowStoryIntro();
                FindButton("Start chapter").Select();
                return;
            }

            SceneManager.LoadSceneAsync("Main");
        }

        private RectTransform Node(string name) => (RectTransform)stage.Find(name);
        private Button FindButton(string name) => Node(name).GetComponent<Button>();

        private Button Action(string name, string text, UnityEngine.Events.UnityAction run, int size = 29)
        {
            var button = FindButton(name);
            SetText(name, text, size);
            button.onClick.AddListener(run);
            return button;
        }

        private void SetText(string name, string value, int size = 30, Color? color = null,
            TextAnchor alignment = TextAnchor.MiddleCenter) =>
            Write(Node(name).GetComponentInChildren<Text>(), value, size, color, alignment);

        private static void Write(Text text, string value, int size, Color? color = null,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            text.text = value;
            text.fontSize = text.resizeTextMaxSize = size;
            text.color = color ?? BattleUi.Ink;
            text.alignment = alignment;
        }

        private static RawImage Media(Transform slot, Texture2D texture, float ratio = 0)
        {
            var image = slot.Find("Artwork").GetComponent<RawImage>();
            image.texture = texture;
            image.enabled = texture != null;
            image.uvRect = new Rect(0, 0, 1, 1);
            if (texture == null || ratio <= 0)
                return image;

            var aspect = texture.width / (float)texture.height;
            var width = Mathf.Min(1, ratio / aspect);
            var height = Mathf.Min(1, aspect / ratio);
            image.uvRect = new Rect((1 - width) * .5f, (1 - height) * .5f, width, height);
            return image;
        }

        private Button[] Grid(string name) => Node(name).GetComponentsInChildren<Button>();
    }
}
