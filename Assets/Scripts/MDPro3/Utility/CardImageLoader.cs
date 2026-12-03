using MDPro3.BattleSpirits;
using Cysharp.Threading.Tasks;
using Ionic.Zip;
using MDPro3.Duel.YGOSharp;
using MDPro3.IO;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;

namespace MDPro3.Utility
{
    public static class CardImageLoader
    {

        #region Fields and properties

        private class VideoCacheEntry
        {
            public Texture Texture;
            public CardRenderer Renderer;
            public int ReferenceCount;
            public bool IsPersistent;
            public Task<(Texture Texture, CardRenderer Renderer)> LoadingTask;
        }

        private const int CARD_NAME_HEIGHT = 175;
        public const float DEFAULT_ASPECT = 723 / 1054f;

        private static readonly ConcurrentDictionary<int, CacheEntry> cachedArts = new();
        private static readonly ConcurrentDictionary<int, CacheEntry> cachedCards = new();
        private static readonly ConcurrentDictionary<int, Texture2D> cachedCardNames = new();
        private static readonly ConcurrentDictionary<int, Texture2D> cachedOverFrames = new();
        private static readonly ConcurrentDictionary<int, VideoCacheEntry> cachedVideoCards = new();

        private static readonly ConcurrentDictionary<int, SemaphoreSlim> artLoadingLocks = new();
        private static readonly ConcurrentDictionary<int, SemaphoreSlim> overFrameLoadingLocks = new();
        private static readonly ConcurrentDictionary<int, SemaphoreSlim> cardLoadingLocks = new();

        private static readonly List<CardRenderer> videos = new();

        public static bool lastCardFoundArt;
        public static bool lastCardRenderSucceed;

        private static SemaphoreSlim artSemaphore;
        private static SemaphoreSlim overFrameSemaphore;
        private static SemaphoreSlim cardSemaphore;
        private static int maxLoads;

        #endregion

        #region Initialization

        public static void Initialize()
        {
            maxLoads = GetOptimalConcurrency();

            artSemaphore = new SemaphoreSlim(maxLoads, maxLoads);
            overFrameSemaphore = new SemaphoreSlim(maxLoads, maxLoads);
            cardSemaphore = new SemaphoreSlim(maxLoads, maxLoads);

            SystemEvent.OnVideoCardConfigChange -= CheckArtVideoConfig;
            SystemEvent.OnVideoCardConfigChange += CheckArtVideoConfig;
        }

        public static async UniTask InitializeAsync()
        {
            maxLoads = GetOptimalConcurrency();

            artSemaphore = new SemaphoreSlim(maxLoads, maxLoads);
            overFrameSemaphore = new SemaphoreSlim(maxLoads, maxLoads);
            cardSemaphore = new SemaphoreSlim(maxLoads, maxLoads);

            SystemEvent.OnVideoCardConfigChange -= CheckArtVideoConfig;
            SystemEvent.OnVideoCardConfigChange += CheckArtVideoConfig;

            await UniTask.CompletedTask;
        }

        private static int GetOptimalConcurrency()
        {
            if (DeviceInfo.OnMobile())
                return 1;
            else
                return 2;
        }

        #endregion

        #region API

        public static async UniTask<Texture2D> LoadArtAsync(
            int code,
            bool persistent = false,
            CancellationToken token = default)
        {
            if (!BattleCatalog.TryGet(code, out _)) return await BattleCardAdapter.BackAsync(token);
            var lockObj = artLoadingLocks.GetOrAdd(code, _ => new SemaphoreSlim(1, 1));
            await lockObj.WaitAsync(token);

            try
            {
                if (cachedArts.TryGetValue(code, out var entry))
                {

                    if (entry.LoadingTask != null)
                        await entry.LoadingTask.AsUniTask().AttachExternalCancellation(token);
                    if (entry.Texture != null)
                    {

                        Interlocked.Increment(ref entry.ReferenceCount);
                        entry.IsPersistent |= persistent;
                    }
                    else
                        Debug.LogError($"Art texture is null for code {code}");

                    return entry.Texture;
                }

                CacheEntry newEntry = new()
                {
                    LoadingTask = InternalLoadArtAsync(code, token)
                };

                if (cachedArts.TryAdd(code, newEntry))
                {

                    newEntry.ReferenceCount = 1;
                    newEntry.IsPersistent = persistent;
                    try
                    {
                        newEntry.Texture = await newEntry.LoadingTask;
                    }
                    catch(OperationCanceledException ex)
                    {
                        cachedArts.TryRemove(code, out _);
                        throw ex;
                    }
                    if (newEntry.Texture == null)
                        Debug.LogError($"{code} art is null");

                    newEntry.LoadingTask = null;
                    return newEntry.Texture;
                }
                else
                {
                    Debug.LogError("CardImageLoader: Unexpected Errror.");
                    return null;
                }
            }
            catch (Exception e)
            {
                throw e;
            }
            finally
            {
                lockObj.Release();
                artLoadingLocks.TryRemove(code, out _);
            }
        }

