using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public static class EvacuationPathFinder
    {
        public static List<(int floorNumber, int x, int y)> PathFinding(Building building, int startFloorNumber, int startX, int startY)
        {
            OwnHashtable<(int floorNumber, int x, int y), double> distances = new OwnHashtable<(int floorNumber, int x, int y), double>();
            OwnHashtable<(int floorNumber, int x, int y), (int floorNumber, int x, int y)> previous = new OwnHashtable<(int floorNumber, int x, int y), (int floorNumber, int x, int y)>();
            OwnHashset<(int floorNumber, int x, int y)> visited = new OwnHashset<(int floorNumber, int x, int y)>();
            OwnPriorityQueue<(int floorNumber, int x, int y), double> cellsToExplore = new OwnPriorityQueue<(int floorNumber, int x, int y), double>();

            for (int floorNumber = 0; floorNumber < building.FloorCount; floorNumber++)
            {
                Floor floor = building.GetFloor(floorNumber);
                for (int y = 0; y < floor.Height; y++)
                {
                    for (int x = 0; x < floor.Width; x++)
                    {
                        Cell cell = floor.GetCell(x, y);

                        if (cell.Element.canBePassedThrough) distances[(floorNumber, x, y)] = double.PositiveInfinity;
                    }
                }
            }

            Floor startFloor = building.GetFloor(startFloorNumber);
            Cell startCell = startFloor.GetCell(startX, startY);

            if (!startCell.Element.canBePassedThrough)
            {
                return new List<(int floorNumber, int x, int y)>();
            }

            (int floorNumber, int x, int y) start = (startFloorNumber, startX, startY);
            distances[start] = 0;
            cellsToExplore.Enqueue(start, 0);

            //mr dijkstras loop here
            while (cellsToExplore.Count > 0)
            {
                (int floorNumber,int x, int y) currentCellPosition = cellsToExplore.Dequeue();
                Floor currentFloor = building.GetFloor(currentCellPosition.floorNumber);
                Cell currentCell = currentFloor.GetCell(currentCellPosition.x, currentCellPosition.y);

                if (visited.Contains(currentCellPosition))
                {
                    continue;
                }
                visited.Add(currentCellPosition);

                if (currentCell.Element is Exit)
                {
                    return BuildPath(previous, start, currentCellPosition);
                }

                foreach (var neighbourPosition in GetMovementNeighbours(building, currentCellPosition))
                {
                    Floor neighbourFloor = building.GetFloor(neighbourPosition.floorNumber);
                    Cell neighbourCell = neighbourFloor.GetCell(neighbourPosition.x, neighbourPosition.y);

                    if (visited.Contains(neighbourPosition))
                    {
                        continue;
                    }
                    if (!distances.ContainsKey(neighbourPosition))
                    {
                        continue;
                    }

                    //double movementCost = Cost(neighbourCell);
                    //double newDistance = distances[currentCellPosition] + movementCost;
                    bool isDiagonal = (neighbourPosition.x != currentCellPosition.x) && (neighbourPosition.y != currentCellPosition.y);
                    double lengthOfStep = 1;
                    if (neighbourPosition.floorNumber == currentCellPosition.floorNumber)
                    {
                        if (isDiagonal) lengthOfStep = Math.Sqrt(2);
                    }
                    else
                    {
                        lengthOfStep = 2;
                    }

                    double newDistance = distances[currentCellPosition] + Cost(neighbourCell) * lengthOfStep;

                    if (newDistance < distances[neighbourPosition])
                    {
                        distances[neighbourPosition] = newDistance;
                        previous[neighbourPosition] = currentCellPosition;
                        cellsToExplore.Enqueue(neighbourPosition, newDistance);
                    }
                }
            }
            return new List<(int floorNumber, int x, int y)>();
        }

        private static double Cost(Cell cell)
        {
            if (cell.State == CellState.BurnedOut)
            {
                return cell.Temperature;
            }
            if (cell.State == CellState.Burning)
            {
                return 1500;
            }
            if (cell.State == CellState.Unburned)
            {
                if (cell.Temperature <= 25) return 1;
                else return cell.Temperature;
            }
            return 1;
        }

        private static List<(int floorNumber, int x, int y)> GetMovementNeighbours(Building building, (int floorNumber, int x, int y) node)
        {
            List<(int floorNumber, int x, int y)> neighbours = new List<(int floorNumber, int x, int y)>();
            Floor floor = building.GetFloor(node.floorNumber);
            foreach (var neighbour in floor.GetNeighbours(node.x, node.y, true))
            {
                Cell neighbourCell = floor.GetCell(neighbour.x, neighbour.y);
                if (neighbourCell.Element.canBePassedThrough)
                {
                    neighbours.Add((node.floorNumber, neighbour.x, neighbour.y));
                }
            }

            Cell currentCell = floor.GetCell(node.x, node.y);

            if (currentCell.Element is Stairwell)
            {
                int floorAbove = node.floorNumber + 1;
                if (floorAbove < building.FloorCount)
                {
                    Cell cellAbove = building.GetFloor(floorAbove).GetCell(node.x, node.y);
                    if (cellAbove.Element is Stairwell)
                    {
                        neighbours.Add((floorAbove, node.x, node.y));
                    }
                }

                int floorBelow = node.floorNumber - 1;
                if (floorBelow >= 0)
                {
                    Cell cellBelow = building.GetFloor(floorBelow).GetCell(node.x, node.y);
                    if (cellBelow.Element is Stairwell)
                    {
                        neighbours.Add((floorBelow, node.x, node.y));
                    }
                }
            }
            return neighbours;
        }

        private static List<(int floorNumber, int x, int y)> BuildPath(OwnHashtable<(int floorNumber, int x, int y), (int floorNumber, int x, int y)> previous, (int floorNumber, int x, int y) start, (int floorNumber,int x, int y) end)
        {
            List<(int floorNumber, int x, int y)> pathToExit = new List<(int floorNumber, int x, int y)>();
            (int floorNumber, int x, int y) currentPosition = end;
            pathToExit.Add(currentPosition);

            while (currentPosition != start)
            {
                currentPosition = previous[currentPosition];
                pathToExit.Add(currentPosition);
            }
            pathToExit.Reverse();
            return pathToExit;
        }
    }
}
