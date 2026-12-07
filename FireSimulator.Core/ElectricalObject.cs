using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class ElectricalObject : OpenFloor
    {
        public ElectricalObject() : base(0.65)
        {
        }

        public override int MonetaryCost
        {
            get { return 1500; }
        }
    }
}
