using FireSimulator.Core;
using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.ConsoleApp
{
    internal class Program
    {
        static void Render(Floor floor, int step)
        {
            Console.WriteLine($"Step: {step}");
            // note fire spreads bottom right as of now instead of a ring due to iteration order. we fix this in Step() by reading and taking note of all the cells to be ignited then burning them simultaneously at the end of a step
            for (int y = 0; y < floor.Height; y++)
            {
                for (int x = 0; x < floor.Width; x++)
                {
                    Cell cell = floor.GetCell(x, y);
                    if (cell.Element is Wall)
                    {
                        Console.Write("#");
                    }
                    else if (cell.State == CellState.Unburned)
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
        static void Main(string[] args) 
        {
            Floor floor = new Floor(20, 20, 0.5, 1);

            for (int x = 0; x < floor.Width; x++)//build the walll
            {
                if (x!= 9 && x != 10)//gap
                {
                    floor.SetElement(x, 8, new Wall());
                }
            }

            for (int x = 0; x < floor.Width; x++)//build the walll
            {
                floor.SetElement(x, 5, new Wall());
            }
            //test for stopping the fire from spreading diagonally through walls WORKS :)
            //floor.SetElement(10, 7, new Wall());
            //floor.SetElement(11, 8, new Wall());
            //floor.Ignite(11, 7);
            floor.Ignite(floor.Width/2, floor.Height/2);//ignite the middle

            for (int step = 0; step < 20; step++)
            {
                Console.Clear();
                Render(floor, step);
                Console.ReadKey();
                floor.Step();
            }
        }
    }
}
