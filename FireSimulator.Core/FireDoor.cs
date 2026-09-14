using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class FireDoor : BuildingElement
    {
        private int ResTicks { get; }
        private int exposureTick;

        public override double Flammability
        {
            get { return 0.2; }
        }

        public override int BurnDuration
        {
            get { return 8; }
        }

        public FireDoor(int resTicks)
        {
            ResTicks = resTicks;
            exposureTick = 0;
        }

        public override void Expose()
        {
            exposureTick++;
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
