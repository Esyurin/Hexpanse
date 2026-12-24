using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Achievements;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Festivals;
using Hexpanse.Domain.Map;
using Hexpanse.Domain.Rivals;
using Newtonsoft.Json;

namespace Hexpanse.Network
{
    /// <summary>
    /// 서버의 저장 형식과 저장 데이터를 서로 바꾼다 (PlayerData Spec 5.2).
    /// </summary>
    public static class PlayerDataSerializer
    {
        private const int CurrentSaveVersion = 1;

        private static MaterialAmount[] ReadMaterials(PlayerDataDto data)
        {
            return new[]
            {
                new MaterialAmount(MaterialKind.Wheat, data.Wheat ?? 0d),
                new MaterialAmount(MaterialKind.Iron, data.Iron ?? 0d),
                new MaterialAmount(MaterialKind.Wood, data.Wood ?? 0d),
                new MaterialAmount(MaterialKind.Stone, data.Stone ?? 0d),
                new MaterialAmount(MaterialKind.Fish, data.Fish ?? 0d),
                new MaterialAmount(MaterialKind.Leather, data.Leather ?? 0d),
                new MaterialAmount(MaterialKind.Tools, data.Tools ?? 0d),
                new MaterialAmount(MaterialKind.Knowledge, data.Knowledge ?? 0d),
            };
        }

        private static TileCoordDto ToDto(HexCoord coord)
        {
            return new TileCoordDto { Q = coord.Q, R = coord.R };
        }

        // 필수 표시는 목록의 원소가 null인지까지 검사하지 않는다.
        private static bool TryReadCoords(List<TileCoordDto> tiles, out List<HexCoord> coords)
        {
            coords = new List<HexCoord>(tiles.Count);
            foreach (TileCoordDto tile in tiles)
            {
                if (tile == null)
                {
                    return false;
                }

                coords.Add(new HexCoord(tile.Q, tile.R));
            }

            return true;
        }

        private static FestivalRecord ReadFestival(FestivalDto festival)
        {
            return festival == null ? default : new FestivalRecord(festival.Count, festival.RemainingSeconds);
        }

        private static FestivalDto ToDto(FestivalRecord festival)
        {
            return festival.HeldCount == 0 ? null : new FestivalDto { Count = festival.HeldCount, RemainingSeconds = festival.RemainingSeconds };
        }

        // 업적은 게임을 이어 가는 데 필요하지 않으므로 모르는 업적은 건너뛴다.
        private static List<AchievementRecord> ReadAchievements(List<AchievementDto> achievements)
        {
            var records = new List<AchievementRecord>();
            foreach (AchievementDto achievement in achievements ?? new List<AchievementDto>())
            {
                if (achievement != null && AchievementIds.TryGetKind(achievement.Id, out AchievementKind kind))
                {
                    records.Add(new AchievementRecord(kind, achievement.Value));
                }
            }

            return records;
        }

        private static List<AchievementDto> ToDtos(IReadOnlyList<AchievementRecord> achievements)
        {
            return achievements.Count == 0
                ? null
                : achievements.Select(record => new AchievementDto { Id = AchievementIds.IdByKind[record.Kind], Value = record.Value }).ToList();
        }

