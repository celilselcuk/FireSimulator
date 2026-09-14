using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class Cell
    {
        public CellState State { get; private set; }

        public BuildingElement Element { get; private set; }

        public int TicksBurning { get; private set; }
        public Cell(BuildingElement element)
        {
            Element = element;
            State = CellState.Unburned;
        }

        public void Ignite()
        {

            if (State != CellState.Unburned)
            {
                return;
            }
            if (!Element.canIgnite())
            {
                return;
            }

            State = CellState.Burning;
            TicksBurning = 0;
        }

        public void Tick()
        {
            if (State == CellState.Burning)
            {
                TicksBurning++;

                if (TicksBurning >= Element.BurnDuration)
                {
                    State = CellState.BurnedOut;
                }
            }
        }
    }
}