        public static void ReleaseArt(int code)
        {
            if (!cachedArts.TryGetValue(code, out var entry)) return;

            var newCount = Interlocked.Decrement(ref entry.ReferenceCount);

            if(newCount < 0)
                Debug.LogError($"Art reference count for code {code} is less than zero.");

            if (newCount == 0 && !entry.IsPersistent)
                if (cachedArts.TryRemove(code, out _))
                    UnityEngine.Object.Destroy(entry.Texture);
        }

        public static UniTask<Texture2D> LoadOverFrameAsync(
            int code,
            CancellationToken token = default)
        {
            // Printed BS faces already contain their complete frames.
            return UniTask.FromResult<Texture2D>(null);
        }


        public static async UniTask<Texture> LoadCardAsync(
            int code,
            bool persistent = false,
            CancellationToken token = default,
            bool forceTexture = false)
        {
            if (!BattleCatalog.TryGet(code, out _)) return await BattleCardAdapter.BackAsync(token);
            if (!BattleCatalog.TryGet(code, out _) && ResourceManager.CardHasOverFrame(code))
                persistent = true;

            var lockObj = cardLoadingLocks.GetOrAdd(code, _ => new SemaphoreSlim(1, 1));
            await lockObj.WaitAsync(token);
            try
            {
                if (BattleCatalog.TryGet(code, out _) || !CardRenderer.CardHasVideoArt(code) || forceTexture)
                {
                    if (cachedCards.TryGetValue(code, out var entry))
                    {
                        if (entry.LoadingTask != null)
                            await entry.LoadingTask.AsUniTask().AttachExternalCancellation(token);
                        if (entry.Texture != null)
                        {
                            Interlocked.Increment(ref entry.ReferenceCount);
                            entry.IsPersistent |= persistent;
                        }
                        else
                            Debug.LogError($"Card texture is null for code {code}");
                        return entry.Texture;
                    }

                    CacheEntry newEntry = new()
                    {
                        LoadingTask = InternalLoadCardAsync(code, token)
                    };

                    if (cachedCards.TryAdd(code, newEntry))
                    {
                        newEntry.ReferenceCount = 1;
                        newEntry.IsPersistent = persistent;
                        try
                        {
                            newEntry.Texture = await newEntry.LoadingTask;
                        }
                        catch (OperationCanceledException ex)
                        {
                            cachedCards.TryRemove(code, out _);
                            throw ex;
                        }
                        newEntry.LoadingTask = null;
                        return newEntry.Texture;
                    }
                    else
                    {
                        Debug.LogError("CardImageLoader: Unexpected Error.");
                        return null;
                    }
                }
                else
                {
                    try
                    {
                        if (cachedVideoCards.TryGetValue(code, out var entry))
                        {
                            if (entry.LoadingTask != null)
                                await entry.LoadingTask.AsUniTask().AttachExternalCancellation(token);
                            if (entry.Texture != null)
                            {
                                Interlocked.Increment(ref entry.ReferenceCount);
                                entry.IsPersistent |= persistent;
                            }
                            else
                                Debug.LogError($"Video card texture is null for code {code}");
                            return entry.Texture;
                        }

                        VideoCacheEntry newEntry = new()
                        {
                            LoadingTask = InternalLoadVideoCardAsync(code, token).AsTask()
                        };

                        if (cachedVideoCards.TryAdd(code, newEntry))
                        {
                            newEntry.ReferenceCount = 1;
                            newEntry.IsPersistent = persistent;
                            try
                            {
                                var result = await newEntry.LoadingTask;
                                newEntry.Texture = result.Texture;
                                newEntry.Renderer = result.Renderer;
                            }
                            catch (OperationCanceledException ex)
                            {
                                cachedVideoCards.TryRemove(code, out _);
                                throw ex;
                            }
                            if (newEntry.Texture == null)
                                Debug.LogError($"{code} video card is null");

                            newEntry.LoadingTask = null;
                            return newEntry.Texture;
                        }
                        else
                        {
                            Debug.LogError("CardImageLoader: Unexpected Error.");
                            return null;
                        }
                    }
                    catch (Exception e)
                    {
                        throw e;
                    }
                }
            }
            catch (Exception e)
            {
                throw e;
            }
            finally
            {
                lockObj.Release();
                cardLoadingLocks.TryRemove(code, out _);
            }
        }

