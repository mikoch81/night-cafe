using NightCafe.Core;

namespace NightCafe.Services
{
    public enum TipChange
    {
        None,
        Appeared,
        Collected,
        Left
    }

    /// <summary>
    /// 1.3.0: now and then a guest leaves a tip at one of Miro's four spots - never the one he
    /// stands on. Standing there picks it up; after a while the guest takes it back. Pure.
    /// </summary>
    public sealed class TipJar
    {
        readonly float _gapMin;
        readonly float _gapMax;
        readonly float _stay;
        readonly IRandom _rng;
        float _until;
        float _left;

        public TipJar(float gapMin, float gapMax, float stay, IRandom rng)
        {
            _gapMin = gapMin;
            _gapMax = gapMax < gapMin ? gapMin : gapMax;
            _stay = stay;
            _rng = rng;
            Reset();
        }

        /// <summary>The lane whose spot holds the tip, or -1.</summary>
        public int Lane { get; private set; } = -1;

        public void Reset()
        {
            Lane = -1;
            _until = Gap();
        }

        /// <param name="baristaLane">Miro's lane, or -1 while he is in no slot.</param>
        public TipChange Tick(float dt, int baristaLane)
        {
            if (Lane >= 0)
            {
                if (baristaLane == Lane)
                    return End(TipChange.Collected);

                _left -= dt;
                return _left <= 0f ? End(TipChange.Left) : TipChange.None;
            }

            _until -= dt;
            if (_until > 0f)
                return TipChange.None;

            Lane = (baristaLane + 1 + _rng.NextInt(0, LanePositionExtensions.Count - 1)) % LanePositionExtensions.Count;
            _left = _stay;
            return TipChange.Appeared;
        }

        TipChange End(TipChange change)
        {
            Lane = -1;
            _until = Gap();
            return change;
        }

        float Gap() => _gapMin + (_gapMax - _gapMin) * _rng.NextFloat();
    }
}