        /// <summary>GET /player 응답을 읽는다. 읽을 수 없으면 예외 없이 false를 돌려준다.</summary>
        public static bool TryRead(string responseBody, out PlayerSaveData saveData, out int offlineSeconds)
        {
            saveData = null;
            offlineSeconds = 0;
            PlayerResponseDto response;
            try
            {
                response = JsonConvert.DeserializeObject<PlayerResponseDto>(responseBody);
            }
            catch (JsonException)
            {
                return false;
            }

            PlayerDataDto data = response?.Data;
            if (data == null || data.SaveVersion != CurrentSaveVersion)
            {
                return false;
            }

            if (!TryReadCoords(data.OwnedTiles, out List<HexCoord> ownedTiles))
            {
                return false;
            }

            var developedTiles = new List<DevelopedTile>(data.Resources.Count);
            foreach (DevelopedTileDto tile in data.Resources)
            {
                if (tile == null)
                {
                    return false;
                }

                developedTiles.Add(new DevelopedTile(new HexCoord(tile.Q, tile.R), tile.Level));
            }

            var placedFacilities = new List<PlacedFacility>(data.Facilities.Count);
            foreach (PlacedFacilityDto facility in data.Facilities)
            {
                if (facility == null || !FacilityIds.TryGetKind(facility.Type, out FacilityKind kind))
                {
                    return false;
                }

                placedFacilities.Add(new PlacedFacility(new HexCoord(facility.Q, facility.R), kind));
            }

            var influencedTiles = new List<TileInfluence>();
            foreach (TileInfluenceDto tile in data.Influence ?? new List<TileInfluenceDto>())
            {
                if (tile == null)
                {
                    return false;
                }

                influencedTiles.Add(new TileInfluence(new HexCoord(tile.Q, tile.R), tile.Progress, tile.HoldSeconds));
            }

            var rivals = new List<RivalTerritory>();
            foreach (RivalTerritoryDto rival in data.Rivals ?? new List<RivalTerritoryDto>())
            {
                if (rival == null || !TryReadCoords(rival.Tiles, out List<HexCoord> tiles))
                {
                    return false;
                }

                rivals.Add(new RivalTerritory(new HexCoord(rival.Capital.Q, rival.Capital.R), tiles));
            }

            if (!TryReadCoords(data.Rebels ?? new List<TileCoordDto>(), out List<HexCoord> rebelTiles))
            {
                return false;
            }

            saveData = new PlayerSaveData(
                data.Map.Seed, data.Map.Radius, ownedTiles, data.Population, data.Money, ReadMaterials(data), data.CapitalLevel, developedTiles, placedFacilities,
                influencedTiles, rivals, rebelTiles, ReadFestival(data.Festival), ReadAchievements(data.Achievements),
                data.Settings.AutoPlace, data.Settings.AutoExpand, data.Settings.AutoDevelop, data.Settings.AutoConstruct);
            offlineSeconds = response.OfflineSeconds;
            return true;
        }

        /// <summary>POST /player로 보낼 저장 형식을 만든다.</summary>
        public static string Write(PlayerSaveData saveData)
        {
            var resources = new List<DevelopedTileDto>(saveData.DevelopedTiles.Count);
            foreach (DevelopedTile tile in saveData.DevelopedTiles)
            {
                resources.Add(new DevelopedTileDto { Q = tile.Coord.Q, R = tile.Coord.R, Level = tile.Level });
            }

            var facilities = new List<PlacedFacilityDto>(saveData.PlacedFacilities.Count);
            foreach (PlacedFacility facility in saveData.PlacedFacilities)
            {
                facilities.Add(new PlacedFacilityDto { Type = FacilityIds.GetId(facility.Kind), Q = facility.Coord.Q, R = facility.Coord.R });
            }

            var influence = new List<TileInfluenceDto>(saveData.InfluencedTiles.Count);
            foreach (TileInfluence tile in saveData.InfluencedTiles)
            {
                influence.Add(new TileInfluenceDto { Q = tile.Coord.Q, R = tile.Coord.R, Progress = tile.Progress, HoldSeconds = tile.HoldSeconds });
            }

            return JsonConvert.SerializeObject(new PlayerDataDto
            {
                SaveVersion = CurrentSaveVersion,
                Population = saveData.Population,
                Money = saveData.Money,
                CapitalLevel = saveData.CapitalLevel,
                Wheat = saveData.GetMaterial(MaterialKind.Wheat),
                Iron = saveData.GetMaterial(MaterialKind.Iron),
                Wood = saveData.GetMaterial(MaterialKind.Wood),
                Stone = saveData.GetMaterial(MaterialKind.Stone),
                Fish = saveData.GetMaterial(MaterialKind.Fish),
                Leather = saveData.GetMaterial(MaterialKind.Leather),
                Tools = saveData.GetMaterial(MaterialKind.Tools),
                Knowledge = saveData.GetMaterial(MaterialKind.Knowledge),
                Map = new PlayerMapDto { Seed = saveData.Seed, Radius = saveData.Radius },
                OwnedTiles = saveData.OwnedTiles.Select(ToDto).ToList(),
                Resources = resources,
                Facilities = facilities,
                Influence = influence,
                Rivals = saveData.Rivals
                    .Select(rival => new RivalTerritoryDto { Capital = ToDto(rival.Capital), Tiles = rival.Tiles.Select(ToDto).ToList() })
                    .ToList(),
                Rebels = saveData.RebelTiles.Count == 0 ? null : saveData.RebelTiles.Select(ToDto).ToList(),
                Festival = ToDto(saveData.Festival),
                Achievements = ToDtos(saveData.Achievements),
                Settings = new PlayerSettingsDto
                {
                    AutoExpand = saveData.IsAutoExpandEnabled,
                    AutoPlace = saveData.IsAutoPlaceEnabled,
                    AutoDevelop = saveData.IsAutoDevelopEnabled,
                    AutoConstruct = saveData.IsAutoConstructEnabled,
                },
            });
        }
    }
}