        public static void ReleaseCard(int code)
        {
            // Release regular cards
            if (cachedCards.TryGetValue(code, out var entry))
            {
                var newCount = Interlocked.Decrement(ref entry.ReferenceCount);
                if (newCount == 0 && !entry.IsPersistent)
                    if (cachedCards.TryRemove(code, out _))
                        UnityEngine.Object.Destroy(entry.Texture);
                return;
            }

            // Release video cards
            if (cachedVideoCards.TryGetValue(code, out var videoEntry))
            {
                var newCount = Interlocked.Decrement(ref videoEntry.ReferenceCount);
                if (newCount == 0 && !videoEntry.IsPersistent)
                {
                    if (cachedVideoCards.TryRemove(code, out _))
                    {
                        if (videoEntry.Renderer != null)
                        {
                            videoEntry.Renderer.Dispose();
                            videos.Remove(videoEntry.Renderer);
                        }
                    }
                }
            }
        }

        public static Texture2D LoadCardName(int code)
        {
            if (cachedCardNames.TryGetValue(code, out var tex))
                return tex;

            tex = InternalLoadCardName(code);
            cachedCardNames.TryAdd(code, tex);

            return tex;
        }

        public static void ClearCache()
        {
            // Regular cards
            foreach (var card in cachedCards.Values)
                UnityEngine.Object.Destroy(card.Texture);
            cachedCards.Clear();

            foreach (var cardNameTex in cachedCardNames.Values)
                UnityEngine.Object.Destroy(cardNameTex);
            cachedCardNames.Clear();

            // Video cards
            foreach (var video in cachedVideoCards.Values)
            {
                if (video.Renderer != null)
                    video.Renderer.Dispose();
            }
            cachedVideoCards.Clear();
            videos.Clear();
        }

        public static int GetCardReferenceCount(int code)
        {
            if (cachedCards.TryGetValue(code, out var entry))
                return entry.ReferenceCount;
            if (cachedVideoCards.TryGetValue(code, out var videoEntry))
                return videoEntry.ReferenceCount;
            return 0;
        }

        #endregion

        #region Private

        private class CacheEntry
        {
            public Texture2D Texture;
            public int ReferenceCount;
            public bool IsPersistent;
            public Task<Texture2D> LoadingTask;
        }

        public static async UniTask<Texture2D> LoadBattleFaceAsync(string cardId, CancellationToken token = default)
        {
            var path = BattleCatalog.CardImagePath(cardId);
            var texture = await LoadBattleTexturePathAsync(path, token);
            if (texture != null && BattleCatalog.TryGet(cardId, out var card) &&
                string.Equals(card.artKind, "illustration", StringComparison.OrdinalIgnoreCase))
            {
                var source = texture;
                try { texture = CardBuilderBattleSpirits.Build(new BSCardData(card), source); }
                finally { UnityEngine.Object.Destroy(source); }
            }
            lastCardFoundArt = texture != null;
            lastCardRenderSucceed = texture != null;
            return texture;
        }

