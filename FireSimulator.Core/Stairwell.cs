using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class Stairwell : BuildingElement
    {
        public override double Flammability { get { return 0.2; } }
        public override int BurnDuration { get { return 10; } }
        public override bool canBePassedThrough { get { return true; } }
        public override int MonetaryCost
        {
            get { return 2000; }
        }
    }
}
