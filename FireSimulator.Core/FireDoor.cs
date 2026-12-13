using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class FireDoor : BuildingElement
    {
        private int ResTicks { get; }
        private double exposureTick;
        private double resistanceTemp = 800;
        public override double Flammability
        {
            get { return 0.2; }
        }

        public override int BurnDuration
        {
            get { return 15; }
        }

        public override double IgnitionTemperature
        {
            get { return 400; }
        }
        public override int MonetaryCost
        {
            get { return 1100; }
        }
        public FireDoor(int resTicks)
        {
            ResTicks = resTicks;
            exposureTick = 0;
        }

        public override void Expose(double temp)
        {
            double degreesAboveAmbient = Math.Max(0, temp - 20);
            double damageThisTick = degreesAboveAmbient / (resistanceTemp - 20);
            exposureTick += damageThisTick;
        }

        public override bool canIgnite()
        {
            if (exposureTick >= ResTicks && base.canIgnite())
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}
