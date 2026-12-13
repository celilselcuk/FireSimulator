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
        private double FlashoverTemp = 500;
        private int MinimumHotCells = 3;
        public int? FlashoverStep { get; private set; }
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

        public void CheckFlashover(int stepNumber)
        {
            if (FlashoverStep.HasValue) return;

            int hotCells = 0;

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    Cell cell = GetCell(x, y);

                    if (cell.State == CellState.Unburned && cell.Element is not Outside && cell.Temperature > FlashoverTemp)
                    {
                        hotCells++;
                        if (hotCells >= MinimumHotCells)
                        {
                            FlashoverStep = stepNumber;
                            return;
                        }
                    }
                }
            }
        }

        public void Ignite(int x, int y)
        {
            GetCell(x, y).Ignite();
        }

        public void UpdateHeat()
        {
            double heatTransferRate = 0.12;
            double coolingRate = 0.15;
            double[,] heatMap = new double[Width, Height];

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

                        heatMap[neighbourX, neighbourY] += rate * (source.Temperature - target.Temperature);
                    }
                }
            }

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    Cell cell = GetCell(x, y);
                    if (cell.State == CellState.Burning) continue;

                    cell.AddHeat(heatMap[x, y]);
                    cell.CoolDown(cell.AmbientTemp, coolingRate);
                }
            }
        }

        public void Step(FireType fireType) 
        {
            UpdateHeat();
            List<(int x, int y)> cellsToIgnite = new List<(int x, int y)>();
            
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    Cell cell = GetCell(x, y);

                    if (cell.State != CellState.Unburned) continue;

                    cell.Element.Expose(cell.Temperature);
                    double degreesAboveIgnition = cell.Temperature - cell.Element.IgnitionTemperature;

                    if (degreesAboveIgnition <= 0 || !cell.Element.canIgnite()) continue;

                    double heatFactor = degreesAboveIgnition / 100;
                    double chanceToIgnite = heatFactor * cell.Element.Flammability * fireType.SpreadMultiplier;
                    chanceToIgnite = Math.Clamp(chanceToIgnite, 0, 1);

                    if (_rand.NextDouble() < chanceToIgnite)
                    {
                        cellsToIgnite.Add((x, y));
                    }
                }
            }

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    Cell cell = GetCell(x, y);
                    cell.Tick();
                }
            }

            foreach (var (x, y) in cellsToIgnite)
            {
                Ignite(x, y);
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
