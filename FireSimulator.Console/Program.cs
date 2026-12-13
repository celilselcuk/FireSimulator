using FireSimulator.Core;
using System;
using System.Collections.Generic;
using System.IO;


namespace FireSimulator.ConsoleApp
{
    internal class Program
    {
        static void Render(Floor floor, int step)
        {
            for (int y = 0; y < floor.Height; y++)
            {
                for (int x = 0; x < floor.Width; x++)
                {
                    Cell cell = floor.GetCell(x, y);
                    // Show layout elements first
                    if (cell.State == CellState.Unburned)
                    {
                        if (cell.Element is Wall)
                        {
                            Console.Write("#");
                            continue;
                        }
                        if (cell.Element is Exit)
                        {
                            Console.Write("E");
                            continue;
                        }
                        if (cell.Element is Stairwell)
                        {
                            Console.Write("S");
                            continue;
                        }
                        if (cell.Element is FireDoor)
                        {
                            Console.Write("F");
                            continue;
                        }
                        if (cell.Element is Carpet)
                        {
                            Console.Write("C");
                            continue;
                        }

                        if (cell.Element is Vinyl)
                        {
                            Console.Write("V");
                            continue;
                        }
                        if (cell.Element is OpenFloor openFloor)
                        {
                            if (cell.Element is Furniture)
                            {
                                Console.Write("U");
                                continue;
                            }
                            if (cell.Element is Door)
                            {
                                Console.Write("D");
                                continue;
                            }
                            if (cell.Element is Kitchen)
                            {
                                Console.Write("K");
                                continue;
                            }
                        }
                    }
                    if (cell.State == CellState.Unburned)
                    {
                        Console.Write(".");
                    }
                    else if (cell.State == CellState.Burning)
                    {
                        Console.Write("^");
                    }
                    else if (cell.State == CellState.BurnedOut)
                    {
                        Console.Write("X");
                    }
                }
                Console.WriteLine();
            }
        }

        static void RenderSavedFrame(Building building, OwnHashtable<(int floorNumber, int x, int y), (CellState state, double temperature)> frame, int step)
        {
            Console.WriteLine($"Loaded frame {step} from database");
            Console.WriteLine();
            for (int floorNumber = building.FloorCount - 1; floorNumber >= 0; floorNumber--)
            {
                Floor floor = building.GetFloor(floorNumber);
                Console.WriteLine($"-------- FLOOR {floorNumber} --------");
                for (int y = 0; y < floor.Height; y++)
                {
                    for (int x = 0; x < floor.Width; x++)
                    {
                        Cell cell = floor.GetCell(x, y);
                        CellState state = frame[(floorNumber, x, y)].state;

                        if (state == CellState.Unburned)
                        {
                            if (cell.Element is Wall)
                            {
                                Console.Write("#");
                                continue;
                            }
                            if (cell.Element is Exit)
                            {
                                Console.Write("E");
                                continue;
                            }
                            if (cell.Element is Stairwell)
                            {
                                Console.Write("S");
                                continue;
                            }
                            if (cell.Element is FireDoor)
                            {
                                Console.Write("F");
                                continue;
                            }
                            if (cell.Element is Carpet)
                            {
                                Console.Write("C");
                                continue;
                            }

                            if (cell.Element is Vinyl)
                            {
                                Console.Write("V");
                                continue;
                            }
                            if (cell.Element is OpenFloor openFloor)
                            {
                                if (cell.Element is Furniture)
                                {
                                    Console.Write("U");
                                    continue;
                                }
                                if (cell.Element is Door)
                                {
                                    Console.Write("D");
                                    continue;
                                }
                                if (cell.Element is Kitchen)
                                {
                                    Console.Write("K");
                                    continue;
                                }
                            }
                        }
                        if (state == CellState.Unburned)
                        {
                            Console.Write(".");
                        }
                        else if (state == CellState.Burning)
                        {
                            Console.Write("^");
                        }
                        else if (state == CellState.BurnedOut)
                        {
                            Console.Write("X");
                        }
                    }
                    Console.WriteLine();
                }
                Console.WriteLine();
            }

        }

