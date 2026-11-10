using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class Cell
    {
        public CellState State { get; private set; }
        public BuildingElement Element { get; private set; }
        public  double AmbientTemp = 20;
        public double BurningTemp = 800;
        public double Temperature { get; private set; }
        public int TicksBurning { get; private set; }
        public Cell(BuildingElement element)
        {
            Element = element;
            State = CellState.Unburned;
            Temperature = AmbientTemp;
        }
        public void AddHeat(double additionalTemp)
        {
            Temperature += additionalTemp;
        }

        public void CoolDown(double ambientTemp, double rate)
        {
            double difference = Temperature - ambientTemp;
            Temperature = Math.Max(ambientTemp, Temperature - (difference * rate));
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
            Temperature = BurningTemp;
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
