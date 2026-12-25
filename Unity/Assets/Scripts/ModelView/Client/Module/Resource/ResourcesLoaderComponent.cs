using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.UI;
using YooAsset;

namespace ET.Client
{
    [EntitySystemOf(typeof(ResourcesLoaderComponent))]
    [FriendOf(typeof(ResourcesLoaderComponent))]
    public static partial class ResourcesLoaderComponentSystem
    {
        [EntitySystem]
        private static void Awake(this ResourcesLoaderComponent self)
        {
            self.Package = YooAssets.GetPackage("DefaultPackage");
            AssetsReference.Register(self);

            EntityRef<ResourcesLoaderComponent> lowMemoryRef = self;
            self.LowMemoryHandler = () =>
            {
                ResourcesLoaderComponent loader = lowMemoryRef;
                loader?.OnLowMemory();
            };
            Application.lowMemory += self.LowMemoryHandler;

            if (self.Root().SceneType == SceneType.Main)
            {
                self.RegisterDebugProviders();
            }

            // 对象池创建时加载预制体（手动引用），对象池销毁时由GameObjectLoadComponent调用UnLoadAsset(path)释放
            EntityRef<ResourcesLoaderComponent> selfRef = self;
            GameObjectPoolHelper.LoadAssetEventHandle = (string location, long _) =>
            {
                ResourcesLoaderComponent loader = selfRef;
                return loader?.LoadAssetSync<GameObject>(location);
            };
        }

        [EntitySystem]
        private static void Destroy(this ResourcesLoaderComponent self)
        {
            if (self.Root().SceneType == SceneType.Main)
            {
                ResourceDebugInfo.SnapshotProvider = null;
                ResourceDebugInfo.SummaryProvider = null;
                ResourceDebugInfo.UnloadUnusedAction = null;
            }

            AssetsReference.Unregister(self);
            if (self.LowMemoryHandler != null)
            {
                Application.lowMemory -= self.LowMemoryHandler;
                self.LowMemoryHandler = null;
            }

            self.UnLoadAllAsset();
        }

        [EntitySystem]
        private static void Update(this ResourcesLoaderComponent self)
        {
            float deltaTime = Time.unscaledDeltaTime;

            // 1. 分帧检查持有者和绑定
            self.CheckTimer += deltaTime;
            if (self.Scanning || self.CheckTimer >= self.CheckInterval)
            {
                self.ScanStep(self.MaxProcessPerFrame);
            }

            // 2. 释放过期的零引用资源
            self.AutoReleaseTimer += deltaTime;
            if (self.AutoReleaseTimer >= self.AutoReleaseInterval)
            {
                self.AutoReleaseTimer = 0f;
                self.ReleaseUnusedEntries(false, null);
            }

            // 3. Resources.UnloadUnusedAssets
            self.UpdateUnloadUnusedAssets(deltaTime);
        }

        #region 加载

        /// <summary>
        /// 同步加载资源。小游戏不支持同步加载，除非提前加载好。
        /// </summary>
        /// <param name="location">资源地址</param>
        /// <param name="owner">持有者，持有者销毁后自动释放；为空时是手动引用，需要UnLoadAsset释放</param>
        public static T LoadAssetSync<T>(this ResourcesLoaderComponent self, string location, Entity owner = null) where T : UnityEngine.Object
        {
            AssetEntry entry = self.AcquireEntrySync(location, typeof(T));
            if (entry == null)
            {
                return null;
            }

            self.AddRef(entry, owner);
            return self.CastAsset<T>(entry);
        }

        /// <summary>
        /// 异步加载资源。
        /// </summary>
        /// <param name="location">资源地址</param>
        /// <param name="owner">持有者，持有者销毁后自动释放；为空时是手动引用，需要UnLoadAsset释放</param>
        /// <param name="cancellationToken">取消后返回null，且不记录引用（资源过期后自动释放）</param>
        public static async ETTask<T> LoadAssetAsync<T>(this ResourcesLoaderComponent self, string location, Entity owner = null,
        ETCancellationToken cancellationToken = null) where T : UnityEngine.Object
        {
            bool hasOwner = owner != null;
            EntityRef<Entity> ownerRef = owner;
            EntityRef<ResourcesLoaderComponent> selfRef = self;
            AssetEntry entry = await self.AcquireEntryAsync(location, typeof(T));
            self = selfRef;
            if (entry == null || self == null || IsCanceled(cancellationToken))
            {
                return null;
            }

            owner = ownerRef;
            if (hasOwner && owner == null)
            {
                // 加载期间持有者已经销毁，不再记录引用，资源过期后自动释放
                entry.LastUseTime = Time.realtimeSinceStartup;
                return self.CastAsset<T>(entry);
            }

            self.AddRef(entry, owner);
            return self.CastAsset<T>(entry);
        }

        /// <summary>
        /// 回调方式异步加载资源（对应参考项目LoadAsset(location, callback)），失败或取消时回调null。
        /// </summary>
        public static void LoadAsset<T>(this ResourcesLoaderComponent self, string location, Action<T> callback, Entity owner = null,
        ETCancellationToken cancellationToken = null) where T : UnityEngine.Object
        {
            self.LoadAssetWithCallback(location, callback, owner, cancellationToken).Coroutine();
        }

        private static async ETTask LoadAssetWithCallback<T>(this ResourcesLoaderComponent self, string location, Action<T> callback, Entity owner,
        ETCancellationToken cancellationToken) where T : UnityEngine.Object
        {
            T asset = await self.LoadAssetAsync<T>(location, owner, cancellationToken);
            if (IsCanceled(cancellationToken))
            {
                return;
            }

            callback?.Invoke(asset);
        }

        private static bool IsCanceled(ETCancellationToken cancellationToken)
        {
            return cancellationToken != null && cancellationToken.IsDispose();
        }

        /// <summary>
        /// 同步加载并实例化预制体，实例销毁后自动释放预制体引用。
        /// </summary>
        public static GameObject LoadGameObjectSync(this ResourcesLoaderComponent self, string location, Transform parent = null, bool worldPositionStays = false)
        {
            AssetEntry entry = self.AcquireEntrySync(location, typeof(GameObject));
            GameObject prefab = entry?.Asset as GameObject;
            if (prefab == null)
            {
                return null;
            }

            GameObject instance = UnityEngine.Object.Instantiate(prefab, parent, worldPositionStays);
            self.AddBinding(entry, AssetBindingType.GameObject, instance, null);
            return instance;
        }

        /// <summary>
        /// 异步加载并实例化预制体，实例销毁后自动释放预制体引用。
        /// </summary>
        public static async ETTask<GameObject> LoadGameObjectAsync(this ResourcesLoaderComponent self, string location, Transform parent = null, bool worldPositionStays = false,
        ETCancellationToken cancellationToken = null)
        {
            EntityRef<ResourcesLoaderComponent> selfRef = self;
            AssetEntry entry = await self.AcquireEntryAsync(location, typeof(GameObject));
            self = selfRef;
            GameObject prefab = entry?.Asset as GameObject;
            if (self == null || prefab == null || IsCanceled(cancellationToken))
            {
                return null;
            }

            GameObject instance = UnityEngine.Object.Instantiate(prefab, parent, worldPositionStays);
            self.AddBinding(entry, AssetBindingType.GameObject, instance, null);
            return instance;
        }

