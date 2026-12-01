using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class Building
    {
        private readonly List<Floor> floors;
        private readonly Random verticalSpreadRandom;

        public int FloorCount { get { return floors.Count; } }
        public int SecondsPerStep = 30;
        public int StepNumber { get; private set; }
        public FireType currentFireType { get; set; } = new SolidCombustibleFire();
        public Building(List<Floor> tempFloors, int? seed = null)
        {
            if (tempFloors == null) throw new ArgumentNullException(nameof(tempFloors));
            if (tempFloors.Count == 0) throw new ArgumentException("How can a building have 0 floors", nameof(tempFloors));

            int expectedWidth = tempFloors[0].Width;
            int expectedHeight = tempFloors[0].Height;

            for (int floorNum = 1; floorNum < tempFloors.Count; floorNum++)//start at 1 cus silly to compare 0th floor with itself
            {
                if (tempFloors[floorNum].Width != expectedWidth || tempFloors[floorNum].Height != expectedHeight) throw new ArgumentException("All the floors must be the same dimension", nameof(tempFloors));
            }

            floors = tempFloors;

            if (seed.HasValue) verticalSpreadRandom = new Random(seed.Value);
            else verticalSpreadRandom = new Random();
        }

        public Floor GetFloor(int floorNumber)
        {
            if (floorNumber < 0 || floorNumber >= floors.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(floorNumber));
            }
            return floors[floorNumber];
        }

        public void Step()
        {
            foreach (Floor floor in floors) //internal spread within each floor
            {
                floor.Step(currentFireType);
            }

            double heatTransferRate = 0.085;
            double upwardRate = heatTransferRate * 2.0;
            double downwardRate = heatTransferRate * 1.5;

            List<(Cell landing, double heat)> heatToAdd = new List<(Cell landing, double heat)>();

            for (int floorNumber = 0; floorNumber < FloorCount; floorNumber++)
            {
                Floor floor = GetFloor(floorNumber);
                for (int y = 0; y < floor.Height; y++)
                {
                    for (int x = 0; x < floor.Width; x++)
                    {
                        Cell source = floor.GetCell(x, y);

                        if (source.Element is not Stairwell || source.State != CellState.Burning)
                        {
                            continue;
                        }
                        if (floorNumber + 1 < FloorCount)
                        {
                            Cell above = GetFloor(floorNumber + 1).GetCell(x, y);

                            if (above.Element is Stairwell && above.State != CellState.Burning)
                            {
                                double heat = upwardRate * (source.Temperature - above.Temperature);
                                heatToAdd.Add((above, heat));
                            }
                        }
                        if (floorNumber > 0)
                        {
                            Cell below = GetFloor(floorNumber - 1).GetCell(x, y);

                            if (below.Element is Stairwell && below.State != CellState.Burning)
                            {
                                double heat = downwardRate * (source.Temperature - below.Temperature);
                                heatToAdd.Add((below, heat));
                            }
                        }
                    }
                }
            }
            foreach (var (landing, heat) in heatToAdd)
            {
                landing.AddHeat(heat);
            }

            StepNumber++;
            foreach(Floor floor in floors)
            {
                floor.CheckFlashover(StepNumber);
            }
        }
    }
}
