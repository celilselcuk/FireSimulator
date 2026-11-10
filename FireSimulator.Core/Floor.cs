using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class Floor
    {
        public int Width { get; }
        public int Height { get; }

        private readonly Cell[,] _cells;

        private readonly Random _rand;

        public Floor(int width, int height, double flammability, int? seed = null)
        {
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "Width must be a positive integer");
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height), "Height must be a positive integer");
            }

            Width = width;
            Height = height;

            _cells = new Cell[width, height];
            if (seed != null)
            {
                _rand = new Random(seed.Value);

            }
            else
            {
                _rand = new Random();
            }

            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    _cells[x, y] = new Cell(new OpenFloor(flammability));
                }
            }
        }
        
        private bool IsInGrid(int x, int y)
        {
            return (x >= 0 && x < Width && y >= 0 && y < Height);
        }

        public Cell GetCell(int x, int y)
        {
            if (!IsInGrid(x, y))
            {
                throw new ArgumentOutOfRangeException(nameof(x), "Cell coordinates are out of bounds");
            }

            return _cells[x, y];
        }

        public void SetElement(int x, int y, BuildingElement element)
        {
            Cell cell = GetCell(x, y);
            if (cell.State != CellState.Unburned)
            {
                throw new InvalidOperationException("Cant change the element of cell thats started burning");
            }
            _cells[x,y] = new Cell(element);
        }


        public void Ignite(int x, int y)
        {
            GetCell(x, y).Ignite();
        }

        public void UpdateHeat()
        {
            double heatTransferRate = 0.085;
            double coolingRate = 0.15;
            double[,] heatDeltas = new double[Width, Height];

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    Cell source = GetCell(x, y);
                    if (source.State != CellState.Burning) continue;

                    foreach (var (neighbourX, neighbourY) in GetNeighbours(x, y))
                    {
                        Cell target = GetCell(neighbourX, neighbourY);
                        if (target.Element is Outside || target.State == CellState.Burning) continue;

                        double rate = heatTransferRate;
                        if (neighbourX != x && neighbourY != y)
                        {
                            rate = rate / Math.Sqrt(2);
                        }

                        heatDeltas[neighbourX, neighbourY] += rate * (source.Temperature - target.Temperature);
                    }
                }
            }

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    Cell cell = GetCell(x, y);
                    if (cell.State == CellState.Burning) continue;

                    cell.AddHeat(heatDeltas[x, y]);
                    cell.CoolDown(cell.AmbientTemp, coolingRate);
                }
            }
        }

        public void Step(FireType fireType) 
        {
            UpdateHeat();
            List<(int x, int y)> exposedCells = new List<(int x, int y)>();
            List<(int x, int y)> CellsToIgnite = new List<(int x, int y)>();

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    Cell cell = GetCell(x,y);

                    if (cell.State == CellState.Burning)
                    {
                        foreach(var (neighbourXPos, neighbourYPos) in GetNeighbours(x, y))
                        {
                            Cell neighbour = _cells[neighbourXPos, neighbourYPos]; //get neighbours already checks if the coords are valid so we dont need to reuse GetCell here

                            if (neighbour.State == CellState.Unburned)
                            {
                                var position = (neighbourXPos, neighbourYPos);
                                if (!exposedCells.Contains(position))
                                {
                                    exposedCells.Add(position);
                                }
                            }
                        }
                    }
                }
            }
            foreach (var (x, y) in exposedCells)
            {
                Cell neighbour = _cells[x,y];
                neighbour.Element.Expose();

                if (neighbour.Element.canIgnite())
                {
                    double chanceToIgnite = neighbour.Element.Flammability * fireType.SpreadMultiplier;
                    chanceToIgnite = Math.Clamp(chanceToIgnite, 0, 1);
                    if (_rand.NextDouble() < chanceToIgnite)
                    {
                        CellsToIgnite.Add((x, y));
                    }
                }

            }
            foreach(var (x, y) in CellsToIgnite)
            {
                Ignite(x, y);
            }

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    Cell cell = GetCell(x, y);
                    cell.Tick();
                }
            }
        }

        public IEnumerable<(int x, int y)> GetNeighbours(int x, int y, bool forMovement = false)//later ill use getneighbours for dijsktra so we add formovement to differentiate between which rules to use
        {
            List<(int x, int y)> neighbours = new List<(int x, int y)>();

            for (int offsetInX = -1; offsetInX <= 1; offsetInX++)
            {
                for (int offsetInY = -1; offsetInY <= 1; offsetInY++)
                {
                    if (offsetInX == 0 && offsetInY == 0) continue;

                    int newXPos = x + offsetInX;
                    int newYPos = y + offsetInY;

                    if (!IsInGrid(newXPos, newYPos)) continue;

                    //gotta stop fire slipping through walls diagonally
                    if (offsetInX != 0 && offsetInY != 0)
                    {
                        Cell hCell = _cells[x + offsetInX, y];
                        Cell vCell = _cells[x, y + offsetInY];

                        if (forMovement)
                        {
                            if (!hCell.Element.canBePassedThrough || !vCell.Element.canBePassedThrough)
                            {
                                continue;
                            }
                        }
                        else
                        {
                            if (!hCell.Element.canBePassedThrough && !vCell.Element.canBePassedThrough)
                            {
                                continue;
                            }
                        }
                    }
                    neighbours.Add((newXPos, newYPos));
                }
            }

            return neighbours;
        }
    }
}
