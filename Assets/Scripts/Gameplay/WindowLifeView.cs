using System;
using NightCafe.Services;
using UnityEngine;

namespace NightCafe.Gameplay
{
    /// <summary>
    /// 1.3.0: the café is seen through a window, so the weather is on the glass: rain running
    /// down it (snow in winter), headlights of passing cars sweeping across, lightning in the
    /// storm, the pendant lamps flickering, and a wash that follows the night (NightPhase).
    /// Cosmetic only: its randomness never touches the shift's seeded dice.
    /// </summary>
    public sealed class WindowLifeView : MonoBehaviour
    {
        const float HalfWidth = 6.36f;
        const float HalfHeight = 4.46f;

        [SerializeField] SpriteRenderer[] drops;
        [SerializeField] SpriteRenderer tint;
        [SerializeField] SpriteRenderer flash;
        [SerializeField] SpriteRenderer sweep;
        [SerializeField] SpriteRenderer[] lampGlows;

        float[] _speed;
        float[] _sway;
        Sprite _streak;
        bool _winter;
        NightPhase _phase;
        int _activeDrops;
        float _untilSweep = 6f;
        float _sweepX = float.PositiveInfinity;
        float _untilLightning = 5f;
        float _flashAlpha;
        int _flashEchoes;

        void Awake()
        {
            _speed = new float[drops.Length];
            _sway = new float[drops.Length];
            _streak = drops[0].sprite;
            SetWinter(NightPhases.IsWinter(DateTime.Now));
            SetLevel(1);
            tint.color = NightPhases.Tint(_phase);
        }

        /// <summary>Snowflakes are the soft round sprite, rain the thin streak.</summary>
        public void SetWinter(bool winter)
        {
            _winter = winter;
            for (int i = 0; i < drops.Length; i++)
            {
                drops[i].sprite = winter ? sweep.sprite : _streak;
                drops[i].transform.localScale = winter ? new Vector3(0.16f, 0.16f, 1f) : new Vector3(0.035f, 0.45f, 1f);
                drops[i].color = winter ? new Color(1f, 1f, 1f, 0.7f) : new Color(0.75f, 0.85f, 1f, 0.32f);
                Respawn(i, anywhere: true);
            }
        }

        public void SetLevel(int level)
        {
            _phase = NightPhases.For(level);
            _activeDrops = Mathf.RoundToInt(drops.Length * NightPhases.Fall(_phase));
            for (int i = 0; i < drops.Length; i++)
                drops[i].enabled = i < _activeDrops;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return; // the MENU froze the café

            tint.color = Color.Lerp(tint.color, NightPhases.Tint(_phase), dt * 0.6f);
            UpdateDrops(dt);
            UpdateSweep(dt);
            UpdateLightning(dt);

            for (int i = 0; i < lampGlows.Length; i++)
            {
                Color c = lampGlows[i].color;
                c.a = 0.10f + 0.06f * Mathf.PerlinNoise(Time.time * 1.7f, i * 9.3f);
                lampGlows[i].color = c;
            }
        }

        void UpdateDrops(float dt)
        {
            for (int i = 0; i < _activeDrops; i++)
            {
                Transform t = drops[i].transform;
                Vector3 p = t.localPosition;
                p.y -= _speed[i] * dt;
                p.x += (_winter ? Mathf.Sin(Time.time * 1.3f + _sway[i]) * 0.5f : -1.2f) * dt;
                t.localPosition = p;
                if (p.y < -HalfHeight - 0.3f)
                    Respawn(i, anywhere: false);
            }
        }

        void Respawn(int i, bool anywhere)
        {
            _speed[i] = _winter ? UnityEngine.Random.Range(0.7f, 1.6f) : UnityEngine.Random.Range(8f, 13f);
            _sway[i] = UnityEngine.Random.Range(0f, 6.28f);
            drops[i].transform.localPosition = new Vector3(
                UnityEngine.Random.Range(-HalfWidth, HalfWidth + 0.8f),
                anywhere ? UnityEngine.Random.Range(-HalfHeight, HalfHeight) : HalfHeight + 0.3f,
                0f);
        }

        /// <summary>A car goes by behind the viewer: its headlights slide across the glass.</summary>
        void UpdateSweep(float dt)
        {
            if (_sweepX > HalfWidth + 3f)
            {
                sweep.enabled = false;
                if (_phase == NightPhase.Dawn)
                    return;
                _untilSweep -= dt;
                if (_untilSweep > 0f)
                    return;
                _untilSweep = UnityEngine.Random.Range(9f, 20f);
                _sweepX = -HalfWidth - 3f;
                sweep.enabled = true;
            }

            _sweepX += 8f * dt;
            sweep.transform.localPosition = new Vector3(_sweepX, 0f, 0f);
        }

        void UpdateLightning(float dt)
        {
            if (_flashAlpha > 0f)
            {
                _flashAlpha -= dt * 0.9f;
                if (_flashAlpha <= 0f && _flashEchoes-- > 0)
                    _flashAlpha = 0.14f;
            }
            else if (_phase == NightPhase.Storm && !_winter)
            {
                _untilLightning -= dt;
                if (_untilLightning <= 0f)
                    Lightning();
            }

            flash.enabled = _flashAlpha > 0f;
            flash.color = new Color(0.85f, 0.92f, 1f, Mathf.Max(0f, _flashAlpha));
        }

        /// <summary>A flash with one echo; also called when the power goes out (1.3.0 blackout).</summary>
        public void Lightning()
        {
            _untilLightning = UnityEngine.Random.Range(8f, 18f);
            _flashAlpha = 0.22f;
            _flashEchoes = 1;
        }
    }
}
