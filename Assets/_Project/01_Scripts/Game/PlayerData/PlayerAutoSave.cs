using Cysharp.Threading.Tasks;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Network;
using UnityEngine;

namespace Hexpanse.Game.PlayerData
{
    /// <summary>
    /// 게임의 변화를 저장 규칙에 전하고, 저장에 실패한 동안 안내를 보여 준다 (PlayerData ADR-002).
    /// </summary>
    public sealed class PlayerAutoSave : MonoBehaviour
    {
        [SerializeField] private GameObject _failureNotice;

        private HexWorld _world;
        private NationEconomy _economy;
        private ResourceDevelopment _development;
        private NationCapital _capital;
        private NationFacilities _facilities;
        private FacilityPlacement _placement;
        private AutoExpansion _autoExpansion;
        private AutoDevelopment _autoDevelopment;
        private AutoConstruction _autoConstruction;
        private PlayerDataSaver _saver;

        private void OnAmountChanged(double amount)
        {
            _saver.MarkChanged();
        }

        private void OnMaterialsChanged()
        {
            _saver.MarkChanged();
        }

        // 타일을 얻거나 빼앗기거나 개발하거나, 시설을 놓거나 팔면 30초를 기다리지 않는다.
        private void OnTileProgressed(HexCoord coord)
        {
            _saver.RequestImmediateSave();
        }

        private void OnCapitalLevelChanged(int level)
        {
            _saver.RequestImmediateSave();
        }

        private void OnSettingChanged()
        {
            _saver.MarkChanged();
        }

        private void ShowFailure()
        {
            _failureNotice.SetActive(_saver.HasFailed);
        }

        public void Bind(
            HexWorld world, NationEconomy economy, ResourceDevelopment development, NationCapital capital, NationFacilities facilities,
            FacilityPlacement placement, AutoExpansion autoExpansion, AutoDevelopment autoDevelopment, AutoConstruction autoConstruction, PlayerDataSaver saver)
        {
            _world = world;
            _economy = economy;
            _development = development;
            _capital = capital;
            _facilities = facilities;
            _placement = placement;
            _autoExpansion = autoExpansion;
            _autoDevelopment = autoDevelopment;
            _autoConstruction = autoConstruction;
            _saver = saver;
            _economy.PopulationChanged += OnAmountChanged;
            _economy.MoneyChanged += OnAmountChanged;
            _economy.Materials.Changed += OnMaterialsChanged;
            _world.TileClaimed += OnTileProgressed;
            _world.TileLost += OnTileProgressed;
            _development.TileDeveloped += OnTileProgressed;
            _capital.LevelChanged += OnCapitalLevelChanged;
            _facilities.FacilityPlaced += OnTileProgressed;
            _facilities.FacilityRemoved += OnTileProgressed;
            _placement.AutoPlaceChanged += OnSettingChanged;
            _autoExpansion.EnabledChanged += OnSettingChanged;
            _autoDevelopment.EnabledChanged += OnSettingChanged;
            _autoConstruction.EnabledChanged += OnSettingChanged;
            _saver.FailureChanged += ShowFailure;
        }

        /// <inheritdoc cref="PlayerDataSaver.RequestImmediateSave"/>
        public void RequestImmediateSave()
        {
            // 로그인을 생략하면 연결되지 않아 저장하지 않는다 (PlayerData FR-011).
            _saver?.RequestImmediateSave();
        }

        /// <inheritdoc cref="PlayerDataSaver.SaveFinalAsync"/>
        public UniTask<bool> SaveFinalAsync()
        {
            return _saver == null ? UniTask.FromResult(true) : _saver.SaveFinalAsync();
        }

        /// <inheritdoc cref="PlayerDataSaver.ResetProgressAsync"/>
        public UniTask<bool> ResetProgressAsync()
        {
            return _saver == null ? UniTask.FromResult(true) : _saver.ResetProgressAsync();
        }

        // 수입을 반영하는 Update가 끝난 뒤에 저장해야 탭으로 돌아온 프레임에도 밀린 수입이 담긴다.
        private void LateUpdate()
        {
            // 로그인을 생략하면 연결되지 않아 저장하지 않는다 (PlayerData FR-011).
            _saver?.Tick();
        }

        private void OnDestroy()
        {
            if (_saver == null)
            {
                return;
            }

            _economy.PopulationChanged -= OnAmountChanged;
            _economy.MoneyChanged -= OnAmountChanged;
            _economy.Materials.Changed -= OnMaterialsChanged;
            _world.TileClaimed -= OnTileProgressed;
            _world.TileLost -= OnTileProgressed;
            _development.TileDeveloped -= OnTileProgressed;
            _capital.LevelChanged -= OnCapitalLevelChanged;
            _facilities.FacilityPlaced -= OnTileProgressed;
            _facilities.FacilityRemoved -= OnTileProgressed;
            _placement.AutoPlaceChanged -= OnSettingChanged;
            _autoExpansion.EnabledChanged -= OnSettingChanged;
            _autoDevelopment.EnabledChanged -= OnSettingChanged;
            _autoConstruction.EnabledChanged -= OnSettingChanged;
            _saver.FailureChanged -= ShowFailure;
            _saver.Stop();
        }
    }
}
