using System.Collections.Generic;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Map;
using UnityEngine;

namespace Hexpanse.Game.Expansion
{
    /// <summary>
    /// 획득, 확장 가능, 축하의 타일 연출과 확장 효과음. 도메인 알림을 모아 프레임 끝에 한 번에 시작한다.
    /// </summary>
    public sealed class TerritoryEffectsView : MonoBehaviour
    {
        private const float HighestPitch = 1.6f;

        [SerializeField] private HexMapView _mapView;
        [SerializeField] private Material _unclaimedMaterial;
        [SerializeField, Header("Claim"), Min(0.01f)] private float _spreadSeconds = 0.3f;
        [SerializeField, Min(0.01f)] private float _hopSeconds = 0.35f;
        [SerializeField, Min(0f)] private float _claimHopHeight = 0.3f;
        [SerializeField, Min(0f)] private float _claimStepSeconds = 0.05f;
        [SerializeField, Min(0f)] private float _maxClaimDelaySeconds = 0.65f;
        [SerializeField, Header("Ready"), Min(0f)] private float _readyHopHeight = 0.15f;
        [SerializeField, Header("Milestone"), Min(0f)] private float _waveHopHeight = 0.35f;
        [SerializeField, Min(0f)] private float _waveStepSeconds = 0.06f;
        [SerializeField, Header("Sound")] private AudioSource _audioSource;
        [SerializeField] private AudioClip _claimClip;
        [SerializeField, Min(0f)] private float _minSoundIntervalSeconds = 0.08f;
        [SerializeField, Min(0f)] private float _pitchStep = 0.06f;

        private readonly List<HexCoord> _claimedCoords = new();
        private readonly List<TileMotion> _motions = new();
        private HexWorld _world;
        private TerritoryExpansion _expansion;
        private FacilityPlacement _placement;
        private TerritoryMilestones _milestones;
        private bool _wasClaimable;
        private bool _isReadyPending;
        private bool _isWavePending;
        private float _time;
        private float _claimsEndTime;
        private float _nextSoundTime;
        private float _pitch = 1f;

        // HexMapView가 타일을 만들고 색을 정한 뒤에 알림을 받도록 HexMapView.Bind 다음에 부른다.
        public void Bind(HexWorld world, TerritoryExpansion expansion, FacilityPlacement placement, TerritoryMilestones milestones)
        {
            _world = world;
            _expansion = expansion;
            _placement = placement;
            _milestones = milestones;
            _wasClaimable = expansion.CanExpand;

            _world.TileClaimed += OnTileClaimed;
            _expansion.ClaimableTilesChanged += OnClaimableTilesChanged;
            _milestones.Reached += OnMilestoneReached;
        }

        // 색이 번지기 시작할 방향. 같은 프레임에 얻은 이웃보다 이미 색이 찬 이웃을 먼저 고른다.
        private Vector3 GetSpreadOrigin(HexCoord coord)
        {
            HexCoord source = coord;
            foreach (HexCoord neighbor in coord.Neighbors())
            {
                if (!_world.IsOwned(neighbor))
                {
                    continue;
                }

                source = neighbor;
                if (!_claimedCoords.Contains(neighbor))
                {
                    break;
                }
            }

            Vector3 toSource = HexLayout.ToWorld(source, _mapView.TileSize) - HexLayout.ToWorld(coord, _mapView.TileSize);
            return toSource * 0.5f;
        }

        // 링이 추가되기 전에 오지만 얻은 타일은 이미 지도에 있다.
        private void OnTileClaimed(HexCoord coord)
        {
            _mapView.GetTileView(coord).BeginSpread(_unclaimedMaterial, GetSpreadOrigin(coord));
            _claimedCoords.Add(coord);
        }

        // 타일을 얻고도 조건이 남아 강조 위치만 바뀐 경우는 빼고, 새로 조건을 채운 순간만 연출한다.
        private void OnClaimableTilesChanged()
        {
            bool isClaimable = _expansion.CanExpand;
            if (isClaimable && !_wasClaimable)
            {
                _isReadyPending = true;
            }

            _wasClaimable = isClaimable;
        }

        private void OnMilestoneReached(int tileCount)
        {
            _isWavePending = true;
        }

        private void AddHop(HexCoord coord, float height, float delaySeconds)
        {
            _motions.Add(new TileMotion(_mapView.GetTileView(coord), _time + delaySeconds, height, false));
        }

