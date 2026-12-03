using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ODS14.Gameplay
{
    internal sealed class ProloguePlayback : MonoBehaviour
    {
        private const int Columns = 8;
        private const int Rows = 6;
        private const int FramesPerPage = Columns * Rows;
        private const int FrameCount = 432;
        private const double FramesPerSecond = 12;
        private RawImage image;
        private Action onCompleted;

        public void Play(Action completed)
        {
            onCompleted = completed;
            gameObject.AddComponent<Image>().color = Color.black;
            var frame = new GameObject("Fotograma", typeof(RectTransform), typeof(RawImage));
            frame.transform.SetParent(transform, false);
            image = frame.GetComponent<RawImage>();
            image.raycastTarget = false;
            image.enabled = false;
            var aspect = frame.AddComponent<AspectRatioFitter>();
            aspect.aspectRatio = 320f / 180f;
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            StartCoroutine(Animate());
        }

        private IEnumerator Animate()
        {
            var first = Resources.LoadAsync<Texture2D>(PagePath(0));
            yield return first;
            image.texture = first.asset as Texture2D;
            if (image.texture == null)
            {
                Debug.LogError("Falta la primera página del prólogo.", this);
                Finish();
                yield break;
            }

            ResourceRequest next = Resources.LoadAsync<Texture2D>(PagePath(1));
            int currentPage = 0;
            int previousFrame = -1;
            double elapsed = 0;
            while (true)
            {
                int frame = (int)(elapsed * FramesPerSecond);
                if (frame >= FrameCount) break;

                if (frame != previousFrame)
                {
                    int page = frame / FramesPerPage;
                    if (page != currentPage)
                    {
                        var texture = page == currentPage + 1 && next != null && next.isDone
                            ? next.asset as Texture2D : Resources.Load<Texture2D>(PagePath(page));
                        if (texture == null)
                        {
                            Debug.LogError($"Falta la página {page + 1} del prólogo.", this);
                            break;
                        }
                        var previousPage = image.texture;
                        image.texture = texture;
                        Resources.UnloadAsset(previousPage);
                        currentPage = page;
                        next = page + 1 < FrameCount / FramesPerPage
                            ? Resources.LoadAsync<Texture2D>(PagePath(page + 1)) : null;
                    }

                    int cell = frame % FramesPerPage;
                    image.uvRect = new Rect((cell % Columns) / (float)Columns,
                        (Rows - 1 - cell / Columns) / (float)Rows, 1f / Columns, 1f / Rows);
                    image.enabled = true;
                    previousFrame = frame;
                }
                yield return null;
                // Keep every source frame visible even after an unusually slow render.
                elapsed += Math.Min(Time.unscaledDeltaTime, 1 / FramesPerSecond);
            }
            Finish();
        }

        public void Skip() => Finish();

        private void Finish()
        {
            var callback = onCompleted;
            if (callback == null) return;
            onCompleted = null;
            StopAllCoroutines();
            callback();
        }

        private static string PagePath(int page) => $"Prologue/Page{page:00}";

        private void OnDestroy()
        {
            if (image != null && image.texture != null) Resources.UnloadAsset(image.texture);
        }
    }
}