        static void RenderWithPath(Building building, List<(int floorNumber, int x, int y)> pathToExit)
        {
            for (int floorNumber = building.FloorCount - 1; floorNumber >= 0; floorNumber--)
            {
                Floor floor = building.GetFloor(floorNumber);
                Console.WriteLine($"-------- FLOOR {floorNumber} --------");
                for (int y = 0; y < floor.Height; y++)
                {
                    for (int x = 0; x < floor.Width; x++)
                    {
                        Cell cell = floor.GetCell(x, y);

                        if (pathToExit.Contains((floorNumber, x, y)))
                        {
                            Console.Write("*");
                            continue;
                        }
                        if (cell.Element is Wall)
                        {
                            Console.Write("#");
                        }
                        else if (cell.Element is Exit)
                        {
                            Console.Write("E");
                        }
                        else if (cell.Element is Stairwell)
                        {
                            Console.Write("S");
                        }
                        else if (cell.Element is FireDoor)
                        {
                            Console.Write("F");
                        }
                        else if (cell.State == CellState.Burning)
                        {
                            Console.Write("^");
                        }
                        else if (cell.State == CellState.BurnedOut)
                        {
                            Console.Write("X");
                        }
                        else if (cell.Element is OpenFloor)
                        {
                            if (cell.Element is Furniture)
                            {
                                Console.Write("U");
                            }
                            else if (cell.Element is Door)
                            {
                                Console.Write("D");
                            }
                            else if (cell.Element is Kitchen)
                            {
                                Console.Write("K");
                            }
                            else if (cell.Element is Carpet)
                            {
                                Console.Write("C");
                            }
                            else if (cell.Element is Vinyl)
                            {
                                Console.Write("V");
                            }
                            else
                            {
                                Console.Write(".");
                            }
                        }
                    }
                    Console.WriteLine();
                }
            }
        }

        static void RenderBuilding(Building building, int step)
        {
            Console.WriteLine($"BUILDING - STEP {step}");
            Console.WriteLine();

            for (int floorNumber = building.FloorCount - 1; floorNumber >= 0; floorNumber--)
            {
                Console.WriteLine($"-------- FLOOR {floorNumber} --------");
                Render(building.GetFloor(floorNumber), step);
                Console.WriteLine();
            }
        }
        static void Main(string[] args)
        {
            int seed = 1;
            string buildingFolderPath = "FloorPlans/Building2";
            Building building = FloorPlanLoader.LoadBuilding(buildingFolderPath, seed);
            //int personFloorLocation = 2;
            //int personX = 15;
            //int personY = 3;

            List<string> floorLayouts = new List<string>();

            for (int floorNumber = 0; floorNumber < building.FloorCount; floorNumber++)
            {
                string floorPath = Path.Combine(buildingFolderPath, $"Floor{floorNumber}.txt");
                string floorText = File.ReadAllText(floorPath);
                floorLayouts.Add(floorText);
            }

            string separator = Environment.NewLine + "-------FLOOR-------"+ Environment.NewLine;
            string layoutText = string.Join(separator, floorLayouts);

            string dbPath = Path.Combine(AppContext.BaseDirectory, "simulation.db");
            SimulationRepository repo = new SimulationRepository(dbPath);

            int layoutId = repo.SaveLayout("Building #2", building.GetFloor(0).Width, building.GetFloor(0).Height, layoutText);
            int runId = repo.StartRun(layoutId, seed, 0, 17, 9);

            Console.WriteLine("Press any key to start the fire simulation.");
            Console.ReadKey(true);

            building.GetFloor(0).Ignite(17, 9);

            for (int step = 0; step < 20; step++)
            {
                Console.Clear();
                RenderBuilding(building, step);
                repo.SaveFrame(runId, step, building);
                Console.ReadKey();
                building.Step();
            }

            //OwnHashtable<(int floorNumber, int x, int y), (CellState state, double temperature)> savedFrame = repo.LoadFrame(runId, 10);
            //Console.Clear();
            //RenderSavedFrame(building, savedFrame, 10);


            Console.ReadKey();
        }
    }
}
