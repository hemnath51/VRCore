using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace VRCore.UI
{
    public sealed class LoginSlideshow
    {
        private const float CycleSeconds = 3f;
        private const float FadeStart = 0.85f;
        private const float GlowSeconds = 1.8f;
        private const string DotActiveClass = "dots__dot--active";
        private const string BrightClass = "--bright";

        private readonly List<VisualElement> m_slides = new List<VisualElement>();
        private readonly List<VisualElement> m_dots = new List<VisualElement>();
        private readonly List<VisualElement> m_fills = new List<VisualElement>();
        private MonoBehaviour m_host;
        private Coroutine m_routine;
        private VisualElement m_frame;
        private VisualElement m_card;
        private readonly LoginGlow m_glow = new LoginGlow();

        public static bool HasSlideshow(VisualElement root) =>
            root != null && root.Q<VisualElement>("slideshow") != null;

        public void Start(MonoBehaviour host, VisualElement root)
        {
            Stop();

            m_frame = root.Q<VisualElement>("slideshow");
            if (m_frame == null) return;
            m_card = root.Q<VisualElement>("login-card");

            root.Query<VisualElement>(className: "slideshow__slide").ForEach(m_slides.Add);
            root.Query<VisualElement>(className: "dots__dot").ForEach(m_dots.Add);
            root.Query<VisualElement>(className: "dots__fill").ForEach(m_fills.Add);
            if (m_slides.Count == 0) return;

            m_glow.Apply(root);

            m_host = host;
            m_routine = host.StartCoroutine(Run());
        }

        public void Stop()
        {
            if (m_host != null && m_routine != null)
                m_host.StopCoroutine(m_routine);

            m_routine = null;
            m_host = null;
            m_slides.Clear();
            m_dots.Clear();
            m_fills.Clear();
            m_frame = null;
            m_card = null;
        }

        private IEnumerator Run()
        {
            int count = m_slides.Count;
            float glowTimer = 0f;
            int index = 0;

            for (int i = 0; i < count; i++)
                m_slides[i].style.opacity = i == 0 ? 1f : 0f;

            while (true)
            {
                int next = (index + 1) % count;
                SetActiveDot(index);
                for (int d = 0; d < m_fills.Count; d++)
                    SetFill(d, 0f);

                float t = 0f;
                while (t < CycleSeconds)
                {
                    t += Time.unscaledDeltaTime;
                    float p = Mathf.Clamp01(t / CycleSeconds);
                    SetFill(index, p);

                    if (next != index)
                    {
                        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((p - FadeStart) / (1f - FadeStart)));
                        m_slides[index].style.opacity = 1f - k;
                        m_slides[next].style.opacity = k;
                    }

                    glowTimer += Time.unscaledDeltaTime;
                    m_glow.Pulse(glowTimer);
                    yield return null;
                }

                SetFill(index, 1f);
                m_slides[index].style.opacity = next == index ? 1f : 0f;
                m_slides[next].style.opacity = 1f;
                index = next;
            }
        }

        private void SetActiveDot(int index)
        {
            for (int i = 0; i < m_dots.Count; i++)
                m_dots[i].EnableInClassList(DotActiveClass, i == index);
        }

        private void SetFill(int index, float amount)
        {
            if (index < m_fills.Count)
                m_fills[index].style.width = Length.Percent(amount * 100f);
        }
    }

    // Starts the slideshow when a UIDocument shows the login UXML directly (no controller involved).
    [DisallowMultipleComponent]
    public sealed class LoginSlideshowDriver : MonoBehaviour
    {
        private readonly LoginSlideshow m_slideshow = new LoginSlideshow();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AttachToLoginDocuments()
        {
            foreach (var doc in FindObjectsByType<UIDocument>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (doc.GetComponent<LoginSlideshowDriver>() == null &&
                    doc.GetComponent<LoginScreenController>() == null)
                    doc.gameObject.AddComponent<LoginSlideshowDriver>();
            }
        }

        private void OnEnable()
        {
            StartCoroutine(StartWhenReady());
        }

        private IEnumerator StartWhenReady()
        {
            // Give the auth flow a frame to claim this document; it drives the slideshow itself.
            yield return null;
            if (GetComponent<VRCore.Authentication.AuthFlowController>() != null ||
                GetComponent<LoginScreenController>() != null)
                yield break;

            var doc = GetComponent<UIDocument>();
            for (int i = 0; i < 30; i++)
            {
                if (doc != null && LoginSlideshow.HasSlideshow(doc.rootVisualElement))
                {
                    m_slideshow.Start(this, doc.rootVisualElement);
                    yield break;
                }
                yield return null;
            }
        }

        private void OnDisable()
        {
            m_slideshow.Stop();
        }
    }
}
