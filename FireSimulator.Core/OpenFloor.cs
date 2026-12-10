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
        public override int MonetaryCost
        {
            get { return 800; }
        }

        public OpenFloor(double flammability, double ignitionTemperature = 180, int burnDuration = 10)
        {
            if (flammability < 0 || flammability > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(flammability), "Flammability has to be between 0 and 1");
            }

            if (burnDuration <=0)
            {
                throw new ArgumentOutOfRangeException(nameof(burnDuration), "Burn duration has to be greater than 0");
            }

            if (ignitionTemperature <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ignitionTemperature), "Iginition temperature has to be greater than 0");
            }

            Flammability = flammability;
            IgnitionTemperature = ignitionTemperature;
            BurnDuration = burnDuration;
        }
    }
}
