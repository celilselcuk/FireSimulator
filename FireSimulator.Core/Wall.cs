using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class Wall : BuildingElement
    {
        public override double Flammability
        {
            get { return 0; }
        }

        public override int BurnDuration
        {
            get { return 0; }
        }

        public override bool canBePassedThrough
        {
            get { return false; }
        }
    }
}
