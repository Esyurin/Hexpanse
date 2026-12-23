using System.Collections.Generic;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 타일 뒤쪽에 서는 산의 메시를 만든다. UV0의 x는 면의 종류, y는 면의 밝기다. 번호가 같으면 모양도 같다.
    /// </summary>
    public static class MountainMesh
    {
        public const int VariantCount = 3;

        private const float Rock = 0f;
        private const float Snow = 1f;
        private const float Grass = 2f;
        private const int PeakSideCount = 8;
        private const int StoneSideCount = 5;
        private const int TuftBladeCount = 4;

        // 눈이 덮이기 시작하는 높이. 산이 낮으면 눈이 없다.
        private const float SnowHeight = 0.24f;

        // 아이콘이 가운데에 서므로 봉우리는 뒤쪽 가장자리에 둔다. x, z는 중심에서의 위치, y는 높이, w는 밑면 반지름이다.
        private static readonly Vector4[][] s_peaks =
        {
            new Vector4[] { new(-0.08f, 0.66f, 0.5f, 0.38f), new(-0.5f, 0.4f, 0.32f, 0.27f), new(0.4f, 0.48f, 0.38f, 0.32f) },
            new Vector4[] { new(0.14f, 0.7f, 0.5f, 0.38f), new(0.54f, 0.36f, 0.3f, 0.26f), new(-0.32f, 0.52f, 0.42f, 0.34f) },
            new Vector4[] { new(-0.26f, 0.6f, 0.46f, 0.36f), new(0.22f, 0.58f, 0.48f, 0.34f), new(0.57f, 0.28f, 0.32f, 0.22f) },
        };

        // 산기슭의 돌과 풀. 아이콘을 가리지 않는 양옆에만 둔다. x, z는 위치, y는 크기다.
        private static readonly Vector3[] s_stones = { new(-0.62f, 0.09f, 0.04f), new(0.64f, 0.07f, 0.02f), new(0.52f, 0.05f, -0.1f) };
        private static readonly Vector3[] s_tufts = { new(-0.5f, 0.12f, -0.08f), new(0.66f, 0.11f, -0.16f), new(-0.68f, 0.1f, -0.18f) };

        public static Mesh Create(int variant, float tileSize, float tileHeight)
        {
            var random = new System.Random(variant + 1);
            var vertices = new List<Vector3>();
            var faces = new List<Vector2>();
            foreach (Vector4 peak in s_peaks[variant])
            {
                AddPeak(vertices, faces, random, peak);
            }

            float mirror = variant == 1 ? -1f : 1f;
            foreach (Vector3 stone in s_stones)
            {
                AddStone(vertices, faces, random, new Vector3(stone.x * mirror, 0f, stone.z), stone.y);
            }

            foreach (Vector3 tuft in s_tufts)
            {
                AddTuft(vertices, faces, random, new Vector3(tuft.x * mirror, 0f, tuft.z), tuft.y);
            }

            for (int i = 0; i < vertices.Count; i++)
            {
                vertices[i] = vertices[i] * tileSize + Vector3.up * tileHeight;
            }

            var mesh = new Mesh { name = $"Mountain {variant}" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, faces);
            mesh.SetTriangles(HexPrismMesh.GetSequentialTriangles(vertices.Count), 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // 밑면, 허리, 눈 경계를 조금씩 흔들어 능선을 만든다. 허리는 하나 걸러 넣고 빼서 골짜기를 판다.
        private static void AddPeak(List<Vector3> vertices, List<Vector2> faces, System.Random random, Vector4 peak)
        {
            var center = new Vector3(peak.x, 0f, peak.y);
            float height = peak.z * 1.12f;
            float radius = peak.w;
            Vector3 top = center + new Vector3(Range(random, -0.12f, 0.12f) * radius, height, Range(random, -0.1f, 0.1f) * radius);
            var bottom = new Vector3[PeakSideCount];
            var waist = new Vector3[PeakSideCount];
            var snow = new Vector3[PeakSideCount];
            for (int i = 0; i < PeakSideCount; i++)
            {
                bool isRidge = i % 2 == 0;
                float angle = i + Range(random, -0.2f, 0.2f);
                bottom[i] = center + GetRim(angle, PeakSideCount, radius * (isRidge ? 1f : 0.86f));
                waist[i] = center + GetRim(angle, PeakSideCount, radius * (isRidge ? 0.62f : 0.4f) * Range(random, 0.9f, 1.1f))
                    + Vector3.up * (height * Range(random, 0.36f, 0.48f));
                float snowStart = Mathf.InverseLerp(waist[i].y, top.y, SnowHeight + (isRidge ? 0.05f : -0.03f) + Range(random, -0.02f, 0.02f));
                snow[i] = Vector3.Lerp(waist[i], top, Mathf.Clamp(snowStart, 0.08f, 0.9f));
            }

            for (int i = 0; i < PeakSideCount; i++)
            {
                int next = (i + 1) % PeakSideCount;
                AddFace(vertices, faces, random, Rock, bottom[i], bottom[next], waist[next]);
                AddFace(vertices, faces, random, Rock, bottom[i], waist[next], waist[i]);
                AddFace(vertices, faces, random, Rock, waist[i], waist[next], snow[next]);
                AddFace(vertices, faces, random, Rock, waist[i], snow[next], snow[i]);
                AddFace(vertices, faces, random, Snow, snow[i], snow[next], top);
            }
        }

        private static void AddStone(List<Vector3> vertices, List<Vector2> faces, System.Random random, Vector3 center, float radius)
        {
            Vector3 top = center + new Vector3(Range(random, -0.3f, 0.3f), 0.95f, Range(random, -0.3f, 0.3f)) * radius;
            for (int i = 0; i < StoneSideCount; i++)
            {
                Vector3 from = center + GetRim(i, StoneSideCount, radius);
                Vector3 to = center + GetRim(i + 1, StoneSideCount, radius);
                Vector3 upperFrom = center + GetRim(i, StoneSideCount, radius * 0.75f) + Vector3.up * (radius * 0.65f);
                Vector3 upperTo = center + GetRim(i + 1, StoneSideCount, radius * 0.75f) + Vector3.up * (radius * 0.65f);
                AddFace(vertices, faces, random, Rock, from, to, upperTo);
                AddFace(vertices, faces, random, Rock, from, upperTo, upperFrom);
                AddFace(vertices, faces, random, Rock, upperFrom, upperTo, top);
            }
        }

        private static void AddTuft(List<Vector3> vertices, List<Vector2> faces, System.Random random, Vector3 center, float height)
        {
            for (int i = 0; i < TuftBladeCount; i++)
            {
                Vector3 lean = GetRim(i + Range(random, -0.3f, 0.3f), TuftBladeCount, height * 0.55f);
                Vector3 root = center + lean * 0.25f;
                Vector3 tip = center + lean + Vector3.up * (height * Range(random, 0.8f, 1.1f));
                float width = height * 0.17f;
                for (int side = 0; side < 3; side++)
                {
                    AddFace(vertices, faces, random, Grass, root + GetRim(side, 3, width), root + GetRim(side + 1, 3, width), tip);
                }
            }
        }

        private static void AddFace(List<Vector3> vertices, List<Vector2> faces, System.Random random, float kind, Vector3 a, Vector3 b, Vector3 c)
        {
            HexPrismMesh.AddTriangle(vertices, a, b, c);
            float shade = kind == Snow ? Range(random, 0.95f, 1f) : Range(random, 0.86f, 1.1f);
            for (int i = 0; i < 3; i++)
            {
                faces.Add(new Vector2(kind, shade));
            }
        }

        // index가 커지면 위에서 볼 때 시계 방향으로 돈다.
        private static Vector3 GetRim(float index, int count, float radius)
        {
            float angle = -2f * Mathf.PI * index / count;
            return new Vector3(radius * Mathf.Cos(angle), 0f, radius * Mathf.Sin(angle));
        }

        private static float Range(System.Random random, float min, float max)
        {
            return Mathf.Lerp(min, max, (float)random.NextDouble());
        }
    }
}
