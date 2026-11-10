using System;
using System.Collections.Generic;
using System.Text;
using System.IO;

namespace FireSimulator.Core
{
    public static class FloorPlanLoader
    {
        public static Floor LoadFloor(string path, int? seed = null)
        {
            string[] lines = File.ReadAllLines(path);

            if (lines.Length == 0)
            {
                throw new InvalidDataException("The layout file is empty");
            }

            int height = lines.Length;
            int width = lines[0].Length;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Length != width)
                {
                    throw new InvalidDataException($"Row number {i + 1} is {lines[i].Length} long instead of {width}");
                }
            }

            Floor floor = new Floor(width, height, 0.4, seed);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    char symbol = lines[y][x];

                    BuildingElement element = ElementMaker.CreateElement(symbol);

                    floor.SetElement(x, y, element);
                }
            }
            return floor;
        }

        public static Building LoadBuilding(string folderPath, int? seed = null)
        {
            List<Floor> floors = new List<Floor>();
            int floorNumber = 0;

            while (true)
            {
                string path = Path.Combine(folderPath, $"Floor{floorNumber}.txt");

                if (!File.Exists(path))
                {
                    break;
                }

                int? floorSeed = null;
                if (seed.HasValue)
                {
                    floorSeed = seed.Value + floorNumber;
                }

                Floor floor = LoadFloor(path, floorSeed);
                floors.Add(floor);
                floorNumber++;
            }

            if (floors.Count == 0) throw new InvalidOperationException($"No floor plans are in the folder: {folderPath}");

            return new Building(floors, seed);
        }
    }
}
