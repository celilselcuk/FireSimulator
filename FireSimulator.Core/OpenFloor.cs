using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class OpenFloor : BuildingElement
    {
        public override double Flammability { get; }
        public override double IgnitionTemperature { get; }
        public override int BurnDuration { get; }

        public OpenFloor(double flammability, double ignitionTemperature = 180)
        {
            if (flammability < 0 || flammability > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(flammability), "Flammability has to be between 0 and 1");
            }

            Flammability = flammability;
            IgnitionTemperature = ignitionTemperature;
            BurnDuration = 10;
        }
    }
}