        /// <summary>
        /// 让资源的生命周期跟随GameObject：GameObject销毁后释放这次引用。
        /// asset必须是通过本组件加载的资源。
        /// </summary>
        public static void BindToGameObject(this ResourcesLoaderComponent self, UnityEngine.Object asset, GameObject gameObject)
        {
            if (asset == null || gameObject == null)
            {
                return;
            }

            if (!self.AssetsByInstanceId.TryGetValue(asset.GetInstanceID(), out AssetEntry entry))
            {
                Log.Warning($"BindToGameObject: {asset.name} 不是通过ResourcesLoaderComponent加载的资源");
                return;
            }

            self.AddBinding(entry, AssetBindingType.GameObject, gameObject, null);
        }

        /// <summary>
        /// 实例化预制体，如果预制体是通过本组件加载的，预制体引用跟随实例（实例销毁后释放）。
        /// </summary>
        public static GameObject Instantiate(this ResourcesLoaderComponent self, GameObject prefab, Transform parent = null, bool worldPositionStays = false)
        {
            GameObject instance = UnityEngine.Object.Instantiate(prefab, parent, worldPositionStays);
            self.TryBindInstance(prefab, instance);
            return instance;
        }

        public static void TryBindInstance(this ResourcesLoaderComponent self, GameObject prefab, GameObject instance)
        {
            AssetEntry entry = self.FindEntry(prefab);
            if (entry != null && instance != null)
            {
                self.AddBinding(entry, AssetBindingType.GameObject, instance, null);
            }
        }

        #endregion

        #region Sprite / Material

        /// <summary>
        /// 同步设置Image的sprite，Image销毁或者sprite被替换后自动释放。
        /// </summary>
        public static Sprite SetSprite(this ResourcesLoaderComponent self, Image image, string location, bool setNativeSize = false)
        {
            if (image == null)
            {
                return null;
            }

            long key = BindingKey(image, AssetBindingType.ImageSprite);
            self.SpriteRequests.Remove(key);

            if (self.TryReuseBinding(key, location, image.sprite, out UnityEngine.Object reused))
            {
                if (setNativeSize)
                {
                    image.SetNativeSize();
                }

                return reused as Sprite;
            }

            AssetEntry entry = string.IsNullOrEmpty(location) ? null : self.AcquireEntrySync(location, typeof(Sprite));
            Sprite sprite = entry?.Asset as Sprite;
            self.ReplaceTargetBinding(key, entry, AssetBindingType.ImageSprite, image, sprite);

            image.sprite = sprite;
            if (setNativeSize && sprite != null)
            {
                image.SetNativeSize();
            }

            return sprite;
        }

        /// <summary>
        /// 异步设置Image的sprite，Image销毁或者sprite被替换后自动释放。连续调用时只有最后一次生效（同步SetSprite/BindSprite也会让之前的异步请求失效）。
        /// </summary>
        public static async ETTask<Sprite> SetSpriteAsync(this ResourcesLoaderComponent self, Image image, string location, bool setNativeSize = false)
        {
            if (image == null)
            {
                return null;
            }

            long key = BindingKey(image, AssetBindingType.ImageSprite);
            if (self.TryReuseBinding(key, location, image.sprite, out UnityEngine.Object reused))
            {
                self.SpriteRequests.Remove(key);
                return reused as Sprite;
            }

            long version = ++self.SpriteRequestSeq;
            self.SpriteRequests[key] = version;

            EntityRef<ResourcesLoaderComponent> selfRef = self;
            AssetEntry entry = string.IsNullOrEmpty(location) ? null : await self.AcquireEntryAsync(location, typeof(Sprite));
            self = selfRef;
            if (self == null)
            {
                return null;
            }

            if (!self.SpriteRequests.TryGetValue(key, out long current) || current != version)
            {
                // 被更新的请求覆盖了，本次加载的资源没有记录引用，过期后自动释放
                return null;
            }

            self.SpriteRequests.Remove(key);
            if (image == null)
            {
                return null;
            }

            Sprite sprite = entry?.Asset as Sprite;
            self.ReplaceTargetBinding(key, entry, AssetBindingType.ImageSprite, image, sprite);
            image.sprite = sprite;
            if (setNativeSize && sprite != null)
            {
                image.SetNativeSize();
            }

            return sprite;
        }

        /// <summary>
        /// 同步设置SpriteRenderer的sprite，SpriteRenderer销毁或者sprite被替换后自动释放。
        /// </summary>
        public static Sprite SetSprite(this ResourcesLoaderComponent self, SpriteRenderer spriteRenderer, string location)
        {
            if (spriteRenderer == null)
            {
                return null;
            }

            long key = BindingKey(spriteRenderer, AssetBindingType.SpriteRendererSprite);
            self.SpriteRequests.Remove(key);

            if (self.TryReuseBinding(key, location, spriteRenderer.sprite, out UnityEngine.Object reused))
            {
                return reused as Sprite;
            }

            AssetEntry entry = string.IsNullOrEmpty(location) ? null : self.AcquireEntrySync(location, typeof(Sprite));
            Sprite sprite = entry?.Asset as Sprite;
            self.ReplaceTargetBinding(key, entry, AssetBindingType.SpriteRendererSprite, spriteRenderer, sprite);
            spriteRenderer.sprite = sprite;
            return sprite;
        }

        /// <summary>
        /// 同步设置Graphic(Image/RawImage/Text)的material，Graphic销毁或者material被替换后自动释放。
        /// </summary>
        public static Material SetMaterial(this ResourcesLoaderComponent self, Graphic graphic, string location)
        {
            if (graphic == null)
            {
                return null;
            }

            long key = BindingKey(graphic, AssetBindingType.GraphicMaterial);
            if (self.TryReuseBinding(key, location, GetGraphicMaterial(graphic), out UnityEngine.Object reused))
            {
                return reused as Material;
            }

            AssetEntry entry = string.IsNullOrEmpty(location) ? null : self.AcquireEntrySync(location, typeof(Material));
            Material material = entry?.Asset as Material;
            self.ReplaceTargetBinding(key, entry, AssetBindingType.GraphicMaterial, graphic, material);
            graphic.material = material;
            return material;
        }

        /// <summary>
        /// 给Image设置一个已经加载好的Sprite，并让该Sprite的引用跟随Image（Image销毁或换图后释放）。
        /// sprite不是通过本组件加载的也可以设置，只是不会记录引用。
        /// </summary>
        public static void BindSprite(this ResourcesLoaderComponent self, Image image, Sprite sprite)
        {
            if (image == null)
            {
                return;
            }

            long key = BindingKey(image, AssetBindingType.ImageSprite);
            self.SpriteRequests.Remove(key);
            self.BindTargetAsset(key, AssetBindingType.ImageSprite, image, sprite);
            image.sprite = sprite;
        }

        /// <summary>
        /// 给Image设置一个已经加载好的overrideSprite，引用跟随Image（Image销毁或overrideSprite被替换后释放）。
        /// </summary>
        public static void BindOverrideSprite(this ResourcesLoaderComponent self, Image image, Sprite sprite)
        {
            if (image == null)
            {
                return;
            }

            long key = BindingKey(image, AssetBindingType.ImageOverrideSprite);
            self.BindTargetAsset(key, AssetBindingType.ImageOverrideSprite, image, sprite);
            image.overrideSprite = sprite;
        }

        /// <summary>
        /// 给SpriteRenderer设置一个已经加载好的Sprite，并让该Sprite的引用跟随SpriteRenderer。
        /// </summary>
        public static void BindSprite(this ResourcesLoaderComponent self, SpriteRenderer spriteRenderer, Sprite sprite)
        {
            if (spriteRenderer == null)
            {
                return;
            }

            long key = BindingKey(spriteRenderer, AssetBindingType.SpriteRendererSprite);
            self.SpriteRequests.Remove(key);
            self.BindTargetAsset(key, AssetBindingType.SpriteRendererSprite, spriteRenderer, sprite);
            spriteRenderer.sprite = sprite;
        }