        // 많이 얻어도 정해진 시간 안에 모두 시작하도록 간격을 줄인다.
        private void StartClaims()
        {
            float step = _claimedCoords.Count > 1
                ? Mathf.Min(_claimStepSeconds, _maxClaimDelaySeconds / (_claimedCoords.Count - 1))
                : 0f;
            for (int i = 0; i < _claimedCoords.Count; i++)
            {
                _motions.Add(new TileMotion(_mapView.GetTileView(_claimedCoords[i]), _time + step * i, _claimHopHeight, true));
            }

            _claimsEndTime = _time + step * (_claimedCoords.Count - 1) + _spreadSeconds;
            _claimedCoords.Clear();
        }

        private void StartReadyHops()
        {
            _isReadyPending = false;

            // 자동 확장이 바로 얻었거나 배치 모드라 강조가 보이지 않으면 연출하지 않는다.
            if (_placement.SelectedKind.HasValue)
            {
                return;
            }

            foreach (HexCoord coord in _expansion.GetClaimableTiles())
            {
                AddHop(coord, _readyHopHeight, 0f);
            }
        }

        // 마지막 타일의 색이 번진 뒤 수도에서 바깥으로 퍼진다.
        private void StartWave()
        {
            _isWavePending = false;
            float startDelay = Mathf.Max(0f, _claimsEndTime - _time);
            foreach (HexCoord coord in _world.OwnedTiles)
            {
                AddHop(coord, _waveHopHeight, startDelay + coord.DistanceTo(HexCoord.Zero) * _waveStepSeconds);
            }
        }

        // 이어서 얻으면 음을 조금씩 올리고, 너무 가까운 소리는 건너뛴다.
        private void PlayClaimSound()
        {
            if (_time < _nextSoundTime)
            {
                return;
            }

            bool isContinuing = _time < _nextSoundTime + _minSoundIntervalSeconds;
            _pitch = isContinuing ? Mathf.Min(_pitch + _pitchStep, HighestPitch) : 1f;
            _nextSoundTime = _time + _minSoundIntervalSeconds;
            _audioSource.pitch = _pitch;
            _audioSource.PlayOneShot(_claimClip);
        }

        private void AdvanceMotions()
        {
            // 한 타일에 연출이 겹치면 가장 높은 쪽을 쓴다.
            foreach (TileMotion motion in _motions)
            {
                motion.Tile.Lift = 0f;
            }

            for (int i = _motions.Count - 1; i >= 0; i--)
            {
                TileMotion motion = _motions[i];
                float elapsed = _time - motion.StartTime;
                if (elapsed < 0f)
                {
                    continue;
                }

                if (motion.IsSpreading)
                {
                    if (!motion.HasStarted)
                    {
                        motion.HasStarted = true;
                        PlayClaimSound();
                    }

                    motion.Tile.SetSpreadProgress(Mathf.Clamp01(elapsed / _spreadSeconds));
                }

                float hopProgress = elapsed / _hopSeconds;
                if (hopProgress < 1f)
                {
                    motion.Tile.Lift = Mathf.Max(motion.Tile.Lift, Mathf.Sin(hopProgress * Mathf.PI) * motion.Height);
                }
                else if (elapsed >= _spreadSeconds)
                {
                    _motions.RemoveAt(i);
                }
            }
        }

        private void LateUpdate()
        {
            _time += Time.deltaTime;
            if (_claimedCoords.Count > 0)
            {
                StartClaims();
            }

            if (_isReadyPending)
            {
                StartReadyHops();
            }

            if (_isWavePending)
            {
                StartWave();
            }

            if (_motions.Count > 0)
            {
                AdvanceMotions();
            }
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_world != null)
            {
                _world.TileClaimed -= OnTileClaimed;
                _expansion.ClaimableTilesChanged -= OnClaimableTilesChanged;
                _milestones.Reached -= OnMilestoneReached;
            }
        }

        private sealed class TileMotion
        {
            public TileMotion(HexTileView tile, float startTime, float height, bool isSpreading)
            {
                Tile = tile;
                StartTime = startTime;
                Height = height;
                IsSpreading = isSpreading;
            }

            public HexTileView Tile { get; }
            public float StartTime { get; }
            public float Height { get; }
            public bool IsSpreading { get; }
            public bool HasStarted { get; set; }
        }
    }
}
