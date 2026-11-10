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
        public FireType currentFireType { get; set; } = new SolidFuelFire();
        public Building(List<Floor> tempFloors, int? seed = null)
        {
            if (tempFloors == null) throw new ArgumentNullException(nameof(tempFloors));
            if (tempFloors.Count == 0) throw new ArgumentException("How can a building have 0 floors bud", nameof(tempFloors));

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
            foreach(Floor floor in floors) //internal spread within each floor
            {
                floor.Step(currentFireType);
            }

            List<(int floorNumber, int x, int y)> stairwellsToIgnite = new List<(int floorNumber, int x, int y)>();

            for (int floorNumber = 0; floorNumber < floors.Count; floorNumber++)
            {
                Floor currentFloor = floors[floorNumber];

                for (int y = 0; y < currentFloor.Height; y++)
                {
                    for (int x = 0; x < currentFloor.Width; x++)
                    {
                        Cell currentCell = currentFloor.GetCell(x, y);

                        if (currentCell.Element is Stairwell && currentCell.State == CellState.Burning)
                        {
                            if (floorNumber + 1 < floors.Count) // looking at the floor above
                            {
                                Cell stairwellAbove = floors[floorNumber + 1].GetCell(x, y);

                                if (stairwellAbove.Element is Stairwell && stairwellAbove.State == CellState.Unburned)
                                {
                                    double spreadUpChance = stairwellAbove.Element.Flammability * 2 * currentFireType.SpreadMultiplier;
                                    spreadUpChance = Math.Clamp(spreadUpChance, 0, 1);
                                    if (verticalSpreadRandom.NextDouble() < spreadUpChance)
                                    {
                                        stairwellsToIgnite.Add((floorNumber + 1, x, y));
                                    }
                                }
                            }

                            if (floorNumber - 1 >= 0)
                            {
                                Cell stairwellBelow = floors[floorNumber - 1].GetCell(x, y);

                                if (stairwellBelow.Element is Stairwell && stairwellBelow.State == CellState.Unburned)
                                {
                                    double spreadDownChance = stairwellBelow.Element.Flammability * 0.7 * currentFireType.SpreadMultiplier;
                                    spreadDownChance = Math.Clamp(spreadDownChance, 0, 1);
                                    if (verticalSpreadRandom.NextDouble() < spreadDownChance)
                                    {
                                        stairwellsToIgnite.Add((floorNumber - 1, x, y));
                                    }
                                }
                            }
                        }
                    }
                }
            }
            foreach((int floorNumber, int x, int y) position in stairwellsToIgnite)
            {
                floors[position.floorNumber].Ignite(position.x, position.y);
            }
        }
    }
}
