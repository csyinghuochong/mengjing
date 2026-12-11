using System;
using UnityEngine;
using UnityEngine.UI;

namespace ET.Client
{
    public static class IconHelper
    {
        /// <summary>
        /// 同步加载图集图片资源。子图只创建一次并随图集释放。
        /// </summary>
        /// <param name="owner">持有者，销毁后自动释放；为空时是手动引用，需要UnLoadAsset(atlasName.StringToAB())释放</param>
        public static Sprite LoadIconSprite(Scene scene, string atlasName, string spriteName, Entity owner = null)
        {
            try
            {
                return scene.GetComponent<ResourcesLoaderComponent>().LoadSubSprite(atlasName.StringToAB(), spriteName, owner);
            }
            catch (Exception e)
            {
                Log.Error(e);
                return null;
            }
        }

        /// <summary>
        /// 异步加载图集图片资源。
        /// </summary>
        /// <param name="owner">持有者，销毁后自动释放；为空时是手动引用，需要UnLoadAsset(atlasName.StringToAB())释放</param>
        public static async ETTask<Sprite> LoadIconSpriteAsync(Scene scene, string atlasName, string spriteName, Entity owner = null)
        {
            try
            {
                ResourcesLoaderComponent loader = scene.GetComponent<ResourcesLoaderComponent>();
                EntityRef<ResourcesLoaderComponent> loaderRef = loader;
                UnityEngine.U2D.SpriteAtlas atlas = await loader.LoadAssetAsync<UnityEngine.U2D.SpriteAtlas>(atlasName.StringToAB());
                loader = loaderRef;
                if (atlas == null || loader == null)
                {
                    return null;
                }

                Sprite sprite = loader.LoadSubSprite(atlasName.StringToAB(), spriteName, owner);
                // 释放上面异步加载的手动引用，子图引用由LoadSubSprite记录
                loader.UnLoadAsset(atlasName.StringToAB());
                return sprite;
            }
            catch (Exception e)
            {
                Log.Error(e);
                return null;
            }
        }

        /// <summary>
        /// 设置Image为图集子图，引用跟随Image（Image销毁或换图后释放）。
        /// </summary>
        public static Sprite SetIconSprite(Scene scene, Image image, string atlasName, string spriteName, bool setNativeSize = false)
        {
            return scene.GetComponent<ResourcesLoaderComponent>().SetSubSprite(image, atlasName.StringToAB(), spriteName, setNativeSize);
        }
    }
}
