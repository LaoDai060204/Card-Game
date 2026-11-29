using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace MDPro3.CoreDuel
{
    internal sealed class CoreDuelCutIn
    {
        private readonly CoreDuelScreen screen;
        private readonly RectTransform overlay;
        private readonly Image background;
        private readonly RawImage image;
        private readonly Text title;
        private readonly Button skip;
        private readonly VideoPlayer player;
        private RenderTexture frame;
        private bool ended;
        public bool Playing { get; private set; }

        public CoreDuelCutIn(CoreDuelScreen screen, Transform root)
        {
            this.screen = screen;
            background = CoreDuelScreen.Paint(root, "Summon effect", 0, 0, 1, 1, Color.black);
            overlay = background.rectTransform;
            image = CoreDuelScreen.Box(overlay, "Cut-in frame", .08f, .064f, .92f, .936f)
                .gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            var fit = image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;
            title = screen.Label(overlay, "", 47, new Color(1f, .86f, .67f), TextAnchor.MiddleCenter,
                .12f, .32f, .88f, .67f);
            skip = screen.ButtonAt(overlay, "Skip", .855f, .875f, .961f, .949f, Skip);
            player = overlay.gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = false;
            player.waitForFirstFrame = true;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.audioOutputMode = VideoAudioOutputMode.Direct;
            player.errorReceived += OnError;
            player.loopPointReached += OnComplete;
            overlay.gameObject.SetActive(false);
        }

        public void Play(DuelCard card)
        {
            if (Playing)
                return;
            Playing = true;
            ended = false;
            var clip = card.ArtKey == null ? null : Resources.Load<VideoClip>($"CoreDuel/CutIn-{card.ArtKey}");
            background.color = new Color(.02f, .025f, .04f, clip == null ? .37f : .96f);
            overlay.gameObject.SetActive(true);
            screen.ModalChanged(true);
            CoreDuelScreen.Focus(skip);
            screen.StartCoroutine(Show(card, clip));
        }

        public void Skip() => ended = true;

        public void Dispose()
        {
            if (player != null)
            {
                player.errorReceived -= OnError;
                player.loopPointReached -= OnComplete;
                player.Stop();
                player.targetTexture = null;
            }
            if (frame != null)
            {
                frame.Release();
                Object.Destroy(frame);
            }
        }

        private IEnumerator Show(DuelCard card, VideoClip clip)
        {
            title.text = card.Name;
            title.gameObject.SetActive(true);
            image.gameObject.SetActive(false);
            try
            {
                if (clip != null)
                {
                    if (frame == null)
                        frame = new RenderTexture(1280, 720, 0);
                    player.targetTexture = frame;
                    image.texture = frame;
                    player.clip = clip;
                    player.Prepare();
                    var deadline = Time.realtimeSinceStartup + 3f;
                    while (!ended && !player.isPrepared && Time.realtimeSinceStartup < deadline)
                        yield return null;
                    if (!ended && player.isPrepared)
                    {
                        title.gameObject.SetActive(false);
                        image.gameObject.SetActive(true);
                        player.Play();
                        deadline = Time.realtimeSinceStartup + (float)clip.length + 2f;
                        while (!ended && Time.realtimeSinceStartup < deadline)
                            yield return null;
                    }
                }
                else
                {
                    var deadline = Time.realtimeSinceStartup + .44f;
                    while (!ended && Time.realtimeSinceStartup < deadline)
                    {
                        var alpha = Mathf.Clamp01((deadline - Time.realtimeSinceStartup) * 5f);
                        title.canvasRenderer.SetAlpha(alpha);
                        yield return null;
                    }
                }
            }
            finally
            {
                Playing = false;
                if (player != null && clip != null)
                {
                    player.Stop();
                    player.clip = null;
                }
                if (title != null)
                    title.canvasRenderer.SetAlpha(1f);
                if (overlay != null)
                    overlay.gameObject.SetActive(false);
                if (screen != null && screen.isActiveAndEnabled)
                    screen.ModalChanged(false);
            }
        }

        private void OnError(VideoPlayer _, string message)
        {
            Debug.LogWarning($"Core Duel could not play a summon clip: {message}");
            ended = true;
        }

        private void OnComplete(VideoPlayer _) => ended = true;
    }
}