        /// <summary>
        /// 给Graphic设置一个已经加载好的material，引用跟随Graphic（销毁或material被替换后释放）。
        /// </summary>
        public static void BindMaterial(this ResourcesLoaderComponent self, Graphic graphic, Material material)
        {
            if (graphic == null)
            {
                return;
            }

            long key = BindingKey(graphic, AssetBindingType.GraphicMaterial);
            self.BindTargetAsset(key, AssetBindingType.GraphicMaterial, graphic, material);
            graphic.material = material;
        }

        /// <summary>
        /// 给Renderer设置一个已经加载好的sharedMaterial，引用跟随Renderer（销毁或sharedMaterial被替换后释放）。
        /// </summary>
        public static void BindSharedMaterial(this ResourcesLoaderComponent self, Renderer renderer, Material material)
        {
            if (renderer == null)
            {
                return;
            }

            long key = BindingKey(renderer, AssetBindingType.RendererSharedMaterial);
            self.BindTargetAsset(key, AssetBindingType.RendererSharedMaterial, renderer, material);
            renderer.sharedMaterial = material;
        }

        /// <summary>
        /// 绑定Key：同一个目标对象每种绑定类型只有一个当前绑定。
        /// </summary>
        private static long BindingKey(UnityEngine.Object target, AssetBindingType type)
        {
            return ((long)target.GetInstanceID() << 8) | (long)type;
        }

        /// <summary>
        /// Graphic.material在没有设置时返回defaultMaterial，这里取实际设置的材质。
        /// </summary>
        private static Material GetGraphicMaterial(Graphic graphic)
        {
            Material material = graphic.material;
            return material == graphic.defaultMaterial ? null : material;
        }

        private static void BindTargetAsset(this ResourcesLoaderComponent self, long key, AssetBindingType type, UnityEngine.Object target, UnityEngine.Object asset)
        {
            if (asset != null
                && self.TargetBindings.TryGetValue(key, out AssetBinding binding)
                && !binding.Released
                && binding.Expected == asset)
            {
                if (self.Assets.TryGetValue(binding.Location, out AssetEntry current))
                {
                    current.LastUseTime = Time.realtimeSinceStartup;
                }

                return;
            }

            self.ReplaceTargetBinding(key, self.FindEntry(asset), type, target, asset);
        }

        private static AssetEntry FindEntry(this ResourcesLoaderComponent self, UnityEngine.Object asset)
        {
            if (asset == null)
            {
                return null;
            }

            return self.AssetsByInstanceId.TryGetValue(asset.GetInstanceID(), out AssetEntry entry) ? entry : null;
        }

        private static bool TryReuseBinding(this ResourcesLoaderComponent self, long key, string location, UnityEngine.Object currentAsset, out UnityEngine.Object asset)
        {
            asset = null;
            if (string.IsNullOrEmpty(location))
            {
                return false;
            }

            if (!self.TargetBindings.TryGetValue(key, out AssetBinding binding) || binding.Released)
            {
                return false;
            }

            if (binding.Location != location || binding.Expected == null || currentAsset != binding.Expected)
            {
                return false;
            }

            if (self.Assets.TryGetValue(location, out AssetEntry entry))
            {
                entry.LastUseTime = Time.realtimeSinceStartup;
            }

            asset = binding.Expected;
            return true;
        }

        private static void ReplaceTargetBinding(this ResourcesLoaderComponent self, long key, AssetEntry entry, AssetBindingType type, UnityEngine.Object target, UnityEngine.Object asset)
        {
            AssetBinding newBinding = null;
            if (entry != null && asset != null)
            {
                newBinding = self.AddBinding(entry, type, target, asset);
                newBinding.Key = key;
            }

            // 与参考项目一致：旧绑定不立即释放，下次扫描发现目标的sprite/material已被替换时再释放
            self.TargetBindings.Remove(key);
            if (newBinding != null)
            {
                self.TargetBindings[key] = newBinding;
            }
        }

        #endregion

        #region 图集子图（对应参考项目SetSubSprite）

        /// <summary>
        /// 加载图集(SpriteAtlas)或多图纹理(SubAssets)中的子图。同一图集同名子图只创建一次，随图集释放。
        /// </summary>
        /// <param name="owner">持有者，持有者销毁后自动释放；为空时是手动引用，需要UnLoadAsset(location)释放</param>
        public static Sprite LoadSubSprite(this ResourcesLoaderComponent self, string location, string spriteName, Entity owner = null)
        {
            AssetEntry entry = self.AcquireSubSpriteEntrySync(location);
            Sprite sprite = self.GetSubSprite(entry, spriteName);
            if (sprite == null)
            {
                return null;
            }

            self.AddRef(entry, owner);
            return sprite;
        }

        /// <summary>
        /// 同步设置Image为图集子图，引用跟随Image（Image销毁或换图后释放）。
        /// </summary>
        public static Sprite SetSubSprite(this ResourcesLoaderComponent self, Image image, string location, string spriteName, bool setNativeSize = false)
        {
            if (image == null)
            {
                return null;
            }

            long key = BindingKey(image, AssetBindingType.ImageSprite);
            self.SpriteRequests.Remove(key);
            Sprite sprite = self.GetSubSprite(self.AcquireSubSpriteEntrySync(location), spriteName);
            self.BindTargetAsset(key, AssetBindingType.ImageSprite, image, sprite);
            image.sprite = sprite;
            if (setNativeSize && sprite != null)
            {
                image.SetNativeSize();
            }

            return sprite;
        }

        /// <summary>
        /// 同步设置SpriteRenderer为图集子图，引用跟随SpriteRenderer。
        /// </summary>
        public static Sprite SetSubSprite(this ResourcesLoaderComponent self, SpriteRenderer spriteRenderer, string location, string spriteName)
        {
            if (spriteRenderer == null)
            {
                return null;
            }

            long key = BindingKey(spriteRenderer, AssetBindingType.SpriteRendererSprite);
            self.SpriteRequests.Remove(key);
            Sprite sprite = self.GetSubSprite(self.AcquireSubSpriteEntrySync(location), spriteName);
            self.BindTargetAsset(key, AssetBindingType.SpriteRendererSprite, spriteRenderer, sprite);
            spriteRenderer.sprite = sprite;
            return sprite;
        }

        /// <summary>
        /// 异步设置Image为图集子图，连续调用时只有最后一次生效。
        /// </summary>
        public static async ETTask<Sprite> SetSubSpriteAsync(this ResourcesLoaderComponent self, Image image, string location, string spriteName, bool setNativeSize = false)
        {
            if (image == null)
            {
                return null;
            }

            long key = BindingKey(image, AssetBindingType.ImageSprite);
            long version = ++self.SpriteRequestSeq;
            self.SpriteRequests[key] = version;

            EntityRef<ResourcesLoaderComponent> selfRef = self;
            AssetEntry entry = await self.AcquireSubSpriteEntryAsync(location);
            self = selfRef;
            if (self == null || !self.SpriteRequests.TryGetValue(key, out long current) || current != version)
            {
                return null;
            }

            self.SpriteRequests.Remove(key);
            if (image == null)
            {
                return null;
            }

            Sprite sprite = self.GetSubSprite(entry, spriteName);
            self.BindTargetAsset(key, AssetBindingType.ImageSprite, image, sprite);
            image.sprite = sprite;
            if (setNativeSize && sprite != null)
            {
                image.SetNativeSize();
            }

            return sprite;
        }

        private static string SubAssetsKey(string location)
        {
            return location + "#SubAssets";
        }

