using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class OpenFloor : BuildingElement
    {
        public override double Flammability { get; }
        public override int BurnDuration { get; }

        public OpenFloor(double flammability)
        {
            if (flammability < 0 || flammability > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(flammability), "Flammability has to be between 0 and 1");
            }

            Flammability = flammability;
            BurnDuration = 5;
        }
    }
}