        public static async UniTask<Texture2D> LoadBattleTexturePathAsync(string path, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new IOException("A Battle Spirits image path is required.");
            // Keep the complete printed face at its native resolution; no YGO crop, render or foil mask.
            string uri = path.Contains("://") ? path : new Uri(Path.GetFullPath(path)).AbsoluteUri;
            using var request = UnityWebRequestTexture.GetTexture(uri, true);
            await request.SendWebRequest().ToUniTask(cancellationToken: token);
            token.ThrowIfCancellationRequested();
            if (request.result != UnityWebRequest.Result.Success) throw new IOException("Battle Spirits image could not be loaded: " + path);
            var texture = DownloadHandlerTexture.GetContent(request);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.anisoLevel = 4;
            return texture;
        }

        private static async Task<Texture2D> InternalLoadArtAsync(
            int code,
            CancellationToken token)
        {
            await artSemaphore.WaitAsync(token);
            lastCardFoundArt = true;

            try
            {
                if (BattleCatalog.TryGet(code, out var definition)) return await LoadBattleFaceAsync(definition.id, token);
                var result = await ResourceManager.GetCardIllustAsync(code, token);
                if(result == null)
                {
                    result = await ResourceManager.GetCardImageAsync(code, token);
                    if(result != null)
                        result = CropCardToArt(result, code);
                }

                lastCardFoundArt = !(result == null);
                return result;
            }
            finally 
            {
                artSemaphore.Release(); 
            }
        }

        private static async UniTask<Texture2D> InternalLoadOverFrameAsync(int code, CancellationToken token)
        {
            if (BattleCatalog.TryGet(code, out _)) return null;
            await overFrameSemaphore.WaitAsync(token);

            try
            {
                var result = await ResourceManager.GetCardOverFrameAsync(code, token);
                if (result != null)
                    result.name = "Opaque";
                if(result == null)
                    result = await ResourceManager.GetCardOverFrame2Async(code, token);
                if(result != null)
                    result.name = "Transparent";

                if (result != null)
                {
                    var aspect = result.width / (float)result.height;
                    if (aspect > DEFAULT_ASPECT)
                        result = TextureProcessor.PadBottomToMatchAspect(result, DEFAULT_ASPECT);
                }
                return result;
            }
            finally
            {
                overFrameSemaphore.Release();
            }
        }

        private static async Task<Texture2D> InternalLoadCardAsync(
            int code,
            CancellationToken token)
        {
            if (BattleCatalog.TryGet(code, out var definition)) return await LoadBattleFaceAsync(definition.id, token);
            await UniTask.WaitUntil(() => TextureManager.container != null, cancellationToken: token);
            await cardSemaphore.WaitAsync(token);
            lastCardRenderSucceed = true;

            try
            {

                var data = CardsManager.Get(code, true);
                if (data.Id == 0)
                {
                    lastCardRenderSucceed = false;
                    return TextureManager.container.unknownCard.texture;
                }

                var art = await LoadArtAsync(code, false, token).AttachExternalCancellation(token);
                if (token.IsCancellationRequested)
                    throw new OperationCanceledException(token);

                if (art == null)
                {
                    Debug.LogError($"Get null from ArtLoad for Card {data.Id}:");
                    art = TextureManager.container.unknownArt.texture;
                }

                Texture2D overFrame = await LoadOverFrameAsync(code, token).AttachExternalCancellation(token);
                if (overFrame != null)
                {
                    CardRenderer.SetOverFrameOpaque(code, overFrame.name == "Opaque");
                    await UniTask.Yield(cancellationToken: token);
                }

                if (!Program.instance.cardRenderer.RenderCard(code, art, overFrame))
                {
                    lastCardRenderSucceed = false;
                    return TextureManager.container.unknownCard.texture;
                }

                RenderTexture.active = Program.instance.cardRenderer.renderTexture;
                var returnValue = new Texture2D(RenderTexture.active.width, RenderTexture.active.height, TextureFormat.RGB24, true);
                returnValue.ReadPixels(new Rect(0, 0, RenderTexture.active.width, RenderTexture.active.height), 0, 0);
                returnValue.Apply();
                returnValue.name = "Card_" + code;
                ReleaseArt(code);

                return returnValue;
            }
            finally { cardSemaphore.Release(); }
        }