        private static bool IsAtlas(AssetInfo assetInfo)
        {
            string path = assetInfo.AssetPath;
            return path.EndsWith(".spriteatlas", StringComparison.OrdinalIgnoreCase)
                    || path.EndsWith(".spriteatlasv2", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 已经缓存的图集/子资源条目直接返回，不再查询资源信息。
        /// </summary>
        private static AssetEntry GetCachedSubSpriteEntry(this ResourcesLoaderComponent self, string location)
        {
            if (string.IsNullOrEmpty(location))
            {
                return null;
            }

            if (!self.Assets.TryGetValue(location, out AssetEntry entry) || entry.Asset is not SpriteAtlas)
            {
                if (!self.Assets.TryGetValue(SubAssetsKey(location), out entry) || entry.Asset == null)
                {
                    return null;
                }
            }

            entry.LastUseTime = Time.realtimeSinceStartup;
            return entry;
        }

        private static AssetEntry AcquireSubSpriteEntrySync(this ResourcesLoaderComponent self, string location)
        {
            AssetEntry cached = self.GetCachedSubSpriteEntry(location);
            if (cached != null)
            {
                return cached;
            }

            AssetInfo assetInfo = self.GetAssetInfo(location);
            if (assetInfo == null || assetInfo.IsInvalid)
            {
                Log.Error($"无效的图集地址: {location}");
                return null;
            }

            return IsAtlas(assetInfo)
                    ? self.AcquireEntrySync(location, typeof(SpriteAtlas))
                    : self.AcquireEntrySync(location, typeof(Sprite), true);
        }

        private static async ETTask<AssetEntry> AcquireSubSpriteEntryAsync(this ResourcesLoaderComponent self, string location)
        {
            AssetEntry cached = self.GetCachedSubSpriteEntry(location);
            if (cached != null)
            {
                return cached;
            }

            AssetInfo assetInfo = self.GetAssetInfo(location);
            if (assetInfo == null || assetInfo.IsInvalid)
            {
                Log.Error($"无效的图集地址: {location}");
                return null;
            }

            return IsAtlas(assetInfo)
                    ? await self.AcquireEntryAsync(location, typeof(SpriteAtlas))
                    : await self.AcquireEntryAsync(location, typeof(Sprite), true);
        }

        private static Sprite GetSubSprite(this ResourcesLoaderComponent self, AssetEntry entry, string spriteName)
        {
            if (entry == null || string.IsNullOrEmpty(spriteName))
            {
                return null;
            }

            entry.SubSprites ??= new Dictionary<string, Sprite>();
            if (entry.SubSprites.TryGetValue(spriteName, out Sprite sprite) && sprite != null)
            {
                entry.LastUseTime = Time.realtimeSinceStartup;
                return sprite;
            }

            sprite = entry.Asset switch
            {
                SpriteAtlas atlas => atlas.GetSprite(spriteName),
                _ => (entry.Handle as SubAssetsHandle)?.GetSubAssetObject<Sprite>(spriteName),
            };

            if (sprite == null)
            {
                Log.Error($"子图不存在: {spriteName}, 图集: {entry.Location}");
                return null;
            }

            entry.SubSprites[spriteName] = sprite;
            // 子图也映射到条目，BindSprite/FindEntry可以找到
            self.AssetsByInstanceId[sprite.GetInstanceID()] = entry;
            entry.LastUseTime = Time.realtimeSinceStartup;
            return sprite;
        }

        #endregion

        #region 资源信息（对应参考项目GetAssetInfo/HasAsset/CheckLocationValid）

        /// <summary>
        /// 获取资源信息（带缓存）。
        /// </summary>
        public static AssetInfo GetAssetInfo(this ResourcesLoaderComponent self, string location)
        {
            if (string.IsNullOrEmpty(location) || self.Package == null)
            {
                return null;
            }

            if (!self.AssetInfos.TryGetValue(location, out AssetInfo assetInfo))
            {
                assetInfo = self.Package.GetAssetInfo(location);
                self.AssetInfos[location] = assetInfo;
            }

            return assetInfo;
        }

        /// <summary>
        /// 检查资源定位地址是否有效。
        /// </summary>
        public static bool CheckLocationValid(this ResourcesLoaderComponent self, string location)
        {
            return !string.IsNullOrEmpty(location) && self.Package != null && self.Package.CheckLocationValid(location);
        }

        /// <summary>
        /// 是否需要从远端下载。
        /// </summary>
        public static bool IsNeedDownloadFromRemote(this ResourcesLoaderComponent self, string location)
        {
            AssetInfo assetInfo = self.GetAssetInfo(location);
            return assetInfo is { IsInvalid: false } && self.Package.IsNeedDownloadFromRemote(assetInfo);
        }

        /// <summary>
        /// 检查资源是否存在：不存在 / 在本地 / 需要下载。
        /// </summary>
        public static HasAssetResult HasAsset(this ResourcesLoaderComponent self, string location)
        {
            if (!self.CheckLocationValid(location))
            {
                return HasAssetResult.NotExist;
            }

            AssetInfo assetInfo = self.GetAssetInfo(location);
            if (assetInfo == null || assetInfo.IsInvalid)
            {
                return HasAssetResult.NotExist;
            }

            return self.Package.IsNeedDownloadFromRemote(assetInfo) ? HasAssetResult.AssetOnline : HasAssetResult.AssetOnDisk;
        }

        #endregion

        #region 内存（对应参考项目OnLowMemory/ForceUnloadAllAssets）

        /// <summary>
        /// 系统低内存回调：立即回收零引用资源，并执行Resources.UnloadUnusedAssets + GC。
        /// </summary>
        public static void OnLowMemory(this ResourcesLoaderComponent self)
        {
            Log.Warning("Low memory reported...");
            self.ForceUnloadUnusedAssets(true, "低内存");
        }

        /// <summary>
        /// 强制卸载所有资源（包括仍被引用的），所有已加载资源都会失效。
        /// 只在切换资源版本（热更新后重启）等确定没有任何资源在使用时调用。
        /// </summary>
        public static void ForceUnloadAllAssets(this ResourcesLoaderComponent self)
        {
#if UNITY_WEBGL
            Log.Warning("WebGL not support invoke ForceUnloadAllAssets");
#else
            self.UnLoadAllAsset();
            self.AssetInfos.Clear();
            self.Package?.UnloadAllAssetsAsync();
#endif
        }

        #endregion

        #region 释放

        /// <summary>
        /// 释放一次手动引用（对应不传owner的LoadAssetSync/LoadAssetAsync）。
        /// </summary>
        public static void UnLoadAsset(this ResourcesLoaderComponent self, string location)
        {
            if (string.IsNullOrEmpty(location) || !self.Assets.TryGetValue(location, out AssetEntry entry))
            {
                return;
            }

            if (entry.ManualRefCount <= 0)
            {
                return;
            }

            entry.ManualRefCount--;
            self.ReleaseRef(entry);
        }

        /// <summary>
        /// 释放一次手动引用（按资源对象）。
        /// </summary>
        public static void UnloadAsset(this ResourcesLoaderComponent self, UnityEngine.Object asset)
        {
            if (asset == null || !self.AssetsByInstanceId.TryGetValue(asset.GetInstanceID(), out AssetEntry entry))
            {
                return;
            }

            if (entry.ManualRefCount <= 0)
            {
                return;
            }

            entry.ManualRefCount--;
            self.ReleaseRef(entry);
        }

        /// <summary>
        /// 立即释放某个持有者的所有引用（持有者销毁时会自动释放，这里用于提前释放）。
        /// </summary>
        public static void ReleaseOwner(this ResourcesLoaderComponent self, Entity owner)
        {
            if (owner == null)
            {
                return;
            }

            if (self.Owners.Remove(owner.InstanceId, out AssetOwnerRecord record))
            {
                self.ReleaseOwnerRecord(record);
            }
        }

        /// <summary>
        /// 回收零引用资源：立即检查所有持有者和绑定，释放所有零引用资源（不等过期），再卸载无用的资源包。
        /// 场景切换时调用。
        /// </summary>
        /// <param name="reason">卸载原因，显示在资源调试面板上</param>
        public static void UnloadUnusedAssets(this ResourcesLoaderComponent self, string reason = "回收零引用")
        {
            self.Scanning = false;
            self.ScanStep(int.MaxValue);
            self.ReleaseUnusedEntries(true, reason);
        }

        /// <summary>
        /// 强制回收：回收零引用资源，并在下一帧调用Resources.UnloadUnusedAssets。
        /// </summary>
        public static void ForceUnloadUnusedAssets(this ResourcesLoaderComponent self, bool performGCCollect, string reason = "强制回收")
        {
            self.UnloadUnusedAssets(reason);
            self.ForceUnloadUnusedAssets = true;
            if (performGCCollect)
            {
                self.PerformGCCollect = true;
            }
        }

        /// <summary>
        /// 释放所有资源句柄，只在组件销毁时调用。
        /// </summary>
        public static void UnLoadAllAsset(this ResourcesLoaderComponent self)
        {
            foreach (AssetEntry entry in self.Assets.Values)
            {
                if (entry.Asset != null)
                {
                    ResourceDebugInfo.RecordUnload(entry.Location, entry.TypeName, "全部卸载");
                }

                DestroySubSprites(entry);
                if (entry.Handle is { IsValid: true })
                {
                    entry.Handle.Release();
                }
            }

            self.Assets.Clear();
            self.AssetsByInstanceId.Clear();
            self.Owners.Clear();
            self.Bindings.Clear();
            self.TargetBindings.Clear();
            self.SpriteRequests.Clear();
            self.Scanning = false;
            self.ScanIndex = 0;
            self.Package?.UnloadUnusedAssetsAsync();
        }

        #endregion

        #region 场景

        public static async ETTask LoadSceneAsync(this ResourcesLoaderComponent self, string location, LoadSceneMode loadSceneMode)
        {
            using CoroutineLock coroutineLock = await self.Root().GetComponent<CoroutineLockComponent>().Wait(CoroutineLockType.ResourcesLoader, location.GetHashCode());

            // YooAsset内部是这样处理的：调用LoadSceneAsync()，如果加载的是主场景，则自动卸载所有缓存的场景
            SceneHandle handler = self.Package.LoadSceneAsync(location, loadSceneMode);
            await handler.Task;
        }

        #endregion

        #region 调试

        /// <summary>
        /// 给资源调试面板(ResourceDebugOverlay)提供数据。
        /// </summary>
        private static void RegisterDebugProviders(this ResourcesLoaderComponent self)
        {
            EntityRef<ResourcesLoaderComponent> selfRef = self;
            ResourceDebugInfo.SnapshotProvider = list =>
            {
                ResourcesLoaderComponent loader = selfRef;
                if (loader == null)
                {
                    return;
                }

                foreach (AssetEntry entry in loader.Assets.Values)
                {
                    list.Add(new ResourceDebugItem
                    {
                        Location = entry.Location,
                        TypeName = entry.TypeName ?? string.Empty,
                        RefCount = entry.RefCount,
                        ManualRefCount = entry.ManualRefCount,
                        LoadTime = entry.LoadTime,
                        LastUseTime = entry.LastUseTime,
                        Loading = entry.Asset == null,
                    });
                }
            };
            ResourceDebugInfo.SummaryProvider = () =>
            {
                ResourcesLoaderComponent loader = selfRef;
                return loader == null ? "资源组件已销毁" : loader.GetDebugInfo();
            };
            ResourceDebugInfo.UnloadUnusedAction = () =>
            {
                ResourcesLoaderComponent loader = selfRef;
                loader?.UnloadUnusedAssets("面板手动回收");
            };

            // 编辑器和Development Build提前创建，用来响应F9快捷键（面板默认不显示）
            if (ResourceDebugInfo.Enabled || UnityEngine.Application.isEditor || UnityEngine.Debug.isDebugBuild)
            {
                ResourceDebugOverlay.Ensure();
            }
        }

        /// <summary>
        /// 当前缓存的资源数量 / 零引用资源数量 / 持有者数量 / 绑定数量
        /// </summary>
        public static string GetDebugInfo(this ResourcesLoaderComponent self)
        {
            int unused = 0;
            foreach (AssetEntry entry in self.Assets.Values)
            {
                if (entry.RefCount <= 0)
                {
                    unused++;
                }
            }

            return $"资源:{self.Assets.Count} 零引用:{unused} 持有者:{self.Owners.Count} 绑定:{self.Bindings.Count}";
        }

        #endregion

        #region 内部实现

        private static T CastAsset<T>(this ResourcesLoaderComponent self, AssetEntry entry) where T : UnityEngine.Object
        {
            T asset = entry.Asset as T;
            if (asset == null && entry.Asset != null)
            {
                Log.Error($"资源类型不匹配: {entry.Location} 实际类型 {entry.Asset.GetType().Name}，请求类型 {typeof(T).Name}");
            }

            return asset;
        }

        private static AssetEntry AcquireEntrySync(this ResourcesLoaderComponent self, string location, Type assetType, bool subAssets = false)
        {
            if (string.IsNullOrEmpty(location))
            {
                Log.Error("资源地址为空");
                return null;
            }

            string key = subAssets ? SubAssetsKey(location) : location;
            if (self.Assets.TryGetValue(key, out AssetEntry entry))
            {
                if (entry.Asset == null)
                {
                    // 正在异步加载中，同步等待完成
                    WaitForAsyncComplete(entry.Handle);
                    if (!self.CompleteEntry(entry))
                    {
                        return null;
                    }
                }

                entry.LastUseTime = Time.realtimeSinceStartup;
                return entry;
            }

            HandleBase handle = subAssets
                    ? self.Package.LoadSubAssetsSync(location, assetType)
                    : self.Package.LoadAssetSync(location, assetType);
            entry = self.CreateEntry(key, handle);
            if (!self.CompleteEntry(entry))
            {
                return null;
            }

            return entry;
        }

        private static async ETTask<AssetEntry> AcquireEntryAsync(this ResourcesLoaderComponent self, string location, Type assetType, bool subAssets = false)
        {
            if (string.IsNullOrEmpty(location))
            {
                Log.Error("资源地址为空");
                return null;
            }

            string key = subAssets ? SubAssetsKey(location) : location;
            EntityRef<ResourcesLoaderComponent> selfRef = self;
            using CoroutineLock coroutineLock = await self.Root().GetComponent<CoroutineLockComponent>().Wait(CoroutineLockType.ResourcesLoader, key.GetHashCode());
            self = selfRef;
            if (self == null)
            {
                return null;
            }

            if (!self.Assets.TryGetValue(key, out AssetEntry entry))
            {
                HandleBase handle = subAssets
                        ? self.Package.LoadSubAssetsAsync(location, assetType)
                        : self.Package.LoadAssetAsync(location, assetType);
                entry = self.CreateEntry(key, handle);
            }

            if (entry.Asset == null)
            {
                await entry.Handle.Task;
                self = selfRef;
                if (self == null)
                {
                    // 组件已销毁，所有句柄已在Destroy中释放
                    return null;
                }

                if (!self.Assets.TryGetValue(key, out AssetEntry current) || current != entry)
                {
                    // 加载期间条目被替换（例如被同步加载失败移除），重新取一次
                    return current is { Asset: not null } ? current : null;
                }

                if (!self.CompleteEntry(entry))
                {
                    return null;
                }
            }

            entry.LastUseTime = Time.realtimeSinceStartup;
            return entry;
        }

        private static AssetEntry CreateEntry(this ResourcesLoaderComponent self, string location, HandleBase handle)
        {
            AssetEntry entry = new()
            {
                Location = location,
                Handle = handle,
                LastUseTime = Time.realtimeSinceStartup,
            };
            self.Assets[location] = entry;
            return entry;
        }

        /// <summary>
        /// 句柄完成后填充资源；失败则移除条目并释放句柄。
        /// </summary>
        private static bool CompleteEntry(this ResourcesLoaderComponent self, AssetEntry entry)
        {
            if (entry.Asset != null)
            {
                return true;
            }

            HandleBase handle = entry.Handle;
            UnityEngine.Object asset = handle is { IsValid: true, Status: EOperationStatus.Succeed } ? GetMainObject(handle) : null;
            if (asset != null)
            {
                entry.Asset = asset;
                entry.AssetInstanceId = entry.Asset.GetInstanceID();
                entry.LoadTime = Time.realtimeSinceStartup;
                entry.TypeName = handle is SubAssetsHandle ? "SubAssets" : asset.GetType().Name;
                self.AssetsByInstanceId[entry.AssetInstanceId] = entry;
                ResourceDebugInfo.RecordLoad(entry.Location, entry.TypeName, "成功");
                return true;
            }

            ResourceDebugInfo.RecordLoad(entry.Location, string.Empty, "失败");
            Log.Error($"资源加载失败: {entry.Location} {handle?.LastError}");
            self.Assets.Remove(entry.Location);
            if (handle is { IsValid: true })
            {
                handle.Release();
            }

            return false;
        }

        private static void AddRef(this ResourcesLoaderComponent self, AssetEntry entry, Entity owner)
        {
            entry.LastUseTime = Time.realtimeSinceStartup;

            if (owner == null)
            {
                entry.ManualRefCount++;
                entry.RefCount++;
                return;
            }

            if (owner.IsDisposed)
            {
                return;
            }

            long ownerId = owner.InstanceId;
            if (!self.Owners.TryGetValue(ownerId, out AssetOwnerRecord record))
            {
                record = new AssetOwnerRecord { Owner = owner };
                self.Owners.Add(ownerId, record);
            }

            if (record.Locations.Add(entry.Location))
            {
                entry.RefCount++;
            }
        }

        private static void ReleaseRef(this ResourcesLoaderComponent self, AssetEntry entry)
        {
            entry.RefCount--;
            entry.LastUseTime = Time.realtimeSinceStartup;
            if (entry.RefCount < 0)
            {
                Log.Warning($"资源引用计数小于0: {entry.Location}");
                entry.RefCount = 0;
            }
        }

        private static void ReleaseRef(this ResourcesLoaderComponent self, string location)
        {
            if (self.Assets.TryGetValue(location, out AssetEntry entry))
            {
                self.ReleaseRef(entry);
            }
        }

        private static AssetBinding AddBinding(this ResourcesLoaderComponent self, AssetEntry entry, AssetBindingType type, UnityEngine.Object target, UnityEngine.Object expected)
        {
            AssetBinding binding = new()
            {
                Type = type,
                Target = target,
                TargetId = target.GetInstanceID(),
                Location = entry.Location,
                Expected = expected,
            };
            self.Bindings.Add(binding);
            entry.RefCount++;
            entry.LastUseTime = Time.realtimeSinceStartup;
            return binding;
        }

        private static void ReleaseBinding(this ResourcesLoaderComponent self, AssetBinding binding)
        {
            if (binding.Released)
            {
                return;
            }

            binding.Released = true;
            if (binding.Key != 0 && self.TargetBindings.TryGetValue(binding.Key, out AssetBinding current) && current == binding)
            {
                self.TargetBindings.Remove(binding.Key);
            }

            self.ReleaseRef(binding.Location);
        }

        private static bool CanReleaseBinding(AssetBinding binding)
        {
            if (binding.Released)
            {
                return true;
            }

            // Unity对象销毁后 == null
            if (binding.Target == null)
            {
                return true;
            }

            switch (binding.Type)
            {
                case AssetBindingType.ImageSprite:
                {
                    Image image = binding.Target as Image;
                    return image == null || image.sprite != binding.Expected;
                }
                case AssetBindingType.SpriteRendererSprite:
                {
                    SpriteRenderer spriteRenderer = binding.Target as SpriteRenderer;
                    return spriteRenderer == null || spriteRenderer.sprite != binding.Expected;
                }
                case AssetBindingType.ImageOverrideSprite:
                {
                    Image image = binding.Target as Image;
                    return image == null || image.overrideSprite != binding.Expected;
                }
                case AssetBindingType.GraphicMaterial:
                {
                    Graphic graphic = binding.Target as Graphic;
                    return graphic == null || GetGraphicMaterial(graphic) != binding.Expected;
                }
                case AssetBindingType.RendererSharedMaterial:
                {
                    Renderer renderer = binding.Target as Renderer;
                    return renderer == null || renderer.sharedMaterial != binding.Expected;
                }
                default:
                    return false;
            }
        }

        private static void ReleaseOwnerRecord(this ResourcesLoaderComponent self, AssetOwnerRecord record)
        {
            foreach (string location in record.Locations)
            {
                self.ReleaseRef(location);
            }

            record.Locations.Clear();
        }

        /// <summary>
        /// 释放所有已销毁持有者的引用。
        /// </summary>
        private static void CheckOwners(this ResourcesLoaderComponent self)
        {
            List<long> disposed = self.CachedOwnerIds;
            disposed.Clear();
            foreach (var kv in self.Owners)
            {
                Entity owner = kv.Value.Owner;
                if (owner == null || owner.IsDisposed)
                {
                    disposed.Add(kv.Key);
                }
            }

            foreach (long ownerId in disposed)
            {
                if (self.Owners.Remove(ownerId, out AssetOwnerRecord record))
                {
                    self.ReleaseOwnerRecord(record);
                }
            }

            disposed.Clear();
        }

        /// <summary>
        /// 分帧检查：开始时检查全部持有者，然后每帧检查maxCount个绑定。
        /// </summary>
        private static void ScanStep(this ResourcesLoaderComponent self, int maxCount)
        {
            if (!self.Scanning)
            {
                self.Scanning = true;
                self.ScanIndex = 0;
                self.CheckOwners();
            }

            List<AssetBinding> bindings = self.Bindings;
            int processed = 0;
            int index = self.ScanIndex;
            while (index < bindings.Count && processed < maxCount)
            {
                AssetBinding binding = bindings[index];
                if (CanReleaseBinding(binding))
                {
                    self.ReleaseBinding(binding);

                    // 与最后一个交换后移除，交换过来的绑定在本位置继续检查
                    int last = bindings.Count - 1;
                    bindings[index] = bindings[last];
                    bindings.RemoveAt(last);
                }
                else
                {
                    index++;
                }

                processed++;
            }

            self.ScanIndex = index;
            if (index >= bindings.Count)
            {
                self.Scanning = false;
                self.ScanIndex = 0;
                self.CheckTimer = 0f;
            }
        }

        /// <summary>
        /// 释放零引用资源。ignoreExpire为false时只释放过期的，并按Capacity限制缓存数量。
        /// </summary>
        private static void ReleaseUnusedEntries(this ResourcesLoaderComponent self, bool ignoreExpire, string reason)
        {
            float now = Time.realtimeSinceStartup;
            List<AssetEntry> unused = self.CachedEntries;
            unused.Clear();
            foreach (AssetEntry entry in self.Assets.Values)
            {
                if (entry.RefCount <= 0 && entry.Asset != null)
                {
                    unused.Add(entry);
                }
            }

            if (unused.Count == 0)
            {
                return;
            }

            int released = 0;
            if (ignoreExpire)
            {
                foreach (AssetEntry entry in unused)
                {
                    self.ReleaseEntry(entry, reason);
                    released++;
                }
            }
            else
            {
                unused.Sort((a, b) => a.LastUseTime.CompareTo(b.LastUseTime));
                int overCapacity = unused.Count - self.Capacity;
                for (int i = 0; i < unused.Count; i++)
                {
                    AssetEntry entry = unused[i];
                    if (i < overCapacity || now - entry.LastUseTime >= self.ExpireTime)
                    {
                        self.ReleaseEntry(entry, i < overCapacity ? "超出缓存容量" : "过期释放");
                        released++;
                    }
                }
            }

            unused.Clear();
            if (released > 0)
            {
                // 卸载零引用的资源包
                self.Package?.UnloadUnusedAssetsAsync();
                self.PreorderUnloadUnusedAssets = true;
            }
        }

        private static void ReleaseEntry(this ResourcesLoaderComponent self, AssetEntry entry, string reason)
        {
            ResourceDebugInfo.RecordUnload(entry.Location, entry.TypeName, reason);
            self.Assets.Remove(entry.Location);
            if (entry.AssetInstanceId != 0
                && self.AssetsByInstanceId.TryGetValue(entry.AssetInstanceId, out AssetEntry current)
                && current == entry)
            {
                self.AssetsByInstanceId.Remove(entry.AssetInstanceId);
            }

            if (entry.SubSprites != null)
            {
                foreach (Sprite sprite in entry.SubSprites.Values)
                {
                    if (sprite != null)
                    {
                        self.AssetsByInstanceId.Remove(sprite.GetInstanceID());
                    }
                }
            }

            DestroySubSprites(entry);
            if (entry.Handle is { IsValid: true })
            {
                entry.Handle.Release();
            }

            entry.Handle = null;
            entry.Asset = null;
        }

        private static void DestroySubSprites(AssetEntry entry)
        {
            if (entry.SubSprites == null)
            {
                return;
            }

            // SpriteAtlas.GetSprite返回的是克隆，随图集一起销毁
            if (entry.Asset is SpriteAtlas)
            {
                foreach (Sprite sprite in entry.SubSprites.Values)
                {
                    if (sprite != null)
                    {
                        UnityEngine.Object.Destroy(sprite);
                    }
                }
            }

            entry.SubSprites.Clear();
        }

        private static void WaitForAsyncComplete(HandleBase handle)
        {
            switch (handle)
            {
                case AssetHandle assetHandle:
                    assetHandle.WaitForAsyncComplete();
                    break;
                case SubAssetsHandle subAssetsHandle:
                    subAssetsHandle.WaitForAsyncComplete();
                    break;
            }
        }

        private static UnityEngine.Object GetMainObject(HandleBase handle)
        {
            switch (handle)
            {
                case AssetHandle assetHandle:
                    return assetHandle.AssetObject;
                case SubAssetsHandle subAssetsHandle:
                {
                    IReadOnlyList<UnityEngine.Object> objects = subAssetsHandle.SubAssetObjects;
                    return objects is { Count: > 0 } ? objects[0] : null;
                }
                default:
                    return null;
            }
        }

        private static void UpdateUnloadUnusedAssets(this ResourcesLoaderComponent self, float deltaTime)
        {
            self.UnloadUnusedAssetsTimer += deltaTime;
            if (self.UnloadUnusedAssetsOperation == null &&
                (self.ForceUnloadUnusedAssets ||
                    (self.UseSystemUnloadUnusedAssets &&
                        (self.UnloadUnusedAssetsTimer >= self.MaxUnloadUnusedAssetsInterval ||
                            (self.PreorderUnloadUnusedAssets && self.UnloadUnusedAssetsTimer >= self.MinUnloadUnusedAssetsInterval)))))
            {
                self.ForceUnloadUnusedAssets = false;
                self.PreorderUnloadUnusedAssets = false;
                self.UnloadUnusedAssetsTimer = 0f;
                self.Package?.UnloadUnusedAssetsAsync();
                self.UnloadUnusedAssetsOperation = Resources.UnloadUnusedAssets();
            }

            if (self.UnloadUnusedAssetsOperation is { isDone: true })
            {
                self.UnloadUnusedAssetsOperation = null;
                if (self.PerformGCCollect)
                {
                    self.PerformGCCollect = false;
                    GC.Collect();
                }
            }
        }

        #endregion
    }

    /// <summary>
    /// 资源条目：一个location对应一个YooAsset句柄，带引用计数。
    /// RefCount = 手动引用(ManualRefCount) + 持有者(Entity)引用 + 绑定(GameObject/Image/SpriteRenderer)引用。
    /// RefCount为0后，超过ExpireTime才会真正释放句柄。
    /// </summary>
    [EnableClass]
    public class AssetEntry
    {
        public string Location;
        public HandleBase Handle;
        public UnityEngine.Object Asset;
        public int AssetInstanceId;
        public int RefCount;
        public int ManualRefCount;
        public float LastUseTime;
        /// <summary>加载完成时间（调试面板用）</summary>
        public float LoadTime;
        /// <summary>资源类型名（调试面板用）</summary>
        public string TypeName;
        /// <summary>图集子图缓存（SpriteAtlas.GetSprite的克隆 / 纹理子资源），随条目释放</summary>
        public Dictionary<string, Sprite> SubSprites;
    }

    /// <summary>
    /// 持有者记录：Entity加载的资源，在Entity销毁后自动释放引用。同一持有者对同一资源只计一次引用。
    /// </summary>
    [EnableClass]
    public class AssetOwnerRecord
    {
        public EntityRef<Entity> Owner;
        public HashSet<string> Locations = new();
    }

    /// <summary>
    /// HasAsset结果。
    /// </summary>
    public enum HasAssetResult
    {
        NotExist,
        AssetOnDisk,
        AssetOnline,
    }

    public enum AssetBindingType
    {
        GameObject,
        ImageSprite,
        SpriteRendererSprite,
        ImageOverrideSprite,
        GraphicMaterial,
        RendererSharedMaterial,
    }

    /// <summary>
    /// 绑定记录：资源引用跟随Unity对象。
    /// GameObject：对象销毁后释放；Image/SpriteRenderer/Graphic/Renderer：对象销毁或者绑定的sprite/material被替换后释放。
    /// </summary>
    [EnableClass]
    public class AssetBinding
    {
        public AssetBindingType Type;
        public UnityEngine.Object Target;
        public int TargetId;
        /// <summary>TargetBindings中的Key，GameObject绑定为0</summary>
        public long Key;
        public string Location;
        public UnityEngine.Object Expected;
        public bool Released;
    }

    /// <summary>
    /// 资源管理组件（引用计数 + 过期释放）。
    /// 推荐用法：
    ///   1. 加载资源时传入持有者Entity：loader.LoadAssetSync&lt;T&gt;(path, self)，Entity销毁后自动释放。
    ///   2. 实例化预制体：loader.LoadGameObjectSync(path, parent)，GameObject销毁后自动释放。
    ///   3. 设置图片：loader.SetSprite(image, path)，Image销毁或换图后自动释放。
    ///   4. 不传持有者时为手动引用，需要自行调用UnLoadAsset(path)/UnloadAsset(asset)释放，否则常驻。
    /// 场景切换时调用UnloadUnusedAssets()回收所有零引用资源。
    /// </summary>
    [ComponentOf]
    public class ResourcesLoaderComponent : Entity, IAwake, IDestroy, IUpdate
    {
        public ResourcePackage Package;

        /// <summary>location -> 资源信息缓存</summary>
        public Dictionary<string, AssetInfo> AssetInfos = new();

        /// <summary>系统低内存回调</summary>
        public Application.LowMemoryCallback LowMemoryHandler;

        /// <summary>location -> 资源条目</summary>
        public Dictionary<string, AssetEntry> Assets = new();

        /// <summary>资源对象InstanceId -> 资源条目</summary>
        public Dictionary<int, AssetEntry> AssetsByInstanceId = new();

        /// <summary>持有者InstanceId -> 持有者记录</summary>
        public Dictionary<long, AssetOwnerRecord> Owners = new();

        /// <summary>所有绑定记录（分帧检查）</summary>
        public List<AssetBinding> Bindings = new();

        /// <summary>(目标InstanceId, 绑定类型) -> 当前绑定。同一个Image的sprite/overrideSprite/material各自只有一个当前绑定</summary>
        public Dictionary<long, AssetBinding> TargetBindings = new();

        /// <summary>异步设置sprite的请求版本，用于丢弃被新请求覆盖的旧请求</summary>
        public Dictionary<long, long> SpriteRequests = new();
        public long SpriteRequestSeq;

        public List<AssetEntry> CachedEntries = new();
        public List<long> CachedOwnerIds = new();

        // ---------------- 检查绑定/持有者 ----------------
        /// <summary>检查绑定和持有者是否可释放的间隔（秒）</summary>
        public float CheckInterval = 30f;
        public float CheckTimer;
        /// <summary>每帧最多检查的绑定数量（分帧，避免卡顿）</summary>
        public int MaxProcessPerFrame = 50;
        public bool Scanning;
        public int ScanIndex;

        // ---------------- 资源池自动释放 ----------------
        /// <summary>自动释放过期资源的间隔（秒）</summary>
        public float AutoReleaseInterval = 60f;
        public float AutoReleaseTimer;
        /// <summary>零引用资源保留多久后释放（秒）</summary>
        public float ExpireTime = 60f;
        /// <summary>零引用资源最多缓存的数量，超出后按最久未使用的顺序释放</summary>
        public int Capacity = 128;

        // ---------------- Resources.UnloadUnusedAssets ----------------
        /// <summary>
        /// 是否定时调用Resources.UnloadUnusedAssets（与参考项目一致默认开启）：
        /// 有资源释放后至少间隔MinUnloadUnusedAssetsInterval，最长间隔MaxUnloadUnusedAssetsInterval执行一次。
        /// </summary>
        public bool UseSystemUnloadUnusedAssets = true;
        public float MinUnloadUnusedAssetsInterval = 60f;
        public float MaxUnloadUnusedAssetsInterval = 300f;
        public float UnloadUnusedAssetsTimer;
        public bool ForceUnloadUnusedAssets;
        public bool PreorderUnloadUnusedAssets;
        public bool PerformGCCollect;
        public AsyncOperation UnloadUnusedAssetsOperation;
    }

    /// <summary>
    /// 资源引用绑定入口（对应参考项目的AssetsReference）。
    /// 主场景的ResourcesLoaderComponent创建时注册，提供不需要拿组件就能使用的绑定方法：
    ///   AssetsReference.Instantiate(prefab, parent)：实例化，预制体引用跟随实例。
    ///   image.BindSprite(sprite)：设置sprite，sprite引用跟随Image。
    /// 资源不是通过ResourcesLoaderComponent加载的时候，行为和普通赋值/实例化一致。
    /// </summary>
    public static class AssetsReference
    {
        [StaticField]
        private static EntityRef<ResourcesLoaderComponent> loader;

        public static ResourcesLoaderComponent Loader => loader;

        public static void Register(ResourcesLoaderComponent component)
        {
            if (component.Root().SceneType != SceneType.Main && (ResourcesLoaderComponent)loader != null)
            {
                return;
            }

            loader = component;
        }

        public static void Unregister(ResourcesLoaderComponent component)
        {
            if ((ResourcesLoaderComponent)loader == component)
            {
                loader = default;
            }
        }

        public static GameObject Instantiate(GameObject original)
        {
            GameObject instance = UnityEngine.Object.Instantiate(original);
            Loader?.TryBindInstance(original, instance);
            return instance;
        }

        public static GameObject Instantiate(GameObject original, Transform parent)
        {
            GameObject instance = UnityEngine.Object.Instantiate(original, parent);
            Loader?.TryBindInstance(original, instance);
            return instance;
        }

        public static GameObject Instantiate(GameObject original, Transform parent, bool instantiateInWorldSpace)
        {
            GameObject instance = UnityEngine.Object.Instantiate(original, parent, instantiateInWorldSpace);
            Loader?.TryBindInstance(original, instance);
            return instance;
        }

        public static GameObject Instantiate(GameObject original, Vector3 position, Quaternion rotation)
        {
            GameObject instance = UnityEngine.Object.Instantiate(original, position, rotation);
            Loader?.TryBindInstance(original, instance);
            return instance;
        }

        public static GameObject Instantiate(GameObject original, Vector3 position, Quaternion rotation, Transform parent)
        {
            GameObject instance = UnityEngine.Object.Instantiate(original, position, rotation, parent);
            Loader?.TryBindInstance(original, instance);
            return instance;
        }

        /// <summary>
        /// 设置sprite，sprite引用跟随Image（Image销毁或换图后释放）。
        /// </summary>
        public static void BindSprite(this Image image, Sprite sprite)
        {
            ResourcesLoaderComponent component = Loader;
            if (component == null)
            {
                if (image != null)
                {
                    image.sprite = sprite;
                }

                return;
            }

            component.BindSprite(image, sprite);
        }

        /// <summary>
        /// 设置sprite，sprite引用跟随SpriteRenderer（销毁或换图后释放）。
        /// </summary>
        public static void BindSprite(this SpriteRenderer spriteRenderer, Sprite sprite)
        {
            ResourcesLoaderComponent component = Loader;
            if (component == null)
            {
                if (spriteRenderer != null)
                {
                    spriteRenderer.sprite = sprite;
                }

                return;
            }

            component.BindSprite(spriteRenderer, sprite);
        }
            /// <summary>
        /// 设置overrideSprite，引用跟随Image（Image销毁或overrideSprite被替换后释放）。
        /// </summary>
        public static void BindOverrideSprite(this Image image, Sprite sprite)
        {
            ResourcesLoaderComponent component = Loader;
            if (component == null)
            {
                if (image != null)
                {
                    image.overrideSprite = sprite;
                }

                return;
            }

            component.BindOverrideSprite(image, sprite);
        }

        /// <summary>
        /// 设置material，引用跟随Graphic（销毁或material被替换后释放）。
        /// </summary>
        public static void BindMaterial(this Graphic graphic, Material material)
        {
            ResourcesLoaderComponent component = Loader;
            if (component == null)
            {
                if (graphic != null)
                {
                    graphic.material = material;
                }

                return;
            }

            component.BindMaterial(graphic, material);
        }

        /// <summary>
        /// 设置sharedMaterial，引用跟随Renderer（销毁或sharedMaterial被替换后释放）。
        /// </summary>
        public static void BindSharedMaterial(this Renderer renderer, Material material)
        {
            ResourcesLoaderComponent component = Loader;
            if (component == null)
            {
                if (renderer != null)
                {
                    renderer.sharedMaterial = material;
                }

                return;
            }

            component.BindSharedMaterial(renderer, material);
        }
    }
}
