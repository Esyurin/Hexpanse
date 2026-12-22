namespace Hexpanse.Tests.EditMode.Network
{
    /// <summary>
    /// 확정 수치가 담긴 GET /tables 응답 (DesignData Spec 5.2). 게임이 쓰지 않는 키와 테이블도 들어 있다.
    /// </summary>
    internal static class TestDesignData
    {
        public const string ValidBody = @"{
            ""version"": 2,
            ""tables"": {
                ""constants"": [
                    { ""key"": ""expansion_population_base"", ""value"": 20 },
                    { ""key"": ""expansion_population_exponent"", ""value"": 1.9 },
                    { ""key"": ""income_per_population"", ""value"": 0.02 },
                    { ""key"": ""offline_max_hours"", ""value"": 8 },
                    { ""key"": ""population_per_click"", ""value"": 1 },
                    { ""key"": ""start_radius"", ""value"": 4 }
                ],
                ""facilities"": [ { ""id"": ""farm"", ""base_cost"": 100, ""cost_rate"": 1.5, ""effect_value"": 1, ""adj_value"": 0.25 } ],
                ""resource_levels"": [ { ""tier"": 1, ""level"": 1, ""cost"": 80, ""income"": 1 } ],
                ""resource_spawns"": [
                    { ""min_ring"": 1, ""max_ring"": 1, ""tier"": 1, ""chance"": 0.15, ""guaranteed"": 1 },
                    { ""min_ring"": 2, ""max_ring"": 3, ""tier"": 1, ""chance"": 0.15, ""guaranteed"": 0 },
                    { ""min_ring"": 3, ""max_ring"": 3, ""tier"": 2, ""chance"": 0.1, ""guaranteed"": 0 },
                    { ""min_ring"": 4, ""max_ring"": null, ""tier"": 1, ""chance"": 0.14, ""guaranteed"": 0 },
                    { ""min_ring"": 4, ""max_ring"": null, ""tier"": 2, ""chance"": 0.1, ""guaranteed"": 0 },
                    { ""min_ring"": 4, ""max_ring"": null, ""tier"": 3, ""chance"": 0.05, ""guaranteed"": 0 }
                ]
            }
        }";
    }
}