        private static async UniTask<(Texture Texture, CardRenderer Renderer)> InternalLoadVideoCardAsync(
            int code,
            CancellationToken token)
        {
            await UniTask.WaitUntil(() => TextureManager.container != null, cancellationToken: token);
            await cardSemaphore.WaitAsync(token);
            lastCardRenderSucceed = true;

            try
            {
                var data = CardsManager.Get(code, true);
                if (data.Id == 0)
                {
                    lastCardRenderSucceed = false;
                    return (TextureManager.container.unknownCard.texture, null);
                }
                var art = await LoadArtAsync(code, false, token).AttachExternalCancellation(token);
                if (token.IsCancellationRequested)
                    throw new OperationCanceledException(token);

                if (art == null)
                {
                    Debug.LogError($"Get null from ArtLoad for Card {data.Id}:");
                    art = TextureManager.container.unknownArt.texture;
                }

                var cardRenderer = (await Addressables.InstantiateAsync("Prefab/CardRenderer.prefab")).GetComponent<CardRenderer>();
                videos.Add(cardRenderer);
                var texture = await cardRenderer.GetVideoCardAsync(code);
                return (texture, cardRenderer);
            }
            finally { cardSemaphore.Release(); }
        }

        private static Texture2D InternalLoadCardName(int code)
        {
            Program.instance.cardRenderer.RenderName(code);
            RenderTexture.active = Program.instance.cardRenderer.renderTexture;
            var result = new Texture2D(RenderTexture.active.width, CARD_NAME_HEIGHT, TextureFormat.RGBA32, false);
            var rect = new Rect(0, Program.instance.cardRenderer.renderTexture.height - CARD_NAME_HEIGHT
                , Program.instance.cardRenderer.renderTexture.width, CARD_NAME_HEIGHT);
            result.ReadPixels(rect, 0, 0);
            result.Apply();
            result.wrapMode = TextureWrapMode.Clamp;
            return result;
        }

        private static Texture2D CropCardToArt(Texture2D pic, int code)
        {
            var data = CardsManager.Get(code);
            if (code >= 120000000 && code < 130000000)
                return GetArtFromRushDuelCard(pic);
            else if (data.HasType(CardType.Pendulum))
                return GetArtFromPendulumCard(pic);
            else
                return GetArtFromCard(pic);
        }

        private static void CheckArtVideoConfig()
        {
            var config = Config.GetBool("VideoCard", true);
            if (!config)
                ClearArtVideos();
        }

        private static void ClearArtVideos()
        {
            foreach (var video in cachedVideoCards.Values)
            {
                if (video.Texture != null)
                    UnityEngine.Object.Destroy(video.Texture);
                if (video.Renderer != null)
                    video.Renderer.Dispose();
            }
            cachedVideoCards.Clear();
            videos.Clear();
        }

        #endregion

        #region Crop Texture

        private static Texture2D GetArtFromCard(Texture2D cardPic)
        {
            var startX = Mathf.CeilToInt(cardPic.width * 0.13f);
            var startY = Mathf.CeilToInt(cardPic.height * 0.3f);
            var width = Mathf.CeilToInt(cardPic.width * 0.87f);
            var height = Mathf.CeilToInt(cardPic.height * 0.81f);
            return TextureProcessor.GetCroppingTex(cardPic, startX, startY, width, height);
        }

        private static Texture2D GetArtFromPendulumCard(Texture2D cardPic)
        {
            var startX = Mathf.CeilToInt(cardPic.width * 0.067f);
            var startY = Mathf.CeilToInt(cardPic.height * 0.38f);
            var width = Mathf.CeilToInt(cardPic.width * 0.933f);
            var height = Mathf.CeilToInt(cardPic.height * 0.81f);
            return TextureProcessor.GetCroppingTex(cardPic, startX, startY, width, height);
        }

        private static Texture2D GetArtFromRushDuelCard(Texture2D cardPic)
        {
            var startX = Mathf.CeilToInt(cardPic.width * 0.052f);
            var startY = Mathf.CeilToInt(cardPic.height * 0.2815f);
            var width = Mathf.CeilToInt(cardPic.width * 0.948f);
            var height = Mathf.CeilToInt(cardPic.height * 0.90f);
            return TextureProcessor.GetCroppingTex(cardPic, startX, startY, width, height);
        }

        #endregion

        #region OverFrame

        public static Texture2D GetOverFrame(int code)
        {
            if(cachedOverFrames.ContainsKey(code))
                return cachedOverFrames[code];
            return null;
        }

        #endregion

    }
}
