using System.Collections.Generic;
using Hexpanse.Domain.Map;
using Newtonsoft.Json;

namespace Hexpanse.Network
{
    /// <summary>
    /// 서버의 저장 형식과 저장 데이터를 서로 바꾼다 (PlayerData Spec 5.2).
    /// </summary>
    public static class PlayerDataSerializer
    {
        private const int CurrentSaveVersion = 1;

        /// <summary>GET /player 응답을 읽는다. 읽을 수 없으면 예외 없이 false를 돌려준다.</summary>
        public static bool TryRead(string responseBody, out PlayerSaveData saveData)
        {
            saveData = null;
            PlayerDataDto data;
            try
            {
                data = JsonConvert.DeserializeObject<PlayerResponseDto>(responseBody)?.Data;
            }
            catch (JsonException)
            {
                return false;
            }

            if (data == null || data.SaveVersion != CurrentSaveVersion)
            {
                return false;
            }

            var ownedTiles = new List<HexCoord>(data.OwnedTiles.Count);
            foreach (TileCoordDto tile in data.OwnedTiles)
            {
                if (tile == null)
                {
                    return false;
                }

                ownedTiles.Add(new HexCoord(tile.Q, tile.R));
            }

            saveData = new PlayerSaveData(data.Map.Seed, data.Map.Radius, ownedTiles, data.Population, data.Money);
            return true;
        }

        /// <summary>POST /player로 보낼 저장 형식을 만든다.</summary>
        public static string Write(PlayerSaveData saveData)
        {
            var ownedTiles = new List<TileCoordDto>(saveData.OwnedTiles.Count);
            foreach (HexCoord coord in saveData.OwnedTiles)
            {
                ownedTiles.Add(new TileCoordDto { Q = coord.Q, R = coord.R });
            }

            return JsonConvert.SerializeObject(new PlayerDataDto
            {
                SaveVersion = CurrentSaveVersion,
                Population = saveData.Population,
                Money = saveData.Money,
                Map = new PlayerMapDto { Seed = saveData.Seed, Radius = saveData.Radius },
                OwnedTiles = ownedTiles,
            });
        }
    }
}
