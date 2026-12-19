using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DDD.TNFY.BRAWL
{
    public static class EditorAssetWarmup
    {
        private const double FrameBudgetMilliseconds = 25.0;

        public static IEnumerator WarmUp(IEnumerable<GameObject> roots, System.Action<float> onProgress = null)
        {
#if UNITY_EDITOR
            if (roots == null) yield break;

            var clips = new HashSet<AnimationClip>();
            var renderers = new HashSet<Renderer>();

            foreach (var root in roots)
            {
                if (root == null) continue;

                foreach (var animator in root.GetComponentsInChildren<Animator>(true))
                {
                    var controller = animator.runtimeAnimatorController;
                    if (controller == null) continue;

                    foreach (var clip in controller.animationClips)
                    {
                        if (clip != null)
                            clips.Add(clip);
                    }
                }

                renderers.UnionWith(root.GetComponentsInChildren<Renderer>(true));
            }

            int total = clips.Count + renderers.Count;
            if (total == 0) yield break;

            var loadedSprites = new HashSet<Sprite>();
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            int processed = 0;

            onProgress?.Invoke(0f);

            foreach (var clip in clips)
            {
                foreach (var binding in UnityEditor.AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    foreach (var keyframe in UnityEditor.AnimationUtility.GetObjectReferenceCurve(clip, binding))
                    {
                        if (keyframe.value is Sprite sprite && sprite != null && loadedSprites.Add(sprite))
                            Load(sprite.texture);

                        if (stopwatch.Elapsed.TotalMilliseconds < FrameBudgetMilliseconds) continue;

                        onProgress?.Invoke(processed / (float)total);
                        yield return null;
                        stopwatch.Restart();
                    }
                }

                processed++;
            }

            foreach (var renderer in renderers)
            {
                if (renderer == null) continue;

                if (renderer is SpriteRenderer spriteRenderer && spriteRenderer.sprite != null)
                    Load(spriteRenderer.sprite.texture);

                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null) continue;

                    foreach (int propertyId in material.GetTexturePropertyNameIDs())
                        Load(material.GetTexture(propertyId));
                }

                processed++;

                if (stopwatch.Elapsed.TotalMilliseconds < FrameBudgetMilliseconds) continue;

                onProgress?.Invoke(processed / (float)total);
                yield return null;
                stopwatch.Restart();
            }

            onProgress?.Invoke(1f);
#else
            yield break;
#endif
        }

#if UNITY_EDITOR
        private static void Load(Texture texture)
        {
            if (texture != null)
                _ = texture.width;
        }
#endif
    }
}