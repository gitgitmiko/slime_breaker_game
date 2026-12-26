using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SlimeBreaker
{
    /// <summary>
    /// Plan of a town: where its streets run and what stands along them. North (+z) is the exit, south the entrance. Buildings turn
    /// to the nearest street by themselves.
    /// </summary>
    public class TownLayout
    {
        public enum Piece { HouseA, HouseB, Landmark, Stall, Crates, Bench, Sign, Npc }

        public struct Spot
        {
            public Piece piece;
            public Vector3 position;
        }

        public readonly string name;
        public readonly List<Spot> spots = new List<Spot>();
        public readonly List<Vector3[]> streets = new List<Vector3[]>();

        const string Letters = "ABLSCHGN";

        /// <summary>
        /// <paramref name="streets"/>: polylines "x z, x z, ..." split by '/'. <paramref name="plan"/>: "letter x z" split by ',';
        /// A/B houses, L landmark, S stall, C crates, H bench, G signpost, N townsperson.
        /// </summary>
        TownLayout(string name, string streets, string plan)
        {
            this.name = name;
            foreach (var line in streets.Split('/'))
                this.streets.Add(Array.ConvertAll(line.Split(','), Point));
            foreach (var entry in plan.Split(','))
            {
                var text = entry.Trim();
                spots.Add(new Spot { piece = (Piece)Letters.IndexOf(text[0]), position = Point(text.Substring(1)) });
            }
        }

        static Vector3 Point(string text)
        {
            var parts = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return new Vector3(float.Parse(parts[0], CultureInfo.InvariantCulture), 0f, float.Parse(parts[1], CultureInfo.InvariantCulture));
        }

        /// <summary>Closest point on any street.</summary>
        public Vector3 NearestStreet(Vector3 from)
        {
            Vector3 best = Vector3.zero;
            float distance = float.MaxValue;
            foreach (var line in streets)
            {
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    Vector3 along = line[i + 1] - line[i];
                    float t = Mathf.Clamp01(Vector3.Dot(from - line[i], along) / Mathf.Max(0.001f, along.sqrMagnitude));
                    Vector3 point = line[i] + along * t;
                    if ((point - from).sqrMagnitude < distance)
                    {
                        distance = (point - from).sqrMagnitude;
                        best = point;
                    }
                }
            }
            return best;
        }

        /// <summary>Room a piece keeps clear of trees, grass and other props.</summary>
        public static float Radius(Piece piece) => piece switch
        {
            Piece.HouseA => 3f,
            Piece.HouseB => 3f,
            Piece.Landmark => 3f,
            Piece.Stall => 1.7f,
            Piece.Npc => 1.3f,
            _ => 1.1f
        };

        public static TownLayout For(Biome biome) => Plans[biome];

        static readonly Dictionary<Biome, TownLayout> Plans = new Dictionary<Biome, TownLayout>
        {
            // A round green with the stump hall in the middle.
            [Biome.Forest] = new TownLayout("Desa Jamur",
                "0 -19, 0 -6.5 / 0 6.5, 0 19 / 0 -6.5, 4.6 -4.6, 6.5 0, 4.6 4.6, 0 6.5, -4.6 4.6, -6.5 0, -4.6 -4.6, 0 -6.5",
                "L 0 0, A 6.8 -10.2, B -6.8 -10.2, B 11.6 -3.6, A -11.6 -3.6, A 11.2 4.6, B -11.2 4.6, B 6.4 10.8, A -6.4 10.8, S 4.4 -14.6, S -4.4 -14.8,"
                + "C 3.4 13.8, H -3.2 14.2, G 1.9 -8.8, N 2.2 -3.6, N 3.2 -12.4, N -8.2 0.6, N 7.6 1.4, N -3 8.6"),
            // One long bazaar street that opens on the oasis.
            [Biome.Desert] = new TownLayout("Kota Oasis",
                "0 -19, 0 19 / -15 7, -4 7, 0 5 / 0 -4, 14 -4",
                "A -5.8 -14.4, B 5.8 -14.4, S -3.6 -9.8, S 3.6 -9.8, S -3.6 -6.2, A -9.6 -8.6, B -6.4 -0.8, A 6.6 0.4, B 11.4 0.6, A 7.4 -8.4, B 13 -8.2,"
                + "L -8.6 11.4, A 6 8.6, B 5.8 14.4, C -3.4 -2.8, C 4.2 4.6, H -4.6 9.2, G 2 -16.6, N 1.9 -11.6, N -2 -7.9, N -4.6 6, N 9.4 -5.4, N 2 9.4"),
            // Cabins huddled in a half circle round the great fire.
            [Biome.Snow] = new TownLayout("Desa Perapian",
                "0 -19, 0 -1 / 0 9, 0 19 / -10 0, -7.6 5.4, 0 9, 7.6 5.4, 10 0, 6 -4, 0 -5, -6 -4, -10 0",
                "L 0 2.6, A -13.6 1.6, B 13.6 1.6, B -11 8.6, A 11 8.6, A -4.8 13, B 4.8 13, A -8.6 -9, B 8.6 -9, S -3.8 -9.6, S 3.8 -9.8, C 3.6 -14.4, H -4 5.6, H 4.2 5.4,"
                + "G -2 -15.6, N 1.8 -1.6, N 2 -8, N -7.4 1.8, N 7.6 2.2, N -1.9 10.8"),
            // Two crossing streets in square blocks, the conductor on the crossing.
            [Biome.Thunder] = new TownLayout("Kota Penangkal",
                "0 -19, 0 -2.5 / 0 2.5, 0 19 / -16 0, -2.5 0 / 2.5 0, 16 0 / 0 -2.5, 2.5 0, 0 2.5, -2.5 0, 0 -2.5",
                "L 0 0, A -5.4 -5, B 5.4 -5, A 5.4 5, B -5.4 5, B -11.4 -4.8, A 11.4 -4.8, B 11.4 4.8, A -11.4 4.8, A -5 -12.4, B 5 -12.4, A 5 12.4, B -5 12.4,"
                + "S -9 1.8, S 9 -1.8, C -2.4 -8.8, C 2.4 9, H 2.4 -15.4, G -1.9 -15.6, N -2.2 -3.4, N 8 1.4, N -8 -1.3, N -1.6 7.4, N 1.6 -10.8"),
            // Huts strewn along a winding boardwalk.
            [Biome.Swamp] = new TownLayout("Kampung Kuali",
                "0 -19, 3 -13, -2 -7, -5 -1, 0 5, 4 11, 0 19 / -5 -1, -13 1 / 0 5, 11 3",
                "L 3.6 -1.6, A 7.6 -13.2, B -4 -13.6, A -7.6 -6, B 3.8 -7.6, A -11 5.2, B -15.2 -3, A -4.4 9, B 9 8.4, A 14.4 -0.4, B 9.6 -4.6, B -3.8 14.4,"
                + "S -9.2 -2.6, S 5.6 6.2, C 0.8 -10.4, C -2 2.8, H 6.2 13.2, G 2 -16.8, N 0.4 -3.2, N 3.6 -10.8, N -7.2 1.4, N 7 1.8, N 0.6 8.6"),
            // A dark avenue that narrows toward the moon gate.
            [Biome.Shadow] = new TownLayout("Kota Gerbang Bulan",
                "-3 -19, -1.8 0, 0 6 / 3 -19, 1.8 0, 0 6 / 0 6, -5 10, -2.4 16, 0 19 / 0 6, 5 10, 2.4 16, 0 19",
                "L 0 11.4, B -7 -13.4, A 7 -13.4, A -6.2 -7.6, B 6.2 -7.6, B -5.6 -1.8, A 5.6 -1.8, A -6 4.2, B 6 4.2, A -10.4 9, B 10.4 9, B -12 -4.6, A 12 -4.6,"
                + "S 0 -13, S 0 -5.6, C 0 -9.4, H 0 -1.4, G -5 -17.2, N 0 7.8, N 1.5 -11, N -1.4 -3.4, N -4.4 7.4, N 4.2 0.8"),
            // Smithies on a square yard round the great anvil.
            [Biome.Volcano] = new TownLayout("Kota Tempa",
                "0 -19, 0 -6 / 0 6, 0 19 / -6 -6, 6 -6, 6 6, -6 6, -6 -6 / 6 0, 14 0 / -6 0, -14 0",
                "L 0 0, A -5 -10.4, B 5 -10.4, B -5 10.4, A 5 10.4, A -10.8 -4.4, B 10.8 -4.4, B -10.8 4.4, A 10.8 4.4, B -10.6 -10.4, B 10.6 10.4, S 3.4 -3, S -3.4 -3, S 3.4 3.4,"
                + "C -3.6 3.6, C 2.6 -14.8, H -2.6 14.6, G -1.9 -15, N 0 -3.8, N 5 0.4, N -4.8 1, N 2 7.6, N 1.9 -8"),
            // A lane that climbs past the windmill.
            [Biome.Storm] = new TownLayout("Desa Kincir",
                "0 -19, 4 -11, 7 -4, 3 3, -3 8, -2 14, 0 19 / 7 -4, 14 -2 / -3 8, -12 6",
                "L -4.6 0, A 8.6 -12.4, B -1.4 -11.4, A 11.6 -7.4, B 2 -4.6, B 11.8 2.2, A 7.6 6.4, B 2 11.4, A -7.8 11.4, B -13.2 9.6, A -11 1.6, B -6.6 -7.6,"
                + "S 5 -15.4, S 3.8 -8.6, C -0.8 4.2, C 9.8 -0.4, H -5.4 6, G 2.2 -16.8, N -1.6 -2.6, N 4.8 -12.6, N 5.6 1.6, N -4.6 9.4, N 9.4 -4.2"),
            // Six fronts on a hexagon, like the crystal between them.
            [Biome.Crystal] = new TownLayout("Kota Prisma",
                "0 -19, 0 -7 / 0 7, 0 19 / 0 -7, 6 -3.5, 6 3.5, 0 7, -6 3.5, -6 -3.5, 0 -7 / 6 3.5, 12 8 / -6 3.5, -12 8",
                "L 0 0, A 5.6 -9.6, B -5.6 -9.6, B 10.8 0, A -10.8 0, A 5.6 10, B -5.6 10, B 12.6 -6.6, A -12.6 -6.6, B 10.2 12.6, A -10.2 12.6, S 2.9 -14, S -2.9 -14.2,"
                + "C 8 -5.6, C -8.2 5.6, H 3.3 3.2, H -3.3 3.2, G 1.8 -10.4, N 0 -3.6, N 4 -0.4, N -4.2 -1, N 1.8 8.8, N -1.7 -11.8"),
            // The capital: a double avenue, the fountain square and the great houses beyond.
            [Biome.Royal] = new TownLayout("Ibu Kota Pangsit",
                "0 -19, 0 -9 / 0 -9, -4.4 -7, -4.8 -2, 0 1.4, 4.8 -2, 4.4 -7, 0 -9 / 0 1.4, 0 19 / -15 6, 15 6",
                "L 0 -3.8, A -5.6 -13.4, A 5.6 -13.4, B -9.4 -7.4, B 9.4 -7.4, A -9.4 -0.8, A 9.4 -0.8, B -14.6 1.4, B 14.6 1.4, A -5.4 10.4, A 5.4 10.4, B -11.4 10.4, B 11.4 10.4, B -4.4 15.8, B 4.4 15.8,"
                + "S -2.9 3.4, S 2.9 3.4, C -13 -4, H 2.6 8, H -2.6 8, G 1.9 -11.4, N 0 -7.2, N 3.4 -4.6, N -3.4 -4.2, N -7 5, N 7.2 7"),
        };
    }
}
